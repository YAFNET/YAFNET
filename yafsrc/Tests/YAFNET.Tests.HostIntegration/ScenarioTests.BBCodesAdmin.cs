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
/// Admin > BBCode Extensions: the selected extensions are exported as xml (nothing selected: a warning), a changed
/// extension of the forum is restored (an own extension has no default), an own extension is deleted, an extension the
/// forum needs is not deleted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Exports_Restores_And_Deletes_BBCode_Extensions()
    {
        const string Page = "/Admin/BBCodes";

        this.Scalar(
            """
            insert into yaf_BBCode (BoardID, Name, Description, SearchRegex, ReplaceRegex, ExecOrder) values (1, 'OWNCODE', 'An own code', 'own', 'own', 1);
            update yaf_BBCode set Description = 'A changed spoiler' where BoardID = 1 and Name = 'SPOILER';
            select 1
            """);

        var own = this.Scalar("select BBCodeID from yaf_BBCode where BoardID = 1 and Name = 'OWNCODE'");
        var spoiler = this.Scalar("select BBCodeID from yaf_BBCode where BoardID = 1 and Name = 'SPOILER'");
        var attach = this.Scalar("select BBCodeID from yaf_BBCode where BoardID = 1 and Name = 'ATTACH'");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // export: nothing selected, the first one
        var (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Export");

        body.Should().Contain("Nothing selected to export.");

        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Export", new Dictionary<string, string> { ["List[0].Selected"] = "true" });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/xml");
        body.Should().Contain("<YafBBCode>").And.Contain("<Name>");

        // the buttons of the list (the extensions can be on another page of the list)
        var form = await AntiforgeryAsync(admin, Page);

        async Task<string> PostAsync(string handler, long id)
        {
            using var post = await admin.PostAsync($"{Page}/1/{handler}?b={id}", new FormUrlEncodedContent(form));

            post.StatusCode.Should().Be(HttpStatusCode.OK, $"{handler} {id}");

            return await post.Content.ReadAsStringAsync();
        }

        // restored, no default
        (await PostAsync("Restore", spoiler)).Should().Contain("The BBCode extension SPOILER was restored to the version of the forum.");
        this.Value($"select Description from yaf_BBCode where BBCodeID = {spoiler}").Should().NotBe("A changed spoiler");

        (await PostAsync("Restore", own)).Should().Contain("The forum has no default version of this BBCode extension.");

        // deleted, needed by the forum
        (await PostAsync("Delete", attach)).Should().Contain("The BBCode extension ATTACH is needed by the forum and can");
        this.Scalar($"select count(*) from yaf_BBCode where BBCodeID = {attach}").Should().Be(1);

        await PostAsync("Delete", own);

        this.Scalar($"select count(*) from yaf_BBCode where BBCodeID = {own}").Should().Be(0, "the own extension is deleted");
    }
}
