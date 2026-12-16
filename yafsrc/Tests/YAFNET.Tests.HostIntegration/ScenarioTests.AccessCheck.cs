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

using System.Collections.Generic;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The access check (Admin > Users and Roles > Access Check): the forums and permissions of a member or a role with
/// the access masks that give them, a locked forum, a suspended member, an unknown name and a member without access
/// to the page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Checks_The_Access_Of_A_Member_And_A_Role()
    {
        const string Page = "/Admin/AccessCheck";

        var userId = await this.RegisterAsync("AccessChecked");
        var messageId = await this.PostTopicAsync("AccessChecked", "A topic to find a forum", "Text");
        var forumId = this.Scalar($"select t.ForumID from yaf_Topic t join yaf_Message m on m.TopicID = t.TopicID where m.MessageID = {messageId}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.GetAsync(admin, Page);

        OkPage(response, body);
        body.Should().Contain("Access Check").And.NotContain("id=\"AccessMatrix\"");

        // the member by name
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "CheckUser", new Dictionary<string, string> { ["UserName"] = "AccessChecked" });

        OkPage(response, body);
        response.RequestMessage!.RequestUri!.Query.Should().Contain($"u={userId}");
        body.Should().Contain("id=\"AccessMatrix\"").And.Contain("access-role").And.Contain("id=\"AccessReadable\"");
        body.Should().Contain($"data-forum-id=\"{forumId}\"");
        body.Should().NotContain("id=\"AccessAdmin\"", "the member has no administrator role");

        // why: the masks of the roles in the forum
        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?u={userId}&f={forumId}");

        OkPage(response, body);
        body.Should().Contain("id=\"ForumDetail\"").And.Contain("data-permission=\"ReadAccess\"").And.Contain("access-source");

        // a locked forum, a suspended member
        this.Scalar(
            $"""
             update yaf_Forum set Flags = Flags | 1 where ForumID = {forumId};
             update yaf_User set Suspended = '{DateTime.UtcNow.AddDays(3):yyyy-MM-dd HH:mm:ss}Z' where UserID = {userId};
             select 1
             """);

        try
        {
            (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?u={userId}&f={forumId}");

            OkPage(response, body);
            body.Should().Contain("id=\"AccessLocked\"").And.Contain("id=\"AccessSuspended\"");
        }
        finally
        {
            this.Scalar(
                $"""
                 update yaf_Forum set Flags = Flags & ~1 where ForumID = {forumId};
                 update yaf_User set Suspended = null where UserID = {userId};
                 select 1
                 """);
        }

        // the admin has the administrator role
        var adminId = this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");

        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?u={adminId}");

        OkPage(response, body);
        body.Should().Contain("id=\"AccessAdmin\"");

        // a role
        var guests = this.Scalar("select GroupID from yaf_Group where BoardID = 1 and (Flags & 2) = 2");

        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "CheckGroup", new Dictionary<string, string> { ["GroupId"] = guests.ToString() });

        OkPage(response, body);
        response.RequestMessage!.RequestUri!.Query.Should().Contain($"g={guests}");
        body.Should().Contain("id=\"AccessMatrix\"").And.Contain("Only this role");

        // a role without a mask in the forum
        this.Scalar("insert into yaf_Group (BoardID, Name, Flags, SortOrder, UsrSigChars, UsrAlbums, UsrAlbumImages) values (1, 'Role without forums', 0, 91, 0, 0, 0); select 1");

        var empty = this.Scalar("select GroupID from yaf_Group where Name = 'Role without forums'");

        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?g={empty}&f={forumId}");

        OkPage(response, body);
        body.Should().Contain("id=\"AccessNoSources\"").And.Contain("Can read 0 of");

        // an unknown name, an unknown user id
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "CheckUser", new Dictionary<string, string> { ["UserName"] = "Nobody at all" });

        OkPage(response, body);
        body.Should().Contain("There is no member with this name.");

        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?u=987654");

        OkPage(response, body);
        body.Should().Contain("There is no member with this name.");

        // the edit pages link to the check
        (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditUser/{userId}");

        OkPage(response, body);
        body.Should().Contain("id=\"AccessCheckLink\"").And.Contain($"AccessCheck?u={userId}");

        // a member can't open the page
        using var member = await this.SignInAsync("AccessChecked");

        (response, _) = await HtmlForms.GetAsync(member, $"{Page}?u={userId}");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWithEquivalentOf(Page, "only admins check the access");
    }
}
