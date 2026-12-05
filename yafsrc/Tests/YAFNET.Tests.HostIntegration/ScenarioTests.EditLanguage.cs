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
using System.Net;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Edit Language on the language files of the web root of the host: a page of the file is opened, a changed
/// text is saved into the file, an empty text and a text missing in the file get the english text; an unknown
/// file is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Translates_A_Language_File()
    {
        var languages = Path.Combine(this.Host.App.Environment.WebRootPath, "languages");
        var file = Path.Combine(languages, "german-du.json");

        var english = await EditProfileTextsAsync(Path.Combine(languages, "english.json"));

        // a text that is missing in the file
        var json = JsonNode.Parse(await File.ReadAllTextAsync(file))!;
        var resources = EditProfilePage(json)["Resource"]!.AsArray();

        resources.Remove(resources.First(r => (string)r!["@tag"]! == "LOCATION_NOT_FOUND"));

        await File.WriteAllTextAsync(file, json.ToJsonString());

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/EditLanguage/german-du.json";

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "LoadPageLocalization",
            new Dictionary<string, string> { ["Input.Pages"] = "EDIT_PROFILE" },
            button: b => b.GetAttribute("value") == "EDIT_PROFILE");

        OkPage(response, body);

        int IndexOf(string tag)
        {
            var index = Regex.Match(body, $@"value=""{tag}"" id=""Locals_(?<i>\d+)__ResourceName""").Groups["i"].Value;

            index.Should().NotBeEmpty($"the page has the text {tag}: {Shorten(body)}");

            return int.Parse(index);
        }

        var getLocation = IndexOf("GET_LOCATION");
        var hideMe = IndexOf("HIDEME");

        IndexOf("LOCATION_NOT_FOUND");

        // the form of the page with the changed texts
        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] =
                Regex.Match(body, @"name=""__RequestVerificationToken"" type=""hidden"" value=""(?<t>[^""]+)""").Groups["t"].Value,
            ["Input.Pages"] = "EDIT_PROFILE"
        };

        foreach (Match field in Regex.Matches(body, @"value=""(?<v>[^""]*)"" id=""[^""]*"" name=""(?<n>Locals\[\d+\]\.\w+)"""))
        {
            form[field.Groups["n"].Value] = WebUtility.HtmlDecode(field.Groups["v"].Value);
        }

        foreach (Match field in Regex.Matches(body, @"name=""(?<n>Locals\[\d+\]\.LocalizedResourceText)""[^>]*>(?<v>[^<]*)</textarea>"))
        {
            form[field.Groups["n"].Value] = WebUtility.HtmlDecode(field.Groups["v"].Value).Trim();
        }

        form[$"Locals[{getLocation}].LocalizedResourceText"] = "Standort aus der IP-Adresse holen";
        form[$"Locals[{hideMe}].LocalizedResourceText"] = string.Empty;

        using (var saved = await admin.PostAsync($"{Page}/Save", new FormUrlEncodedContent(form)))
        {
            OkPage(saved, await saved.Content.ReadAsStringAsync());
        }

        var texts = await EditProfileTextsAsync(file);

        texts["GET_LOCATION"].Should().Be("Standort aus der IP-Adresse holen", "the changed text is saved");
        texts["HIDEME"].Should().Be(english["HIDEME"], "an empty text gets the english text");
        texts["LOCATION_NOT_FOUND"].Should().Be(english["LOCATION_NOT_FOUND"], "the missing text is added");

        // an unknown file
        (response, _) = await HtmlForms.GetAsync(admin, "/Admin/EditLanguage/no-such-language.json");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the unknown file is refused");
    }

    private static JsonNode EditProfilePage(JsonNode json) =>
        json["Resources"]!["page"]!.AsArray().First(p => (string)p!["@name"]! == "EDIT_PROFILE")!;

    private async static Task<Dictionary<string, string>> EditProfileTextsAsync(string file) =>
        EditProfilePage(JsonNode.Parse(await File.ReadAllTextAsync(file))!)["Resource"]!.AsArray()
            .ToDictionary(r => (string)r!["@tag"]!, r => (string)r!["#text"]);
}
