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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The sort order that is suggested for a new forum.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task New_Forum_Is_Sorted_Behind_The_Other_Forums()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // a category without forums (its row of the list has no forum)
        var category = this.Scalar(
            "insert into yaf_Category (BoardID, Name, SortOrder, Flags) select BoardID, 'Category without forums', 99, 1 from yaf_Category limit 1; select last_insert_rowid()");

        var forum = this.Scalar("select min(ForumID) from yaf_Forum");
        var sortOrder = this.Scalar($"select SortOrder from yaf_Forum where ForumID = {forum}");

        try
        {
            this.Scalar($"update yaf_Forum set SortOrder = 4000 where ForumID = {forum}; select 1");

            var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/EditForum/false");

            OkPage(response, body);

            var document = await new HtmlParser().ParseDocumentAsync(body);

            document.QuerySelector("input[name='Input.SortOrder']")!.GetAttribute("value")
                .Should().Be("4001", "the new forum is the last one");
        }
        finally
        {
            this.Scalar($"update yaf_Forum set SortOrder = {sortOrder} where ForumID = {forum}; delete from yaf_Category where CategoryID = {category}; select 1");
        }
    }
}
