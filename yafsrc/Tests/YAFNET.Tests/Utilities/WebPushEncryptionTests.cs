/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Tests.Utilities;

using System.Buffers.Binary;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

using YAF.Core.WebPush;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The encrypted payload and the VAPID signature of the web push requests, checked with the
/// cryptography of .NET (decrypted like a browser does it, the JWT verified like a push service).
/// </summary>
[TestFixture]
public class WebPushEncryptionTests
{
    private const string Subject = "mailto:forum@example.com";

    private readonly static DateTimeOffset Now = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

    private const string Payload = "{\"title\":\"Bob replied in Push topic\",\"body\":\"ä ö ü\"}";

    private ECDiffieHellman browserKey;

    private byte[] browserPublicKey;

    private byte[] browserAuth;

    private DeviceSubscription subscription;

    private VapidConfiguration vapid;

    [SetUp]
    public void SetUp()
    {
        this.browserKey = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
        this.browserPublicKey = ToUncompressed(this.browserKey.ExportParameters(false).Q);
        this.browserAuth = RandomNumberGenerator.GetBytes(16);

        this.subscription = this.Subscription("https://fcm.googleapis.com/fcm/send/device-1", Base64Url(this.browserPublicKey));

        this.vapid = VapidHelper.GenerateVapidKeys();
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
        for (var i = 0; i < 3000; i++)
        {
            using var request = this.Request(this.subscription);

            this.Decrypt(request).Should().Be(Payload, $"request {i} must be readable by the browser");
        }
    }

    [Test]
    [Description("The encryption gives the result of the example of RFC 8291 (appendix A) with its keys and salt")]
    public void Rfc8291_Example_Test()
    {
        using var messageKey = ECDiffieHellman.Create(
            new ECParameters
            {
                Curve = ECCurve.NamedCurves.nistP256,
                Q = FromUncompressed(FromBase64Url("BP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A8")),
                D = FromBase64Url("yfWPiYE-n46HLnH0KqZOF1fJJU3MYrct3AELtAQ-oRw")
            });

        var result = WebPushEncryption.Encrypt(
            FromBase64Url("BCVxsr7N_eNgVRqvHtD0zTZsEc6-VV-JvLexhqUzORcxaOzi6-AYWXvTBHm4bjyPjs7Vd8pZGH6SRpkNtoIAiw4"),
            FromBase64Url("BTBZMqHH6r4Tts7J_aSIgg"),
            Encoding.UTF8.GetBytes("When I grow up, I want to be a watermelon"),
            messageKey,
            FromBase64Url("DGv6ra1nlYgDCS1FRnbzlw"));

        // the header and the encrypted record of the RFC, sent one after the other
        Base64Url(result[..86]).Should().Be(
            "DGv6ra1nlYgDCS1FRnbzlwAAEABBBP4z9KsN6nGRTbVYI_c7VJSPQTBtkgcy27mlmlMoZIIgDll6e3vCYLocInmYWAmS6TlzAC8wEqKK6PBru3jl7A8");
        Base64Url(result[86..]).Should().Be(
            "8pfeW0KbunFT06SuDKoJH9Ql87S1QUrdirN6GcG7sFz1y1sqLgVi1VhjVkHsUoEsbI_0LpXMuGvnzQ");
    }

    [Test]
    [Description("A request has the content coding aes128gcm and the RFC 8292 Authorization header, without the Encryption and Crypto-Key headers of the old aesgcm draft")]
    public void Request_Headers_Test()
    {
        using var request = this.Request(this.subscription);

        request.Content!.Headers.ContentEncoding.Should().Equal("aes128gcm");
        request.Content.Headers.ContentType!.MediaType.Should().Be("application/octet-stream");
        request.Headers.GetValues("TTL").Should().Equal("2419200");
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
            var token = this.Token(
                VapidHelper.CreateAuthorization(this.vapid, new Uri(this.subscription.EndPoint), Subject, Now).ToString());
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
        this.Audience("https://push.example.com/send/1").Should().Be("https://push.example.com");
        this.Audience("https://push.example.com:443/send/1").Should().Be("https://push.example.com");
        this.Audience("https://push.example.com:8443/send/1").Should().Be("https://push.example.com:8443");
    }

    [Test]
    [Description("The VAPID token has the contact of the forum and ends after 12 hours (a push service refuses more than 24)")]
    public void Vapid_Claims_Test()
    {
        using var claims = this.Claims("https://push.example.com/send/1");

        claims.RootElement.GetProperty("sub").GetString().Should().Be(Subject);
        claims.RootElement.GetProperty("exp").GetInt64().Should().Be(Now.AddHours(12).ToUnixTimeSeconds());
    }

    [Test]
    [Description("The longest payload gives a body of 4096 bytes, the limit of the push services; a longer one is refused")]
    public void Longest_Payload_Test()
    {
        var longest = new string('x', WebPushEncryption.MaxPayloadLength);

        using var request = this.Request(this.subscription, longest);

        request.Content!.Headers.ContentLength.Should().Be(4096);
        this.Decrypt(request).Should().Be(longest);

        FluentActions.Invoking(() => this.Request(this.subscription, longest + "x")).Should().Throw<ArgumentException>();
    }

    [Test]
    [Description("A subscription with a p256dh key that is no point of the curve can not be encrypted for")]
    public void Invalid_Browser_Key_Test()
    {
        var key = (byte[])this.browserPublicKey.Clone();
        key[40] ^= 0xFF;

        foreach (var p256dh in new[] { Base64Url(key), Base64Url(new byte[65]), Base64Url([4, 1, 2, 3]), "not base64!" })
        {
            var broken = this.Subscription(this.subscription.EndPoint, p256dh);

            FluentActions.Invoking(() => this.Request(broken)).Should().Throw<InvalidPushSubscriptionException>(p256dh);
        }

        foreach (var auth in new[] { null, "", "AAAA", "not base64!" })
        {
            var broken = this.Subscription(this.subscription.EndPoint, this.subscription.P256dh);
            broken.Auth = auth;

            FluentActions.Invoking(() => this.Request(broken)).Should().Throw<InvalidPushSubscriptionException>(auth);
        }
    }

    private DeviceSubscription Subscription(string endpoint, string p256dh)
    {
        return new DeviceSubscription { EndPoint = endpoint, P256dh = p256dh, Auth = Base64Url(this.browserAuth) };
    }

    private HttpRequestMessage Request(DeviceSubscription target, string payload = Payload)
    {
        return WebPushRequest.Create(target, payload, this.vapid, Subject, Now);
    }

    private string Audience(string endpoint)
    {
        using var claims = this.Claims(endpoint);

        return claims.RootElement.GetProperty("aud").GetString();
    }

    private JsonDocument Claims(string endpoint)
    {
        using var request = this.Request(this.Subscription(endpoint, this.subscription.P256dh));

        var jwt = this.Token(request.Headers.GetValues("Authorization").Single());

        return JsonDocument.Parse(FromBase64Url(jwt[1]));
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
}
