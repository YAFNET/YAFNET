/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// My Drafts: drafts of a reply and of a topic are listed (drafts of a deleted topic and without a place are not),
/// an own draft is deleted (the draft of another user is not), a scheduled topic is edited as a draft again, an
/// unknown scheduled topic is not published.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task My_Drafts_Lists_Deletes_And_Edits()
    {
        var userId = await this.RegisterAsync("DraftKeeper");
        var adminId = (int)this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Topic with a draft reply", "Reply to me"));

        int Draft(int user, string forum, string topic, string subject)
        {
            this.Scalar(
                $"insert into yaf_Draft (UserID, ForumID, TopicID, Subject, Message, Updated) values ({user}, {forum}, {topic}, '{subject}', 'Text of {subject}', '2026-12-01 10:00:00'); select 1");

            return (int)this.Scalar($"select max(DraftID) from yaf_Draft where Subject = '{subject}'");
        }

        long Exists(int id) => this.Scalar($"select count(*) from yaf_Draft where DraftID = {id}");

        Draft(userId, $"{forumId}", $"{topicId}", "Reply draft");
        var topicDraft = Draft(userId, $"{forumId}", "null", "Topic draft");

        if (HostDatabase.Kind == HostDatabaseKind.Sqlite)
        {
            // the other databases have the foreign key
            Draft(userId, $"{forumId}", "99999", "Draft of a deleted topic");
        }

        Draft(userId, "null", "null", "Draft without a place");
        var foreign = Draft(adminId, $"{forumId}", "null", "Draft of the admin");

        try
        {
            using var member = await this.SignInAsync("DraftKeeper");

            var (response, body) = await HtmlForms.GetAsync(member, "/MyDrafts");

            OkPage(response, body);
            body.Should().Contain("Topic with a draft reply").And.Contain("Topic draft")
                .And.NotContain("Draft of a deleted topic").And.NotContain("Draft without a place").And.NotContain("Draft of the admin");

            var form = await AntiforgeryAsync(member, "/MyDrafts");

            async Task<HttpResponseMessage> PostAsync(string handler, int id)
            {
                var post = await member.PostAsync($"/MyDrafts/{handler}?id={id}", new FormUrlEncodedContent(form));

                return post;
            }

            // deleted: own, not the one of another user
            using (var deleted = await PostAsync("Delete", topicDraft))
            {
                deleted.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            using (var deleted = await PostAsync("Delete", foreign))
            {
                deleted.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            Exists(topicDraft).Should().Be(0, "the own draft is deleted");
            Exists(foreign).Should().Be(1, "the draft of another user stays");

            // a scheduled topic is a draft again
            this.Scalar(
                $"""
                 insert into yaf_ScheduledTopic (UserID, ForumID, Subject, Message, Priority, Persistent, Watch, PublishAt, Created)
                 values ({userId}, {forumId}, 'Scheduled to edit', 'Edit me later', 0, 0, 0, '2099-01-01 10:00:00', '2026-12-01 10:00:00');
                 select 1
                 """);

            var scheduled = (int)this.Scalar("select ScheduledTopicID from yaf_ScheduledTopic where Subject = 'Scheduled to edit'");

            using (var edit = await PostAsync("Edit", scheduled))
            {
                edit.StatusCode.Should().Be(HttpStatusCode.Redirect);
                edit.Headers.Location!.ToString().Should().Contain("PostTopic");
            }

            this.Scalar($"select count(*) from yaf_ScheduledTopic where ScheduledTopicID = {scheduled}").Should().Be(0);
            this.Scalar($"select count(*) from yaf_Draft where UserID = {userId} and Subject = 'Scheduled to edit' and Message = 'Edit me later'")
                .Should().Be(1, "the scheduled topic is a draft again");

            // unknown scheduled topics
            using (var edit = await PostAsync("Edit", 99999))
            {
                edit.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            using (var publish = await PostAsync("Publish", 99999))
            {
                (await publish.Content.ReadAsStringAsync()).Should().Contain("The topic could not be published");
            }
        }
        finally
        {
            this.Scalar($"delete from yaf_ScheduledTopic where UserID = {userId}; delete from yaf_Draft where UserID = {userId} or DraftID = {foreign}; select 1");
        }
    }
}
