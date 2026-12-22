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
using System.Collections.Generic;
using System.Linq;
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

                MembershipPasswordFormat.Hashed => VerifyHashed(providedPassword, passwordHash, salt),

                // Encrypted (legacy machineKey-based) passwords cannot be re-derived here without the
                // original ASP.NET machineKey configuration. Rather than perform a comparison that can
                // never validate the real secret, fail closed and require a password reset for these accounts.
                _ => false
            }
                   ? PasswordVerificationResult.SuccessRehashNeeded
                   : PasswordVerificationResult.Failed;
    }

    /// <summary>
    /// Verifies a hashed legacy password: the hashes of the ASP.NET membership (salt + password) and of the YAF
    /// provider (password + salt), and the hashes without salt: the YAF provider with <c>useSalt="false"</c> hashed
    /// the password alone (the salt is empty, or an old one that is not used) with the hash algorithm of the
    /// membership (<c>SHA1</c> in the recommended web.config, <c>MD5</c> without it), YAF.NET 1.x before the
    /// membership provider saved the MD5 hash of the password.
    /// </summary>
    /// <param name="password">The provided password.</param>
    /// <param name="stored">The stored hash.</param>
    /// <param name="salt">The stored salt (base64), can be empty.</param>
    /// <returns><c>true</c> if the password matches.</returns>
    private static bool VerifyHashed(string password, string stored, string salt)
    {
        if (salt.Length > 0
            && (FixedTimeEquals(Hash(password, salt, true), stored, Config.LegacyMembershipHashHex)
                || FixedTimeEquals(Hash(password, salt, false), stored, Config.LegacyMembershipHashHex)))
        {
            return true;
        }

        // without salt: the algorithm of the length of the hash (the web.config of the old version is gone) or the
        // configured one, as hex (in any case) or base64
        var matches = false;

        foreach (var algorithm in UnsaltedAlgorithms(stored))
        {
            matches |= FixedTimeEquals(HashHelper.Hash(password, algorithm, null, true, HashCaseType.None), stored, true);
            matches |= FixedTimeEquals(HashHelper.Hash(password, algorithm, null, false, HashCaseType.None), stored, false);
        }

        return matches;
    }

    /// <summary>
    /// Gets the hash algorithms a hash without salt can have: the configured one and the ones whose hash (as hex or
    /// base64) has the length of the stored hash.
    /// </summary>
    /// <param name="stored">The stored hash.</param>
    /// <returns>The hash algorithms.</returns>
    private static IEnumerable<HashAlgorithmType> UnsaltedAlgorithms(string stored)
    {
        var bySize = new (HashAlgorithmType Algorithm, int Bytes)[]
                         {
                             (HashAlgorithmType.MD5, 16), (HashAlgorithmType.SHA1, 20), (HashAlgorithmType.SHA256, 32),
                             (HashAlgorithmType.SHA384, 48), (HashAlgorithmType.SHA512, 64)
                         };

        return bySize
            .Where(a => stored.Length == a.Bytes * 2 || stored.Length == ((a.Bytes + 2) / 3) * 4)
            .Select(a => a.Algorithm).Prepend(Config.LegacyMembershipHashAlgorithmType).Distinct();
    }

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