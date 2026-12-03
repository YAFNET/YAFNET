/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */
namespace YAF.Tests.HostIntegration;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A member adds a passkey in the settings and signs in with it, without a password; a removed passkey no longer
/// signs in. The browser side (navigator.credentials) is a software authenticator here (ES256, no attestation).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Adds_A_Passkey_And_Signs_In_With_It()
    {
        await this.RegisterAsync("PasskeyUser");

        var authenticator = new SoftwareAuthenticator();

        using (var member = await this.SignInAsync("PasskeyUser"))
        {
            // the wrong password: nothing is added
            var options = await PostOptionsAsync(member, "/Profile/EditSettings", "/Profile/EditSettings/PasskeyOptions");
            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditSettings",
                form: "#PasskeyAddForm",
                values: new Dictionary<string, string>
                {
                    ["PasskeyCredential"] = authenticator.Create(options),
                    ["PasskeyName"] = "Laptop",
                    ["CurrentPassword"] = "wrong"
                });

            OkPage(response, body);
            this.Scalar("select count(*) from yaf_AspNetUserPasskeys").Should().Be(0);

            options = await PostOptionsAsync(member, "/Profile/EditSettings", "/Profile/EditSettings/PasskeyOptions");
            (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditSettings",
                form: "#PasskeyAddForm",
                values: new Dictionary<string, string>
                {
                    ["PasskeyCredential"] = authenticator.Create(options),
                    ["PasskeyName"] = "<b>Laptop</b>",
                    ["CurrentPassword"] = HostApplication.Password
                });

            OkPage(response, body);
            body.Should().Contain("The passkey was added.", HtmlForms.PageMessages(body)).And.Contain("PasskeyList").And.Contain("Laptop");
            this.Scalar("select count(*) from yaf_AspNetUserPasskeys").Should().Be(1);
        }

        // a visitor signs in with the passkey (the forum asks for any passkey, the user comes from the passkey)
        using (var visitor = this.Host.CreateBrowser())
        {
            var options = await PostOptionsAsync(visitor, "/Account/Login", "/Account/Login?handler=PasskeyOptions");
            var (response, body) = await HtmlForms.SubmitAsync(
                visitor,
                "/Account/Login",
                form: "#PasskeyForm",
                values: new Dictionary<string, string> { ["passkeyCredential"] = authenticator.Get(options) });

            OkPage(response, body);
            (await this.WhoAmIAsync(visitor)).Should().Be("PasskeyUser");
            this.Scalar("select count(*) from yaf_AspNetUserPasskeys where LastUsed is not null").Should().Be(1);
        }

        // the member removes the passkey, then it signs in no more
        using (var member = await this.SignInAsync("PasskeyUser"))
        {
            var (response, body) = await HtmlForms.SubmitAsync(member, "/Profile/EditSettings", "RemovePasskey");

            OkPage(response, body);
            body.Should().Contain("The passkey was removed.");
            this.Scalar("select count(*) from yaf_AspNetUserPasskeys").Should().Be(0);
        }

        using (var visitor = this.Host.CreateBrowser())
        {
            var options = await PostOptionsAsync(visitor, "/Account/Login", "/Account/Login?handler=PasskeyOptions");
            var (response, body) = await HtmlForms.SubmitAsync(
                visitor,
                "/Account/Login",
                form: "#PasskeyForm",
                values: new Dictionary<string, string> { ["passkeyCredential"] = authenticator.Get(options) });

            OkPage(response, body);
            body.Should().Contain("The sign-in with the passkey failed.");
            (await this.WhoAmIAsync(visitor)).Should().BeNull();
        }
    }

    /// <summary>
    /// Asks the page for the options of the browser, like the script (antiforgery token in a header).
    /// </summary>
    private async static Task<JsonNode> PostOptionsAsync(HttpClient browser, string page, string url)
    {
        // a browser sends the origin with a POST, Identity compares it with the origin the authenticator signed
        if (!browser.DefaultRequestHeaders.Contains("Origin"))
        {
            browser.DefaultRequestHeaders.Add("Origin", "https://localhost");
        }

        var (_, html) = await HtmlForms.GetAsync(browser, page);
        var document = await new HtmlParser().ParseDocumentAsync(html);
        var token = document.QuerySelector("input[name=__RequestVerificationToken]")!.GetAttribute("value");

        using var request = new HttpRequestMessage(HttpMethod.Post, url);

        request.Headers.Add("RequestVerificationToken", token);

        using var response = await browser.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return JsonNode.Parse(await response.Content.ReadAsStringAsync());
    }

    /// <summary>
    /// A passkey on a device: creates the credential and signs the challenges (WebAuthn level 3 JSON).
    /// </summary>
    private sealed class SoftwareAuthenticator
    {
        private const string Origin = "https://localhost";

        private readonly ECDsa key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        private readonly byte[] credentialId = RandomNumberGenerator.GetBytes(32);

        private byte[] userHandle;

        private uint signCount;

        public string Create(JsonNode options)
        {
            this.userHandle = Base64Url((string)options["user"]!["id"]);

            var clientData = ClientData("webauthn.create", (string)options["challenge"]);
            var parameters = this.key.ExportParameters(false);

            // the COSE key: kty EC2, alg ES256, crv P-256, x, y
            var coseKey = Cbor.Map(
                (Cbor.Int(1), Cbor.Int(2)),
                (Cbor.Int(3), Cbor.Int(-7)),
                (Cbor.Int(-1), Cbor.Int(1)),
                (Cbor.Int(-2), Cbor.Bytes(parameters.Q.X)),
                (Cbor.Int(-3), Cbor.Bytes(parameters.Q.Y)));

            var authData = AuthData(
                0x45,
                0,
                [.. new byte[16], (byte)(this.credentialId.Length >> 8), (byte)this.credentialId.Length, .. this.credentialId, .. coseKey]);

            var attestation = Cbor.Map(
                (Cbor.Text("fmt"), Cbor.Text("none")),
                (Cbor.Text("attStmt"), Cbor.Map()),
                (Cbor.Text("authData"), Cbor.Bytes(authData)));

            return JsonSerializer.Serialize(
                new
                {
                    id = Encode(this.credentialId),
                    rawId = Encode(this.credentialId),
                    type = "public-key",
                    authenticatorAttachment = "platform",
                    clientExtensionResults = new { },
                    response = new
                    {
                        clientDataJSON = Encode(clientData),
                        attestationObject = Encode(attestation),
                        transports = new[] { "internal" }
                    }
                });
        }

        public string Get(JsonNode options)
        {
            var clientData = ClientData("webauthn.get", (string)options["challenge"]);
            var authData = AuthData(0x05, ++this.signCount, []);
            var signature = this.key.SignData(
                [.. authData, .. SHA256.HashData(clientData)],
                HashAlgorithmName.SHA256,
                DSASignatureFormat.Rfc3279DerSequence);

            return JsonSerializer.Serialize(
                new
                {
                    id = Encode(this.credentialId),
                    rawId = Encode(this.credentialId),
                    type = "public-key",
                    authenticatorAttachment = "platform",
                    clientExtensionResults = new { },
                    response = new
                    {
                        clientDataJSON = Encode(clientData),
                        authenticatorData = Encode(authData),
                        signature = Encode(signature),
                        userHandle = Encode(this.userHandle)
                    }
                });
        }

        private static byte[] ClientData(string type, string challenge)
        {
            return Encoding.UTF8.GetBytes(
                JsonSerializer.Serialize(new { type, challenge, origin = Origin, crossOrigin = false }));
        }

        private static byte[] AuthData(byte flags, uint count, byte[] attested)
        {
            return
            [
                .. SHA256.HashData(Encoding.UTF8.GetBytes("localhost")), flags,
                (byte)(count >> 24), (byte)(count >> 16), (byte)(count >> 8), (byte)count, .. attested
            ];
        }

        private static string Encode(byte[] bytes)
        {
            return System.Buffers.Text.Base64Url.EncodeToString(bytes);
        }

        private static byte[] Base64Url(string text)
        {
            return System.Buffers.Text.Base64Url.DecodeFromChars(text);
        }
    }

    /// <summary>
    /// The few CBOR items of an attestation.
    /// </summary>
    private static class Cbor
    {
        public static byte[] Int(int value)
        {
            return value >= 0 ? Head(0, (ulong)value) : Head(1, (ulong)(-1 - value));
        }

        public static byte[] Bytes(byte[] value)
        {
            return [.. Head(2, (ulong)value.Length), .. value];
        }

        public static byte[] Text(string value)
        {
            var bytes = Encoding.UTF8.GetBytes(value);

            return [.. Head(3, (ulong)bytes.Length), .. bytes];
        }

        public static byte[] Map(params (byte[] Key, byte[] Value)[] entries)
        {
            return [.. Head(5, (ulong)entries.Length), .. entries.SelectMany(e => e.Key.Concat(e.Value))];
        }

        private static byte[] Head(int major, ulong value)
        {
            var type = (byte)(major << 5);

            return value switch
            {
                < 24 => [(byte)(type | (byte)value)],
                < 256 => [(byte)(type | 24), (byte)value],
                _ => [(byte)(type | 25), (byte)(value >> 8), (byte)value]
            };
        }
    }
}
