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
using System.Linq;

/// <summary>
/// The style sheets for right-to-left languages (*.rtl.min.css): every style sheet of the forum and of the included
/// themes has one, it is built from the same source by "npm run css".
/// </summary>
[TestFixture]
public class RightToLeftStyleSheetTests
{
    private const string Script = "run: npm run css";

    /// <summary>
    /// yafsrc/YetAnotherForum.NET/wwwroot/css
    /// </summary>
    private readonly static string Css = FindCss();

    [TestCaseSource(nameof(BootstrapStyleSheets))]
    [Description("The margins of Bootstrap are on the other side")]
    public void Bootstrap_Is_Mirrored_Test(string styleSheet)
    {
        // the size of the margin is different in some themes
        Read(styleSheet).Should().Contain(".ms-3{margin-left:").And.Contain(".text-start{text-align:left!important}");

        ReadRtl(styleSheet).Should().Contain(".ms-3{margin-right:").And.Contain(".text-start{text-align:right!important}")
            .And.NotContain(".ms-3{margin-left:");
    }

    [TestCase("themes/yaf/bootstrap-forum.min.css", ".choices")]
    [TestCase("forum.min.css", ".lightbox")]
    [Description("The rules a style sheet has for right-to-left pages are not mirrored, they would be on the wrong side again")]
    public void Rules_For_Right_To_Left_Pages_Are_Not_Mirrored_Test(string styleSheet, string component)
    {
        var expected = Rules(Read(styleSheet)).Where(rule => rule.Contains("[dir=rtl]")).ToList();

        expected.Should().Contain(rule => rule.Contains(component));
        Rules(ReadRtl(styleSheet)).Where(rule => rule.Contains("[dir=rtl]")).Should().Equal(expected);
    }

    [TestCase("forum.min.css")]
    [TestCase("forum-admin.min.css")]
    [Description("Source code is always written from left to right, and the turned icons point into the same direction")]
    public void Code_And_Turned_Icons_Are_Not_Mirrored_Test(string styleSheet)
    {
        var expected = Rules(Read(styleSheet));
        var rtl = Rules(ReadRtl(styleSheet));

        foreach (var part in new[] { "language-", ".th-line", ".code-block", ".fa-rotate-", ".fa-spin" })
        {
            var rules = expected.Where(rule => rule.Contains(part)).ToList();

            rules.Should().NotBeEmpty();
            rtl.Where(rule => rule.Contains(part)).Should().Equal(rules);
        }
    }

    [TestCase("forum.min.css")]
    [TestCase("forum-admin.min.css")]
    [Description("The styles of the forum are mirrored")]
    public void Forum_Styles_Are_Mirrored_Test(string styleSheet)
    {
        Read(styleSheet).Should().Contain(".unread{position:absolute;top:8px;left:16px}");
        ReadRtl(styleSheet).Should().Contain(".unread{position:absolute;top:8px;right:16px}");
    }

    [Test]
    [Description("The editor is mirrored, but not the fading edges of its toolbar: the script sets their classes for the left and the right edge")]
    public void Editor_Is_Mirrored_Test()
    {
        var expected = Rules(Read("sceditor.min.css"));
        var rtl = Rules(ReadRtl("sceditor.min.css"));

        expected.Should().Contain(rule => rule.StartsWith("div.sceditor-grip{") && rule.Contains("right:0"));
        rtl.Should().Contain(rule => rule.StartsWith("div.sceditor-grip{") && rule.Contains("left:0"));

        rtl.Where(rule => rule.Contains("toolbar-more-")).Should().NotBeEmpty()
            .And.Equal(expected.Where(rule => rule.Contains("toolbar-more-")));
    }

    [TestCase("forum.min.css")]
    [TestCase("forum-admin.min.css")]
    [Description("The arrows point into the reading direction")]
    public void Arrows_Are_Turned_Test(string styleSheet)
    {
        ReadRtl(styleSheet).Should().MatchRegex(@"\[dir=rtl\] :is\([^)]*\.fa-arrow-left,[^)]*\)\{scale:-1 1\}");
    }

    [TestCase("forum.min.css")]
    [TestCase("forum-admin.min.css")]
    [Description("A long latin entry of a select box is cut off at its end, not at its start")]
    public void Select_Entries_Are_Cut_Off_At_The_End_Test(string styleSheet)
    {
        const string Entry = @"\[dir=rtl\] \.choices__list:is\([^)]*\) \.choices__item";

        ReadRtl(styleSheet).Should()
            .MatchRegex(Entry + @"\{overflow:hidden;text-overflow:ellipsis\}")
            .And.MatchRegex(Entry + @":not\(:has\(bdi\)\)\{text-align:right;unicode-bidi:plaintext\}")
            .And.MatchRegex(Entry + @" bdi\{min-width:0;overflow:hidden;text-overflow:ellipsis\}");
    }

    private static IEnumerable<string> BootstrapStyleSheets()
    {
        return Directory.GetDirectories(Path.Combine(Css, "..", "lib", "themes"))
            .Select(theme => $"themes/{Path.GetFileName(theme)}/bootstrap-forum.min.css").Append("InstallWizard.min.css");
    }

    private static List<string> Rules(string css)
    {
        return [.. css.Split('}')];
    }

    private static string ReadRtl(string styleSheet)
    {
        var file = styleSheet.Replace(".min.css", ".rtl.min.css");

        File.Exists(Path.Combine(Css, file)).Should().BeTrue($"{file} is missing, {Script}");

        return Read(file);
    }

    private static string Read(string styleSheet)
    {
        return File.ReadAllText(Path.Combine(Css, styleSheet));
    }

    private static string FindCss()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, "YetAnotherForum.NET", "wwwroot")))
        {
            folder = folder.Parent;
        }

        return Path.Combine(folder!.FullName, "YetAnotherForum.NET", "wwwroot", "css");
    }
}
