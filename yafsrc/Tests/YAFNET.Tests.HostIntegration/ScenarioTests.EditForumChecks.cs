/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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
/// Admin > Edit Forum: the checks of the save (no category, the forum as its own parent, a sub forum as the parent),
/// the theme, the moderated post count and the image shown again, the change of the category and a forum that does
/// not exist.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Edit_Forum_Checks()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");

        async Task<long> CreateAsync(string name, long? parentId = null)
        {
            var values = new Dictionary<string, string> { ["Input.Name"] = name, ["Input.Description"] = $"The {name}" };

            if (parentId.HasValue)
            {
                values["Input.ParentID"] = parentId.Value.ToString();
            }

            var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

            OkPage(created, createdBody);

            return this.Scalar($"select ForumID from yaf_Forum where Name = '{name}'");
        }

        var parent = await CreateAsync("Edit checks parent");
        var child = await CreateAsync("Edit checks child", parent);

        var page = $"/Admin/EditForum/false/{parent}";

        Task<(HttpResponseMessage Response, string Body)> SaveAsync(Dictionary<string, string> values) =>
            HtmlForms.SubmitAsync(admin, page, "Save", values);

        var (response, body) = await SaveAsync(new Dictionary<string, string> { ["Input.CategoryID"] = "0" });

        OkPage(response, body);
        body.Should().Contain("You must select a category for the forum.");

        (response, body) = await SaveAsync(new Dictionary<string, string> { ["Input.ParentID"] = parent.ToString() });

        OkPage(response, body);
        body.Should().Contain("Forum cannot be parent of itself.");

        (response, body) = await SaveAsync(new Dictionary<string, string> { ["Input.ParentID"] = child.ToString() });

        OkPage(response, body);
        body.Should().Contain("The chosen forum cannot be a child forum as it");
        this.Value($"select ParentID from yaf_Forum where ForumID = {parent}").Should().BeOfType<DBNull>("nothing is saved");

        // no description
        (response, body) = await SaveAsync(new Dictionary<string, string> { ["Input.Description"] = "" });

        OkPage(response, body);
        this.Value($"select Description from yaf_Forum where ForumID = {parent}").Should().BeOfType<DBNull>("a description is not required");

        // the access mask of another board
        this.Scalar(
            """
            insert into yaf_Board (Name) values ('Edit checks board');
            insert into yaf_AccessMask (BoardID, Name, Flags, SortOrder) values ((select BoardID from yaf_Board where Name = 'Edit checks board'), 'Edit checks mask', 1023, 1);
            select 1
            """);

        var foreignMask = this.Scalar("select AccessMaskID from yaf_AccessMask where Name = 'Edit checks mask'");

        (response, body) = await SaveAsync(new Dictionary<string, string> { ["AccessList[0].AccessMaskID"] = foreignMask.ToString() });

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_ForumAccess where AccessMaskID = {foreignMask}").Should().Be(0, "the mask belongs to another board");

        this.Scalar("delete from yaf_AccessMask where Name = 'Edit checks mask'; delete from yaf_Board where Name = 'Edit checks board'; select 1");

        // a theme, a moderated post count and an image (only the name of the file)
        var (_, editor) = await HtmlForms.GetAsync(admin, page);
        var document = await new HtmlParser().ParseDocumentAsync(editor);
        var theme = document.QuerySelectorAll("select[name='Input.ThemeURL'] option")
            .Select(o => o.GetAttribute("value"))
            .First(v => !string.IsNullOrEmpty(v));

        (response, body) = await SaveAsync(
            new Dictionary<string, string>
            {
                ["Input.ThemeURL"] = theme,
                ["Input.Moderated"] = "true",
                ["Input.ModerateAllPosts"] = "false",
                ["Input.ModeratedPostCount"] = "5"
            });

        OkPage(response, body);
        this.Value($"select ThemeURL from yaf_Forum where ForumID = {parent}").Should().Be(theme, Shorten(body));
        this.Scalar($"select ModeratedPostCount from yaf_Forum where ForumID = {parent}").Should().Be(5);

        // an image of the forums folder saved with the name of the file only (like older versions)
        var image = document.QuerySelectorAll("select[name='Input.ImageURL'] option")
            .Select(o => o.GetAttribute("value"))
            .First(v => !string.IsNullOrEmpty(v));

        this.Scalar($"update yaf_Forum set ImageURL = '{image[(image.LastIndexOf('/') + 1)..]}' where ForumID = {parent}; select 1");

        (response, body) = await HtmlForms.GetAsync(admin, page);

        OkPage(response, body);

        document = await new HtmlParser().ParseDocumentAsync(body);
        document.QuerySelector("select[name='Input.ImageURL'] option[selected]")!.GetAttribute("value")
            .Should().Be(image, "the image of the forums folder is selected");
        document.QuerySelector("input[name='Input.ModeratedPostCount']")!.GetAttribute("value").Should().Be("5");

        // the category was changed: the page is shown again with the entered name
        var category = new Dictionary<string, string>(await AntiforgeryAsync(admin, page))
            {
                ["Input.Id"] = parent.ToString(),
                ["Input.Name"] = "Entered name",
                ["Input.CategoryID"] = this.Scalar("select min(CategoryID) from yaf_Category").ToString()
            };

        using (var changed = await admin.PostAsync(page, new FormUrlEncodedContent(category)))
        {
            changed.StatusCode.Should().Be(HttpStatusCode.OK);
            (await changed.Content.ReadAsStringAsync()).Should().Contain("value=\"Entered name\"", "the entered name is kept");
        }

        this.Value($"select Name from yaf_Forum where ForumID = {parent}").Should().Be("Edit checks parent", "nothing is saved");

        // a forum that does not exist
        (response, _) = await HtmlForms.GetAsync(admin, "/Admin/EditForum/false/987654");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");
    }
}
