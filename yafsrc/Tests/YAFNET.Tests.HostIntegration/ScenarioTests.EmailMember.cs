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
/// The email to a member (Email/{u}): subject and message are needed, the mail is sent from the board with the
/// sender as reply address, at most five mails, the mail server error, and who can't get an email (the own user, an
/// unknown user, a blocked or ignoring member; a friend and an admin can write to a member that blocks emails).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Sends_An_Email_To_A_Member()
    {
        var senderId = await this.RegisterAsync("EmailSender");
        var receiverId = await this.RegisterAsync("EmailReceiver");
        var blockerId = await this.RegisterAsync("EmailBlocker");
        var ignorerId = await this.RegisterAsync("EmailIgnorer");

        var receiverMail = this.Value($"select Email from yaf_User where UserID = {receiverId}").ToString();

        this.Scalar(
            $"""
             update yaf_User set BlockFlags = 4 where UserID = {blockerId};
             insert into yaf_IgnoreUser (UserID, IgnoredUserID) values ({ignorerId}, {senderId});
             select 1
             """);

        using var sender = await this.SignInAsync("EmailSender");

        async Task<(HttpResponseMessage Response, string Body)> SendAsync(long to, string subject, string message, HttpClient browser = null)
        {
            return await HtmlForms.SubmitAsync(
                browser ?? sender,
                $"/Email/{to}",
                null,
                new Dictionary<string, string> { ["Input.Subject"] = subject, ["Input.Body"] = message });
        }

        var (response, body) = await SendAsync(receiverId, " ", "A message");

        OkPage(response, body);
        body.Should().Contain("You must enter an email subject.");

        (response, body) = await SendAsync(receiverId, "A subject", " ");

        OkPage(response, body);
        body.Should().Contain("You must enter a Message.");

        var mails = this.Mails.Sent.Count;

        (response, body) = await SendAsync(receiverId, "Hello receiver", "The text of the mail");

        OkPage(response, body);
        body.Should().Contain("Your email was sent to EmailReceiver.");
        response.RequestMessage!.RequestUri!.AbsolutePath.Should().ContainEquivalentOf($"/{receiverId}/");

        var mail = this.Mails.Sent.Skip(mails).Single(m => m.To.Mailboxes.Any(a => a.Address == receiverMail));

        mail.Subject.Should().Be("Hello receiver");
        mail.TextBody.Should().Contain("The text of the mail");

        // at most five mails in a short time
        for (var i = 0; i < 4; i++)
        {
            (response, body) = await SendAsync(receiverId, $"Mail {i}", "Again");

            OkPage(response, body);
        }

        (response, body) = await SendAsync(receiverId, "Mail too many", "Again");

        OkPage(response, body);
        body.Should().Contain("You have sent too many emails, please try again later.");

        // who can't get an email
        foreach (var refused in new long[] { senderId, 999999, blockerId, ignorerId })
        {
            (response, _) = await HtmlForms.GetAsync(sender, $"/Email/{refused}");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", refused.ToString());
        }

        // a friend can write to a member that blocks emails
        this.Scalar($"insert into yaf_Buddy (FromUserID, ToUserID, Approved, Requested) values ({blockerId}, {senderId}, 1, '2026-12-01 10:00:00'); select 1");

        (response, body) = await HtmlForms.GetAsync(sender, $"/Email/{blockerId}");

        OkPage(response, body);
        body.Should().Contain("Input_Subject", "the friend gets the form");

        // the mail server refuses the mail: the admin sees the error
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        this.Mails.FailingAddress = receiverMail;

        try
        {
            (response, body) = await SendAsync(receiverId, "Refused", "The server refuses it", admin);

            OkPage(response, body);
            body.Should().Contain($"The mail server refused {receiverMail}");
        }
        finally
        {
            this.Mails.FailingAddress = null;
            this.Scalar("delete from yaf_EventLog where Description like '%The mail server refused%'; select 1");
        }
    }
}
