/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */
namespace YAF.Tests.HostIntegration;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The checks of the moderate page of a forum: no selected topic, a move into the same forum, a lock of a topic
/// that is locked already (not counted).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderate_Forum_Checks()
    {
        await this.RegisterAsync("ModCheckPoster");

        var topicId = this.TopicOf(await this.PostTopicAsync("ModCheckPoster", "Moderate check topic", "Check me"));
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var moderate = $"/Moderate/Forums/{forumId}";

        // nothing selected
        foreach (var handler in new[] { "LockTopics", "UnlockTopics", "DeleteTopics" })
        {
            var (response, body) = await HtmlForms.SubmitAsync(admin, moderate, handler, new Dictionary<string, string>());

            OkPage(response, body);
            body.Should().Contain("You need to select at least one topic", handler);
        }

        // a second forum (a copy of the first one with its access)
        var (copied, copiedBody) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/true/{forumId}",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "Moderate check target", ["Input.Description"] = "The target" });

        OkPage(copied, copiedBody);

        var otherForum = this.Scalar("select ForumID from yaf_Forum where Name = 'Moderate check target'");

        var values = new Dictionary<string, string> { ["forumList"] = otherForum.ToString(), ["Input.ForumListSelected"] = otherForum.ToString() };

        var (moved, movedBody) = await HtmlForms.SubmitAsync(admin, moderate, "Move", values);

        OkPage(moved, movedBody);
        movedBody.Should().Contain("You need to select at least one topic", $"{moved.RequestMessage!.RequestUri} {otherForum} {Shorten(movedBody)}");

        // into the same forum
        values = await this.SelectTopicAsync(admin, moderate, "Moderate check topic");
        values["forumList"] = forumId.ToString();
        values["Input.ForumListSelected"] = forumId.ToString();

        (moved, movedBody) = await HtmlForms.SubmitAsync(admin, moderate, "Move", values);

        OkPage(moved, movedBody);
        movedBody.Should().Contain("The forum you want to move the topic(s) to must be different from the current forum.");
        this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}").Should().Be(forumId);

        // no forum, and a link without its days
        values["forumList"] = "0";
        values["Input.ForumListSelected"] = "0";

        (moved, movedBody) = await HtmlForms.SubmitAsync(admin, moderate, "Move", values);

        OkPage(moved, movedBody);
        movedBody.Should().Contain("please select a Forum and not a Category");

        values["Input.LeavePointer"] = "true";
        values["Input.LinkDays"] = "0";

        (moved, movedBody) = await HtmlForms.SubmitAsync(admin, moderate, "Move", values);

        OkPage(moved, movedBody);
        movedBody.Should().Contain("You should enter a positive integer value for the link");

        // a locked topic is not locked again
        this.Scalar($"update yaf_Topic set Flags = Flags | 1 where TopicID = {topicId}; select 1");

        var (locked, lockedBody) = await HtmlForms.SubmitAsync(
            admin,
            moderate,
            "LockTopics",
            await this.SelectTopicAsync(admin, moderate, "Moderate check topic"));

        OkPage(locked, lockedBody);
        lockedBody.Should().Contain("0 topic(s) locked.");

        this.Scalar($"delete from yaf_ForumAccess where ForumID = {otherForum}; delete from yaf_ActiveAccess where ForumID = {otherForum}; delete from yaf_Forum where ForumID = {otherForum}; select 1");
    }
}
