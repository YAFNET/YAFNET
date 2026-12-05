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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Register User refuses missing fields, different passwords, a name with a semicolon, a too short and a too
/// long name, an invalid address, a known name or address and a too weak password; a user that is not approved gets
/// the verification mail.
/// </summary>
public partial class ScenarioTests
{
    [TestCase("", "regcheck@example.com", "x", "x", "User Name is required.")]
    [TestCase("RegCheck", "", "x", "x", "Email is required.")]
    [TestCase("RegCheck", "regcheck@example.com", "", "x", "Password is required.")]
    [TestCase("RegCheck", "regcheck@example.com", "x", "", "Confirmed password is required.")]
    [TestCase("RegCheck", "regcheck@example.com", "One-Password-1", "Two-Password-2", "Password and Confirm Password do not match!")]
    [TestCase("Reg;Check", "regcheck@example.com", null, null, "Username cannot contain semi-colons")]
    [TestCase("Re", "regcheck@example.com", null, null, "must be more than 3 characters.")]
    [TestCase("RegCheckRegCheckRegCheckRegCheckRegCheckRegCheckRegCheck", "regcheck@example.com", null, null, "cannot be more than 50 characters.")]
    [TestCase("RegCheck", "no address", null, null, "You have entered an invalid email address.")]
    [TestCase(HostApplication.AdminName, "regcheck@example.com", null, null, "Username or email is already registered.")]
    [TestCase("RegCheck", "regcheck@example.com", "weak", "weak", "Passwords must be at least")]
    public async Task Admin_Register_User_Refuses(string name, string email, string password, string confirm, string message)
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/RegisterUser",
            "ForumRegister",
            new Dictionary<string, string>
            {
                ["Input.UserName"] = name,
                ["Input.Email"] = email,
                ["Input.Password"] = password ?? HostApplication.Password,
                ["Input.Password2"] = confirm ?? HostApplication.Password
            });

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK);

        body.Should().Contain(message);
        this.Scalar("select count(*) from yaf_AspNetUsers where Email = 'regcheck@example.com'").Should().Be(0);
    }

    [Test]
    public async Task Admin_Registers_A_User_That_Verifies_The_Address()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/RegisterUser",
            "ForumRegister",
            new Dictionary<string, string>
            {
                ["Input.UserName"] = "Unverified",
                ["Input.Email"] = "unverified@example.com",
                ["Input.Password"] = HostApplication.Password,
                ["Input.Password2"] = HostApplication.Password
            });

        OkPage(response, body);

        body.Should().Contain("User Unverified Created Successfully.");
        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Admin/EditUser", "the new user is opened");
        this.Scalar("select Flags & 2 from yaf_User where Name = 'Unverified'").Should().Be(0, "the user is not approved");
        this.Mails.Sent.Should().Contain(m => m.To.Mailboxes.Any(a => a.Address == "unverified@example.com"), "the verification mail is sent");
    }
}
