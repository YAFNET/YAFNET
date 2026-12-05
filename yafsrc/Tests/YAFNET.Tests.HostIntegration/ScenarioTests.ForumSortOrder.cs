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
/// Admin > Forums: the order of the categories and of the forums that the script sends after a drag and drop is
/// saved; a list with an unknown, a missing or the same id twice, or of an unknown type is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Sorts_Categories_And_Forums_By_Drag_And_Drop()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        this.Scalar("insert into yaf_Category (BoardID, Name, SortOrder, Flags) values (1, 'Sorted category', 99, 0); select 1");

        foreach (var name in new[] { "Sorted forum A", "Sorted forum B" })
        {
            var (created, createdBody) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditForum/true/{firstForum}",
                "Save",
                new Dictionary<string, string> { ["Input.Name"] = name, ["Input.Description"] = name });

            OkPage(created, createdBody);
        }

        var (_, page) = await HtmlForms.GetAsync(admin, "/Admin/Forums");

        async Task<HttpStatusCode> SaveAsync(string type, IEnumerable<long> ids)
        {
            using var response = await PostJsonAsync(admin, page, "/Admin/Forums/1/SaveOrder", new { Type = type, Ids = ids.ToList() });

            return response.StatusCode;
        }

        // the categories in the reverse order
        var categories = this.Value("select group_concat(CategoryID) from (select CategoryID from yaf_Category where BoardID = 1 order by SortOrder, CategoryID)")
            .ToString()!.Split(',').Select(long.Parse).ToList();

        categories.Should().HaveCountGreaterThan(1);

        var reversed = Enumerable.Reverse(categories).ToList();

        (await SaveAsync("categories", reversed)).Should().Be(HttpStatusCode.OK);

        for (var i = 0; i < reversed.Count; i++)
        {
            this.Scalar($"select SortOrder from yaf_Category where CategoryID = {reversed[i]}").Should().Be(i, "the order is saved");
        }

        // the forums
        var forumA = this.Scalar("select ForumID from yaf_Forum where Name = 'Sorted forum A'");
        var forumB = this.Scalar("select ForumID from yaf_Forum where Name = 'Sorted forum B'");

        (await SaveAsync("forums", [forumB, forumA])).Should().Be(HttpStatusCode.OK);

        this.Scalar($"select SortOrder from yaf_Forum where ForumID = {forumB}").Should().Be(0);
        this.Scalar($"select SortOrder from yaf_Forum where ForumID = {forumA}").Should().Be(1);

        // refused
        (await SaveAsync("categories", categories.Skip(1))).Should().Be(HttpStatusCode.BadRequest, "a category is missing");
        (await SaveAsync("categories", [.. categories, 99999])).Should().Be(HttpStatusCode.BadRequest, "an unknown category");
        (await SaveAsync("forums", [forumA, forumA])).Should().Be(HttpStatusCode.BadRequest, "the same forum twice");
        (await SaveAsync("forums", [forumA, 99999])).Should().Be(HttpStatusCode.BadRequest, "an unknown forum");
        (await SaveAsync("topics", [forumA])).Should().Be(HttpStatusCode.BadRequest, "an unknown type");
        (await SaveAsync("forums", [])).Should().Be(HttpStatusCode.BadRequest, "nothing");

        this.Scalar($"select SortOrder from yaf_Forum where ForumID = {forumA}").Should().Be(1, "nothing is changed");
    }
}
