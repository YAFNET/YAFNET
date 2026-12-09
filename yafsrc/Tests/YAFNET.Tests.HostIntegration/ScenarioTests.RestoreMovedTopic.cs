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
/// Admin > Restore with a deleted topic that was moved with a link in the old forum: the link is not listed as a
/// deleted topic of its own, it is restored with its topic, it stays when the deleted topics without posts are
/// erased and it is erased with its topic.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Restores_A_Deleted_Moved_Topic_With_Its_Link()
    {
        var restored = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "A moved topic to restore", "Restore me"));
        var erased = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "A moved topic to erase", "Erase me"));

        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {restored}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the target of the move (a copy of the forum with its access)
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/true/{forumId}",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "Moved with links", ["Input.Description"] = "The moved topics" });

        OkPage(response, body);

        var targetForum = this.Scalar("select ForumID from yaf_Forum where Name = 'Moved with links'");

        targetForum.Should().BeGreaterThan(0, Shorten(body));

        // both topics are moved with a link in the old forum and deleted in the new forum
        foreach (var subject in new[] { "A moved topic to restore", "A moved topic to erase" })
        {
            var move = await this.SelectTopicAsync(admin, $"/Moderate/Forums/{forumId}", subject);

            move["forumList"] = targetForum.ToString();
            move["Input.ForumListSelected"] = targetForum.ToString();
            move["Input.LeavePointer"] = "true";
            move["Input.LinkDays"] = "30";

            (response, body) = await HtmlForms.SubmitAsync(admin, $"/Moderate/Forums/{forumId}", "Move", move);

            OkPage(response, body);

            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Moderate/Forums/{targetForum}",
                "DeleteTopics",
                await this.SelectTopicAsync(admin, $"/Moderate/Forums/{targetForum}", subject));

            OkPage(response, body);
        }

        var restoredLink = this.Scalar($"select TopicID from yaf_Topic where TopicMovedID = {restored}");
        var erasedLink = this.Scalar($"select TopicID from yaf_Topic where TopicMovedID = {erased}");

        restoredLink.Should().BeGreaterThan(0, "the move left a link");
        erasedLink.Should().BeGreaterThan(0, "the move left a link");

        this.Scalar($"select Flags & 8 from yaf_Topic where TopicID = {restoredLink}").Should().Be(8, "the link is deleted with its topic");

        const string Page = "/Admin/Restore";

        bool ButtonOf(AngleSharp.Dom.IElement button, string parameter) =>
            button.GetAttribute("formaction")?.Contains(parameter, StringComparison.OrdinalIgnoreCase) == true;

        // only the topics are listed, not their links
        (response, body) = await HtmlForms.GetAsync(admin, Page);

        OkPage(response, body);

        var listed = (await new HtmlParser().ParseDocumentAsync(body)).QuerySelectorAll("button[formaction]")
            .Select(b => b.GetAttribute("formaction")!).ToList();

        bool Listed(long topicId) => listed.Exists(a => a.Contains($"topicId={topicId}&", StringComparison.OrdinalIgnoreCase));

        Listed(restored).Should().BeTrue("the deleted topic is listed");
        Listed(erased).Should().BeTrue("the deleted topic is listed");
        Listed(restoredLink).Should().BeFalse("the link goes with its topic");
        Listed(erasedLink).Should().BeFalse("the link goes with its topic");

        // the deleted topics without posts are erased: the links stay with their topics
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "DeleteZeroTopics");

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Topic where TopicID in ({restoredLink}, {erasedLink})").Should().Be(2, $"the links stay: {Shorten(body)}");

        // the topic is restored with its link
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "RestoreTopic", button: b => ButtonOf(b, $"topicId={restored}&"));

        OkPage(response, body);

        this.Scalar($"select Flags & 8 from yaf_Topic where TopicID = {restored}").Should().Be(0, $"the topic is restored: {Shorten(body)}");
        this.Scalar($"select Flags & 8 from yaf_Topic where TopicID = {restoredLink}").Should().Be(0, "the link is restored with its topic");

        (response, body) = await HtmlForms.GetAsync(admin, $"/Topics/{forumId}/old-forum");

        OkPage(response, body);

        body.Should().Contain("A moved topic to restore", "the link is shown in the old forum again");

        // the other topic is erased with its link
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "DeleteTopic", button: b => ButtonOf(b, $"topicId={erased}&"));

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Topic where TopicID in ({erased}, {erasedLink})").Should().Be(0, $"the topic is erased with its link: {Shorten(body)}");
    }
}
