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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Mail: the mail to a role is sent to its members and the fields are emptied, a role without members gets
/// no mail, a group of another board is refused, the error of the mail server is shown; the test mail.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Mails_A_Role()
    {
        var userId = await this.RegisterAsync("RoleMailReader");
        var email = this.Value($"select Email from yaf_User where UserID = {userId}").ToString();
        var registered = this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Registered Users'");

        this.Scalar("insert into yaf_Group (BoardID, Name, Flags, SortOrder, UsrSigChars, UsrAlbums, UsrAlbumImages) values (1, 'Empty mail role', 0, 90, 0, 0, 0); select 1");

        var empty = this.Scalar("select GroupID from yaf_Group where Name = 'Empty mail role'");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/Mail";

        Task<(HttpResponseMessage Response, string Body)> SendAsync(long group, string subject) =>
            HtmlForms.SubmitAsync(
                admin,
                Page,
                "Send",
                new Dictionary<string, string>
                {
                    ["Input.ToListItem"] = group.ToString(), ["Input.Subject"] = subject, ["Input.Body"] = "The text to all"
                });

        try
        {
            var mails = this.Mails.Sent.Count;

            var (response, body) = await SendAsync(registered, "To all members");

            OkPage(response, body);
            body.Should().Contain("The mail was sent to");
            this.Mails.Sent.Skip(mails).Should().Contain(m => m.Subject == "To all members" && m.To.Mailboxes.Any(a => a.Address == email));

            var document = await new HtmlParser().ParseDocumentAsync(body);

            document.QuerySelector("#Input_Subject")!.GetAttribute("value").Should().BeNullOrEmpty("the fields are emptied");

            // nobody in the role
            (response, body) = await SendAsync(empty, "To nobody");

            OkPage(response, body);
            body.Should().Contain("Nobody received the mail, the selected role has no users with an email address.");

            // the mail server refuses a recipient
            this.Mails.FailingAddress = email;

            (response, body) = await SendAsync(registered, "Refused");

            OkPage(response, body);
            body.Should().Contain($"The mail server refused {email}");

            // the test mail
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "TestSmtp",
                new Dictionary<string, string>
                {
                    ["Input.TestFromEmail"] = "forum@example.com", ["Input.TestToEmail"] = email, ["Input.TestSubject"] = "Test", ["Input.TestBody"] = "Test"
                });

            OkPage(response, body);
            body.Should().Contain($"The mail server refused {email}", "the error of the test mail is shown");

            this.Mails.FailingAddress = null;

            mails = this.Mails.Sent.Count;

            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "TestSmtp",
                new Dictionary<string, string>
                {
                    ["Input.TestFromEmail"] = "forum@example.com", ["Input.TestToEmail"] = email, ["Input.TestSubject"] = "Smtp test", ["Input.TestBody"] = "Test"
                });

            OkPage(response, body);
            body.Should().Contain("Mail Sent.");
            this.Mails.Sent.Skip(mails).Should().Contain(m => m.Subject == "Smtp test");

            // a group that doesn't exist
            var values = await AntiforgeryAsync(admin, Page);

            values["Input.ToListItem"] = "999999";
            values["Input.Subject"] = "Unknown";
            values["Input.Body"] = "Unknown";

            using var content = new FormUrlEncodedContent(values);
            using var unknown = await admin.PostAsync($"{Page}/Send", content);

            unknown.Headers.Location!.ToString().Should().Contain("/Info");
        }
        finally
        {
            this.Mails.FailingAddress = null;
            this.Scalar($"delete from yaf_Group where GroupID = {empty}; delete from yaf_EventLog where Description like '%The mail server refused%'; select 1");
        }
    }
}
