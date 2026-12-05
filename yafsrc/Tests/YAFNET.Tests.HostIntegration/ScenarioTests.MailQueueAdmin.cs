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
/// Host > Mail Queue: the failed mails are filtered, a failed mail is sent again (a sent mail can't be), all failed
/// mails are sent again, a mail is deleted, the failed mails are deleted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Retries_And_Deletes_Queued_Mails()
    {
        const string Page = "/Admin/MailQueue";

        long Queue(string to, int status)
        {
            // the mail is saved as MIME text (it is sent when it is retried)
            var mime = $"From: forum@example.com\r\nTo: {to}\r\nSubject: Queued {to}\r\nContent-Type: text/plain\r\n\r\nText\r\n";

            this.Scalar(
                $"""
                 insert into yaf_MailQueue (Created, Status, NextAttempt, Tries, ToEmail, Subject, Message, LastError)
                 values ('2026-12-01 10:00:00', {status}, '2099-01-01 00:00:00', 5, '{to}', 'Queued {to}', '{mime}', 'Mailbox unavailable');
                 select 1
                 """);

            return this.Scalar($"select MailQueueID from yaf_MailQueue where ToEmail = '{to}'");
        }

        long Tries(long id) => this.Scalar($"select Tries from yaf_MailQueue where MailQueueID = {id}");

        long Status(long id) => this.Scalar($"select coalesce(max(Status), -1) from yaf_MailQueue where MailQueueID = {id}");

        var retried = Queue("retried@example.com", 2);
        var sent = Queue("sent@example.com", 1);
        var deleted = Queue("deleted@example.com", 2);

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the failed mails
        var (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?s=2");

        OkPage(response, body);
        body.Should().Contain("retried@example.com").And.Contain("Mailbox unavailable").And.NotContain("sent@example.com");

        var form = await AntiforgeryAsync(admin, Page);

        async Task<string> PressAsync(string handler, long? id = null)
        {
            using var post = await admin.PostAsync(
                $"{Page}/1/{handler}{(id.HasValue ? $"?id={id}" : string.Empty)}",
                new FormUrlEncodedContent(form));

            post.StatusCode.Should().Be(System.Net.HttpStatusCode.Redirect, handler);

            var (_, shown) = await HtmlForms.GetAsync(admin, post.Headers.Location!.ToString());

            return shown;
        }

        // sent again: a failed one, not a sent one
        (await PressAsync("Retry", retried)).Should().Contain("The mail is being sent.");
        Tries(retried).Should().BeLessThan(2, "the mail is sent again (the host of the tests has no mail server, it fails again)");

        (await PressAsync("Retry", sent)).Should().Contain("The mail can");
        Status(sent).Should().Be(1, "the sent mail stays sent");
        Tries(sent).Should().Be(5);

        // deleted: one mail, the failed mails
        (await PressAsync("Delete", deleted)).Should().Contain("The mail was deleted.");
        Status(deleted).Should().Be(-1);

        var failed = Queue("failed@example.com", 2);

        (await PressAsync("DeleteFailed")).Should().Contain("failed mail(s) deleted.");
        Status(failed).Should().Be(-1, "the failed mails are deleted");

        // all again
        var again = Queue("again@example.com", 2);

        (await PressAsync("RetryAll")).Should().Contain("mail(s) are being sent.");
        Tries(again).Should().BeLessThan(2, "the failed mail is sent again");

        this.Scalar("delete from yaf_MailQueue where ToEmail in ('retried@example.com', 'sent@example.com', 'again@example.com'); select 1");
    }
}
