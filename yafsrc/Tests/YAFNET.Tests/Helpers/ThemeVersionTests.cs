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


namespace YAF.Tests.Helpers;

using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

/// <summary>
/// The versions of the included themes: yaf has the version of the forum, bootstrap the one of Bootstrap and the other
/// ones the version of Bootswatch.
/// </summary>
[TestFixture]
public class ThemeVersionTests
{
    /// <summary>
    /// yafsrc/YetAnotherForum.NET
    /// </summary>
    private readonly static string Forum = FindForum();

    [TestCaseSource(nameof(Themes))]
    [Description("The version of a theme is up to date")]
    public void Theme_Version_Test(string theme)
    {
        var (expected, script) = theme switch
        {
            "yaf" => (ReadVersion("package.json"), "updateVersionNumber"),
            "bootstrap" => (InstalledVersion("bootstrap"), "css"),
            _ => (InstalledVersion("@w8tcha/bootswatch"), "updateBootswatchThemes")
        };

        ReadVersion("wwwroot", "lib", "themes", theme, "package.json").Should().Be(
            expected,
            $"the theme {theme} is not up to date, run: npm run {script}");
    }

    [TestCaseSource(nameof(Themes))]
    [Description("The built theme has the package.json of its source")]
    public void Built_Theme_Has_The_Package_Json_Of_The_Source_Test(string theme)
    {
        ReadLines("wwwroot", "css", "themes", theme, "package.json").Should().Equal(
            ReadLines("wwwroot", "lib", "themes", theme, "package.json"),
            $"the built theme {theme} is not up to date, run: npm run css");
    }

    [TestCaseSource(nameof(Themes))]
    [Description("The styles of the Bootswatch themes are the ones of the installed version")]
    public void Bootswatch_Styles_Test(string theme)
    {
        if (theme is "yaf" or "bootstrap")
        {
            Assert.Pass("No Bootswatch theme");
        }

        // the first line is e.g. "// Cosmo 5.3.9"
        ReadLines("wwwroot", "lib", "themes", theme, "_variables.scss")[0].Should().EndWith(
            $" {InstalledVersion("@w8tcha/bootswatch")}",
            "the styles are not up to date, run: npm run updateBootswatchThemes");
    }

    private static IEnumerable<string> Themes()
    {
        return Directory.GetDirectories(Path.Combine(Forum, "wwwroot", "lib", "themes")).Select(Path.GetFileName);
    }

    /// <summary>
    /// The version of the lock file, node_modules doesn't exist when only the tests are built.
    /// </summary>
    private static string InstalledVersion(string package)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine(Forum, "package-lock.json")));

        return json.RootElement.GetProperty("packages").GetProperty($"node_modules/{package}").GetProperty("version")
            .GetString();
    }

    private static string ReadVersion(params string[] path)
    {
        using var json = JsonDocument.Parse(File.ReadAllText(Path.Combine([Forum, .. path])));

        return json.RootElement.GetProperty("version").GetString();
    }

    private static string[] ReadLines(params string[] path)
    {
        return File.ReadAllLines(Path.Combine([Forum, .. path]));
    }

    private static string FindForum()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, "YetAnotherForum.NET", "wwwroot")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder!.FullName, "YetAnotherForum.NET");
    }
}
