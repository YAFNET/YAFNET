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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.Utilities;

using System.Buffers.Binary;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using WebEssentials.AspNetCore.Pwa.WebPush;
using WebEssentials.AspNetCore.Pwa.WebPush.Model;
using WebEssentials.AspNetCore.Pwa.WebPush.Util;

/// <summary>
/// The encrypted payload and the VAPID signature of the web push requests, checked with the
/// cryptography of .NET (decrypted like a browser does it, the JWT verified like a push service).
/// </summary>
[TestFixture]
public class WebPushEncryptionTests
{
    private const string Payload = "{\"title\":\"Bob replied in Push topic\",\"body\":\"ä ö ü\"}";

    private ECDiffieHellman browserKey;

    private byte[] browserPublicKey;

    private byte[] browserAuth;

    private PushSubscription subscription;

    private VapidDetails vapid;

    [SetUp]
    public void SetUp()
    {
        this.browserKey = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        this.browserPublicKey = ToUncompressed(this.browserKey.ExportParameters(false).Q);
        this.browserAuth = RandomNumberGenerator.GetBytes(16);

        this.subscription = new PushSubscription(
            "https://fcm.googleapis.com/fcm/send/device-1",
            Base64Url(this.browserPublicKey),
            Base64Url(this.browserAuth));

        this.vapid = VapidHelper.GenerateVapidKeys();
        this.vapid.Subject = "mailto:forum@example.com";
    }

    [TearDown]
    public void TearDown()
    {
        this.browserKey?.Dispose();
    }

    [Test]
    [Description("The browser decrypts every notification, also when the shared ECDH secret starts with zero bytes (1 of 256)")]
    public void Every_Payload_Can_Be_Decrypted_Test()
    {
        using var client = new WebPushClient();

        for (var i = 0; i < 3000; i++)
        {
            using var request = client.GenerateRequestDetails(this.subscription, Payload);

            this.Decrypt(request).Should().Be(Payload, $"request {i} must be readable by the browser");
        }
    }

    [Test]
    [Description("The encryption gives the result of the example of RFC 8291 (appendix A) with its keys and salt")]
    public void Rfc8291_Example_Test()
    {
        var result = Encryptor.Encrypt(
            FromBase64Url("BCVxsr7N_eNgVRqvHtD0zTZsEc6-VV-JvLexhqUzORcxaOzi6-AYWXvTBHm4bjyPjs7Vd8pZGH6SRpkNtoIAiw4"),
            FromBase64Url("BTBZMqHH6r4Tts7J_aSIgg"),
            Encoding.UTF8.GetBytes("When I grow up, I want to be a watermelon"),
            ECKeyHelper.GetPrivateKey(FromBase64Url("yfWPiYE-n46HLnH0KqZOF1fJJU3MYrct3AELtAQ-oRw")),
            FromBase64Url("DGv6ra1nlYgDCS1FRnbzlw"));

        // the header and the encrypted record of the RFC, sent one after the other
        Base64Url(result.Payload[..86]).Should().Be(
            "DGv6ra1nlYgDCS1FRnbzlwAAEABBBP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A8");
        Base64Url(result.Payload[86..]).Should().Be(
            "8pfeW0KbunFT06SuDKoJH9Ql87S1QUrdirN6GcG7sFz1y1sqLgVi1VhjVkHsUoEsbI_0LpXMuGvnzQ");
    }

    [Test]
    [Description("A request has the content coding aes128gcm and the RFC 8292 Authorization header, without the Encryption and Crypto-Key headers of the old aesgcm draft")]
    public void Request_Headers_Test()
    {
        using var client = new WebPushClient();

        using var request = client.GenerateRequestDetails(
            this.subscription,
            Payload,
            new Dictionary<string, object> { ["vapidDetails"] = this.vapid });

        request.Content!.Headers.ContentEncoding.Should().Equal("aes128gcm");
        request.Content.Headers.ContentType!.MediaType.Should().Be("application/octet-stream");
        request.Headers.Contains("Encryption").Should().BeFalse();
        request.Headers.Contains("Crypto-Key").Should().BeFalse();
        this.Token(request.Headers.GetValues("Authorization").Single()).Should().HaveCount(3);
    }

    [Test]
    [Description("The VAPID token is a valid ES256 JWT of the public key, the signature has 64 bytes (r and s of 32 bytes each)")]
    public void Vapid_Signature_Is_Valid_Test()
    {
        using var verifier = ECDsa.Create(
            new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = FromUncompressed(FromBase64Url(this.vapid.PublicKey))
            });

        for (var i = 0; i < 300; i++)
        {
            var headers = VapidHelper.GetVapidHeaders(
                "https://fcm.googleapis.com",
                this.vapid.Subject,
                this.vapid.PublicKey,
                this.vapid.PrivateKey);

            var token = this.Token(headers["Authorization"]);
            var signature = FromBase64Url(token[2]);

            signature.Should().HaveCount(64);
            verifier.VerifyData(
                    Encoding.ASCII.GetBytes($"{token[0]}.{token[1]}"),
                    signature,
                    HashAlgorithmName.SHA256)
                .Should().BeTrue();
        }
    }

    [Test]
    [Description("The audience of the VAPID token is the origin of the push service, with its port when it is not the default port")]
    public void Vapid_Audience_Is_The_Origin_Test()
    {
        using var client = new WebPushClient();

        this.Audience(client, "https://push.example.com/send/1").Should().Be("https://push.example.com");
        this.Audience(client, "https://push.example.com:443/send/1").Should().Be("https://push.example.com");
        this.Audience(client, "https://push.example.com:8443/send/1").Should().Be("https://push.example.com:8443");
    }

    [Test]
    [Description("An unknown option is named in the error")]
    public void Unknown_Option_Is_Named_Test()
    {
        using var client = new WebPushClient();

        FluentActions.Invoking(
                () => client.GenerateRequestDetails(
                    this.subscription,
                    Payload,
                    new Dictionary<string, object> { ["TTL"] = 60, ["urgency"] = "high" }))
            .Should().Throw<ArgumentException>().WithMessage("urgency is an invalid option*");
    }

    [Test]
    [Description("A subscription with a p256dh key that is no point of the curve can not be encrypted for")]
    public void Invalid_Browser_Key_Test()
    {
        using var client = new WebPushClient();

        var key = (byte[])this.browserPublicKey.Clone();
        key[40] ^= 0xFF;

        foreach (var p256dh in new[] { Base64Url(key), Base64Url(new byte[65]), Base64Url([4, 1, 2, 3]), "not base64!" })
        {
            var broken = new PushSubscription(this.subscription.Endpoint, p256dh, this.subscription.Auth);

            FluentActions.Invoking(() => client.GenerateRequestDetails(broken, Payload))
                .Should().Throw<InvalidEncryptionDetailsException>(p256dh);
        }
    }

    [Test]
    [Description("The response of the push service is disposed after a successful request")]
    public async Task Response_Is_Disposed_Test()
    {
        var handler = new ResponseHandler();
        using var client = new WebPushClient(new HttpClient(handler));

        await client.SendNotificationAsync(this.subscription, Payload, this.vapid);

        handler.Content.Disposed.Should().BeTrue();
    }

    private string Audience(WebPushClient client, string endpoint)
    {
        var target = new PushSubscription(endpoint, this.subscription.P256DH, this.subscription.Auth);

        using var request = client.GenerateRequestDetails(
            target,
            Payload,
            new Dictionary<string, object> { ["vapidDetails"] = this.vapid });

        var jwt = this.Token(request.Headers.GetValues("Authorization").Single());

        using var payload = JsonDocument.Parse(FromBase64Url(jwt[1]));

        return payload.RootElement.GetProperty("aud").GetString();
    }

    /// <summary>
    /// Decrypts the aes128gcm payload (RFC 8291, RFC 8188) like the browser does.
    /// </summary>
    private string Decrypt(HttpRequestMessage request)
    {
        request.Content!.Headers.ContentEncoding.Should().Equal("aes128gcm");

        var body = request.Content.ReadAsByteArrayAsync().GetAwaiter().GetResult();

        // header: salt (16) || rs (4) || idlen (1) || keyid (the public key of the server)
        var salt = body[..16];
        BinaryPrimitives.ReadUInt32BigEndian(body.AsSpan(16)).Should().Be(4096);
        body[20].Should().Be(65);
        var serverPublicKey = body[21..86];
        var record = body[86..];

        using var server = ECDiffieHellman.Create(
            new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = FromUncompressed(serverPublicKey) });

        var secret = this.browserKey.DeriveRawSecretAgreement(server.PublicKey);

        var ikm = HKDF.DeriveKey(
            HashAlgorithmName.SHA256,
            secret,
            32,
            this.browserAuth,
            [.. Encoding.ASCII.GetBytes("WebPush: info\0"), .. this.browserPublicKey, .. serverPublicKey]);

        var key = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 16, salt, Encoding.ASCII.GetBytes("Content-Encoding: aes128gcm\0"));
        var nonce = HKDF.DeriveKey(HashAlgorithmName.SHA256, ikm, 12, salt, Encoding.ASCII.GetBytes("Content-Encoding: nonce\0"));

        var plain = new byte[record.Length - 16];

        using (var aes = new AesGcm(key, 16))
        {
            try
            {
                aes.Decrypt(nonce, record.AsSpan(0, plain.Length), record.AsSpan(plain.Length), plain);
            }
            catch (AuthenticationTagMismatchException)
            {
                return null;
            }
        }

        // the last record ends with the delimiter 0x02, followed by zero bytes of padding
        var end = Array.LastIndexOf(plain, (byte)2);
        plain.AsSpan(end + 1).ToArray().Should().AllSatisfy(b => b.Should().Be(0));

        return Encoding.UTF8.GetString(plain, 0, end);
    }

    /// <summary>
    /// The token of the RFC 8292 Authorization header (vapid t=..., k=...); checks the public key.
    /// </summary>
    private string[] Token(string authorization)
    {
        var match = System.Text.RegularExpressions.Regex.Match(authorization, "^vapid t=([^,]+), k=(.+)$");
        match.Success.Should().BeTrue(authorization);
        match.Groups[2].Value.Should().Be(this.vapid.PublicKey);

        return match.Groups[1].Value.Split('.');
    }

    private static byte[] ToUncompressed(ECPoint point) => [4, .. point.X, .. point.Y];

    private static ECPoint FromUncompressed(byte[] key) => new() { X = key[1..33], Y = key[33..65] };

    private static string Base64Url(byte[] data) => Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromBase64Url(string text)
    {
        var base64 = text.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64.PadRight(base64.Length + ((4 - (base64.Length % 4)) % 4), '='));
    }

    private sealed class TrackedContent() : ByteArrayContent([])
    {
        public bool Disposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            this.Disposed = true;
            base.Dispose(disposing);
        }
    }

    private sealed class ResponseHandler : HttpMessageHandler
    {
        public TrackedContent Content { get; } = new();

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created) { Content = this.Content });
        }
    }
}
