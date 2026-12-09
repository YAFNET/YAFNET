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

using System.Diagnostics.CodeAnalysis;

namespace YAF.Core.Membership;

using System;
using System.Security.Cryptography;
using System.Text;

using Microsoft.AspNetCore.Identity;

using PasswordVerificationResult = Microsoft.AspNetCore.Identity.PasswordVerificationResult;

#pragma warning disable S101
/// <summary>
/// The password hasher of the forum: the ASP.NET Core Identity hashes, and the passwords that were migrated from the
/// legacy membership provider (stored as <c>password|format|salt</c>), which are verified with the legacy
/// settings and then need a rehash.
/// </summary>
[SuppressMessage("ReSharper", "InconsistentNaming")]
public class SQLPasswordHasher : PasswordHasher<AspNetUsers>
{
    /// <summary>
    /// Verifies the provided password against the stored hash. A migrated legacy password (clear text, MD5 of
    /// YAF.NET 1.x or a hash of the membership provider) gives <see cref="PasswordVerificationResult.SuccessRehashNeeded"/>
    /// when it matches; encrypted legacy passwords and unknown formats always fail.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <param name="hashedPassword">
    /// The hashed password.
    /// </param>
    /// <param name="providedPassword">
    /// The provided password.
    /// </param>
    /// <returns>
    /// The result of the verification.
    /// </returns>
    public override PasswordVerificationResult VerifyHashedPassword(AspNetUsers user, string hashedPassword, string providedPassword)
    {
        if (hashedPassword.IsNotSet())
        {
            return PasswordVerificationResult.Failed;
        }

        // migrated legacy passwords are stored as "password|format|salt",
        // the format and the (base64) salt never contain the separator, a clear text password can
        var lastSeparator = hashedPassword.LastIndexOf('|');
        var formatSeparator = lastSeparator > 0 ? hashedPassword.LastIndexOf('|', lastSeparator - 1) : -1;

        if (formatSeparator < 0)
        {
            return base.VerifyHashedPassword(user, hashedPassword, providedPassword);
        }

        var passwordHash = hashedPassword[..formatSeparator];
        var format = hashedPassword[(formatSeparator + 1)..lastSeparator];
        var salt = hashedPassword[(lastSeparator + 1)..];

        // unknown formats fail, they must never be compared as clear text
        if (!Enum.TryParse<MembershipPasswordFormat>(format, out var passwordFormat)
            || !Enum.IsDefined(passwordFormat))
        {
            return PasswordVerificationResult.Failed;
        }

        return passwordFormat switch
            {
                // passwords are case-sensitive
                MembershipPasswordFormat.Clear => FixedTimeEquals(providedPassword, passwordHash, false),

                // YAF.NET 1.x before the membership provider: the MD5 hash (hex) of the password, without salt
                MembershipPasswordFormat.Hashed when salt.Length == 0 => FixedTimeEquals(
                    Md5Hex(providedPassword),
                    passwordHash,
                    true),

                // ASP.NET membership hashes (salt + password) and hashes of the old YAF provider (password + salt)
                MembershipPasswordFormat.Hashed => FixedTimeEquals(Hash(providedPassword, salt, true), passwordHash, Config.LegacyMembershipHashHex)
                                                   || FixedTimeEquals(Hash(providedPassword, salt, false), passwordHash, Config.LegacyMembershipHashHex),

                // Encrypted (legacy machineKey-based) passwords cannot be re-derived here without the
                // original ASP.NET machineKey configuration. Rather than perform a comparison that can
                // never validate the real secret, fail closed and require a password reset for these accounts.
                _ => false
            }
                   ? PasswordVerificationResult.SuccessRehashNeeded
                   : PasswordVerificationResult.Failed;
    }

    /// <summary>
    /// Gets the MD5 hash (hex) of the password, the passwords of YAF.NET 1.x before the membership provider.
    /// </summary>
    /// <param name="password">The password.</param>
    /// <returns>The hash as upper case hex.</returns>
#pragma warning disable S4790 // only to verify the passwords of old versions, they are replaced at the login
    private static string Md5Hex(string password) => Convert.ToHexString(MD5.HashData(Encoding.UTF8.GetBytes(password)));
#pragma warning restore S4790

    /// <summary>
    /// Hashes the password like the legacy membership provider.
    /// </summary>
    /// <param name="clearPassword">The clear password.</param>
    /// <param name="salt">The salt.</param>
    /// <param name="standardComp">If the salt is put before the password (ASP.NET membership) or after it (old YAF provider).</param>
    /// <returns>The hash, or null if the salt is invalid.</returns>
    private static string Hash(string clearPassword, string salt, bool standardComp)
    {
        try
        {
            return HashHelper.Hash(
                clearPassword,
                Config.LegacyMembershipHashAlgorithmType,
                salt,
                Config.LegacyMembershipHashHex,
                Config.LegacyMembershipHashCase,
                null,
                standardComp);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    /// <summary>
    /// Compares the provided value with the stored one in constant time.
    /// </summary>
    /// <param name="provided">The provided value.</param>
    /// <param name="stored">The stored value.</param>
    /// <param name="ignoreCase">Ignore the case (only for hex hashes).</param>
    /// <returns><c>true</c> if both are equal; <c>false</c> if not or if one of them is <c>null</c>.</returns>
    private static bool FixedTimeEquals(string provided, string stored, bool ignoreCase)
    {
        if (provided is null || stored is null)
        {
            return false;
        }

        if (ignoreCase)
        {
            provided = provided.ToUpperInvariant();
            stored = stored.ToUpperInvariant();
        }

        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(provided),
            Encoding.UTF8.GetBytes(stored));
    }
}
#pragma warning restore S101