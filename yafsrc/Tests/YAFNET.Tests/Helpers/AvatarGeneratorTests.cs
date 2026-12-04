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

using System.Globalization;
using System.Linq;
using System.Threading;
using System.Xml.Linq;

using YAF.Core.Helpers;
using YAF.Types.Constants;

/// <summary>
/// The generated avatars of users without an own avatar.
/// </summary>
[TestFixture]
public class AvatarGeneratorTests
{
    [Test]
    [Description("Every style is a valid svg, the same seed gives the same picture")]
    public void Every_Style_Is_Valid_Svg_Test([Values] AvatarStyle style)
    {
        foreach (var seed in new[] { "abcdef12-0000-0000-0000-000000000000", "1", "2", string.Empty, null, "😀 & <x>" })
        {
            var svg = AvatarGenerator.CreateSvg(style, seed, "AS", "#abcdef", 200, 100);

            var root = XDocument.Parse(svg).Root!;
            root.Name.LocalName.Should().Be("svg");
            // the text fills the avatar size, the patterns are square (shown in squares and circles)
            root.Attribute("width")!.Value.Should().Be("200px");
            root.Attribute("height")!.Value.Should().Be(style == AvatarStyle.Text ? "100px" : "200px");

            AvatarGenerator.CreateSvg(style, seed, "AS", "#abcdef", 200, 100).Should().Be(svg, "the picture of a user never changes");

            // the colors are only #rrggbb, url(#...) or none (no NaN or culture formats in the numbers)
            svg.Should().NotContain("NaN").And.NotContain("−");
        }
    }

    [Test]
    [Description("The pattern styles give other users other pictures")]
    public void Different_Seeds_Give_Different_Pictures_Test(
        [Values(AvatarStyle.Identicon, AvatarStyle.Pixel, AvatarStyle.Marble, AvatarStyle.Bauhaus, AvatarStyle.Rings, AvatarStyle.Sunset, AvatarStyle.Face)] AvatarStyle style)
    {
        var pictures = Enumerable.Range(1, 30)
            .Select(id => AvatarGenerator.CreateSvg(style, id.ToString(), "AS", "#abcdef", 80, 80))
            .Distinct()
            .Count();

        pictures.Should().BeGreaterThan(25);
    }

    [Test]
    [Description("The numbers of the svg do not depend on the culture of the request (e.g. the minus sign of sv-SE)")]
    public void Culture_Independent_Test()
    {
        var culture = Thread.CurrentThread.CurrentCulture;

        try
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;

            var invariant = Enum.GetValues<AvatarStyle>()
                .Select(s => AvatarGenerator.CreateSvg(s, "seed", "AS", "#abcdef", 200, 100)).ToList();

            foreach (var name in new[] { "sv-SE", "de-DE", "ar-SA", "fa-IR" })
            {
                Thread.CurrentThread.CurrentCulture = new CultureInfo(name);

                Enum.GetValues<AvatarStyle>()
                    .Select(s => AvatarGenerator.CreateSvg(s, "seed", "AS", "#abcdef", 200, 100))
                    .Should().Equal(invariant, name);
            }
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = culture;
        }
    }

    [Test]
    [Description("The identicon is symmetric and has at least one cell")]
    public void Identicon_Is_Symmetric_Test()
    {
        for (var id = 1; id <= 50; id++)
        {
            var cells = XDocument.Parse(AvatarGenerator.CreateSvg(AvatarStyle.Identicon, id.ToString(), null, null, 80, 80))
                .Root!.Elements().Skip(1)
                .Select(e => ((int)e.Attribute("x")!, (int)e.Attribute("y")!))
                .ToHashSet();

            cells.Should().NotBeEmpty();
            cells.Where(c => !cells.Contains((80 - 12 - c.Item1, c.Item2))).Should()
                .BeEmpty("the right half mirrors the left half");
        }
    }

    [Test]
    [Description("The text style escapes the initials, an unknown style is the text style")]
    public void Text_Style_Test()
    {
        var svg = AvatarGenerator.CreateSvg(AvatarStyle.Text, "x", "T&", "#0c7333", 200, 100);

        svg.Should().Contain("T&amp;").And.Contain("#0c7333");
        XDocument.Parse(svg);

        AvatarGenerator.CreateSvg((AvatarStyle)99, "x", "T&", "#0c7333", 200, 100).Should().Be(svg);
    }
}
