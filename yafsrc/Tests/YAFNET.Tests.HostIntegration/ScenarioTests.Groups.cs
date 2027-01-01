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

using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Groups with roles of the identity database that have no group: a role becomes a group (the edit page of
/// the new group opens), a role is deleted, a group is deleted; the administrators group can't be deleted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Links_And_Deletes_Roles_And_Groups()
    {
        this.Scalar(
            """
            insert into yaf_AspNetRoles (Id, Name) values ('linked-role-id', 'LinkedRole');
            insert into yaf_AspNetRoles (Id, Name) values ('removed-role-id', 'RemovedRole');
            select 1
            """);

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/Groups";

        bool ButtonOf(AngleSharp.Dom.IElement button, string parameter) =>
            button.GetAttribute("formaction")?.Contains(parameter, StringComparison.OrdinalIgnoreCase) == true;

        var (response, body) = await HtmlForms.GetAsync(admin, Page);

        OkPage(response, body);

        body.Should().Contain("LinkedRole", "the role without a group is listed").And.Contain("RemovedRole");

        // a role becomes a group
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Add", button: b => ButtonOf(b, "role=LinkedRole"));

        OkPage(response, body);

        var groupId = this.Scalar("select GroupID from yaf_Group where Name = 'LinkedRole'");

        groupId.Should().BeGreaterThan(0, $"the group is created: {Shorten(body)}");
        response.RequestMessage!.RequestUri!.ToString().Should().Contain("EditGroup", "the new group is edited");

        // a double click adds it only once
        using (var twice = await admin.PostAsync(
                   $"{Page}/Add?role=LinkedRole",
                   new FormUrlEncodedContent(await AntiforgeryAsync(admin, Page))))
        {
            twice.StatusCode.Should().Be(HttpStatusCode.Redirect);
            twice.Headers.Location!.OriginalString.Should().ContainEquivalentOf($"EditGroup/{groupId}");
        }

        this.Scalar("select count(*) from yaf_Group where Name = 'LinkedRole'").Should().Be(1);

        // a role is deleted
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "DeleteNet", button: b => ButtonOf(b, "role=RemovedRole"));

        OkPage(response, body);

        this.Scalar("select count(*) from yaf_AspNetRoles where Name = 'RemovedRole'").Should().Be(0, $"the role is deleted: {Shorten(body)}");

        // a group is deleted, the administrators group stays (a direct post)
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Delete", button: b => ButtonOf(b, $"id={groupId}"));

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Group where GroupID = {groupId}").Should().Be(0, $"the group is deleted: {Shorten(body)}");

        var adminGroup = this.Scalar("select GroupID from yaf_Group where Name = 'Administrators' and BoardID = 1");

        using (var direct = await admin.PostAsync(
                   $"{Page}/Delete?id={adminGroup}",
                   new FormUrlEncodedContent(await AntiforgeryAsync(admin, Page))))
        {
            direct.EnsureSuccessStatusCode();
        }

        this.Scalar($"select count(*) from yaf_Group where GroupID = {adminGroup}").Should().Be(1, "the administrators group can't be deleted");
    }
}
