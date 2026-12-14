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

using Microsoft.AspNetCore.TestHost;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The page of the active users: all users, the members, the guests and (only for an admin) the hidden members;
/// a hidden member is not listed for the other members, an unknown list is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Members_See_The_Active_Users()
    {
        var hiddenId = await this.RegisterAsync("ActiveHidden");
        await this.RegisterAsync("ActiveVisible");
        await this.RegisterAsync("ActiveWatcher");

        this.Scalar($"update yaf_User set Flags = Flags | 16 where UserID = {hiddenId}; select 1");

        // the members are on the board
        using var hidden = await this.SignInAsync("ActiveHidden");
        using var visible = await this.SignInAsync("ActiveVisible");

        foreach (var browser in new[] { hidden, visible })
        {
            var (visit, visitBody) = await HtmlForms.GetAsync(browser, "/");

            OkPage(visit, visitBody);
        }

        using var watcher = await this.SignInAsync("ActiveWatcher");

        var (response, body) = await HtmlForms.GetAsync(watcher, "/ActiveUsers");

        OkPage(response, body);
        body.Should().Contain("ActiveVisible").And.NotContain("ActiveHidden", "a hidden member is not listed");

        (response, body) = await HtmlForms.GetAsync(watcher, "/ActiveUsers/1");

        OkPage(response, body);
        body.Should().Contain("ActiveVisible").And.NotContain("ActiveHidden");

        foreach (var refused in new[] { "/ActiveUsers/3", "/ActiveUsers/9" })
        {
            (response, _) = await HtmlForms.GetAsync(watcher, refused);

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", refused);
        }

        // the admin sees the hidden members
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        (response, body) = await HtmlForms.GetAsync(admin, "/ActiveUsers/3");

        OkPage(response, body);
        body.Should().Contain("ActiveHidden").And.NotContain("ActiveVisible", "only the hidden members");

        (response, body) = await HtmlForms.GetAsync(admin, "/ActiveUsers");

        OkPage(response, body);
        body.Should().Contain("ActiveHidden").And.Contain("ActiveVisible");

        // the guests
        using (var guest = this.Host.CreateBrowser())
        {
            var (visit, visitBody) = await HtmlForms.GetAsync(guest, "/");

            OkPage(visit, visitBody);
        }

        (response, body) = await HtmlForms.GetAsync(admin, "/ActiveUsers/2");

        OkPage(response, body);
        body.Should().NotContain("ActiveVisible", "only the guests are listed");

        // a guest can't see the list
        using var visitor = this.Host.CreateBrowser();

        (response, _) = await HtmlForms.GetAsync(visitor, "/ActiveUsers");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWithEquivalentOf("/ActiveUsers");
    }

    [Test]
    public async Task A_Guest_Is_Active_From_The_Second_Request()
    {
        // a bot that keeps no cookies starts a new session with every request: it is no active user
        var botAddress = System.Net.IPAddress.Parse("203.0.113.7");

        using (var bot = new HttpClient(
                   this.Host.App.GetTestServer().CreateHandler(context => context.Connection.RemoteIpAddress = botAddress))
               {
                   BaseAddress = new Uri("https://localhost/")
               })
        {
            bot.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/154.0.0.0 Safari/537.36");

            for (var i = 0; i < 3; i++)
            {
                (await bot.GetAsync("/")).EnsureSuccessStatusCode();
            }
        }

        this.Scalar("select count(*) from yaf_Active where IP = '203.0.113.7'").Should().Be(0);

        // a browser gets the session cookie with the first page and is an active user with the next one
        using var guest = this.Host.CreateBrowser(System.Net.IPAddress.Parse("203.0.113.8"));

        var (visit, visitBody) = await HtmlForms.GetAsync(guest, "/");

        OkPage(visit, visitBody);
        visit.Headers.TryGetValues("Set-Cookie", out var cookies).Should().BeTrue();
        cookies.Should().Contain(c => c.StartsWith(".YAFNET.Session="));
        this.Scalar("select count(*) from yaf_Active where IP = '203.0.113.8'").Should().Be(0);

        (visit, visitBody) = await HtmlForms.GetAsync(guest, "/");

        OkPage(visit, visitBody);
        this.Scalar("select count(*) from yaf_Active where IP = '203.0.113.8'").Should().Be(1);
    }
}
