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

namespace YAF.Tests.Membership;

using System.Security.Cryptography;
using System.Text;

using Microsoft.AspNetCore.Identity;

using YAF.Configuration;
using YAF.Core.Helpers;
using YAF.Core.Membership;
using YAF.Types.Constants;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

/// <summary>
/// <see cref="SQLPasswordHasher"/>: current identity hashes and the passwords migrated from the
/// legacy ASP.NET membership ("password|format|salt").
/// </summary>
[TestFixture]
[NonParallelizable]
public class SQLPasswordHasherTests
{
    private const string Salt = "c2FsdHNhbHRzYWx0c2FsdA==";

    private readonly AspNetUsers user = new() { UserName = "alice" };

    private readonly SQLPasswordHasher hasher = new();

    private (HashAlgorithmType, HashCaseType, bool) previous;

    [SetUp]
    public void SetUp()
    {
        this.previous = (Config.LegacyMembershipHashAlgorithmType, Config.LegacyMembershipHashCase, Config.LegacyMembershipHashHex);

        // the defaults of the ASP.NET membership (see appsettings.json)
        Config.LegacyMembershipHashAlgorithmType = HashAlgorithmType.SHA1;
        Config.LegacyMembershipHashCase = HashCaseType.None;
        Config.LegacyMembershipHashHex = false;
    }

    [TearDown]
    public void TearDown()
    {
        (Config.LegacyMembershipHashAlgorithmType, Config.LegacyMembershipHashCase, Config.LegacyMembershipHashHex) = this.previous;
    }

    [Test]
    [Description("Current identity hashes are verified by the default hasher, empty hashes always fail")]
    public void Identity_Hash_Test()
    {
        var hash = this.hasher.HashPassword(this.user, "Secret1!");

        this.Verify(hash, "Secret1!").Should().Be(PasswordVerificationResult.Success);
        this.Verify(hash, "wrong").Should().Be(PasswordVerificationResult.Failed);
        this.Verify(null, "Secret1!").Should().Be(PasswordVerificationResult.Failed);
        this.Verify(string.Empty, string.Empty).Should().Be(PasswordVerificationResult.Failed);
    }

    [Test]
    [Description("Migrated clear text passwords: the right password is accepted (and rehashed), a wrong one is not")]
    public void Clear_Test()
    {
        this.Verify($"Secret1!|0|{Salt}", "Secret1!").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
        this.Verify($"Secret1!|0|{Salt}", "wrong").Should().Be(PasswordVerificationResult.Failed);
        this.Verify($"Secret1!|Clear|{Salt}", "Secret1!").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
    }

    [Test]
    [Description("Passwords are case sensitive, also migrated clear text passwords")]
    public void Clear_Case_Sensitive_Test()
    {
        this.Verify($"Secret1!|0|{Salt}", "SECRET1!").Should().Be(PasswordVerificationResult.Failed);
        this.Verify($"Secret1!|0|{Salt}", "secret1!").Should().Be(PasswordVerificationResult.Failed);
    }

    [Test]
    [Description("A migrated clear text password may contain the separator")]
    public void Clear_With_Separator_Test()
    {
        this.Invoking(t => t.Verify($"a|b|0|{Salt}", "a|b")).Should().NotThrow();
        this.Verify($"a|b|0|{Salt}", "a|b").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
    }

    [Test]
    [Description("Hashed passwords of the ASP.NET membership (SHA1 of salt + password, base64) can log in")]
    public void AspNet_Membership_Hash_Test()
    {
        var stored = Convert.ToBase64String(
            SHA1.HashData([.. Convert.FromBase64String(Salt), .. Encoding.Unicode.GetBytes("Secret1!")]));

        this.Verify($"{stored}|1|{Salt}", "Secret1!").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
        this.Verify($"{stored}|1|{Salt}", "wrong").Should().Be(PasswordVerificationResult.Failed);
    }

    [Test]
    [Description("Without settings (appsettings.json) the passwords of YAF.NET 2.x (ASP.NET membership) can log in")]
    public void Default_Settings_Verify_AspNet_Membership_Hash_Test()
    {
        var defaults = new BoardConfiguration();

        Config.LegacyMembershipHashAlgorithmType = defaults.LegacyMembershipHashAlgorithmType;
        Config.LegacyMembershipHashCase = defaults.LegacyMembershipHashCase;
        Config.LegacyMembershipHashHex = defaults.LegacyMembershipHashHex;

        var stored = Convert.ToBase64String(
            SHA1.HashData([.. Convert.FromBase64String(Salt), .. Encoding.Unicode.GetBytes("Secret1!")]));

        this.Verify($"{stored}|1|{Salt}", "Secret1!").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
    }

    [Test]
    [Description("Hashed passwords of the old YAF membership provider (not MS compliant) can log in")]
    public void Yaf_Provider_Hash_Test()
    {
        var stored = HashHelper.Hash("Secret1!", HashAlgorithmType.SHA1, Salt, false, HashCaseType.None, null, false);

        this.Verify($"{stored}|1|{Salt}", "Secret1!").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
        this.Verify($"{stored}|1|{Salt}", "wrong").Should().Be(PasswordVerificationResult.Failed);
    }

    [Test]
    [Description("The passwords of YAF.NET 1.x before the membership provider (MD5 of the password, hex, no salt) can log in")]
    public void Yaf1_Md5_Hash_Test()
    {
        // the hash 1.9.1 saved for "Upgrade-Pass-1234"
        const string Stored = "4A44E1B148F43BDBB7213940D6A91A59";

        this.Verify($"{Stored}|1|", "Upgrade-Pass-1234").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
        this.Verify($"{Stored.ToLowerInvariant()}|1|", "Upgrade-Pass-1234").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
        this.Verify($"{Stored}|1|", "upgrade-pass-1234").Should().Be(PasswordVerificationResult.Failed);
    }

    [TestCase("")]
    [TestCase(Salt)]
    [Description("The YAF provider with useSalt=\"false\" (hashHex=\"true\" hashCase=\"lower\", SHA1 of the recommended web.config) hashed the password without salt, the salt is empty or an old one that was not used; the default settings verify it")]
    public void Yaf_Provider_Without_Salt_Test(string salt)
    {
        var stored = Convert.ToHexString(SHA1.HashData(Encoding.UTF8.GetBytes("Secret1!"))).ToLowerInvariant();

        this.Verify($"{stored}|1|{salt}", "Secret1!").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
        this.Verify($"{stored.ToUpperInvariant()}|1|{salt}", "Secret1!").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
        this.Verify($"{stored}|1|{salt}", "secret1!").Should().Be(PasswordVerificationResult.Failed);
        this.Verify($"{stored}|1|{salt}", "wrong").Should().Be(PasswordVerificationResult.Failed);
    }

    [TestCase(HashAlgorithmType.MD5, true)]
    [TestCase(HashAlgorithmType.MD5, false)]
    [TestCase(HashAlgorithmType.SHA1, false)]
    [TestCase(HashAlgorithmType.SHA256, true)]
    [TestCase(HashAlgorithmType.SHA512, false)]
    [Description("A hash without salt is verified with the algorithm of its length (hex or base64), not only with the configured one")]
    public void Without_Salt_Any_Algorithm_Test(HashAlgorithmType algorithm, bool hex)
    {
        var stored = HashHelper.Hash("Secret1!", algorithm, null, hex, HashCaseType.None);

        this.Verify($"{stored}|1|", "Secret1!").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
        this.Verify($"{stored}|1|", "wrong").Should().Be(PasswordVerificationResult.Failed);
    }

    [Test]
    [Description("Hex hashes are compared ignoring the case of the hex digits")]
    public void Hex_Hash_Test()
    {
        Config.LegacyMembershipHashHex = true;
        Config.LegacyMembershipHashCase = HashCaseType.Upper;
        Config.LegacyMembershipHashAlgorithmType = HashAlgorithmType.MD5;

        var stored = HashHelper.Hash("Secret1!", HashAlgorithmType.MD5, Salt, true, HashCaseType.Lower, null, false);

        this.Verify($"{stored}|1|{Salt}", "Secret1!").Should().Be(PasswordVerificationResult.SuccessRehashNeeded);
        this.Verify($"{stored}|1|{Salt}", "wrong").Should().Be(PasswordVerificationResult.Failed);
    }

    [Test]
    [Description("Encrypted (machine key) passwords can not be verified and fail, the user has to reset the password")]
    public void Encrypted_Test()
    {
        this.Verify($"Secret1!|2|{Salt}", "Secret1!").Should().Be(PasswordVerificationResult.Failed);
    }

    [TestCase("x|abc|salt")]
    [TestCase("x|9|salt")]
    [Description("Unknown password formats fail instead of causing an error or being compared as clear text")]
    public void Unknown_Format_Test(string stored)
    {
        this.Invoking(t => t.Verify(stored, "x")).Should().NotThrow();
        this.Verify(stored, "x").Should().Be(PasswordVerificationResult.Failed);
    }

    private PasswordVerificationResult Verify(string stored, string password)
    {
        return this.hasher.VerifyHashedPassword(this.user, stored, password);
    }
}
