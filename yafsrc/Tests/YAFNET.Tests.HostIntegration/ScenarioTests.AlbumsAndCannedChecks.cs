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
/// The albums of a member: shown to others when there are albums, denied for no albums of another member, an
/// unknown or not approved member or without albums. Canned replies: a reply without a title, the change of an
/// unknown reply and more than the allowed number of replies are refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Albums_Page_Checks()
    {
        var withAlbumId = await this.RegisterAsync("AlbumsShown");
        var withoutAlbumId = await this.RegisterAsync("AlbumsNone");
        var notApprovedId = await this.RegisterAsync("AlbumsNotApproved");

        this.Scalar(
            $"""
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({withAlbumId}, 'Holidays shown', '2026-12-01 10:00:00');
             update yaf_User set Flags = Flags & ~2 where UserID = {notApprovedId};
             select 1
             """);

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        try
        {
            // the albums of another member
            var (response, body) = await HtmlForms.GetAsync(admin, $"/Albums/{withAlbumId}");

            OkPage(response, body);
            body.Should().Contain("Holidays shown");

            foreach (var userId in new[] { withoutAlbumId, notApprovedId, 999999 })
            {
                (response, _) = await HtmlForms.GetAsync(admin, $"/Albums/{userId}");

                response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", userId.ToString());
            }

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "false" });

            (response, _) = await HtmlForms.GetAsync(admin, $"/Albums/{withAlbumId}");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the albums are turned off");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "false" });
        }
    }

    [Test]
    public async Task Canned_Replies_Checks()
    {
        const string Page = "/Moderate/CannedReplies";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // without a title
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "Save",
            new Dictionary<string, string> { ["Title"] = " ", ["Text"] = "Only a text" },
            form: "#NewCannedReply");

        OkPage(response, body);
        body.Should().Contain("A canned reply needs a title and a text.");
        this.Scalar("select count(*) from yaf_CannedReply where Text = 'Only a text'").Should().Be(0);

        // a reply that does not exist
        var form = await AntiforgeryAsync(admin, Page);

        form["Title"] = "Unknown";
        form["Text"] = "Unknown reply";

        using (var content = new FormUrlEncodedContent(form))
        {
            using var denied = await admin.PostAsync($"{Page}/Save?id=999999", content);

            denied.StatusCode.Should().Be(HttpStatusCode.Redirect);
            denied.Headers.Location!.OriginalString.Should().StartWith("/Info");
        }

        // the board has the allowed number of replies (the page does not offer a new reply then: a page opened before)
        var existing = (int)this.Scalar("select count(*) from yaf_CannedReply where BoardID = 1");
        var added = Enumerable.Range(1, 100 - existing).Select(i => $"(1, 'Full {i}', 'Text {i}')").ToList();

        if (added.Count > 0)
        {
            this.Scalar($"insert into yaf_CannedReply (BoardID, Title, Text) values {string.Join(", ", added)}; select 1");
        }

        try
        {
            form["Title"] = "One too many";
            form["Text"] = "Not saved";

            using var content = new FormUrlEncodedContent(form);
            using var full = await admin.PostAsync($"{Page}/Save", content);

            full.StatusCode.Should().Be(HttpStatusCode.Redirect);

            (response, body) = await HtmlForms.GetAsync(admin, Page);

            OkPage(response, body);
            body.Should().NotContain("id=\"NewCannedReply\"", "no new reply is offered").And.Contain("A forum can have 100 canned replies at most.");
            this.Scalar("select count(*) from yaf_CannedReply where Title = 'One too many'").Should().Be(0);
        }
        finally
        {
            this.Scalar("delete from yaf_CannedReply where Title like 'Full %'; select 1");
        }
    }
}
