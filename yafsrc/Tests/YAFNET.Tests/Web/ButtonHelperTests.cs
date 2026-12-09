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

namespace YAF.Tests.Web;

using System.IO;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

using NSubstitute;

using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;
using YAF.Web.TagHelpers;

/// <summary>
/// The button tag helper: the css classes of the styles and sizes, the popover and dismiss attributes, the texts
/// with a parameter (of a page or the current page), the title that is not localized.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ButtonHelperTests
{
    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext();

        this.board.Localization.Add("TOPICS", "PAGES_COUNT", "{0} pages");
        this.board.Localization.Add("DEFAULT", "NEW_COUNT", "{0} new");
    }

    [TearDown]
    public void TearDown()
    {
        this.board.Dispose();
    }

    [TestCase(ButtonStyle.OutlineInfo, ButtonSize.Large, "btn btn-outline-info btn-lg")]
    [TestCase(ButtonStyle.Light, ButtonSize.Small, "btn btn-light btn-sm")]
    [TestCase(ButtonStyle.Dark, ButtonSize.Normal, "btn btn-dark")]
    public void The_Style_And_Size_Give_The_Css_Classes(ButtonStyle style, ButtonSize size, string expected)
    {
        var (output, _) = this.Render(new ButtonHelper(this.Locator(), Substitute.For<IHtmlHelper>()) { ButtonStyle = style, ButtonSize = size });

        output.Attributes["class"].Value.ToString().Should().Be(expected);
        output.Attributes["type"].Value.ToString().Should().Be("button");
    }

    [Test]
    public void Popover_Dismiss_Texts_With_A_Parameter_And_The_Title()
    {
        var (output, content) = this.Render(
            new ButtonHelper(this.Locator(), Substitute.For<IHtmlHelper>())
            {
                BsContent = "Say \"hello\"",
                BsDismiss = "modal",
                TextLocalizedPage = "TOPICS",
                TextLocalizedTag = "PAGES_COUNT",
                TextParam0 = "3",
                TitleNonLocalized = "Plain title"
            });

        output.Attributes["data-bs-content"].Value.ToString().Should().Be("Say 'hello'", "the quotes don't end the attribute");
        output.Attributes["tabindex"].Value.ToString().Should().Be("0");
        output.Attributes["data-bs-dismiss"].Value.ToString().Should().Be("modal");
        output.Attributes["title"].Value.ToString().Should().Be("Plain title");
        content.Should().Contain("3 pages");

        (_, content) = this.Render(
            new ButtonHelper(this.Locator(), Substitute.For<IHtmlHelper>()) { TextLocalizedTag = "NEW_COUNT", TextParam0 = "5" });

        content.Should().Contain("5 new", "the text of the current page");
    }

    [Test]
    public void The_Title_With_A_Parameter_Is_The_Text_Of_The_Given_Page()
    {
        // the tag exists on two pages (the forum finds the first one when it is missing on the current page)
        this.board.Localization.Add("HELP_BBCODES", "EMAIL_TITLE", "E-mail address");
        this.board.Localization.Add("POSTS", "EMAIL_TITLE", "Send {0} an Email");
        this.board.Localization.Add("DEFAULT", "PAGES_TITLE", "{0} pages");

        var (output, _) = this.Render(
            new ButtonHelper(this.Locator(), Substitute.For<IHtmlHelper>())
            {
                TitleLocalizedPage = "POSTS", TitleLocalizedTag = "EMAIL_TITLE", TitleParam0 = "Bob"
            });

        output.Attributes["title"].Value.ToString().Should().Be("Send Bob an Email");

        (output, _) = this.Render(
            new ButtonHelper(this.Locator(), Substitute.For<IHtmlHelper>()) { TitleLocalizedTag = "PAGES_TITLE", TitleParam0 = "4" });

        output.Attributes["title"].Value.ToString().Should().Be("4 pages", "the text of the current page");
    }

    private IServiceLocator Locator() => this.board.Resolve<IServiceLocator>();

    private (TagHelperOutput Output, string Content) Render(ButtonHelper helper)
    {
        var context = new TagHelperContext(new TagHelperAttributeList(), new Dictionary<object, object>(), "button1");
        var output = new TagHelperOutput(
            "button",
            [],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        helper.Process(context, output);

        using var writer = new StringWriter();

        output.Content.WriteTo(writer, HtmlEncoder.Default);

        return (output, writer.ToString());
    }
}
