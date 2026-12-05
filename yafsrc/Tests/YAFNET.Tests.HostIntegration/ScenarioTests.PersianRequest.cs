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

using System.IO;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A browser with the persian language (the request culture fa uses the persian calendar): the dates of the date
/// fields, the iCalendar file and the name of a backup are gregorian.
/// </summary>
public partial class ScenarioTests
{
    /// <summary>
    /// The languages a persian browser sends.
    /// </summary>
    private const string PersianBrowser = "fa-IR,fa;q=0.9,en-US;q=0.8";

    [Test]
    public async Task Persian_Browser_Posts_An_All_Day_Event()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        admin.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", PersianBrowser);

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        // the form is sent url encoded like the browser sends it (HtmlForms sends multipart)
        var values = new Dictionary<string, string>(await AntiforgeryAsync(admin, $"/PostTopic/{forumId}"))
            {
                ["Input.TopicSubject"] = "Persian all day event",
                ["Input.Editor"] = "Two days",
                ["Input.Priority"] = "1",
                ["Input.PriorityEnd"] = "2026-12-20T10:00",
                ["Input.Event.AddEvent"] = "true",
                ["Input.Event.AllDay"] = "true",
                ["Input.Event.Start"] = "2026-12-20",
                ["Input.Event.End"] = "2026-12-21"
            };

        using (var posted = await admin.PostAsync($"/PostTopic/{forumId}/PostReply", new FormUrlEncodedContent(values)))
        {
            posted.StatusCode.Should().Be(System.Net.HttpStatusCode.Redirect, await posted.Content.ReadAsStringAsync());
        }

        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'Persian all day event'");

        this.Value($"select StartDate from yaf_TopicEvent where TopicID = {topicId}").ToString()
            .Should().StartWith("2026-12-20", "the date of the date field is gregorian (it was read as the year 2648)");
        this.Value($"select EndDate from yaf_TopicEvent where TopicID = {topicId}").ToString().Should().StartWith("2026-12-21");
        this.Value($"select PriorityEnd from yaf_Topic where TopicID = {topicId}").ToString().Should().StartWith("2026-12-20");

        // the iCalendar file of the persian browser
        using var ics = await admin.GetAsync($"/Event/Ics?t={topicId}");

        var file = await ics.Content.ReadAsStringAsync();

        file.Should().Contain("DTSTART;VALUE=DATE:20261220").And.Contain("DTEND;VALUE=DATE:20261222", "the dates are gregorian");
    }

    [Test]
    public async Task Persian_Browser_Keeps_The_Newest_Backup()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/Backup";

        var folder = Path.Combine(this.Host.App.Environment.ContentRootPath, "App_Data", "Backups");

        string[] Backups() => Directory.Exists(folder) ? [.. Directory.GetFiles(folder, "yaf-backup-*.zip").Select(Path.GetFileName)] : [];

        try
        {
            // one backup is kept
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Save",
                new Dictionary<string, string> { ["Enabled"] = "false", ["Keep"] = "1" });

            OkPage(response, body);

            (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Backup");

            OkPage(response, body);

            var first = Backups().Should().ContainSingle().Subject;

            // the names have the second of the backup
            await Task.Delay(1100);

            using var persian = await this.SignInAsync(HostApplication.AdminName);

            persian.DefaultRequestHeaders.TryAddWithoutValidation("Accept-Language", PersianBrowser);

            (response, body) = await HtmlForms.SubmitAsync(persian, Page, "Backup");

            OkPage(response, body);

            var newest = Backups().Should().ContainSingle("one backup is kept").Subject;

            newest.Should().NotBe(first, "the new backup is kept, the older one is deleted (the persian year made the new one the oldest)");
            newest.Should().StartWith($"yaf-backup-{DateTime.UtcNow.Year}");
        }
        finally
        {
            foreach (var backup in Backups())
            {
                File.Delete(Path.Combine(folder, backup));
            }

            await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Save",
                new Dictionary<string, string> { ["Enabled"] = "false", ["Keep"] = "0" });
        }
    }
}
