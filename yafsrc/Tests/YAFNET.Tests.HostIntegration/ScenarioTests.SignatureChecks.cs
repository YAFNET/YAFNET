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
/// The checks of the own signature: a too long signature and a link of a new member are not saved, an empty
/// signature removes the signature.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Signature_Checks()
    {
        var userId = await this.RegisterAsync("SignatureChecker");

        using var member = await this.SignInAsync("SignatureChecker");

        async Task<string> SaveAsync(string signature)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditSignature",
                "Save",
                new Dictionary<string, string> { ["Signature"] = signature });

            OkPage(response, body);

            return body;
        }

        const string Signature = "Greetings from the test";
        const string Stored = $"select Signature from yaf_User where UserID = {{0}}";

        (await SaveAsync(Signature)).Should().Contain("Your signature was saved.");
        this.Value(string.Format(Stored, userId)).Should().Be(Signature);

        (await SaveAsync(new string('a', 5000))).Should().Contain("Your signature is too long.");
        this.Value(string.Format(Stored, userId)).Should().Be(Signature, "the too long signature is not saved");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string> { ["Input.NewMemberPosts"] = "5", ["Input.NewMemberNoLinks"] = "true" });

        try
        {
            (await SaveAsync("Visit www.example.com")).Should().Contain("you can not post links or images from other sites yet");
            this.Value(string.Format(Stored, userId)).Should().Be(Signature, "the link of the new member is not saved");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.NewMemberPosts"] = "0", ["Input.NewMemberNoLinks"] = "false" });
        }

        (await SaveAsync(string.Empty)).Should().Contain("Your signature was saved.");
        this.Value(string.Format(Stored, userId)).Should().BeOfType<DBNull>("the empty signature removes the signature");
    }
}
