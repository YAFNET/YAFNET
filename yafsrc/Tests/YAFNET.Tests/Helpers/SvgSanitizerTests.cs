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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.Helpers;

using System.IO;
using System.Text;

/// <summary>
/// The uploaded svg logos: only the elements and attributes of drawings are kept.
/// </summary>
[TestFixture]
public class SvgSanitizerTests
{
    private const string Open = """<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" viewBox="0 0 10 10">""";

    [Test]
    public void A_Drawing_Is_Kept()
    {
        var svg = Clean($$"""
            {{Open}}
              <defs><linearGradient id="g"><stop offset="0" stop-color="#f00"/></linearGradient></defs>
              <style>.a { fill: url(#g); }</style>
              <g transform="translate(1 1)"><rect class="a" width="5" height="5" rx="1"/><circle cx="3" cy="3" r="2" fill="url('#g')"/></g>
              <use xlink:href="#g"/><use href="#g"/>
              <text x="1" y="9" font-family="Arial">YAF</text>
            </svg>
            """);

        svg.Should().Contain("<linearGradient id=\"g\">").And.Contain("stop-color=\"#f00\"")
            .And.Contain(".a { fill: url(#g); }").And.Contain("transform=\"translate(1 1)\"")
            .And.Contain("rx=\"1\"").And.Contain("fill=\"url('#g')\"").And.Contain(">YAF</text>");
        CountOf(svg, "xlink:href=\"#g\"").Should().Be(2, "both kinds of links to elements of the image");
        svg.Should().StartWith("<?xml");
    }

    [TestCase("<script>alert(1)</script>")]
    [TestCase("<script xlink:href=\"https://example.com/x.js\"/>")]
    [TestCase("<rect onload=\"alert(1)\" onclick=\"alert(1)\" width=\"1\"/>")]
    [TestCase("<a href=\"javascript:alert(1)\"><rect width=\"1\"/></a>")]
    [TestCase("<use href=\"https://example.com/evil.svg#x\"/>")]
    [TestCase("<use xlink:href=\"data:image/svg+xml;base64,PHN2Zz48L3N2Zz4=#x\"/>")]
    [TestCase("<image href=\"https://example.com/track.png\"/>")]
    [TestCase("<foreignObject><iframe xmlns=\"http://www.w3.org/1999/xhtml\" src=\"javascript:alert(1)\"/></foreignObject>")]
    [TestCase("<animate attributeName=\"href\" to=\"javascript:alert(1)\"/>")]
    [TestCase("<set attributeName=\"onmouseover\" to=\"alert(1)\"/>")]
    [TestCase("<style>@import url(https://example.com/x.css);</style>")]
    [TestCase("<style>rect { background: url(https://example.com/track.png) }</style>")]
    [TestCase("<rect style=\"fill: url(https://example.com/x.svg#a)\" width=\"1\"/>")]
    [TestCase("<rect fill=\"url(javascript:alert(1))\" width=\"1\"/>")]
    [TestCase("<rect style=\"fill:u\\72l(https://example.com)\" width=\"1\"/>")]
    [TestCase("<html:script xmlns:html=\"http://www.w3.org/1999/xhtml\">alert(1)</html:script>")]
    [TestCase("<?xml-stylesheet href=\"https://example.com/x.css\"?><!-- comment --><rect width=\"1\"/>")]
    public void Scripts_And_Links_To_Other_Files_Are_Removed(string content)
    {
        var svg = Clean($"{Open}{content}</svg>").ToLowerInvariant();

        svg.Should().NotContain("script").And.NotContain("example.com").And.NotContain("alert")
            .And.NotContain("onload").And.NotContain("onclick").And.NotContain("foreignobject")
            .And.NotContain("iframe").And.NotContain("animate").And.NotContain("<set").And.NotContain("@import")
            .And.NotContain("data:image/svg").And.NotContain("comment").And.NotContain("xml-stylesheet");
    }

    [Test]
    public void An_Embedded_Png_Image_Is_Kept()
    {
        var svg = Clean($"""{Open}<image width="1" height="1" href="data:image/png;base64,iVBORw0KGgo="/></svg>""");

        svg.Should().Contain("xlink:href=\"data:image/png;base64,iVBORw0KGgo=\"");
    }

    [Test]
    public void Entities_Of_A_Doctype_Are_Not_Expanded()
    {
        const string Xxe = """
            <?xml version="1.0"?>
            <!DOCTYPE svg [<!ENTITY xxe SYSTEM "file:///c:/windows/win.ini"><!ENTITY big "lol">]>
            <svg xmlns="http://www.w3.org/2000/svg"><text>&xxe;&big;</text></svg>
            """;

        // the entity is unknown without the DTD: the file is no valid svg
        SvgSanitizer.TrySanitize(Encoding.UTF8.GetBytes(Xxe), out _).Should().BeFalse();
    }

    [Test]
    public void A_Doctype_Of_Illustrator_Is_Skipped()
    {
        const string Illustrator = """
            <?xml version="1.0" encoding="utf-8"?>
            <!DOCTYPE svg PUBLIC "-//W3C//DTD SVG 1.1//EN" "http://www.w3.org/Graphics/SVG/1.1/DTD/svg11.dtd">
            <svg version="1.1" xmlns="http://www.w3.org/2000/svg" x="0px" y="0px" viewBox="0 0 10 10" xml:space="preserve"><rect width="1" height="1"/></svg>
            """;

        var svg = Clean(Illustrator);

        svg.Should().NotContain("DOCTYPE").And.Contain("<rect width=\"1\" height=\"1\"");
    }

    [TestCase("not an image")]
    [TestCase("<html><body>no svg</body></html>")]
    [TestCase("<svg><rect/></svg>")]
    [TestCase("<svg xmlns=\"http://www.w3.org/2000/svg\"><rect>")]
    public void A_File_That_Is_No_Svg_Is_Refused(string content)
    {
        SvgSanitizer.TrySanitize(Encoding.UTF8.GetBytes(content), out _).Should().BeFalse();
    }

    [Test]
    public void The_Logo_Of_YAF_Is_Kept()
    {
        var path = Path.Combine(
            TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "YetAnotherForum.NET", "wwwroot", "images", "logos", "YAFLogo.svg");

        if (!File.Exists(path))
        {
            Assert.Ignore("The logo of YAF.NET was not found.");
        }

        var svg = Clean(File.ReadAllText(path));

        CountOf(svg, "<path").Should().Be(CountOf(File.ReadAllText(path), "<path"), "all paths of the logo stay");
    }

    private static string Clean(string svg)
    {
        SvgSanitizer.TrySanitize(Encoding.UTF8.GetBytes(svg.Trim()), out var clean).Should().BeTrue();

        return Encoding.UTF8.GetString(clean);
    }

    private static int CountOf(string text, string value)
    {
        var count = 0;

        for (var i = text.IndexOf(value, StringComparison.Ordinal); i >= 0; i = text.IndexOf(value, i + 1, StringComparison.Ordinal))
        {
            count++;
        }

        return count;
    }
}
