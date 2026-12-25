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
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;

/// <summary>
/// Reads and writes the keys of the P-256 curve as web push uses them: base64, the public key uncompressed.
/// </summary>
internal static class P256KeyHelper
{
    /// <summary>
    /// The length of a coordinate of a point and of a private key.
    /// </summary>
    public const int CoordinateLength = 32;

    /// <summary>
    /// The length of an uncompressed public key: the marker 0x04 and both coordinates.
    /// </summary>
    public const int PublicKeyLength = 1 + (2 * CoordinateLength);

    /// <summary>
    /// The prime of the field and the coefficient b of the curve (FIPS 186, SP 800-186).
    /// </summary>
    private readonly static BigInteger Prime = ParseHex("ffffffff00000001000000000000000000000000ffffffffffffffffffffffff");

    private readonly static BigInteger CoefficientB = ParseHex("5ac635d8aa3a93e7b3ebbd55769886bc651d06b0cc53b0f63bce3c3e27d2604b");

    /// <summary>
    /// Decodes base64, url safe or standard (the forum script sends the keys of the browser as standard base64),
    /// with or without padding.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The bytes.</returns>
    /// <exception cref="FormatException">The text is no base64.</exception>
    public static byte[] Decode(string text)
    {
        return Base64Url.DecodeFromChars((text ?? string.Empty).Replace('+', '-').Replace('/', '_'));
    }

    /// <summary>
    /// Gets the uncompressed public key of a point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns>The public key.</returns>
    public static byte[] ToBytes(ECPoint point)
    {
        return [0x04, .. point.X, .. point.Y];
    }

    /// <summary>
    /// Gets the point of an uncompressed public key. The point is checked here: every platform reports a point that
    /// is not on the curve with another exception, it could not be distinguished from an error of the server.
    /// </summary>
    /// <param name="publicKey">The public key.</param>
    /// <returns>The point.</returns>
    /// <exception cref="FormatException">The bytes are no public key of the curve.</exception>
    public static ECPoint ToPoint(byte[] publicKey)
    {
        if (publicKey.Length != PublicKeyLength || publicKey[0] != 0x04)
        {
            throw new FormatException("The public key must be an uncompressed key with 65 bytes.");
        }

        var point = new ECPoint
                    {
                        X = publicKey[1..(1 + CoordinateLength)],
                        Y = publicKey[(1 + CoordinateLength)..]
                    };

        if (!IsOnCurve(point))
        {
            throw new FormatException("The public key is no point of the P-256 curve.");
        }

        return point;
    }

    /// <summary>
    /// Checks the equation of the curve: y² = x³ - 3x + b.
    /// </summary>
    private static bool IsOnCurve(ECPoint point)
    {
        var x = new BigInteger(point.X, isUnsigned: true, isBigEndian: true);
        var y = new BigInteger(point.Y, isUnsigned: true, isBigEndian: true);

        return x < Prime && y < Prime && ((y * y) - ((x * x * x) - (3 * x) + CoefficientB)) % Prime == 0;
    }

    private static BigInteger ParseHex(string hex)
    {
        return BigInteger.Parse($"0{hex}", NumberStyles.HexNumber, CultureInfo.InvariantCulture);
    }
}
