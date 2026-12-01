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

 * http://www.apache.org/licenses/LICENSE-2.0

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
/// Moderating the topics of a forum (lock, unlock, move, delete) and restoring a deleted topic in the admin.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Moderates_The_Topics_Of_A_Forum_And_Restores_One()
    {
        await this.RegisterAsync("Poster1");
        await this.RegisterAsync("Poster2");

        // a user waits 30 seconds between two posts
        var lockedTopic = this.TopicOf(await this.PostTopicAsync("Poster1", "Moderated topic", "Lock and move me"));
        var deletedTopic = this.TopicOf(await this.PostTopicAsync("Poster2", "Spam topic", "Delete me"));

        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {lockedTopic}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // a second forum (a copy of the first one with its access), the target of the move
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/true/{forumId}",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "Moved topics", ["Input.Description"] = "The moved topics" });

        OkPage(response, body);

        var targetForum = this.Scalar("select ForumID from yaf_Forum where Name = 'Moved topics'");

        targetForum.Should().BeGreaterThan(0, Shorten(body));

        var moderate = $"/Moderate/Forums/{forumId}";

        // lock and unlock
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            moderate,
            "LockTopics",
            await this.SelectTopicAsync(admin, moderate, "Moderated topic"));

        OkPage(response, body);

        this.Scalar($"select Flags & 1 from yaf_Topic where TopicID = {lockedTopic}").Should().Be(1, $"the topic is locked: {Shorten(body)}");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            moderate,
            "UnlockTopics",
            await this.SelectTopicAsync(admin, moderate, "Moderated topic"));

        OkPage(response, body);

        this.Scalar($"select Flags & 1 from yaf_Topic where TopicID = {lockedTopic}").Should().Be(0, "the topic is unlocked");

        // move (the forum list is filled by the script)
        var move = await this.SelectTopicAsync(admin, moderate, "Moderated topic");

        move["forumList"] = targetForum.ToString();
        move["Input.ForumListSelected"] = targetForum.ToString();

        (response, body) = await HtmlForms.SubmitAsync(admin, moderate, "Move", move);

        OkPage(response, body);

        this.Scalar($"select ForumID from yaf_Topic where TopicID = {lockedTopic}").Should().Be(targetForum, $"the topic is moved: {Shorten(body)}");

        // delete
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            moderate,
            "DeleteTopics",
            await this.SelectTopicAsync(admin, moderate, "Spam topic"));

        OkPage(response, body);

        this.Scalar($"select Flags & 8 from yaf_Topic where TopicID = {deletedTopic}").Should().Be(8, $"the topic is deleted: {Shorten(body)}");

        // the admin restores the deleted topic, deletes it again and erases it
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Restore",
            "RestoreTopic",
            button: b => b.GetAttribute("formaction")?.Contains($"topicId={deletedTopic}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select Flags & 8 from yaf_Topic where TopicID = {deletedTopic}").Should().Be(0, $"the topic is restored: {Shorten(body)}");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            moderate,
            "DeleteTopics",
            await this.SelectTopicAsync(admin, moderate, "Spam topic"));

        OkPage(response, body);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Restore",
            "DeleteTopic",
            button: b => b.GetAttribute("formaction")?.Contains($"topicId={deletedTopic}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Topic where TopicID = {deletedTopic}").Should().Be(0, $"the topic is erased: {Shorten(body)}");
    }

    /// <summary>
    /// The topic of a post.
    /// </summary>
    private long TopicOf(int messageId)
    {
        return this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
    }

    /// <summary>
    /// The values that select a topic in the list of the moderate page (its check box).
    /// </summary>
    private async Task<Dictionary<string, string>> SelectTopicAsync(HttpClient browser, string page, string subject)
    {
        var (_, html) = await HtmlForms.GetAsync(browser, page);

        var document = await new HtmlParser().ParseDocumentAsync(html);

        var checkbox = document.QuerySelectorAll("input[type=checkbox][data-bulk-name]")
            .FirstOrDefault(c => c.GetAttribute("data-bulk-name") == subject);

        checkbox.Should().NotBeNull($"the topic {subject} is listed on {page}");

        return new Dictionary<string, string> { [checkbox!.GetAttribute("name")!] = "true" };
    }
}
