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

namespace YAF.Tests.HostIntegration;

using AngleSharp.Dom;
using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The forum pages in the frame of a site (its own _SiteLayout.cshtml): the site only has the tags around the forum, the
/// head tag, the menu, the footer and the scripts of the forum come with the sections.
/// </summary>
[TestFixture]
[NonParallelizable]
public class SiteLayoutTests : ForumHostTests
{
    protected override string Area => "Forums";

    protected override bool HostViews => true;

    [OneTimeSetUp]
    public Task RegisterMember() => this.RegisterAsync("Member");

    [TestCase(null, "/Forums", "forum.min.css")]
    [TestCase(null, "/Forums/Search", "forum.min.css")]
    [TestCase("Member", "/Forums", "forum.min.css")]
    [TestCase("Member", "/Forums/PostMessage?t=1", "forum.min.css")]
    [TestCase(HostApplication.AdminName, "/Forums/Admin/Admin", "forum-admin.min.css")]
    public async Task Page_Is_In_The_Frame_Of_The_Site(string user, string url, string forumCss)
    {
        using var browser = user is null ? this.Host.CreateBrowser() : await this.SignInAsync(user);

        var (response, body) = await HtmlForms.GetAsync(browser, url);

        response.StatusCode.Should().Be(HttpStatusCode.OK, body[..Math.Min(body.Length, 1000)]);

        using var page = new HtmlParser().ParseDocument(body);

        // the frame of the site
        page.QuerySelectorAll("#site-header").Should().ContainSingle();
        page.QuerySelectorAll("#site-footer").Should().ContainSingle();
        page.Body!.ClassName.Should().Be("site");

        // the head tag of the forum, the css of the site is the last one
        page.Title.Should().Contain(HostApplication.ForumName);
        page.DocumentElement.GetAttribute("lang").Should().Be("en");

        var styles = page.Head!.QuerySelectorAll("link[rel=stylesheet]").Select(link => link.GetAttribute("href")).ToList();

        styles.Should().ContainSingle(href => href.Contains("/bootstrap-forum.min.css"))
            .And.ContainSingle(href => href.StartsWith($"/css/{forumCss}?v="));
        styles[^1].Should().Be("/site.css");
        page.Head.QuerySelectorAll("script[src*=themeSelector]").Should().ContainSingle();

        // the forum between the header and the footer of the site, without the board logo
        var forum = page.QuerySelectorAll(".yafnet").Should().ContainSingle().Subject;

        forum.ParentElement.Should().BeSameAs(page.Body);
        forum.QuerySelectorAll("#yaf-main").Should().ContainSingle();
        forum.QuerySelectorAll("nav.navbar").Should().NotBeEmpty();
        forum.QuerySelectorAll("footer.footer").Should().ContainSingle();
        page.QuerySelectorAll("img[src*=YAFLogo]").Should().BeEmpty();

        // what the scripts read
        forum.GetAttribute("data-live-updates").Should().Be("true");
        forum.GetAttribute("data-relative-time").Should().StartWith("{");
        forum.GetAttribute("data-lightbox-labels").Should().StartWith("{");

        // the scripts, each one once and after the footer of the site
        var scripts = page.QuerySelectorAll("script[src]").Select(script => script.GetAttribute("src")).ToList();

        scripts.Should().OnlyHaveUniqueItems().And.ContainSingle(src => src.StartsWith("/js/forumExtensions.min.js"));
        page.QuerySelector("script[src*=forumExtensions]")!.CompareDocumentPosition(page.QuerySelector("#site-footer")!)
            .Should().HaveFlag(DocumentPositions.Preceding);

        this.EventLogErrors().Should().BeEmpty();
    }

    [Test]
    public async Task Styles_And_Scripts_Of_A_Page_Are_In_The_Sections()
    {
        using var browser = await this.SignInAsync("Member");

        var (_, body) = await HtmlForms.GetAsync(browser, "/Forums/PostMessage?t=1");

        using var page = new HtmlParser().ParseDocument(body);

        page.Head!.QuerySelectorAll("link[href*=sceditor]").Should().ContainSingle();
        page.QuerySelectorAll("#site-footer ~ script[src*=sceditor]").Should().NotBeEmpty();
    }
}
