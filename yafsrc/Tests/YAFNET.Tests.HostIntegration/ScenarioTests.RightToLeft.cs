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

namespace YAF.Tests.HostIntegration;

using System.IO;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The pages in a right-to-left language: the direction of the page and the mirrored style sheets.
/// </summary>
public partial class ScenarioTests
{
    [TestCase("he-IL", "hebrew.json", "he")]
    [TestCase("ar-SA", "arabic.json", "ar")]
    [TestCase("fa-IR", "persian.json", "fa")]
    public async Task Right_To_Left_Language_Has_The_Mirrored_Style_Sheets(string culture, string languageFile, string language)
    {
        var name = $"RightToLeft{language}";
        var userId = await this.RegisterAsync(name);

        // an admin sees the pages of the forum and of the administration
        this.Scalar(
            $"update yaf_User set Flags = Flags | 1, Culture = '{culture}', LanguageFile = '{languageFile}' where UserID = {userId}; select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var guest = this.Host.CreateBrowser();

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowUserLanguage"] = "true" });

        try
        {
            using var member = await this.SignInAsync(name);

            foreach (var (page, forumCss) in new[] { ("/", "forum"), ("/Admin/Admin", "forum-admin") })
            {
                var (response, body) = await HtmlForms.GetAsync(member, page);

                OkPage(response, body);

                body.Should().MatchRegex($"<html[^>]* dir=\"rtl\"[^>]* lang=\"{language}\"", Shorten(body));

                var links = StyleSheets(body);

                links.Should().ContainSingle(link => Regex.IsMatch(link, @"^/css/themes/[a-z]+/bootstrap-forum\.rtl\.min\.css\?v=.+"))
                    .And.ContainSingle(link => link.StartsWith($"/css/{forumCss}.rtl.min.css?v="))
                    .And.NotContain(link => link.Contains("/bootstrap-forum.min.css") || link.Contains($"/{forumCss}.min.css"));

                // the version is the one of the mirrored file
                using var file = await member.GetAsync(links.Single(link => link.Contains($"/{forumCss}.rtl.")));

                file.StatusCode.Should().Be(HttpStatusCode.OK);
            }
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowUserLanguage"] = "false" });
        }

        // the other languages have the normal ones
        var english = await guest.GetStringAsync("/");

        english.Should().NotContain("dir=\"rtl\"").And.NotContain(".rtl.min.css");
        StyleSheets(english).Should().Contain(link => link.Contains("/bootstrap-forum.min.css?v="))
            .And.Contain(link => link.StartsWith("/css/forum.min.css?v="));
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task The_Editor_Has_The_Direction_Of_The_Language(bool hebrew)
    {
        var name = $"RightToLeftEditor{hebrew}";
        var userId = await this.RegisterAsync(name);

        if (hebrew)
        {
            this.Scalar($"update yaf_User set Culture = 'he-IL', LanguageFile = 'hebrew.json' where UserID = {userId}; select 1");
        }

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowUserLanguage"] = "true" });

        try
        {
            using var member = await this.SignInAsync(name);

            var (response, body) = await HtmlForms.GetAsync(member, "/PostMessage?t=1");

            OkPage(response, body);

            // the content of the editor is a page of its own
            var file = hebrew ? ".rtl.min.css" : ".min.css";

            body.Should().MatchRegex($"styles: ?\\['/css/themes/[a-z]+/bootstrap-forum{Regex.Escape(file)}', ?'/css/forum{Regex.Escape(file)}'\\]", Shorten(body))
                .And.MatchRegex("rtl: ?null");
            StyleSheets(body).Should().ContainSingle(link => link.StartsWith($"/css/sceditor{file}?v="));
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowUserLanguage"] = "false" });
        }
    }

    [Test]
    public async Task Theme_Without_A_Mirrored_Style_Sheet_Is_Still_Shown()
    {
        const string Name = "RightToLeftOldTheme";

        var themes = Path.Combine(this.Host.App.Environment.WebRootPath, "css", "themes");
        var folder = Path.Combine(themes, "old-theme");

        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(themes, "yaf", "bootstrap-forum.min.css"), Path.Combine(folder, "bootstrap-forum.min.css"), true);

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string> { ["Input.AllowUserLanguage"] = "true", ["Input.AllowUserTheme"] = "true" });

        try
        {
            var userId = await this.RegisterAsync(Name);

            this.Scalar(
                $"update yaf_User set Culture = 'he-IL', LanguageFile = 'hebrew.json', ThemeFile = 'old-theme' where UserID = {userId}; select 1");

            using var member = await this.SignInAsync(Name);

            var body = await member.GetStringAsync("/");

            body.Should().Contain("dir=\"rtl\"", Shorten(body));
            StyleSheets(body).Should().Contain(link => link.StartsWith("/css/themes/old-theme/bootstrap-forum.min.css?v="))
                .And.Contain(link => link.StartsWith("/css/forum.rtl.min.css?v="));
        }
        finally
        {
            Directory.Delete(folder, true);

            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.AllowUserLanguage"] = "false", ["Input.AllowUserTheme"] = "false" });
        }
    }

    private static List<string> StyleSheets(string body)
    {
        return
        [
            .. Regex.Matches(body, "<link[^>]*>").Select(link => link.Value).Where(link => link.Contains("rel=\"stylesheet\""))
                .Select(link => Regex.Match(link, "href=\"([^\"]*)\"").Groups[1].Value)
        ];
    }
}
