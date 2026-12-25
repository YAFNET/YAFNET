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

namespace YAF.Core.WebPush;

using System;
using System.Buffers.Text;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text.Json;

using YAF.Types.Objects;

/// <summary>
/// The VAPID keys that identify the forum to the push services, and the signed token of a request (RFC 8292).
/// </summary>
public static class VapidHelper
{
    /// <summary>
    /// The lifetime of a token, a push service refuses a token of more than 24 hours.
    /// </summary>
    private readonly static TimeSpan TokenLifetime = TimeSpan.FromHours(12);

    /// <summary>
    /// Generates a new key pair for the <see cref="VapidConfiguration"/> of the forum.
    /// </summary>
    /// <returns>The public and the private key as url safe base64 without padding.</returns>
    public static VapidConfiguration GenerateVapidKeys()
    {
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);

        var parameters = key.ExportParameters(true);

        return new VapidConfiguration
               {
                   PublicKey = Base64Url.EncodeToString(P256KeyHelper.ToBytes(parameters.Q)),
                   PrivateKey = Base64Url.EncodeToString(parameters.D)
               };
    }

    /// <summary>
    /// Creates the Authorization header of a request to a push service.
    /// </summary>
    /// <param name="keys">The keys of the forum.</param>
    /// <param name="endpoint">The endpoint of the subscription.</param>
    /// <param name="subject">The contact of the forum (a mailto: or https: address).</param>
    /// <param name="now">The current time.</param>
    /// <returns>The header with the signed token and the public key.</returns>
    /// <exception cref="ArgumentException">The keys are no valid VAPID keys.</exception>
    public static AuthenticationHeaderValue CreateAuthorization(
        VapidConfiguration keys,
        Uri endpoint,
        string subject,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(keys);
        ArgumentNullException.ThrowIfNull(endpoint);

        using var key = ImportKeys(keys, out var publicKey);

        var header = JsonSerializer.SerializeToUtf8Bytes(new { typ = "JWT", alg = "ES256" });

        // the audience is the origin of the push service (with its port if it is not the default port)
        var claims = JsonSerializer.SerializeToUtf8Bytes(
            new
            {
                aud = endpoint.GetLeftPart(UriPartial.Authority),
                exp = now.Add(TokenLifetime).ToUnixTimeSeconds(),
                sub = subject
            });

        var content = $"{Base64Url.EncodeToString(header)}.{Base64Url.EncodeToString(claims)}";

        // the signature of a JWT is r and s with 32 bytes each, not the ASN.1 format
        var signature = key.SignData(
            Encoding.ASCII.GetBytes(content),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);

        return new AuthenticationHeaderValue(
            "vapid",
            $"t={content}.{Base64Url.EncodeToString(signature)}, k={Base64Url.EncodeToString(publicKey)}");
    }

    /// <summary>
    /// Imports the configured keys.
    /// </summary>
    /// <param name="keys">The keys.</param>
    /// <param name="publicKey">The bytes of the public key.</param>
    /// <returns>The key that signs the token.</returns>
    private static ECDsa ImportKeys(VapidConfiguration keys, out byte[] publicKey)
    {
        try
        {
            publicKey = P256KeyHelper.Decode(keys.PublicKey);

            var privateKey = P256KeyHelper.Decode(keys.PrivateKey);

            if (privateKey.Length != P256KeyHelper.CoordinateLength)
            {
                throw new FormatException("The private key must have 32 bytes.");
            }

            return ECDsa.Create(
                new ECParameters
                {
                    Curve = ECCurve.NamedCurves.nistP256,
                    Q = P256KeyHelper.ToPoint(publicKey),
                    D = privateKey
                });
        }
        catch (Exception x) when (x is FormatException or CryptographicException or PlatformNotSupportedException)
        {
            throw new ArgumentException("The keys of the VapidConfiguration are no valid VAPID keys.", nameof(keys), x);
        }
    }
}
