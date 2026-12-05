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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Edit User > Groups: the last group is kept, a group is added and removed with the mails to the user, a
/// member can't open the page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Changes_The_Groups_Of_A_User()
    {
        var userId = await this.RegisterAsync("GroupChanger");

        using var admin = await this.OpenEditUserAsync(userId);

        var page = $"/Admin/EditUser/UsersGroups?userId={userId}";

        var (response, body) = await HtmlForms.GetAsync(admin, page);

        OkPage(response, body);

        // the index of each group in the form
        var groups = Regex.Matches(body, @"name=""UserGroups\[(?<i>\d+)\]\.GroupID""[^>]*value=""(?<g>\d+)""|value=""(?<g>\d+)""[^>]*name=""UserGroups\[(?<i>\d+)\]\.GroupID""")
            .ToDictionary(m => m.Groups["g"].Value, m => m.Groups["i"].Value);

        groups.Should().NotBeEmpty(Shorten(body));

        var adminGroup = this.AdministratorsGroupId();
        var registered = this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Registered Users'").ToString();
        var email = this.Value($"select Email from yaf_User where UserID = {userId}").ToString();

        string InGroups() => this.Value($"select group_concat(GroupID) from (select GroupID from yaf_UserGroup where UserID = {userId} order by GroupID)")?.ToString();

        var before = InGroups();

        Task<(HttpResponseMessage Response, string Body)> SaveAsync(params string[] selected)
        {
            var values = groups.ToDictionary(g => $"UserGroups[{g.Value}].Selected", g => selected.Contains(g.Key) ? "true" : "false");

            values["Input.SendEmail"] = "true";

            return HtmlForms.SubmitAsync(admin, page, "Save", values);
        }

        // no group: the last group is kept
        (response, body) = await SaveAsync();

        OkPage(response, body);
        body.Should().Contain("A user keeps at least one role, the last role is not removed.");
        InGroups().Should().Be(before);

        // a group is added, the user gets a mail
        var mails = this.Mails.Sent.Count;

        await this.OpenEditUserAsync(userId, admin);

        (response, body) = await SaveAsync(registered, adminGroup);

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_UserGroup where UserID = {userId} and GroupID = {adminGroup}").Should().Be(1, Shorten(body));
        this.Mails.Sent.Skip(mails).Should().Contain(m => m.To.Mailboxes.Any(a => a.Address == email), "the user is told about the new group");

        // the group is removed, the user gets a mail
        mails = this.Mails.Sent.Count;

        await this.OpenEditUserAsync(userId, admin);

        (response, body) = await SaveAsync(registered);

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_UserGroup where UserID = {userId} and GroupID = {adminGroup}").Should().Be(0, Shorten(body));
        this.Mails.Sent.Skip(mails).Should().Contain(m => m.To.Mailboxes.Any(a => a.Address == email), "the user is told about the removed group");

        // a member can't open the page
        using var member = await this.SignInAsync("GroupChanger");

        (response, _) = await HtmlForms.GetAsync(member, page);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");
    }
}
