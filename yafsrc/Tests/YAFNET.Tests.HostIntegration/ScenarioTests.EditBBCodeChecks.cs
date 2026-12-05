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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Edit BB Code checks: the name is needed, an invalid search expression is refused, an extension the forum
/// needs keeps its name, an unknown extension is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Edit_BBCode_Checks()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var count = this.Scalar("select count(*) from yaf_BBCode");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditBBCode",
            "Add",
            new Dictionary<string, string> { ["Input.Name"] = " ", ["Input.SearchRegEx"] = "own", ["Input.ExecOrder"] = "1" });

        OkPage(response, body);
        body.Should().Contain("You must enter a name.");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditBBCode",
            "Add",
            new Dictionary<string, string> { ["Input.Name"] = "BADREGEX", ["Input.SearchRegEx"] = "([a", ["Input.ExecOrder"] = "1" });

        OkPage(response, body);
        body.Should().Contain("The Regular expression statement you have entered is invalid.");
        this.Scalar("select count(*) from yaf_BBCode").Should().Be(count, "nothing is saved");

        // the media extension keeps its name
        var media = this.Scalar("select BBCodeID from yaf_BBCode where BoardID = 1 and Name = 'MEDIA'");
        var description = this.Value($"select Description from yaf_BBCode where BBCodeID = {media}").ToString();

        try
        {
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditBBCode/{media}",
                "Add",
                new Dictionary<string, string> { ["Input.Name"] = "RENAMEDMEDIA", ["Input.Description"] = "A changed media" });

            OkPage(response, body);
            this.Value($"select Name from yaf_BBCode where BBCodeID = {media}").Should().Be("MEDIA");
            this.Value($"select Description from yaf_BBCode where BBCodeID = {media}").Should().Be("A changed media", Shorten(body));
        }
        finally
        {
            this.Scalar($"update yaf_BBCode set Description = '{description.Replace("'", "''")}' where BBCodeID = {media}; select 1");
        }

        // an unknown extension
        (response, _) = await HtmlForms.GetAsync(admin, "/Admin/EditBBCode/999999");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");
    }
}
