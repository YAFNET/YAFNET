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
using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Edit Language: the admin of a board (not the host admin) is denied, a page missing in the file is added
/// when it is saved, a file that is no language file is refused when a page is loaded or saved.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Edit_Language_Checks()
    {
        var boardAdminId = await this.RegisterAsync("LanguageBoardAdmin");

        this.Scalar($"insert into yaf_UserGroup (UserID, GroupID) values ({boardAdminId}, {this.AdministratorsGroupId()}); select 1");

        const string Page = "/Admin/EditLanguage/danish.json";

        using (var boardAdmin = await this.SignInAsync("LanguageBoardAdmin"))
        {
            using var denied = await boardAdmin.GetAsync(Page);

            denied.StatusCode.Should().Be(HttpStatusCode.Found);
            denied.Headers.Location!.OriginalString.Should().Contain("Info", "only the host admin edits the language files");
        }

        // a page that is missing in the file
        var file = Path.Combine(this.Host.App.Environment.WebRootPath, "languages", "danish.json");
        var original = await File.ReadAllTextAsync(file);

        try
        {
            var json = JsonNode.Parse(original)!;
            var pages = json["Resources"]!["page"]!.AsArray();

            pages.Remove(pages.First(p => (string)p!["@name"]! == "EDIT_PROFILE"));

            await File.WriteAllTextAsync(file, json.ToJsonString());

            using var admin = await this.SignInAsync(HostApplication.AdminName);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "LoadPageLocalization",
                new Dictionary<string, string> { ["Input.Pages"] = "EDIT_PROFILE" },
                button: b => b.GetAttribute("value") == "EDIT_PROFILE");

            OkPage(response, body);

            body.Should().Contain("data-resource=\"GET_LOCATION\"", "the texts of the page come from the english file");

            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Save",
                new Dictionary<string, string>
                {
                    ["ShownPage"] = "EDIT_PROFILE",
                    ["Texts[GET_LOCATION]"] = "Hent placering"
                });

            OkPage(response, body);

            var saved = JsonNode.Parse(await File.ReadAllTextAsync(file))!["Resources"]!["page"]!.AsArray();

            saved.Should().Contain(p => (string)p!["@name"]! == "EDIT_PROFILE", $"the missing page is added: {Shorten(body)}");

            // saved without a page loaded
            (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Save", new Dictionary<string, string>());

            OkPage(response, body);

            JsonNode.Parse(await File.ReadAllTextAsync(file))!["Resources"]!["page"]!.AsArray()
                .Should().OnlyContain(p => p!["@name"] != null, $"no page without name is saved: {Shorten(body)}");

            // no language file
            foreach (var handler in new[] { "LoadPageLocalization", "Save" })
            {
                var form = await AntiforgeryAsync(admin, Page);

                form["Input.Pages"] = "EDIT_PROFILE";

                using var refused = await admin.PostAsync($"/Admin/EditLanguage/readme.txt/{handler}", new FormUrlEncodedContent(form));

                refused.StatusCode.Should().Be(HttpStatusCode.Found, handler);
                refused.Headers.Location!.OriginalString.Should().StartWith("/Info", $"{handler}: no language file");
            }
        }
        finally
        {
            await File.WriteAllTextAsync(file, original);
        }
    }

    [Test]
    public async Task Edit_Language_Saves_The_Page_With_The_Most_Texts()
    {
        const string Page = "/Admin/EditLanguage/danish.json";

        var file = Path.Combine(this.Host.App.Environment.WebRootPath, "languages", "danish.json");
        var original = await File.ReadAllTextAsync(file);

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        try
        {
            // more than 500 texts, a form has at most 1024 fields
            var (response, body) = await HtmlForms.SubmitAsync(
                                       admin,
                                       Page,
                                       "LoadPageLocalization",
                                       button: b => b.GetAttribute("value") == "ADMIN_HOSTSETTINGS");

            OkPage(response, body);

            var form = Regex.Matches(body, @"name=""(?<n>Texts\[\w+\])""[^>]*>(?<v>[^<]*)</textarea>")
                .ToDictionary(field => field.Groups["n"].Value, field => System.Net.WebUtility.HtmlDecode(field.Groups["v"].Value).Trim());

            form.Count.Should().BeGreaterThan(500);
            form["ShownPage"] = "ADMIN_HOSTSETTINGS";
            form["Texts[ABANDON_TRACKUSR]"] = "Alle indstillinger";
            form["__RequestVerificationToken"] = Regex.Match(body, @"name=""__RequestVerificationToken"" type=""hidden"" value=""(?<t>[^""]+)""").Groups["t"].Value;

            using var saved = await admin.PostAsync($"{Page}/Save", new FormUrlEncodedContent(form));

            OkPage(saved, await saved.Content.ReadAsStringAsync());
            (await File.ReadAllTextAsync(file)).Should().Contain("Alle indstillinger", "the texts are saved");
        }
        finally
        {
            await File.WriteAllTextAsync(file, original);
        }
    }
}
