/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

namespace YAF.Tests.Services;

using System.IO;
using System.Text.Json;

using YAF.Types.Objects.Language;

/// <summary>
/// Reading and writing the language files with System.Text.Json (<see cref="LanguageJson"/>): the files are read
/// like before with Newtonsoft.Json and a saved file has the same format, so a save in Admin > Edit language only
/// changes the edited texts.
/// </summary>
[TestFixture]
public class LanguageJsonTests
{
    [Test]
    [Description("A saved language file has the format Newtonsoft.Json wrote: indented with two spaces, line breaks of the system, texts not escaped, null texts as null")]
    public void Serialize_Writes_The_Newtonsoft_Format_Test()
    {
        var language = new LanguageResource
        {
            Resources = new Resources
            {
                Language = "Deutsch",
                Code = "de",
                Page =
                [
                    new Page
                    {
                        Name = "DEFAULT",
                        Resource =
                        [
                            new Resource { Tag = "HTML", Text = "<b>Grüße</b> & \"Zitat\" \\ 😀\u00a0Ende\nZeile 2" },
                            new Resource { Tag = "EMPTY", Text = null }
                        ]
                    },
                    new Page { Name = "NONE", Resource = [] }
                ]
            }
        };

        // the output of Newtonsoft.Json (JsonSerializer with Formatting.Indented) for the same object
        const string Newtonsoft =
            "{\r\n  \"Resources\": {\r\n    \"@language\": \"Deutsch\",\r\n    \"@code\": \"de\",\r\n    \"page\": [\r\n      {\r\n"
            + "        \"@name\": \"DEFAULT\",\r\n        \"Resource\": [\r\n          {\r\n            \"@tag\": \"HTML\",\r\n"
            + "            \"#text\": \"<b>Grüße</b> & \\\"Zitat\\\" \\\\ 😀\u00a0Ende\\nZeile 2\"\r\n          },\r\n          {\r\n"
            + "            \"@tag\": \"EMPTY\",\r\n            \"#text\": null\r\n          }\r\n        ]\r\n      },\r\n      {\r\n"
            + "        \"@name\": \"NONE\",\r\n        \"Resource\": []\r\n      }\r\n    ]\r\n  }\r\n}";

        LanguageJson.Serialize(language).Should().Be(Newtonsoft.Replace("\r\n", Environment.NewLine));
    }

    [Test]
    [Description("The texts of a page can be a single object (only one text), they are read as a list and saved as an array")]
    public void Single_Text_Of_A_Page_Is_Read_As_List_Test()
    {
        var file = Path.Combine(Path.GetTempPath(), $"yaf-language-{Guid.NewGuid():N}.json");

        try
        {
            File.WriteAllText(
                file,
                """
                {
                  // comments and a trailing comma are accepted, as before
                  "resources": {
                    "@language": "Test",
                    "@code": "tt",
                    "page": [
                      { "@name": "ONE", "Resource": { "@tag": "TITLE", "#text": "Titel" } },
                      { "@name": "TWO", "Resource": [ { "@tag": "A", "#text": "1" }, { "@tag": "B", "#text": "2" }, ] }
                    ]
                  }
                }
                """);

            var language = LanguageJson.Load(file);

            language.Resources.Code.Should().Be("tt");
            language.Resources.Page[0].Resource.Should().ContainSingle().Which.Text.Should().Be("Titel");
            language.Resources.Page[1].Resource.Select(r => r.Tag).Should().Equal("A", "B");

            LanguageJson.Save(file, language);

            File.ReadAllBytes(file)[0].Should().Be((byte)'{', "the file is written without a byte order mark");

            using var json = JsonDocument.Parse(File.ReadAllText(file));
            json.RootElement.GetProperty("Resources").GetProperty("page")[0].GetProperty("Resource").ValueKind
                .Should().Be(JsonValueKind.Array);
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Test]
    [Description("A language page that is not an array or object is an error (the file is broken)")]
    public void Broken_Texts_Of_A_Page_Throw_Test()
    {
        var act = () => JsonSerializer.Deserialize<LanguageResource>(
            """{"Resources":{"page":[{"@name":"X","Resource":"text"}]}}""",
            LanguageJson.Options);

        act.Should().Throw<JsonException>();
    }

    [Test]
    [Description("All language files are read completely, and saving a file again changes nothing")]
    public void All_Language_Files_Round_Trip_Test()
    {
        var root = FindSourceRoot();

        if (root is null)
        {
            Assert.Ignore("The source code is not available next to the tests.");
        }

        var files = new[]
                        {
                            Path.Combine(root, "YetAnotherForum.NET", "wwwroot", "languages")
                        }.Where(Directory.Exists).SelectMany(folder => Directory.EnumerateFiles(folder, "*.json")).ToList();

        files.Should().NotBeEmpty();

        foreach (var file in files)
        {
            var language = LanguageJson.Load(file);

            language.Resources.Code.Should().NotBeNullOrWhiteSpace(file);
            language.Resources.Page.Should().NotBeEmpty(file);
            language.Resources.Page.Should().OnlyContain(p => p.Name != null && p.Resource != null, file);

            // the texts as the old JsonDocument based reader of the other tests sees them
            var texts = Texts(language);
            texts.Count.Should().Be(CountTexts(file), file);

            var saved = LanguageJson.Serialize(language);
            var reloaded = JsonSerializer.Deserialize<LanguageResource>(saved, LanguageJson.Options);

            Texts(reloaded).Should().Equal(texts, file);
            LanguageJson.Serialize(reloaded).Should().Be(saved, file);
        }
    }

    [Test]
    [Description("The language and the code are read from the start of a language file, like the whole file has them; also when they come after the texts, without a BOM or are missing")]
    public void Load_Header_Test()
    {
        var root = FindSourceRoot();

        if (root is not null)
        {
            foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "YetAnotherForum.NET", "wwwroot", "languages"), "*.json"))
            {
                var language = LanguageJson.Load(file);

                LanguageJson.LoadHeader(file).Should().Be((language.Resources.Language, language.Resources.Code), file);
            }
        }

        var folder = Path.Combine(Path.GetTempPath(), $"yaf-header-{Guid.NewGuid():N}");
        Directory.CreateDirectory(folder);

        try
        {
            var texts = string.Join(
                ",",
                Enumerable.Range(0, 2000).Select(i => $"{{ \"@tag\": \"T{i}\", \"#text\": \"Text {i}\" }}"));

            var cases = new (string Json, string Language, string Code)[]
                            {
                                // the start of a file: BOM, comment, other properties first
                                ("\uFEFF{ /* c */ \"Resources\": { \"x\": { \"y\": [1] }, \"@code\": \"de\", \"@language\": \"Deutsch\", \"page\": [] } }", "Deutsch", "de"),
                                // after 16 KB of texts
                                ($"{{ \"Resources\": {{ \"page\": [ {{ \"@name\": \"P\", \"Resource\": [ {texts} ] }} ], \"@language\": \"Late\", \"@code\": \"la\" }} }}", "Late", "la"),
                                // without a code
                                ("{ \"Resources\": { \"@language\": \"None\", \"page\": [] } }", "None", null)
                            };

            for (var i = 0; i < cases.Length; i++)
            {
                var file = Path.Combine(folder, $"{i}.json");
                File.WriteAllText(file, cases[i].Json);

                LanguageJson.LoadHeader(file).Should().Be((cases[i].Language, cases[i].Code), cases[i].Json[..Math.Min(80, cases[i].Json.Length)]);
            }

            // a damaged file is an error, not a language without a name
            var damaged = Path.Combine(folder, "damaged.json");
            File.WriteAllText(damaged, "{ \"Resources\": { \"page\" ] }");

            FluentActions.Invoking(() => LanguageJson.LoadHeader(damaged)).Should().Throw<JsonException>();
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static List<string> Texts(LanguageResource language)
    {
        return [.. language.Resources.Page.SelectMany(p => p.Resource.Select(r => $"{p.Name}.{r.Tag}={r.Text}"))];
    }

    private static int CountTexts(string file)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(file));

        return json.RootElement.GetProperty("Resources").GetProperty("page").EnumerateArray().Sum(
            page => page.GetProperty("Resource") is { ValueKind: JsonValueKind.Array } array ? array.GetArrayLength() : 1);
    }

    private static string FindSourceRoot()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "YetAnotherForum.NET", "Pages")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName;
    }
}
