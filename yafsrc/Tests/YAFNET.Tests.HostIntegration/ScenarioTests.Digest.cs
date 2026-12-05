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
/// Admin > Digest: a test digest (sent, without an address, refused by the mail server) and the digest sent at once.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Sends_A_Test_Digest()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/Digest";

        // a new topic for the digest
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Digest news topic");

        Task DigestAsync(bool on) =>
            HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.AllowDigestEmail"] = on ? "true" : "false" });

        var (response, body) = await HtmlForms.GetAsync(admin, Page);

        OkPage(response, body);
        body.Should().Contain("The digest is turned off", "the digest of the board is off");

        await DigestAsync(true);

        try
        {

            // without an address
            (response, body) = await HtmlForms.SubmitAsync(admin, Page, "TestSend", new Dictionary<string, string> { ["TextSendEmail"] = string.Empty });

            OkPage(response, body);
            body.Should().Contain("Please enter a valid email address to send a test.");

            // the test digest
            (response, body) = await HtmlForms.SubmitAsync(admin, Page, "TestSend", new Dictionary<string, string> { ["TextSendEmail"] = "digest-test@example.com" });

            OkPage(response, body);
            body.Should().Contain("The test digest was sent to digest-test@example.com.");

            var digest = this.Mails.Sent.Last(m => m.To.Mailboxes.Any(a => a.Address == "digest-test@example.com"));

            digest.HtmlBody.Should().Contain("Digest news topic", "the digest has the new topic");

            // the mail server refuses the address
            this.Mails.FailingAddress = "digest-refused@example.com";

            try
            {
                (response, body) = await HtmlForms.SubmitAsync(admin, Page, "TestSend", new Dictionary<string, string> { ["TextSendEmail"] = "digest-refused@example.com" });

                OkPage(response, body);
                body.Should().Contain("Exception Getting Digest: The mail server refused digest-refused@example.com");
            }
            finally
            {
                this.Mails.FailingAddress = null;
            }

            // the digest is sent at once
            (response, body) = await HtmlForms.SubmitAsync(admin, Page, "ForceSend");

            OkPage(response, body);
            body.Should().Contain("Digest Send Scheduled for Immediate Sending");
        }
        finally
        {
            await DigestAsync(false);

            // the error of the refused mail is logged (the TearDown expects no error)
            this.Scalar("delete from yaf_EventLog where Description like '%digest-refused@example.com%'; select 1");
        }
    }
}
