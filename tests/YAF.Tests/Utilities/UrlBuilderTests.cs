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

namespace YAF.Tests.Utilities;

using YAF.Core.URLBuilder;
using YAF.Core.Utilities;
using YAF.Tests.TestInfrastructure;

/// <summary>
/// The addresses with url rewriting
/// </summary>
[TestFixture]
[NonParallelizable]
public class UrlBuilderTests
{
    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext();
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [TestCase("g=Topics&f=5&name=My-Forum", "Topics/5-My-Forum")]
    [TestCase("g=Topics&f=5&name=My-Forum&p=3", "Topics/5-My-Forum/page3")]
    [TestCase("g=Posts&t=7&name=A Topic", "Posts/t7-A-Topic")]
    [TestCase("g=Posts&t=7&name=Topic&p=2", "Posts/t7-Topic/page2")]
    [TestCase("g=Posts&m=8&name=Topic#post8", "Posts/m8-Topic#post8")]
    [TestCase("g=Posts&m=8&name=Topic-", "Posts/m8-Topic")]
    [TestCase("g=UserProfile&u=2&name=Bob", "UserProfile/2-Bob")]
    [TestCase("g=Board&c=3&name=Cat", "category/3-Cat")]
    [TestCase("g=Board", "")]
    [TestCase("g=Feed&feed=1", "Feed/1-posts")]
    [TestCase("g=Feed&feed=1&f=5&name=News", "Feed/1-f5-News")]
    [TestCase("g=Feed&feed=2&t=5&name=News", "Feed/2-t5-News")]
    [TestCase("g=Admin_EditUser&u=5&tab=1", "Admin/EditUser?u=5&amp;tab=1")]
    [TestCase("g=Moderate_Index", "Moderate/Index")]
    [TestCase("g=Profile_EditProfile", "Profile/EditProfile")]
    [TestCase("g=Account_Login", "Account/Login")]
    [TestCase("g=Search&search=x", "Search?search=x")]
    [TestCase("g=Unknown", "Unknown")]
    [Description("Each page has its address")]
    public void Advanced_Url_Test(string url, string expected)
    {
        new AdvancedUrlBuilder().BuildUrl(url).Should().Be($"/{expected}");
        new AdvancedUrlBuilder().BuildUrl(new object(), url).Should().Be($"/{expected}");
    }

    [Test]
    [Description("Without parameters it is the start page, a script with another name is not rewritten")]
    public void Advanced_Url_Without_Rewriting_Test()
    {
        new AdvancedUrlBuilder().BuildUrl(string.Empty).Should().Be("/default.aspx?");

        using var script = TestAppSettings.Set("YAF.ForceScriptName", "other.aspx");

        new AdvancedUrlBuilder().BuildUrl("g=Topics&f=5").Should().Be("/other.aspx?g=Topics&amp;f=5");
    }

    [Test]
    [Description("The parser of the parameters")]
    public void Parameter_Parser_Test()
    {
        var parser = new SimpleURLParameterParser("a=1&b&c=2,3#top");

        parser.Count.Should().Be(3);
        parser["a"].Should().Be("1");
        parser[1].Should().BeEmpty();
        parser["c"].Should().Be("2");
        parser.HasAnchor.Should().BeTrue();
        parser.Anchor.Should().Be("top");
        parser.CreateQueryString(["a"]).Should().Be("b=&c=2");
    }
}
