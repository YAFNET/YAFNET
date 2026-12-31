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
/// The statuses of the topics: the administrator defines them, the topic starter and the moderators set them (some
/// only the moderators), the topic list and the topic show the badge.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topics_Have_A_Status()
    {
        await this.RegisterAsync("StatusStarter");

        var messageId = await this.PostTopicAsync("StatusStarter", "A topic with a status", "It does not work");
        var topicId = this.TopicOf(messageId);
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");
        var page = $"/topic/{topicId}/a-topic-with-a-status";
        var api = $"/api/PostsModal/EditTopic?t={topicId}";

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var starter = await this.SignInAsync("StatusStarter");

        // without a status of the board the field is not shown
        (await starter.GetStringAsync($"{page}?handler=EditTopic")).Should().NotContain("name=\"StatusId\"");

        // the admin defines two statuses
        var (response, body) = await this.SaveStatusAsync(admin, "", "#198754", "circle-check", false);

        OkPage(response, body);
        body.Should().Contain("Please enter a name.");
        this.Scalar("select count(*) from yaf_TopicStatus").Should().Be(0);

        (response, body) = await this.SaveStatusAsync(admin, "Resolved <b>", "#198754", "circle-check", false);

        OkPage(response, body);
        body.Should().Contain("background-color:#198754;color:#fff").And.Contain("Resolved &lt;b&gt;").And.NotContain("Resolved <b>");

        (response, body) = await this.SaveStatusAsync(admin, "Implemented", "#FFC107", "rocket", true);

        OkPage(response, body);
        body.Should().Contain("background-color:#ffc107;color:#000").And.Contain("Moderators only");

        var resolved = this.Scalar("select TopicStatusID from yaf_TopicStatus where Name like 'Resolved%'");
        var implemented = this.Scalar("select TopicStatusID from yaf_TopicStatus where Name = 'Implemented'");

        this.Scalar($"select SortOrder from yaf_TopicStatus where TopicStatusID = {implemented}").Should().Be(2);

        try
        {
            // an icon the css files do not have
            (response, body) = await this.SaveStatusAsync(admin, "Broken", "#198754", "no-icon", false);

            OkPage(response, body);
            this.Scalar("select count(*) from yaf_TopicStatus").Should().Be(2);

            // the starter: only the first one, the other one is refused
            (_, body) = await HtmlForms.GetAsync(starter, page);

            var dialog = await starter.GetStringAsync($"{page}?handler=EditTopic");

            dialog.Should().Contain($"<option value=\"{resolved}\"").And.NotContain($"<option value=\"{implemented}\"");

            (await this.SetStatusAsync(starter, body, api, topicId, $"{implemented}")).Should().Be(0);
            (await this.SetStatusAsync(starter, body, api, topicId, $"{resolved}")).Should().Be(resolved);

            // the list and the topic show the badge
            (response, body) = await HtmlForms.GetAsync(starter, $"/forum/{forumId}/x");

            OkPage(response, body);
            body.Should().Contain("badge topic-status");

            (response, body) = await HtmlForms.GetAsync(starter, page);

            OkPage(response, body);
            body.Should().Contain("badge topic-status").And.Contain("Resolved &lt;b&gt;");

            // the edit page of the first post keeps the status, or removes it
            (response, body) = await this.SaveFirstPostAsync(starter, messageId, []);

            OkPage(response, body);
            this.StatusOf(topicId).Should().Be(resolved);

            (response, body) = await this.SaveFirstPostAsync(starter, messageId, new() { ["Input.StatusId"] = "0" });

            OkPage(response, body);
            this.StatusOf(topicId).Should().Be(0);

            // a moderator sets the other one, the starter can not replace or remove it
            (_, body) = await HtmlForms.GetAsync(admin, page);

            (await this.SetStatusAsync(admin, body, api, topicId, $"{implemented}")).Should().Be(implemented);

            (_, body) = await HtmlForms.GetAsync(starter, page);

            (await starter.GetStringAsync($"{page}?handler=EditTopic")).Should().NotContain("name=\"StatusId\"");
            (await this.SetStatusAsync(starter, body, api, topicId, "0")).Should().Be(implemented);
            (await this.SetStatusAsync(starter, body, api, topicId, $"{resolved}")).Should().Be(implemented);

            // the status is changed
            (response, body) = await HtmlForms.SubmitAsync(
                                   admin,
                                   $"/Admin/EditTopicStatus?statusId={implemented}",
                                   "Save",
                                   new Dictionary<string, string> { ["Input.Name"] = "Done" });

            OkPage(response, body);
            this.Value($"select Name from yaf_TopicStatus where TopicStatusID = {implemented}").Should().Be("Done");
            this.Scalar($"select ModeratorsOnly from yaf_TopicStatus where TopicStatusID = {implemented}").Should().Be(1);

            // a status of another board can not be edited
            using var unknown = await admin.GetAsync("/Admin/EditTopicStatus?statusId=999999");

            unknown.Headers.Location.Should().NotBeNull();
        }
        finally
        {
            foreach (var status in new[] { resolved, implemented })
            {
                (response, body) = await HtmlForms.SubmitAsync(
                                       admin,
                                       "/Admin/TopicStatuses",
                                       "Delete",
                                       button: b => b.GetAttribute("formaction")?.Contains($"statusId={status}") == true);

                OkPage(response, body);
            }
        }

        this.Scalar("select count(*) from yaf_TopicStatus").Should().Be(0);
        this.StatusOf(topicId).Should().Be(0, "the topics lose a deleted status");
        body.Should().Contain("No topic statuses");
    }

    private long StatusOf(long topicId)
    {
        return this.Scalar($"select coalesce(StatusID, 0) from yaf_Topic where TopicID = {topicId}");
    }

    private Task<(HttpResponseMessage Response, string Body)> SaveStatusAsync(
        HttpClient admin,
        string name,
        string color,
        string icon,
        bool moderatorsOnly)
    {
        return HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditTopicStatus",
            "Save",
            new Dictionary<string, string>
            {
                ["Input.Name"] = name,
                ["Input.Color"] = color,
                ["Input.Icon"] = icon,
                ["Input.ModeratorsOnly"] = moderatorsOnly ? "true" : "false"
            });
    }

    private Task<(HttpResponseMessage Response, string Body)> SaveFirstPostAsync(
        HttpClient client,
        long messageId,
        Dictionary<string, string> values)
    {
        values["Input.Editor"] = "Edited";

        return HtmlForms.SubmitAsync(client, $"/EditMessage/{messageId}", "PostReply", values);
    }

    /// <summary>
    /// Saves the edit topic dialog as the browser does (texts) and gets the status of the topic.
    /// </summary>
    private async Task<long> SetStatusAsync(HttpClient client, string body, string api, long topicId, string statusId)
    {
        using var saved = await PostJsonAsync(
                              client,
                              body,
                              api,
                              new Dictionary<string, object>
                              {
                                  ["Subject"] = "A topic with a status", ["StatusId"] = statusId
                              });

        saved.IsSuccessStatusCode.Should().BeTrue();

        return this.StatusOf(topicId);
    }
}
