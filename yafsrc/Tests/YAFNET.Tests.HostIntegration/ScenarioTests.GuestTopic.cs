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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A guest posts a topic in a forum where guests can post: a too long name and the name of a member are refused,
/// the topic is posted with the name of the guest.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Guest_Posts_A_Topic_With_An_Own_Name()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        // a forum where the guests have the access of the members
        var (_, editor) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/true/{firstForum}");

        var values = new Dictionary<string, string> { ["Input.Name"] = "Guest post forum", ["Input.Description"] = "Guests welcome" };
        var memberAccess = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'Member Access'");
        var guestGroup = this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Guests'").ToString();

        foreach (Match access in Regex.Matches(editor, @"<input[^>]*name=""AccessList\[(?<i>\d+)\]\.GroupID""[^>]*>"))
        {
            if (Regex.Match(access.Value, @"value=""(?<g>\d+)""").Groups["g"].Value == guestGroup)
            {
                values[$"AccessList[{access.Groups["i"].Value}].AccessMaskID"] = memberAccess.ToString();
            }
        }

        var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

        OkPage(created, createdBody);

        var forumId = this.Scalar("select ForumID from yaf_Forum where Name = 'Guest post forum'");

        using var guest = this.Host.CreateBrowser();

        Task<(HttpResponseMessage Response, string Body)> PostAsync(string from, string subject) =>
            HtmlForms.SubmitAsync(
                guest,
                $"/PostTopic/{forumId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.From"] = from, ["Input.TopicSubject"] = subject, ["Input.Editor"] = "Hello from a guest" });

        const string Topics = "select count(*) from yaf_Topic where Topic like 'Guest topic%'";

        var (response, body) = await PostAsync(new string('g', 101), "Guest topic too long");

        body.Should().Contain("Guest Username cannot be more than 100 characters.");

        (response, body) = await PostAsync(HostApplication.AdminName, "Guest topic of a member name");

        body.Should().Contain("This name belongs to a registered member, please enter another name.");
        this.Scalar(Topics).Should().Be(0, "nothing is posted");

        (response, body) = await PostAsync("Visiting Vera", "Guest topic of Vera");

        response.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, Shorten(body));
        this.Value("select m.UserName from yaf_Message m join yaf_Topic t on t.TopicID = m.TopicID where t.Topic = 'Guest topic of Vera'")
            .Should().Be("Visiting Vera", "the post has the name of the guest");

        // the guest edits the post: the same checks of the name, an empty name is the name of the guest user
        var messageId = this.Scalar("select m.MessageID from yaf_Message m join yaf_Topic t on t.TopicID = m.TopicID where t.Topic = 'Guest topic of Vera'");

        Task<(HttpResponseMessage Response, string Body)> EditAsync(string from) =>
            HtmlForms.SubmitAsync(
                guest,
                $"/EditMessage/{messageId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.From"] = from, ["Input.Editor"] = "Edited by the guest" });

        (_, body) = await EditAsync(new string('g', 101));

        body.Should().Contain("Guest Username cannot be more than 100 characters.");

        (_, body) = await EditAsync(HostApplication.AdminName);

        body.Should().Contain("This name belongs to a registered member, please enter another name.");
        this.Value($"select Message from yaf_Message where MessageID = {messageId}").Should().Be("Hello from a guest", "nothing is saved");

        (response, body) = await EditAsync(string.Empty);

        OkPage(response, body);
        this.Value($"select Message from yaf_Message where MessageID = {messageId}").Should().Be("Edited by the guest", Shorten(body));
    }
}
