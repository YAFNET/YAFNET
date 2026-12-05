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
/// Email a topic to a friend: an invalid address, the sent email, a refused email, the limit of emails, a topic that
/// does not exist and a guest.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Emails_A_Topic_To_A_Friend()
    {
        await this.RegisterAsync("TopicMailer");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Topic for a friend");

        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'Topic for a friend'");
        var page = $"/EmailTopic/{topicId}";

        using var member = await this.SignInAsync("TopicMailer");

        // the form is sent url encoded like the browser sends it
        async Task<(HttpResponseMessage Response, string Body)> SendAsync(string email)
        {
            var values = new Dictionary<string, string>(await AntiforgeryAsync(member, page)) { ["Input.Email"] = email };

            var response = await member.PostAsync(page, new FormUrlEncodedContent(values));

            if (response.StatusCode == HttpStatusCode.Redirect)
            {
                var location = response.Headers.Location!.OriginalString;

                response.Dispose();
                response = await member.GetAsync(location);
            }

            return (response, await response.Content.ReadAsStringAsync());
        }

        var (response, body) = await HtmlForms.GetAsync(member, page);

        OkPage(response, body);
        body.Should().Contain("Topic for a friend", "the subject is the name of the topic");

        (response, body) = await SendAsync("not an address");

        OkPage(response, body);
        body.Should().Contain("You have entered an invalid email address.");

        (response, body) = await SendAsync("friend@example.com");

        OkPage(response, body);
        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf($"/topic/{topicId}", "the member is back on the topic");
        body.Should().Contain("The email was sent to friend@example.com.");

        this.Mails.Sent.Should().Contain(
            m => m.To.Mailboxes.Any(a => a.Address == "friend@example.com") && m.Subject == "Topic for a friend",
            "the friend gets the topic");

        // the mail server refuses the address
        this.Mails.FailingAddress = "refused-friend@example.com";

        try
        {
            (response, body) = await SendAsync("refused-friend@example.com");

            OkPage(response, body);
            body.Should().Contain("Failed to send email.").And.Contain("The mail server refused refused-friend@example.com");
        }
        finally
        {
            this.Mails.FailingAddress = null;

            // the error is logged (the TearDown expects no error)
            this.Scalar("delete from yaf_EventLog where Description like '%refused-friend@example.com%'; select 1");
        }

        // 5 emails in an hour
        for (var i = 0; i < 3; i++)
        {
            (response, body) = await SendAsync($"friend{i}@example.com");

            body.Should().Contain($"The email was sent to friend{i}@example.com.");
        }

        (response, body) = await SendAsync("one-too-many@example.com");

        OkPage(response, body);
        body.Should().Contain("You have sent too many emails, please try again later.");
        this.Mails.Sent.Should().NotContain(m => m.To.Mailboxes.Any(a => a.Address == "one-too-many@example.com"));

        // a topic that does not exist
        (response, _) = await HtmlForms.GetAsync(member, "/EmailTopic/987654");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the topic does not exist");

        // a guest can't send emails
        using var guest = this.Host.CreateBrowser();

        (response, _) = await HtmlForms.GetAsync(guest, page);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWith("/EmailTopic", "a guest is denied");
    }
}
