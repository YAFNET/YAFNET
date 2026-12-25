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

namespace YAF.Tests.UITests.Tests;

using System.Threading.Tasks;

using Microsoft.Playwright;

using YAF.Tests.UITests.Infrastructure;

/// <summary>
/// The atom feeds of the forum: the latest posts, the posts of a topic and the topics of a forum.
/// </summary>
[TestFixture]
public class FeedTests : ForumTestBase
{
    [Test]
    [Description("With the atom links the feeds are atom xml (an invalid feed is the latest posts), the posts feed without a topic is the info page")]
    public async Task Atom_Feeds_Test()
    {
        await this.LoginAsAdminAsync();
        await this.SetAtomLinkAsync(true);

        try
        {
            await this.LoginAsUserAsync(TestConfig.TestUserName);
            await this.GotoAsync(string.Empty);

            foreach (var url in new[] { "Feed?feed=0", "Feed?feed=1&t=1", "Feed?feed=2&f=1", "Feed?feed=notafeed" })
            {
                var response = await this.Page.APIRequest.GetAsync($"{TestConfig.BaseUrl}{url}");

                response.Headers["content-type"].Should().StartWith("application/atom+xml", url);
                (await response.TextAsync()).Should().Contain("<feed", url);
            }

            await this.GotoAsync("Feed?feed=1");
            this.Page.Url.Should().Contain("Info");

            // the atom links of a forum and of a topic (the address of the feed is rewritten)
            await this.GotoAsync("Topics/1-Test-Forum");
            await this.AssertFeedLinkAsync("the forum", "-f1");

            var topic = await this.Page.Locator("a[href*='/Posts/t']").First.GetAttributeAsync("href");
            await this.GotoAsync(topic.TrimStart('/'));
            await this.AssertFeedLinkAsync("the topic", "-t");
        }
        finally
        {
            await this.LoginAsAdminAsync();
            await this.SetAtomLinkAsync(false);
        }

        // turned off
        await this.GotoAsync("Feed?feed=0");
        this.Page.Url.Should().Contain("Info");
    }

    [Test]
    [Description("The posts feed and the print view show no topic of a forum without access, whatever other post or forum is in the address")]
    public async Task Posts_Feed_Of_Private_Forum_Test()
    {
        var name = $"Closed feed {System.DateTime.UtcNow:HHmmssfff}";
        const string Secret = "The secret text of the closed feed.";

        await this.LoginAsAdminAsync();
        await this.SetAtomLinkAsync(true);

        try
        {
            await this.GotoAsync("Admin/EditForum");
            await this.Control("Name").FillAsync(name);
            await this.Control("Description").FillAsync("A closed forum of the feed test");
            await this.Control("CategoryList").SelectOptionAsync(new SelectOptionValue { Label = "Test Category" });
            await this.Control("SortOrder").FillAsync("1");

            foreach (var role in new[] { "Registered Users", "Guests" })
            {
                await this.Page.GetByLabel(role, new PageGetByLabelOptions { Exact = true }).SelectOptionAsync(
                    new SelectOptionValue { Label = "No Access" },
                    new LocatorSelectOptionOptions { Force = true });
            }

            await this.ClickAndWaitAsync(this.Control("Save"));

            await this.GotoAsync($"PostTopic?f={ForumId(name)}");
            await this.Control("TopicSubjectTextBox").FillAsync(name);
            await this.Control("YafTextEditor").FillAsync(Secret);
            await this.ClickAndWaitAsync(this.Control("PostReply"));

            var topic = Scalar("select TopicID from yaf_Topic where Topic = @name", name);

            (await this.GetTextAsync($"Feed?feed=1&t={topic}")).Should().Contain(Secret, "the admin can read the forum");

            await this.LoginAsUserAsync(TestConfig.TestUserName);

            (await this.GetTextAsync("Feed?feed=1&t=1&m=1")).Should().Contain("<entry", "the topic of the post can be read");

            foreach (var url in new[]
                     {
                         $"Feed?feed=1&t={topic}", $"Feed?feed=1&t={topic}&f=1", $"Feed?feed=1&t={topic}&m=1", $"PrintTopic?t={topic}",
                         $"PrintTopic?t={topic}&m=1"
                     })
            {
                (await this.GetTextAsync(url)).Should().NotContain(Secret, url);
            }

            // a topic in a disabled category is not found: the access is the access to the forum of the address
            ExecuteSql("insert into yaf_Category (BoardID, Name, SortOrder, Flags) values (1, @name, 99, 0)", name);
            ExecuteSql(
                "update yaf_Forum set CategoryID = (select CategoryID from yaf_Category where Name = @name) where Name = @name",
                name);

            foreach (var url in new[] { $"Feed?feed=1&t={topic}&f=1", $"PrintTopic?t={topic}&f=1" })
            {
                (await this.GetTextAsync(url)).Should().NotContain(Secret, url);
            }
        }
        finally
        {
            await this.LoginAsAdminAsync();
            await this.SetAtomLinkAsync(false);
        }
    }

    /// <summary>
    /// The content of an address for the current user.
    /// </summary>
    private async Task<string> GetTextAsync(string url)
    {
        var response = await this.Page.APIRequest.GetAsync($"{TestConfig.BaseUrl}{url}");

        return await response.TextAsync();
    }

    /// <summary>
    /// The atom link of the page opens an atom feed.
    /// </summary>
    private async Task AssertFeedLinkAsync(string page, string feedOf)
    {
        var href = await this.Page.Locator($"a[href*='Feed'][href*='{feedOf}']").First.GetAttributeAsync("href");
        href.Should().NotBeNull($"{page} has an atom link of {page}");

        var response = await this.Page.APIRequest.GetAsync(new System.Uri(new System.Uri(TestConfig.BaseUrl), href).ToString());

        response.Headers["content-type"].Should().StartWith("application/atom+xml", $"the link {href} of {page}");
        (await response.TextAsync()).Should().Contain("<entry", $"the link {href} of {page}");
    }

    private async Task SetAtomLinkAsync(bool enabled)
    {
        await this.GotoAsync("Admin/HostSettings");
        await this.Control("ShowAtomLink").EvaluateAsync("(e, v) => e.checked = v", enabled);
        await this.ClickAndWaitAsync(this.Control("Save"));
    }
}
