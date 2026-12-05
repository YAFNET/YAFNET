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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Edit Category checks: an image is saved with the name of its file and selected again, the name of another
/// category is refused (also when a category is renamed), an unknown category is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Edit_Category_Checks()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (_, editor) = await HtmlForms.GetAsync(admin, "/Admin/EditCategory");
        var document = await new HtmlParser().ParseDocumentAsync(editor);

        var image = document.QuerySelectorAll("select[name='Input.CategoryImage'] option")
            .Select(o => o.GetAttribute("value"))
            .FirstOrDefault(v => !string.IsNullOrEmpty(v) && v.Contains('/'));

        image.Should().NotBeNull("the categories folder has images");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditCategory",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "Category with an image", ["Input.SortOrder"] = "20", ["Input.CategoryImage"] = image! });

        OkPage(response, body);

        var categoryId = this.Scalar("select CategoryID from yaf_Category where Name = 'Category with an image'");

        this.Value($"select CategoryImage from yaf_Category where CategoryID = {categoryId}")
            .Should().Be(image![(image.LastIndexOf('/') + 1)..], "only the name of the file is saved");

        // the image is selected again
        (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditCategory/{categoryId}");

        OkPage(response, body);

        document = await new HtmlParser().ParseDocumentAsync(body);
        document.QuerySelector("select[name='Input.CategoryImage'] option[selected]")!.GetAttribute("value").Should().Be(image);

        // the name of another category
        var existing = this.Value("select Name from yaf_Category where CategoryID = (select min(CategoryID) from yaf_Category)").ToString();

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditCategory",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = existing, ["Input.SortOrder"] = "21" });

        OkPage(response, body);
        body.Should().Contain("A Category with such a name already exists.");
        this.Scalar($"select count(*) from yaf_Category where Name = '{existing}'").Should().Be(1);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditCategory/{categoryId}",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = existing });

        OkPage(response, body);
        body.Should().Contain("A Category with such a name already exists.");
        body.Should().Contain("select2-image-select", "the page is shown again with the images");
        this.Value($"select Name from yaf_Category where CategoryID = {categoryId}").Should().Be("Category with an image");

        // the own name is kept
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditCategory/{categoryId}",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "Category with an image", ["Input.Active"] = "false" });

        OkPage(response, body);
        body.Should().NotContain("A Category with such a name already exists.");

        // an unknown category
        (response, _) = await HtmlForms.GetAsync(admin, "/Admin/EditCategory/999999");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");

        this.Scalar($"delete from yaf_Category where CategoryID = {categoryId}; select 1");
    }
}
