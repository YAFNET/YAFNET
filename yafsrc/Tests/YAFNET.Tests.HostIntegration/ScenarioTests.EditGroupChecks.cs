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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Edit Group: a new group gets its role, a renamed group renames the role, the access mask of a forum is
/// saved with the form; the name of another group and the admin flag of the last admin group are refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Edits_A_Group_With_Checks()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task<string> SaveAsync(object groupId, Dictionary<string, string> values)
        {
            var (response, body) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditGroup/{groupId}", "Save", values);

            OkPage(response, body);

            return body;
        }

        // a new group with its role
        // (the access mask is not one of the board, the default one is used)
        await SaveAsync(0, new Dictionary<string, string> { ["Input.Name"] = "Checked testers", ["Input.NewAccessMaskID"] = "999999" });

        var groupId = this.Scalar("select GroupID from yaf_Group where Name = 'Checked testers'");

        groupId.Should().BeGreaterThan(0, "the group is created");
        this.Scalar($"select count(*) from yaf_ForumAccess where GroupID = {groupId}").Should().BeGreaterThan(0);
        this.Scalar($"select count(*) from yaf_ForumAccess where GroupID = {groupId} and AccessMaskID = 999999").Should().Be(0);
        this.Scalar("select count(*) from yaf_AspNetRoles where Name = 'Checked testers'").Should().Be(1, "the role is created");

        // the name of another group
        (await SaveAsync(groupId, new Dictionary<string, string> { ["Input.Name"] = "Administrators" }))
            .Should().Contain("A group with such a name already exists.");

        // renamed, the access mask of the first forum changed
        var (_, page) = await HtmlForms.GetAsync(admin, $"/Admin/EditGroup/{groupId}");

        var forumId = Regex.Match(page, @"name=""AccessMasks\[0\]\.ForumID"" value=""(?<id>\d+)""").Groups["id"].Value;

        forumId.Should().NotBeEmpty("the forums are listed");

        var current = this.Scalar($"select AccessMaskID from yaf_ForumAccess where GroupID = {groupId} and ForumID = {forumId}");
        var other = this.Scalar($"select min(AccessMaskID) from yaf_AccessMask where BoardID = 1 and AccessMaskID <> {current}");

        await SaveAsync(
            groupId,
            new Dictionary<string, string> { ["Input.Name"] = "Renamed testers", ["AccessMasks[0].AccessMaskID"] = other.ToString() });

        this.Scalar($"select count(*) from yaf_Group where GroupID = {groupId} and Name = 'Renamed testers'").Should().Be(1);
        this.Scalar("select count(*) from yaf_AspNetRoles where Name = 'Renamed testers'").Should().Be(1, "the role is renamed");
        this.Scalar("select count(*) from yaf_AspNetRoles where Name = 'Checked testers'").Should().Be(0);
        this.Scalar($"select AccessMaskID from yaf_ForumAccess where GroupID = {groupId} and ForumID = {forumId}")
            .Should().Be(other, "the access mask is saved");

        // the last admin group keeps its flag
        var adminGroup = this.AdministratorsGroupId();

        (await SaveAsync(adminGroup, new Dictionary<string, string> { ["Input.IsAdminX"] = "false" }))
            .Should().Contain("without it the board has no admins");

        this.Scalar($"select Flags & 1 from yaf_Group where GroupID = {adminGroup}").Should().Be(1, "the flag is kept");
    }
}
