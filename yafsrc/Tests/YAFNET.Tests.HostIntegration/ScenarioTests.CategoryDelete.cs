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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Forums: only a category without forums is deleted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Category_With_Forums_Is_Not_Deleted()
    {
        this.Scalar("insert into yaf_Category (BoardID, Name, SortOrder, Flags) values (1, 'Category to delete', 99, 1); select 1");

        var categoryId = this.Scalar("select CategoryID from yaf_Category where Name = 'Category to delete'");

        this.Scalar(
            $"insert into yaf_Forum (CategoryID, Name, SortOrder, NumTopics, NumPosts, Flags) values ({categoryId}, 'Forum of the category', 1, 0, 0, 0); select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task<string> DeleteAsync()
        {
            using var content = new FormUrlEncodedContent(await AntiforgeryAsync(admin, "/Admin/Forums"));
            using var response = await admin.PostAsync($"/Admin/Forums?handler=DeleteCategory&id={categoryId}", content);

            response.StatusCode.Should().Be(HttpStatusCode.Found);

            return (await HtmlForms.GetAsync(admin, "/Admin/Forums")).Body;
        }

        try
        {
            // e.g. the list is open in the browser while another admin adds the forum
            var body = await DeleteAsync();

            this.Scalar($"select count(*) from yaf_Category where CategoryID = {categoryId}").Should().Be(1, "the category has a forum");
            body.Should().Contain("You cannot delete this Category as it has at least one forum assigned to it.");
        }
        finally
        {
            this.Scalar($"delete from yaf_Forum where CategoryID = {categoryId}; select 1");
        }

        await DeleteAsync();
        this.Scalar($"select count(*) from yaf_Category where CategoryID = {categoryId}").Should().Be(0);
    }
}
