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
/// Deleted posts are restored: the author restores an own deleted post, but not one a moderator deleted (the
/// moderator restores it); the author can't delete the post of another user or an own locked post.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Deleted_Posts_Are_Restored_By_The_Author_Or_The_Moderator()
    {
        await this.RegisterAsync("PostRestorer");

        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Topic with restored posts", "The first post"));
        var own = await this.ReplyAsync("PostRestorer", topicId, "My own reply");
        var moderated = await this.ReplyAsync("PostRestorer", topicId, "A reply the moderator deletes");
        var locked = await this.ReplyAsync("PostRestorer", topicId, "A locked reply");
        var foreign = (int)this.Scalar($"select min(MessageID) from yaf_Message where TopicID = {topicId}");

        const string Deleted = "select Flags & 8 from yaf_Message where MessageID = ";

        using var member = await this.SignInAsync("PostRestorer");
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        Task<(HttpResponseMessage Response, string Body)> PressAsync(HttpClient browser, long messageId, string handler) =>
            HtmlForms.SubmitAsync(browser, $"/DeleteMessage/{messageId}", handler, new Dictionary<string, string> { ["ReasonEditor"] = "a reason" });

        // the own post: deleted, restored
        var (response, body) = await PressAsync(member, own, "Delete");

        OkPage(response, body);
        this.Scalar($"{Deleted}{own}").Should().Be(8);

        (response, body) = await PressAsync(member, own, "Restore");

        OkPage(response, body);
        this.Scalar($"{Deleted}{own}").Should().Be(0, "the author restores the own post");

        // deleted by the moderator: only the moderator restores it
        (response, body) = await PressAsync(admin, moderated, "Delete");

        OkPage(response, body);
        this.Scalar($"{Deleted}{moderated}").Should().Be(8);

        (response, _) = await HtmlForms.GetAsync(member, $"/DeleteMessage/{moderated}");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the author can't restore what the moderator deleted");

        (response, body) = await PressAsync(admin, moderated, "Restore");

        OkPage(response, body);
        this.Scalar($"{Deleted}{moderated}").Should().Be(0, "the moderator restores the post");

        // the post of another user, a locked post
        this.Scalar($"update yaf_Message set Flags = Flags | 32 where MessageID = {locked}; select 1");

        foreach (var messageId in new[] { foreign, locked })
        {
            (response, _) = await HtmlForms.GetAsync(member, $"/DeleteMessage/{messageId}");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", $"{messageId} can't be deleted");
        }

        this.Scalar($"{Deleted}{locked}").Should().Be(0);
    }
}
