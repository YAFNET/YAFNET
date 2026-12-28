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

using System.Globalization;

using AngleSharp.Dom;
using AngleSharp.Html.Parser;

using Microsoft.Extensions.DependencyInjection;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;

/// <summary>
/// The most active users of the board index: the rank (the same for the same number of posts), the avatar, the number
/// of posts with the bar, and the own row of the member.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Board_Index_Shows_The_Most_Active_Users()
    {
        var first = await this.RegisterAsync("ActiveFirst");
        var second = await this.RegisterAsync("ActiveSecond");
        var alsoSecond = await this.RegisterAsync("ActiveAlsoSecond");
        var fourth = await this.RegisterAsync("ActiveFourth");

        var messageId = await this.PostTopicAsync("ActiveFirst", "Topic of the most active users", "The first post");
        var lastId = this.Scalar("select max(MessageID) from yaf_Message");

        // more posts than the users of the other tests: 1200 (with the topic), 600, 600 and 300
        this.CopyMessage(messageId, first, 1199);
        this.CopyMessage(messageId, second, 600);
        this.CopyMessage(messageId, alsoSecond, 600);
        this.CopyMessage(messageId, fourth, 300);

        this.ClearMostActiveUsers();

        try
        {
            using var member = await this.SignInAsync("ActiveSecond");
            using var guest = this.Host.CreateBrowser();

            var users = await MostActiveUsersAsync(member);

            users.Take(4).Select(u => u.GetAttribute("data-user-id")).Should()
                .Equal(new[] { first, second, alsoSecond, fourth }.Select(id => id.ToString()), "sorted by the posts, then by the user");
            users.Take(4).Select(u => u.QuerySelector(".most-active-rank")!.TextContent).Should()
                .Equal(["1", "2", "2", "4"], "the same number of posts is the same rank");
            users.Take(4).Select(u => u.QuerySelector(".most-active-count")!.TextContent).Should()
                .Equal(1200.ToString("N0", new CultureInfo("en-US")), "600", "600", "300");
            users.Take(4).Select(u => u.QuerySelector(".most-active-bar div")!.GetAttribute("style")).Should()
                .Equal("width: 100%", "width: 50%", "width: 50%", "width: 25%");

            users[0].QuerySelector("img.most-active-avatar")!.GetAttribute("src").Should().Contain($"{first}");
            users[0].QuerySelector("a")!.TextContent.Should().Contain("ActiveFirst");

            users.Where(u => u.ClassList.Contains("most-active-current")).Should().ContainSingle("only the own row is marked")
                .Which.GetAttribute("data-user-id").Should().Be($"{second}");

            (await MostActiveUsersAsync(guest)).Should().HaveCountGreaterThanOrEqualTo(4)
                .And.NotContain(u => u.ClassList.Contains("most-active-current"), "a guest has no row");
        }
        finally
        {
            this.Scalar($"delete from yaf_Message where MessageID > {lastId}; select 1");
            this.ClearMostActiveUsers();
        }
    }

    /// <summary>
    /// The rows of the most active users on the board index.
    /// </summary>
    private static async Task<List<IElement>> MostActiveUsersAsync(HttpClient browser)
    {
        var (response, body) = await HtmlForms.GetAsync(browser, "/");

        OkPage(response, body);

        var document = await new HtmlParser().ParseDocumentAsync(body);

        return [.. document.QuerySelectorAll(".most-active-users .most-active-user")];
    }

    /// <summary>
    /// Adds copies of the post as posts of the user.
    /// </summary>
    private void CopyMessage(int messageId, int userId, int count)
    {
        this.Scalar(
            $"""
             create temp table MessageCopy as
                 with recursive numbers(n) as (select 1 union all select n + 1 from numbers where n < {count})
                 select m.*, numbers.n as CopyNumber from yaf_Message m, numbers where m.MessageID = {messageId};
             update MessageCopy set UserID = {userId}, MessageID = CopyNumber + (select max(MessageID) from yaf_Message);
             alter table MessageCopy drop column CopyNumber;
             insert into yaf_Message select * from MessageCopy;
             drop table MessageCopy;
             select 1
             """);
    }

    /// <summary>
    /// Clears the cached most active users, the posts were added in the database.
    /// </summary>
    private void ClearMostActiveUsers()
    {
        this.Host.App.Services.GetRequiredService<IDataCache>().Remove(Constants.Cache.MostActiveUsers);
    }
}
