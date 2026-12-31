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

namespace YAF.Tests.Helpers;

using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

using YAF.Core.Helpers;

/// <summary>
/// The theme packages: the information of the package.json, the zip files that are installed and refused.
/// </summary>
[TestFixture]
public class ThemePackageHelperTests
{
    private const string Css = "bootstrap-forum.min.css";

    private string themes;

    [SetUp]
    public void SetUp()
    {
        this.themes = Path.Combine(Path.GetTempPath(), $"yaf-themes-{Guid.NewGuid():N}");

        var yaf = Directory.CreateDirectory(Path.Combine(this.themes, "yaf")).FullName;

        File.WriteAllText(Path.Combine(yaf, Css), "body{}");
        File.WriteAllText(Path.Combine(yaf, "EmailTemplate.html"), "default mail");
        File.WriteAllText(Path.Combine(yaf, "DigestTopicTemplate.html"), "default digest");
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(this.themes, true);
    }

    [Test]
    [Description("A downloaded theme can be uploaded again (as the theme it is after a new name in the package.json)")]
    public void Install_And_Download_Test()
    {
        const string Package = """
            { "name": "@company/my-theme", "version": "1.2.0", "description": "Our colors",
              "author": "Jane Doe <jane@example.com> (https://www.example.com/jane)", "license": "MIT" }
            """;

        this.Install(
                new() { ["dist/x/" + Css] = "a{}", ["dist/x/package.json"] = Package, ["dist/x/preview-light.webp"] = "img", ["dist/x/fonts/a.woff2"] = "font", ["other/run.exe"] = "not in the theme" })
            .Should().Be(("my-theme", null));

        var theme = ThemePackageHelper.List(this.themes).Single(t => t.Name == "my-theme");

        theme.Version.Should().Be("1.2.0");
        theme.Description.Should().Be("Our colors");
        theme.Author.Should().Be("Jane Doe");
        theme.Homepage.Should().Be("https://www.example.com/jane");
        theme.License.Should().Be("MIT");
        theme.PreviewLight.Should().Be("preview-light.webp");
        theme.PreviewDark.Should().BeNull();
        theme.IsIncluded.Should().BeFalse();

        this.Read("my-theme", "EmailTemplate.html").Should().Be("default mail", "mails need the templates");
        this.Read("my-theme", "fonts", "a.woff2").Should().Be("font");

        var package = ThemePackageHelper.CreatePackage(this.themes, "my-theme");

        ThemePackageHelper.Delete(this.themes, "my-theme").Should().BeTrue();

        ThemePackageHelper.Install(this.themes, package, "x.zip", false).Should().Be(("my-theme", null));
        this.Read("my-theme", Css).Should().Be("a{}");
    }

    [Test]
    [Description("Without a package.json the theme has the name of its folder, or of the zip file")]
    public void Name_Test()
    {
        this.Install(new() { ["ocean/" + Css] = "a{}" }).Should().Be(("ocean", null));
        this.Install(new() { [Css] = "a{}", ["package.json"] = "no json" }, "forest.zip").Should().Be(("forest", null));
        this.Install(new() { [Css] = "a{}" }, "my theme (1).zip").Error.Should().Be("MSG_NAME");
        this.Install(Named("../../evil")).Should().Be(("evil", null), "the name is never a path");
        this.Install(Named("..")).Error.Should().Be("MSG_NAME");
    }

    [Test]
    [Description("Only an uploaded theme can be replaced, and only when the admin wants it")]
    public void Replace_Test()
    {
        this.Install(new() { ["ocean/" + Css] = "a{}", ["ocean/old.png"] = "old" }).Error.Should().BeNull();

        this.Install(new() { ["OCEAN/" + Css] = "b{}" }).Should().Be(("ocean", "MSG_EXISTS"));
        this.Read("ocean", Css).Should().Be("a{}");

        this.Install(new() { ["OCEAN/" + Css] = "b{}" }, replace: true).Should().Be(("ocean", null));
        this.Read("ocean", Css).Should().Be("b{}");
        File.Exists(Path.Combine(this.themes, "ocean", "old.png")).Should().BeFalse();

        this.Install(Named("Yaf"), replace: true).Should().Be(("Yaf", "MSG_INCLUDED"));
        ThemePackageHelper.Delete(this.themes, "yaf").Should().BeFalse();
        this.Read("yaf", Css).Should().Be("body{}");
    }

    [TestCase("page.html")]
    [TestCase("script.js")]
    [TestCase("fonts/EmailTemplate.html")]
    [TestCase("web.config")]
    [TestCase("other.json")]
    [TestCase("../yaf/a.css")]
    [TestCase("fonts/../../yaf/a.css")]
    [TestCase("c:/a.css")]
    [TestCase("a//b.css")]
    [TestCase(".hidden.css")]
    [Description("Files that run on the website, or are outside of the theme, are refused")]
    public void Refused_File_Test(string file)
    {
        this.Install(new() { ["ocean/" + Css] = "a{}", ["ocean/" + file] = "x" }).Should().Be((file, "MSG_FILE_TYPE"));

        Directory.GetDirectories(this.themes).Should().ContainSingle();
    }

    [Test]
    [Description("No zip file, no theme in it, or unpacked too big")]
    public void Invalid_Package_Test()
    {
        ThemePackageHelper.Install(this.themes, "no zip file"u8.ToArray(), "a.zip", false).Error.Should().Be("MSG_INVALID");
        ThemePackageHelper.Install(this.themes, new byte[5000], "a.zip", false).Error.Should().Be("MSG_INVALID");

        this.Install(new() { ["ocean/readme.md"] = "x" }).Error.Should().Be("MSG_INVALID");
        this.Install(new() { ["ocean/" + Css] = new string(' ', 41 * 1024 * 1024) }).Error.Should().Be("MSG_INVALID");

        Directory.GetDirectories(this.themes).Should().ContainSingle();
    }

    [TestCase("""{ "author": { "name": "Jane", "url": "https://a.example/" } }""", "Jane", "https://a.example/")]
    [TestCase("""{ "author": "Jane", "homepage": "javascript:alert(1)" }""", "Jane", null)]
    [TestCase("""{ "author": 5, "homepage": 6, "version": null }""", null, null)]
    [TestCase("""[ 1 ]""", null, null)]
    [TestCase("", null, null)]
    [Description("Everything in the package.json is optional, script links are not shown")]
    public void Package_Json_Test(string json, string author, string homepage)
    {
        File.WriteAllText(Path.Combine(this.themes, "yaf", "package.json"), json);

        var theme = ThemePackageHelper.List(this.themes).Single();

        theme.Name.Should().Be("yaf");
        theme.IsIncluded.Should().BeTrue();
        theme.Author.Should().Be(author);
        theme.Homepage.Should().Be(homepage);
    }

    private static Dictionary<string, string> Named(string name)
    {
        return new() { [Css] = "a{}", ["package.json"] = $$"""{ "name": "{{name}}" }""" };
    }

    private string Read(params string[] path)
    {
        return File.ReadAllText(Path.Combine([this.themes, .. path]));
    }

    private (string Name, string Error) Install(
        Dictionary<string, string> files,
        string fileName = "theme.zip",
        bool replace = false)
    {
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            foreach (var (path, content) in files)
            {
                using var entry = archive.CreateEntry(path).Open();

                entry.Write(Encoding.UTF8.GetBytes(content));
            }
        }

        return ThemePackageHelper.Install(this.themes, stream.ToArray(), fileName, replace);
    }
}
