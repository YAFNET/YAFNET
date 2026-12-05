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

using System.Globalization;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Board Announcement: the announcement is saved and shown on the pages (BB codes formatted, html encoded),
/// the admin page shows it with its end, the preview formats a text, a huge time is limited, an announcement that
/// ended is removed, the remove button removes it.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Saves_A_Board_Announcement()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/BoardAnnouncement";

        string Until() => this.Value("select Value from yaf_Registry where Name = 'boardannouncementuntil' and BoardID = 1")?.ToString();

        try
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "SaveAnnouncement",
                new Dictionary<string, string>
                {
                    ["Input.Message"] = "[b]Maintenance tonight[/b] <script>alert(1)</script>",
                    ["Input.BoardAnnouncementType"] = "warning",
                    ["Input.BoardAnnouncementUntil"] = "3",
                    ["Input.BoardAnnouncementUntilUnit"] = "2"
                });

            OkPage(response, body);

            var until = DateTime.Parse(Until()!, CultureInfo.InvariantCulture);

            until.Should().BeCloseTo(DateTime.UtcNow.AddHours(3), TimeSpan.FromMinutes(5), "the end is saved in utc");

            // the admin page shows the announcement
            body.Should().Contain("<strong>Maintenance tonight</strong>").And.Contain("alert alert-warning");

            // the pages show it, the html is encoded
            using var guest = this.Host.CreateBrowser();

            var (index, indexBody) = await HtmlForms.GetAsync(guest, "/");

            OkPage(index, indexBody);
            indexBody.Should().Contain("<strong>Maintenance tonight</strong>").And.Contain("alert alert-warning alert-dismissible");
            indexBody.Should().NotContain("<script>alert(1)</script>");

            // the preview of the editor
            using (var preview = new FormUrlEncodedContent(new Dictionary<string, string>(await AntiforgeryAsync(admin, Page)) { ["message"] = "[i]Preview[/i]" }))
            {
                using var previewResponse = await admin.PostAsync($"{Page}/Preview", preview);

                previewResponse.StatusCode.Should().Be(HttpStatusCode.OK);
                (await previewResponse.Content.ReadAsStringAsync()).Should().Contain("<em>Preview</em>");
            }

            // a huge number of months is limited to 100 years
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "SaveAnnouncement",
                new Dictionary<string, string>
                {
                    ["Input.Message"] = "Long announcement",
                    ["Input.BoardAnnouncementType"] = "info",
                    ["Input.BoardAnnouncementUntil"] = "999999",
                    ["Input.BoardAnnouncementUntilUnit"] = "3"
                });

            OkPage(response, body);
            DateTime.Parse(Until()!, CultureInfo.InvariantCulture).Year.Should().Be(DateTime.UtcNow.AddMonths(1200).Year);

            // the end has passed: the announcement is removed
            this.Scalar("update yaf_Registry set Value = '01/01/2020 00:00:00' where Name = 'boardannouncementuntil' and BoardID = 1; select 1");
            // the settings of the board are cached in the process of the host
            System.Runtime.Caching.MemoryCache.Default.Remove("BoardSettings$1");

            (index, indexBody) = await HtmlForms.GetAsync(guest, "/");

            OkPage(index, indexBody);
            indexBody.Should().NotContain("Long announcement");

            this.Value("select Value from yaf_Registry where Name = 'boardannouncement' and BoardID = 1")?.ToString()
                .Should().BeNullOrEmpty("the ended announcement is removed");

            // remove an announcement with the button
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "SaveAnnouncement",
                new Dictionary<string, string>
                {
                    ["Input.Message"] = "Removed announcement",
                    ["Input.BoardAnnouncementType"] = "info",
                    ["Input.BoardAnnouncementUntil"] = "1",
                    ["Input.BoardAnnouncementUntilUnit"] = "1"
                });

            OkPage(response, body);

            (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Delete");

            OkPage(response, body);

            (index, indexBody) = await HtmlForms.GetAsync(guest, "/");

            indexBody.Should().NotContain("Removed announcement");
        }
        finally
        {
            using var content = new FormUrlEncodedContent(await AntiforgeryAsync(admin, Page));
            using var _ = await admin.PostAsync($"{Page}/Delete", content);
        }
    }
}
