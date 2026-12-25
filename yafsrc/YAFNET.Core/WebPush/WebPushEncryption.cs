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
using System.Buffers.Binary;
using System.Security.Cryptography;

/// <summary>
/// Encrypts the payload of a push message for the browser (RFC 8291) with the content coding aes128gcm (RFC 8188).
/// </summary>
internal static class WebPushEncryption
{
    /// <summary>
    /// The longest payload that push services have to accept: 4096 bytes with the header (86 bytes), the
    /// delimiter and the tag.
    /// </summary>
    public const int MaxPayloadLength = RecordSize - HeaderLength - 1 - TagLength;

    private const int SaltLength = 16;

    private const int AuthSecretLength = 16;

    /// <summary>
    /// The record size; a push message is always a single record.
    /// </summary>
    private const int RecordSize = 4096;

    private const int TagLength = 16;

    /// <summary>
    /// The header: salt, record size, length of the key and the public key of the message.
    /// </summary>
    private const int HeaderLength = SaltLength + sizeof(uint) + 1 + P256KeyHelper.PublicKeyLength;

    /// <summary>
    /// Encrypts a payload with a new key and salt.
    /// </summary>
    /// <param name="browserKey">The public key of the browser (p256dh).</param>
    /// <param name="authSecret">The authentication secret of the browser (auth).</param>
    /// <param name="payload">The payload.</param>
    /// <returns>The body of the request.</returns>
    public static byte[] Encrypt(byte[] browserKey, byte[] authSecret, byte[] payload)
    {
        using var messageKey = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);

        return Encrypt(browserKey, authSecret, payload, messageKey, RandomNumberGenerator.GetBytes(SaltLength));
    }

    /// <summary>
    /// Encrypts a payload.
    /// </summary>
    /// <param name="browserKey">The public key of the browser (p256dh).</param>
    /// <param name="authSecret">The authentication secret of the browser (auth).</param>
    /// <param name="payload">The payload.</param>
    /// <param name="messageKey">The key pair of this message.</param>
    /// <param name="salt">The salt of this message.</param>
    /// <returns>The body of the request.</returns>
    /// <exception cref="FormatException">The keys of the browser are not valid.</exception>
    /// <exception cref="ArgumentException">The payload is too long.</exception>
    public static byte[] Encrypt(
        byte[] browserKey,
        byte[] authSecret,
        byte[] payload,
        ECDiffieHellman messageKey,
        byte[] salt)
    {
        if (payload.Length > MaxPayloadLength)
        {
            throw new ArgumentException(
                $"The payload of a push message can have {MaxPayloadLength} bytes, it has {payload.Length}.",
                nameof(payload));
        }

        if (authSecret.Length != AuthSecretLength)
        {
            throw new FormatException("The authentication secret must have 16 bytes.");
        }

        using var browser = ECDiffieHellman.Create(
            new ECParameters { Curve = ECCurve.NamedCurves.nistP256, Q = P256KeyHelper.ToPoint(browserKey) });
        using var browserPublicKey = browser.PublicKey;

        var messagePublicKey = P256KeyHelper.ToBytes(messageKey.ExportParameters(false).Q);
        var sharedSecret = messageKey.DeriveRawSecretAgreement(browserPublicKey);

        // RFC 8291, section 3.4: the authentication secret and both public keys are part of the key material
        byte[] keyInfo = [.. "WebPush: info\0"u8, .. browserKey, .. messagePublicKey];
        var keyMaterial = HKDF.DeriveKey(HashAlgorithmName.SHA256, sharedSecret, 32, authSecret, keyInfo);

        var key = HKDF.DeriveKey(
            HashAlgorithmName.SHA256, keyMaterial, 16, salt, "Content-Encoding: aes128gcm\0"u8.ToArray());
        var nonce = HKDF.DeriveKey(
            HashAlgorithmName.SHA256, keyMaterial, 12, salt, "Content-Encoding: nonce\0"u8.ToArray());

        // the delimiter 0x02 marks the last (here the only) record
        byte[] record = [.. payload, 0x02];

        var body = new byte[HeaderLength + record.Length + TagLength];

        salt.CopyTo(body, 0);
        BinaryPrimitives.WriteUInt32BigEndian(body.AsSpan(SaltLength), RecordSize);
        body[SaltLength + sizeof(uint)] = P256KeyHelper.PublicKeyLength;
        messagePublicKey.CopyTo(body, SaltLength + sizeof(uint) + 1);

        using var aes = new AesGcm(key, TagLength);

        aes.Encrypt(
            nonce,
            record,
            body.AsSpan(HeaderLength, record.Length),
            body.AsSpan(HeaderLength + record.Length));

        return body;
    }
}
