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

using System.Text.RegularExpressions;

using Microsoft.Extensions.Hosting;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Extensions;

namespace YAF.Tests.HostIntegration;

/// <summary>
/// The pages only the host admin can use: an admin of the board and a guest can't open them or send their forms, also
/// not with an access to the page that was saved before.
/// </summary>
[TestFixture]
[NonParallelizable]
public class HostAdminPagesTests : ForumHostTests
{
    [Test]
    [Description("The host pages are denied for a board admin who has an access to them, their forms as well")]
    public async Task Board_Admin_Is_Denied()
    {
        const string Name = "BoardAdminHostPages";

        var userId = await this.RegisterAsync(Name);

        var access = string.Join(
            "\n",
            ForumPagesExtensions.HostAdminPages.Select(
                page => $"insert into yaf_AdminPageUserAccess (UserID, PageName) values ({userId}, '{page}');"));

        this.Scalar(
            $"""
             insert into yaf_UserGroup (UserID, GroupID) select {userId}, min(GroupID) from yaf_Group where Name = 'Administrators';
             {access}
             select 1
             """);

        using var admin = await this.SignInAsync(Name);

        var (index, body) = await HtmlForms.GetAsync(admin, "/Admin/Admin");

        index.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Admin", "the user is an admin of the board");

        await this.ShouldBeDeniedAsync(admin, Token(body));
    }

    [Test]
    [Description("A guest can't send the forms of the host pages")]
    public async Task Guest_Is_Denied()
    {
        using var guest = this.Host.CreateBrowser();

        var (_, body) = await HtmlForms.GetAsync(guest, "/");

        await this.ShouldBeDeniedAsync(guest, Token(body));
    }

    private IHostApplicationLifetime Lifetime => this.Host.App.Lifetime;

    private async Task ShouldBeDeniedAsync(HttpClient browser, string token)
    {
        foreach (var name in ForumPagesExtensions.HostAdminPages)
        {
            var page = name.ToEnum<ForumPages>();

            // pages that need a value of the address
            var url = page switch
            {
                ForumPages.Admin_PageAccessEdit => $"{page.GetPageName()}/1",
                ForumPages.Admin_EditLanguage => $"{page.GetPageName()}/english.json",
                _ => page.GetPageName()
            };

            using var get = await browser.GetAsync(url);
            using var post = await browser.PostAsync(url, Form(token));

            foreach (var response in new[] { get, post })
            {
                response.StatusCode.Should().Be(HttpStatusCode.Redirect, $"{response.RequestMessage!.Method} {url}");
                response.Headers.Location!.OriginalString.Should().ContainAny("/Info/", "/Account/Login");
            }
        }

        // the application would stop a second after the answer
        await Task.Delay(1500);

        this.Lifetime.ApplicationStopping.IsCancellationRequested.Should().BeFalse();
    }

    private static string Token(string body)
    {
        var token = Regex.Match(body, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value;

        token.Should().NotBeEmpty("a form without the token is refused before the access is checked");

        return token;
    }

    private static FormUrlEncodedContent Form(string token)
    {
        return new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token });
    }
}