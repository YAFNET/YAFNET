using System;
using System.Buffers.Binary;
using System.Text;

using Org.BouncyCastle.Crypto.Engines;
using Org.BouncyCastle.Crypto.Modes;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Security;
using Org.BouncyCastle.Utilities;

using WebEssentials.AspNetCore.Pwa.WebPush.Model;

namespace WebEssentials.AspNetCore.Pwa.WebPush.Util;

/// <summary>
/// Encrypts a push message with the content coding aes128gcm (RFC 8188) as defined for web push in RFC 8291.
/// Originally based on https://github.com/LogicSoftware/WebPushEncryption/blob/master/src/Encryptor.cs
/// </summary>
internal static class Encryptor
{
    /// <summary>
    /// The record size of the content coding header: the push message is a single record of at most 4096 bytes.
    /// </summary>
    private const int RecordSize = 4096;

    /// <summary>
    /// Encrypts the payload for the browser.
    /// </summary>
    /// <param name="userKey">The public key of the browser (p256dh, url safe base64).</param>
    /// <param name="userSecret">The authentication secret of the browser (auth, url safe base64).</param>
    /// <param name="payload">The payload.</param>
    /// <returns>The encrypted payload.</returns>
    public static EncryptionResult Encrypt(string userKey, string userSecret, string payload)
    {
        var userKeyBytes = UrlBase64.Decode(userKey);
        var userSecretBytes = UrlBase64.Decode(userSecret);
        var payloadBytes = Encoding.UTF8.GetBytes(payload);

        return Encrypt(userKeyBytes, userSecretBytes, payloadBytes);
    }

    /// <summary>
    /// Encrypts the payload for the browser with a new key pair and a new salt.
    /// </summary>
    /// <param name="userKey">The public key of the browser (uncompressed P-256 point, 65 bytes).</param>
    /// <param name="userSecret">The authentication secret of the browser (16 bytes).</param>
    /// <param name="payload">The payload.</param>
    /// <returns>The encrypted payload.</returns>
    public static EncryptionResult Encrypt(byte[] userKey, byte[] userSecret, byte[] payload)
    {
        var serverKeyPair = ECKeyHelper.GenerateKeys();

        return Encrypt(userKey, userSecret, payload, (ECPrivateKeyParameters)serverKeyPair.Private, GenerateSalt(16));
    }

    /// <summary>
    /// Encrypts the payload for the browser (RFC 8291 section 3.4).
    /// </summary>
    /// <param name="userKey">The public key of the browser (uncompressed P-256 point, 65 bytes).</param>
    /// <param name="userSecret">The authentication secret of the browser (16 bytes).</param>
    /// <param name="payload">The payload.</param>
    /// <param name="serverPrivateKey">The private key of the application server for this message.</param>
    /// <param name="salt">The salt of this message (16 bytes).</param>
    /// <returns>The encrypted payload: the content coding header followed by the encrypted record.</returns>
    internal static EncryptionResult Encrypt(
        byte[] userKey,
        byte[] userSecret,
        byte[] payload,
        ECPrivateKeyParameters serverPrivateKey,
        byte[] salt)
    {
        var ecdhAgreement = AgreementUtilities.GetBasicAgreement("ECDH");
        ecdhAgreement.Init(serverPrivateKey);

        var userPublicKey = ECKeyHelper.GetPublicKey(userKey);

        // the shared secret is the x coordinate with its full 32 bytes, also when it starts with zero bytes
        var ecdhSecret = BigIntegers.AsUnsignedByteArray(
            ecdhAgreement.GetFieldSize(),
            ecdhAgreement.CalculateAgreement(userPublicKey));

        var serverPublicKey = serverPrivateKey.Parameters.G.Multiply(serverPrivateKey.D).Normalize().GetEncoded(false);

        // the key info: "WebPush: info", a zero byte, the public key of the browser and the one of the server
        byte[] keyInfo = [.. "WebPush: info\0"u8, .. userKey, .. serverPublicKey];

        var ikm = HKDF(userSecret, ecdhSecret, keyInfo, 32);
        var cek = HKDF(salt, ikm, [.. "Content-Encoding: aes128gcm\0"u8], 16);
        var nonce = HKDF(salt, ikm, [.. "Content-Encoding: nonce\0"u8], 12);

        // a single record: the plaintext and the padding delimiter 0x02 of the last record, no padding
        byte[] record = [.. payload, 0x02];
        var encryptedRecord = EncryptAes(nonce, cek, record);

        // header: salt (16) || rs (4) || idlen (1) || keyid (the public key of the server, 65)
        var header = new byte[16 + 4 + 1 + serverPublicKey.Length];
        salt.CopyTo(header, 0);
        BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(16), RecordSize);
        header[20] = (byte)serverPublicKey.Length;
        serverPublicKey.CopyTo(header, 21);

        return new EncryptionResult
        {
            Salt = salt,
            Payload = [.. header, .. encryptedRecord],
            PublicKey = serverPublicKey
        };
    }

    /// <summary>
    /// Generates the salt.
    /// </summary>
    /// <param name="length">The length.</param>
    /// <returns>The random salt.</returns>
    private static byte[] GenerateSalt(int length)
    {
        var salt = new byte[length];
        var random = new SecureRandom();
        random.NextBytes(salt);
        return salt;
    }

    /// <summary>
    /// Encrypts the record with AES-128-GCM.
    /// </summary>
    /// <param name="nonce">The nonce.</param>
    /// <param name="cek">The content encryption key.</param>
    /// <param name="message">The record.</param>
    /// <returns>The cipher text with the authentication tag.</returns>
    private static byte[] EncryptAes(byte[] nonce, byte[] cek, byte[] message)
    {
        var cipher = new GcmBlockCipher(new AesEngine());
        var parameters = new AeadParameters(new KeyParameter(cek), 128, nonce);
        cipher.Init(true, parameters);

        //Generate Cipher Text With Auth Tag
        var cipherText = new byte[cipher.GetOutputSize(message.Length)];
        var len = cipher.ProcessBytes(message, 0, message.Length, cipherText, 0);
        cipher.DoFinal(cipherText, len);

        return cipherText;
    }

    /// <summary>
    /// The expand step of HKDF-SHA-256 for at most 32 bytes.
    /// </summary>
    /// <param name="key">The pseudorandom key.</param>
    /// <param name="info">The info.</param>
    /// <param name="length">The length.</param>
    /// <returns>The output key material.</returns>
    public static byte[] HKDFSecondStep(byte[] key, byte[] info, int length)
    {
        var hmac = new HmacSha256(key);
        byte[] infoAndOne = [.. info, 0x01];
        var result = hmac.ComputeHash(infoAndOne);

        if (result.Length > length)
        {
            Array.Resize(ref result, length);
        }

        return result;
    }

    /// <summary>
    /// HKDF-SHA-256 (extract and expand) for at most 32 bytes.
    /// </summary>
    /// <param name="salt">The salt.</param>
    /// <param name="prk">The input key material.</param>
    /// <param name="info">The information.</param>
    /// <param name="length">The length.</param>
    /// <returns>The output key material.</returns>
    public static byte[] HKDF(byte[] salt, byte[] prk, byte[] info, int length)
    {
        var hmac = new HmacSha256(salt);
        var key = hmac.ComputeHash(prk);

        return HKDFSecondStep(key, info, length);
    }
}
