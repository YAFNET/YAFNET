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
/// "Forgot password" for an account that is not approved: the verification mail is sent again with a new link (the
/// old one is replaced); an account that waits for the admin (no verification) gets no mail.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Forgot_Password_Sends_The_Verification_Again()
    {
        using var guest = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.SubmitAsync(
            guest,
            "/Account/Register",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = "ForgotWaiter",
                ["Input.DisplayName"] = "ForgotWaiter",
                ["Input.Email"] = "forgotwaiter@example.com",
                ["Input.Password"] = HostApplication.Password,
                ["Input.ConfirmPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        const string Hash = "select Hash from yaf_CheckEmail where Email = 'forgotwaiter@example.com'";

        var oldHash = this.Value(Hash);

        oldHash.Should().NotBeNull("the account waits for the verification");

        int MailsToWaiter() => this.Mails.Sent.Count(m => m.To.Mailboxes.Any(a => a.Address == "forgotwaiter@example.com"));

        var mails = MailsToWaiter();

        async Task ForgotAsync()
        {
            var (forgot, forgotBody) = await HtmlForms.SubmitAsync(
                guest,
                "/Account/ForgotPassword",
                values: new Dictionary<string, string> { ["Input.UserName"] = "forgotwaiter@example.com" });

            OkPage(forgot, forgotBody);
        }

        await ForgotAsync();

        MailsToWaiter().Should().Be(mails + 1, "the verification mail is sent again");
        this.Value(Hash).Should().NotBe(oldHash, "the new link replaces the old one");
        this.Scalar("select count(*) from yaf_CheckEmail where Email = 'forgotwaiter@example.com'").Should().Be(1);

        // waits for the admin (no verification): no mail
        this.Scalar("delete from yaf_CheckEmail where Email = 'forgotwaiter@example.com'; select 1");

        await ForgotAsync();

        MailsToWaiter().Should().Be(mails + 1, "no mail without a verification");
    }
}
