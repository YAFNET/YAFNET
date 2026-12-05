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
/// Admin > ReIndex: the recovery mode (the select is only shown for databases that have one) is not changed on
/// SQLite, the page says so; a recovery mode that is not in the list is refused; only the host admin can use the page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task ReIndex_Recovery_Mode_Is_Not_Supported_By_SQLite()
    {
        const string Page = "/Admin/ReIndex";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (_, page) = await HtmlForms.GetAsync(admin, Page);

        page.Should().NotContain("name=\"RecoveryMode\"", "SQLite has no recovery mode");

        var form = await AntiforgeryAsync(admin, Page);

        async Task<string> PostAsync(string mode)
        {
            using var post = await admin.PostAsync(
                $"{Page}?handler=RecoveryMode",
                new FormUrlEncodedContent(new Dictionary<string, string>(form) { ["RecoveryMode"] = mode }));

            post.StatusCode.Should().Be(System.Net.HttpStatusCode.OK, mode);

            return await post.Content.ReadAsStringAsync();
        }

        (await PostAsync("FULL")).Should().Contain("Not Supported by");
        (await PostAsync("NO_MODE")).Should().Contain("Something went wrong with this operation.");
    }

    [Test]
    [Description("The page works on the whole database: an admin of the board who is not the host admin is denied")]
    public async Task ReIndex_Is_Only_For_The_Host_Admin()
    {
        var boardAdminId = await this.RegisterAsync("BoardAdminReIndex");

        using var host = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            host,
            "/Admin/Users",
            "BulkAddRole",
            new Dictionary<string, string> { ["SelectedUsers"] = boardAdminId.ToString(), ["BulkRole"] = this.AdministratorsGroupId() });

        OkPage(response, body);

        using var boardAdmin = await this.SignInAsync("BoardAdminReIndex");

        (response, _) = await HtmlForms.GetAsync(boardAdmin, "/Admin/Admin");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/Admin", "the user is an admin of the board");

        (response, _) = await HtmlForms.GetAsync(boardAdmin, "/Admin/ReIndex");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "only the host admin can use the page");
    }
}
