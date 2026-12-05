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
/// Profile > Subscriptions pages the watched topics: the page of the address shows its topics, the pager has the
/// pages of the list.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Subscriptions_Are_Paged()
    {
        var userId = await this.RegisterAsync("PagedWatcher");

        var topics = new List<long>();

        for (var i = 1; i <= 12; i++)
        {
            topics.Add(this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, $"Paged watch {i:00}", "Watch me")));
        }

        var sql = new System.Text.StringBuilder();

        foreach (var topic in topics)
        {
            sql.AppendLine($"insert into yaf_WatchTopic (TopicID, UserID, Created) values ({topic}, {userId}, '2026-01-01');");
        }

        sql.AppendLine($"update yaf_User set NotificationType = 0, PageSize = 5 where UserID = {userId};");
        sql.AppendLine("select 1");

        this.Scalar(sql.ToString());

        using var member = await this.SignInAsync("PagedWatcher");

        var shown = new List<string>();

        for (var page = 1; page <= 3; page++)
        {
            var (response, body) = await HtmlForms.GetAsync(member, $"/Profile/Subscriptions?topics={page}");

            OkPage(response, body);

            var names = System.Text.RegularExpressions.Regex.Matches(body, @"Paged watch \d\d").Select(m => m.Value).Distinct().ToList();

            names.Should().HaveCount(page < 3 ? 5 : 2, $"page {page} shows its topics");

            shown.AddRange(names);

            if (page == 3)
            {
                body.Should().Contain("pagination", "the pager is shown");
            }
        }

        shown.Should().OnlyHaveUniqueItems().And.HaveCount(12, "every topic is on one page");
    }
}
