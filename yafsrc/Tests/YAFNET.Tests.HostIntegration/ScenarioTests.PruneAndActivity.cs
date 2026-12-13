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
/// Admin > Prune starts the prune task; My Account filters the activity stream by its kinds and resets the filter.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Prune_Starts_The_Task()
    {
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // only topics older than 100 years: nothing of the other tests is pruned
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Prune",
            "Commit",
            new Dictionary<string, string>
            {
                ["Input.ForumListSelected"] = forumId.ToString(),
                ["Input.Days"] = "36500",
                ["Input.PermanentDelete"] = "false"
            });

        OkPage(response, body);

        body.Should().ContainAny("Prune Task Scheduled", "Prune Task is currently RUNNING");
    }

    [Test]
    public async Task My_Account_Filters_The_Activities()
    {
        const string Subject = "Activity filter topic";

        await this.PostTopicAsync(HostApplication.AdminName, Subject, "A topic for the activity stream");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // a filter chip reloads the list (as the script of the page: the first page, the values of the chips)
        const string Reload = "/MyAccount/LoadMoreActivity?page=0&size=10&CreatedReply=true&GivenThanks=true&BecomeFriends=true";

        (await admin.GetStringAsync($"{Reload}&CreatedTopic=true")).Should().Contain(Subject);
        (await admin.GetStringAsync($"{Reload}&CreatedTopic=false")).Should().NotContain(Subject, "the new topics are filtered");

        // the form without a script: only the replies, then all kinds again
        var form = await AntiforgeryAsync(admin, "/MyAccount");

        form["CreatedTopic"] = "false";
        form["CreatedReply"] = "true";

        using (var content = new FormUrlEncodedContent(form))
        {
            using var response = await admin.PostAsync("/MyAccount", content);
            var body = await response.Content.ReadAsStringAsync();

            OkPage(response, body);
            body.Should().NotContain(Subject);
        }

        var (reset, resetBody) = await HtmlForms.SubmitAsync(admin, "/MyAccount", "Reset");

        OkPage(reset, resetBody);

        resetBody.Should().Contain(Subject);
    }
}
