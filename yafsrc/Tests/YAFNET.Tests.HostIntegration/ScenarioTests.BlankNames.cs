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
/// A name of spaces: the browser accepts it for a required field and the forum gets no value. The admin pages show a warning
/// and save nothing. An empty list of the file extensions is the default list, like the other empty settings.
/// </summary>
public partial class ScenarioTests
{
    [TestCase("/Admin/EditAccessMask/0", "You must enter a name for the Access Mask.")]
    [TestCase("/Admin/EditAccessMask/1", "You must enter a name for the Access Mask.")]
    [TestCase("/Admin/EditCategory/0", "Must enter a value for the category name field.")]
    [TestCase("/Admin/EditCategory/1?c=1", "Must enter a value for the category name field.")]
    [TestCase("/Admin/EditGroup/0", "You need to enter a Role name.")]
    [TestCase("/Admin/EditGroup/1", "You need to enter a Role name.")]
    [TestCase("/Admin/EditForum/False", "You must enter a name for the forum.")]
    [TestCase("/Admin/EditForum/False/1", "You must enter a name for the forum.")]
    [TestCase("/Admin/EditBoard/0", "You must enter a name for the board.")]
    [TestCase("/Admin/EditBoard/1", "You must enter a name for the board.")]
    [TestCase("/Admin/Settings", "You must enter a name for the board.")]
    public async Task Name_Of_Spaces_Is_Refused(string page, string warning)
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Names =
            "select (select count(*) from yaf_AccessMask where trim(coalesce(Name, '')) = '') + (select count(*) from yaf_Category where trim(coalesce(Name, '')) = '') + (select count(*) from yaf_Group where trim(coalesce(Name, '')) = '') + (select count(*) from yaf_Forum where trim(coalesce(Name, '')) = '') + (select count(*) from yaf_Board where trim(coalesce(Name, '')) = '')";

        var values = new Dictionary<string, string> { ["Input.Name"] = " " };

        if (page.StartsWith("/Admin/EditForum", StringComparison.Ordinal))
        {
            values["Input.CategoryID"] = "1";
        }

        var (response, body) = await HtmlForms.SubmitAsync(admin, page, "Save", values);

        TestContext.Out.WriteLine($"{page}: {(int)response.StatusCode} {HtmlForms.PageMessages(body)}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        HtmlForms.PageMessages(body).Should().Contain(warning);
        this.Scalar(Names).Should().Be(0);
    }

    [Test]
    public async Task Empty_File_Extensions_Are_The_Default()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Extensions = "bmp,doc,gif,jpg,jpeg,webp,mov,mp3,mpg,png,rar,tif,txt,xls,xml,zip";

        try
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowedFileExtensions"] = string.Empty });

            var (_, page) = await HtmlForms.GetAsync(admin, "/Admin/HostSettings");

            var field = System.Text.RegularExpressions.Regex.Match(page, "<input[^>]*name=\"Input.AllowedFileExtensions\"[^>]*>").Value;

            field.Should().Contain($"value=\"{Extensions}\"", "an empty setting is the default");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowedFileExtensions"] = Extensions });
        }
    }
}
