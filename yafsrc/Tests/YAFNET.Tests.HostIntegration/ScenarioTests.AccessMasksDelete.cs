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
/// Admin > Access Masks: an unused mask is deleted, a used mask is kept (its button is disabled, the post is sent
/// directly), an unknown mask is refused, the new and edit buttons open the editor.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Deletes_Access_Masks()
    {
        this.Scalar("insert into yaf_AccessMask (BoardID, Name, Flags, SortOrder) values (1, 'Unused mask', 1, 50); select 1");

        var unused = this.Scalar("select AccessMaskID from yaf_AccessMask where Name = 'Unused mask'");
        var used = this.Scalar("select min(AccessMaskID) from yaf_ForumAccess");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/AccessMasks";

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "Delete",
            button: b => b.GetAttribute("formaction")?.Contains($"maskId={unused}") == true);

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_AccessMask where AccessMaskID = {unused}").Should().Be(0);

        async Task<HttpResponseMessage> PostAsync(string handler, long maskId)
        {
            using var content = new FormUrlEncodedContent(await AntiforgeryAsync(admin, Page));

            return await admin.PostAsync($"{Page}/{handler}?maskId={maskId}", content);
        }

        using (var inUse = await PostAsync("Delete", used))
        {
            inUse.StatusCode.Should().Be(HttpStatusCode.OK);
            (await inUse.Content.ReadAsStringAsync()).Should().Contain("You cannot delete this access mask because it is in use.");
        }

        this.Scalar($"select count(*) from yaf_AccessMask where AccessMaskID = {used}").Should().Be(1);

        using (var unknown = await PostAsync("Delete", 999999))
        {
            unknown.Headers.Location!.ToString().Should().Contain("/Info");
        }

        // the buttons of the editor
        using (var edit = await PostAsync("Edit", used))
        {
            edit.Headers.Location!.ToString().Should().ContainEquivalentOf($"/Admin/EditAccessMask").And.Contain(used.ToString());
        }

        using (var create = await PostAsync("New", 0))
        {
            create.Headers.Location!.ToString().Should().ContainEquivalentOf("/Admin/EditAccessMask");
        }
    }
}
