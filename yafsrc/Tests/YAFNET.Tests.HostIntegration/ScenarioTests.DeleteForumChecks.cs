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
/// Admin > Delete Forum: an unknown forum is not shown, the forum is only deleted with its typed name, the topics are
/// only moved to a forum of the board; a forum is deleted with its topics, the topics of a forum are moved to another
/// forum.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Deletes_A_Forum_Or_Moves_Its_Topics()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        async Task<long> CopyAsync(string name)
        {
            var (created, createdBody) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditForum/true/{firstForum}",
                "Save",
                new Dictionary<string, string> { ["Input.Name"] = name, ["Input.Description"] = $"The {name}" });

            OkPage(created, createdBody);

            return this.Scalar($"select ForumID from yaf_Forum where Name = '{name}'");
        }

        var doomed = await CopyAsync("Doomed forum");
        var emptied = await CopyAsync("Emptied forum");
        var target = await CopyAsync("Target forum");

        var doomedPost = await this.PostTopicInForumAsync(HostApplication.AdminName, doomed, "Topic of a doomed forum");
        var movedPost = await this.PostTopicInForumAsync(HostApplication.AdminName, emptied, "Topic that moves");

        Task<(HttpResponseMessage Response, string Body)> DeleteAsync(long forumId, Dictionary<string, string> values) =>
            HtmlForms.SubmitAsync(admin, $"/Admin/DeleteForum/{forumId}", values: values);

        // an unknown forum
        var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/DeleteForum/99999");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the forum is not one of the board");

        // refused: a wrong name, a move without a forum, a move to an unknown forum
        (response, body) = await DeleteAsync(doomed, new Dictionary<string, string> { ["ConfirmName"] = "Doomed" });

        body.Should().Contain("The typed forum name did not match, the forum was not deleted.");

        (response, body) = await DeleteAsync(emptied, new Dictionary<string, string> { ["MoveTopics"] = "true", ["ForumListSelected"] = "0" });

        body.Should().Contain("Select the new Forum for the Topics.");

        (response, body) = await DeleteAsync(emptied, new Dictionary<string, string> { ["MoveTopics"] = "true", ["ForumListSelected"] = "99999" });

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the forum is not one of the board");
        this.Scalar($"select count(*) from yaf_Forum where ForumID in ({doomed}, {emptied})").Should().Be(2, "nothing is deleted");

        // deleted with the topics
        (response, body) = await DeleteAsync(doomed, new Dictionary<string, string> { ["ConfirmName"] = "Doomed forum" });

        OkPage(response, body);
        body.Should().Contain("The forum Doomed forum was deleted.");
        this.Scalar($"select count(*) from yaf_Forum where ForumID = {doomed}").Should().Be(0);
        this.Scalar($"select count(*) from yaf_Message where MessageID = {doomedPost}").Should().Be(0, "the topics are deleted");

        // the topics are moved
        (response, body) = await DeleteAsync(emptied, new Dictionary<string, string> { ["MoveTopics"] = "true", ["ForumListSelected"] = $"{target}" });

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_Forum where ForumID = {emptied}").Should().Be(0);
        this.Scalar($"select t.ForumID from yaf_Message m join yaf_Topic t on t.TopicID = m.TopicID where m.MessageID = {movedPost}")
            .Should().Be(target, "the topic is moved");
    }
}
