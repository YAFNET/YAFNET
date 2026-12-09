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
namespace YAF.Tests.HostIntegration;

using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Test Data (only in debug builds) on a forum of its own (it creates boards): a board with its users,
/// a sticky topic with a poll and a reply, a forum below a forum, posts in a topic, the lists of a category and a
/// forum, a category of the other board (the access mask of that board), unknown private message users; a member
/// has no access.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TestDataTests : ForumHostTests
{
    private const string Page = "/Admin/TestData";

    /// <summary>
    /// A quote in the script of the notification.
    /// </summary>
    private const string Quote = "\\" + "u0027";

    [Test]
    public async Task Host_Admin_Creates_Test_Data()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.GetAsync(admin, Page);

        if (response.StatusCode != HttpStatusCode.OK || response.RequestMessage!.RequestUri!.AbsolutePath != Page)
        {
            Assert.Ignore("the test data page is only there in debug builds");
        }

        var categoryId = this.Scalar("select min(CategoryID) from yaf_Category");
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        async Task<string> CreateAsync(Dictionary<string, string> values)
        {
            var (created, createdBody) = await HtmlForms.SubmitAsync(admin, Page, "CreateTestData", values);

            created.StatusCode.Should().Be(HttpStatusCode.OK, createdBody);

            return createdBody;
        }

        // a board with a user, a sticky topic with a poll and a reply
        body = await CreateAsync(
            new Dictionary<string, string>
            {
                ["Input.BoardNumber"] = "1",
                ["Input.BoardsUsersNumber"] = "1",
                ["Input.TopicsCategory"] = categoryId.ToString(),
                ["Input.TopicsForum"] = forumId.ToString(),
                ["Input.TopicsNumber"] = "1",
                ["Input.TopicsMessagesNumber"] = "1",
                ["Input.TopicsPriorityList"] = "1",
                ["Input.PollCreate"] = "true"
            });

        body.Should().Contain("1 Boards, 1 Users in each Board").And.Contain("1 Topics");

        var boardId = this.Scalar("select max(BoardID) from yaf_Board where Name like 'brd-%'");

        boardId.Should().BeGreaterThan(1, "the board is created");
        this.Scalar($"select count(*) from yaf_User where BoardID = {boardId} and Name like 'usr-%'").Should().Be(1);

        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic like 'topic-%'");

        this.Scalar($"select Priority from yaf_Topic where TopicID = {topicId}").Should().Be(1, "the topic is sticky");
        this.Scalar($"select count(*) from yaf_Topic where TopicID = {topicId} and PollID is not null").Should().Be(1, "the topic has a poll");
        this.Scalar($"select count(*) from yaf_Choice c join yaf_Topic t on t.PollID = c.PollID where t.TopicID = {topicId}").Should().Be(3);
        this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId}").Should().Be(2, "the topic has a reply");

        // the lists of the category and the forum (the select sends the form)
        var (_, page) = await HtmlForms.GetAsync(admin, Page);

        var form = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = System.Text.RegularExpressions.Regex
                .Match(page, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value
        };

        form["Input.ForumsCategory"] = categoryId.ToString();
        form["Input.PostsCategory"] = categoryId.ToString();
        form["Input.PostsForum"] = forumId.ToString();

        using (var lists = await admin.PostAsync(Page, new FormUrlEncodedContent(form)))
        {
            lists.StatusCode.Should().Be(HttpStatusCode.OK);

            (await lists.Content.ReadAsStringAsync()).Should().Contain($"value=\"{topicId}\"", "the topics of the forum are listed");
        }

        // a forum below the forum, posts in the topic, private messages from an unknown user
        body = await CreateAsync(
            new Dictionary<string, string>
            {
                ["Input.ForumsCategory"] = categoryId.ToString(),
                ["Input.ForumsParent"] = forumId.ToString(),
                ["Input.ForumsNumber"] = "1",
                ["Input.PostsCategory"] = categoryId.ToString(),
                ["Input.PostsForum"] = forumId.ToString(),
                ["Input.PostsTopic"] = topicId.ToString(),
                ["Input.PostsNumber"] = "2",
                ["Input.PMessagesNumber"] = "1",
                ["Input.From"] = "Nobody at all"
            });

        body.Should().Contain("1 Forums").And.Contain("2 Messages").And.Contain($"0 Private Messages, You should enter valid {Quote}from{Quote} user name.");

        this.Scalar($"select count(*) from yaf_Forum where ParentID = {forumId} and Name like 'frm-%'").Should().Be(1, "the forum is below the forum");
        this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId}").Should().Be(4);

        body = await CreateAsync(new Dictionary<string, string> { ["Input.PMessagesNumber"] = "1", ["Input.To"] = "Nobody at all" });

        body.Should().Contain($"0 Private Messages, You should enter valid {Quote}to{Quote} user name.");

        // private messages marked read (the update quotes its column names, PostgreSQL did not find unquoted ones)
        await CreateAsync(
            new Dictionary<string, string>
            {
                ["Input.PMessagesNumber"] = "2",
                ["Input.From"] = HostApplication.AdminName,
                ["Input.To"] = HostApplication.AdminName,
                ["Input.MarkRead"] = "true"
            });

        this.Scalar("select count(*) from yaf_PrivateMessage where (Flags & 1) = 0").Should().Be(0, "the messages are marked read");
        this.Scalar("select count(*) from yaf_PrivateMessage").Should().BeGreaterThanOrEqualTo(2);

        // a category of the other board: its forum gets the access mask of that board
        await CreateAsync(
            new Dictionary<string, string>
            {
                ["Input.CategoriesNumber"] = "1",
                ["Input.CategoriesBoardsList"] = boardId.ToString(),
                ["Input.CategoriesForumsNumber"] = "1"
            });

        this.Scalar(
                $"""
                 select count(*) from yaf_ForumAccess fa
                 join yaf_Forum f on f.ForumID = fa.ForumID join yaf_Category c on c.CategoryID = f.CategoryID
                 join yaf_AccessMask m on m.AccessMaskID = fa.AccessMaskID
                 where c.BoardID = {boardId} and c.Name like 'cat-%' and m.BoardID <> {boardId}
                 """)
            .Should().Be(0, "the masks of the other board are used");
        this.Scalar($"select count(*) from yaf_Forum f join yaf_Category c on c.CategoryID = f.CategoryID where c.BoardID = {boardId} and c.Name like 'cat-%'")
            .Should().Be(1);

        // a member
        await this.RegisterAsync("TestDataMember");

        using var member = await this.SignInAsync("TestDataMember");

        (response, _) = await HtmlForms.GetAsync(member, Page);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotBe(Page, "a member has no access");
    }
}
