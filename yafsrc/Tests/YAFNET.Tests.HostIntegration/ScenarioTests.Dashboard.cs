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
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The dashboard: an address of the active users is banned (once), the not approved users older than a number of
/// days are deleted; an admin without the access to the users and the banned addresses can do neither.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Dashboard_Bans_Addresses_And_Deletes_Old_Unapproved_Users()
    {
        var oldId = await this.RegisterAsync("OldUnapproved");
        var newId = await this.RegisterAsync("NewUnapproved");
        var boardAdminId = await this.RegisterAsync("BoardAdmin");

        this.Scalar(
            $"""
             update yaf_User set Flags = Flags & ~2 where UserID in ({oldId}, {newId});
             update yaf_User set Joined = '2020-01-01 10:00:00' where UserID = {oldId};
             update yaf_AspNetUsers set CreateDate = '2020-01-01 10:00:00' where UserName = 'OldUnapproved';
             insert into yaf_UserGroup (UserID, GroupID) values ({boardAdminId}, {this.AdministratorsGroupId()});
             select 1
             """);

        const string Page = "/Admin/Admin";
        const string Banned = "select count(*) from yaf_BannedIP where Mask = '192.0.2.77'";

        async Task<HttpResponseMessage> PostAsync(HttpClient browser, string handler)
        {
            var form = await AntiforgeryAsync(browser, Page);

            form["Input.DaysOld"] = "14";

            return await browser.PostAsync($"{Page}/1/1/{handler}", new FormUrlEncodedContent(form));
        }

        // an admin without the access to the users and the banned addresses
        using (var boardAdmin = await this.SignInAsync("BoardAdmin"))
        {
            using (var ban = await PostAsync(boardAdmin, "BanIp?mask=192.0.2.77"))
            {
                ban.StatusCode.Should().Be(HttpStatusCode.Found);
                ban.Headers.Location!.OriginalString.Should().Contain("Info", "host admin permissions are required");
            }

            using (var deleteAll = await PostAsync(boardAdmin, "DeleteAll"))
            {
                deleteAll.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            // the other actions on the not approved users
            var mails = this.Mails.Sent.Count;

            using (var resend = await PostAsync(boardAdmin, $"ResendEmail?id={newId}"))
            {
                resend.StatusCode.Should().Be(HttpStatusCode.Found);
                resend.Headers.Location!.OriginalString.Should().Contain("Info", "host admin permissions are required");
            }

            foreach (var handler in new[] { $"Delete?id={newId}", $"Approve?id={newId}", "ApproveAll" })
            {
                using var refused = await PostAsync(boardAdmin, handler);

                refused.StatusCode.Should().Be(HttpStatusCode.OK, handler);
            }

            this.Scalar(Banned).Should().Be(0);
            this.Scalar($"select count(*) from yaf_User where UserID = {oldId}").Should().Be(1, "the admin can not delete users");
            this.Scalar($"select count(*) from yaf_User where UserID = {newId} and Flags & 2 = 0").Should().Be(1, "nor approve them");
            this.Mails.Sent.Count.Should().Be(mails, "no mail is sent again");
        }

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the address is banned once
        for (var i = 0; i < 2; i++)
        {
            using var ban = await PostAsync(admin, "BanIp?mask=192.0.2.77");

            ban.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        this.Scalar(Banned).Should().Be(1, "the address is banned once");

        // the mail again for a member that is not (or no longer) waiting
        using (var resend = await PostAsync(admin, "ResendEmail?id=999999"))
        {
            resend.StatusCode.Should().Be(HttpStatusCode.Found);
            resend.Headers.Location!.OriginalString.Should().Contain("Info");
        }

        // the pager of the lists
        using (var pager = await PostAsync(admin, string.Empty))
        {
            pager.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        // the not approved users older than 14 days
        using (var deleteAll = await PostAsync(admin, "DeleteAll"))
        {
            deleteAll.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        this.Scalar($"select count(*) from yaf_User where UserID = {oldId}").Should().Be(0, "the old account is deleted");
        this.Scalar($"select count(*) from yaf_User where UserID = {newId}").Should().Be(1, "the new account stays");

        this.Scalar("delete from yaf_BannedIP where Mask = '192.0.2.77'; select 1");
    }

    [Test]
    [Description("The dialog of a banned visitor shows the ban, and the chosen number of unapproved users is used")]
    public async Task Dashboard_Edits_A_Ban_And_Shows_The_Chosen_Number_Of_Users()
    {
        const string Address = "192.0.2.78";

        foreach (var name in new[] { "ManyWaiting1", "ManyWaiting2", "ManyWaiting3", "ManyWaiting4", "ManyWaiting5", "ManyWaiting6" })
        {
            await this.RegisterAsync(name);
        }

        this.Scalar("update yaf_User set Flags = Flags & ~2 where Name like 'ManyWaiting%'; select 1");

        using var visitor = this.Host.CreateBrowser(IPAddress.Parse(Address));
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // a guest is an active user from the second request on
        await visitor.GetAsync("/");
        await visitor.GetAsync("/");

        try
        {
            this.Scalar($"insert into yaf_BannedIP (BoardID, Mask, Since, Reason, UserID) values (1, '{Address}', '2026-01-01', 'Test ban', 1); select 1");

            var (_, body) = await HtmlForms.SubmitAsync(admin, "/Admin/Admin", string.Empty, new Dictionary<string, string> { ["Size"] = "50", ["Input.UnverifiedPageSize"] = "5" });

            Regex.Matches(body, "fw-semibold\">\\s*ManyWaiting\\d").Should().HaveCount(5);

            // other visitors can be banned too
            var id = this.Value($"select ID from yaf_BannedIP where Mask = '{Address}'");
            var dialog = Regex.Matches(body, "data-url=\"([^\"]*BannedIps[^\"]*)\"").Select(match => match.Groups[1].Value.Replace("&amp;", "&"))
                .Single(address => Regex.IsMatch(address, $"[?&]id={id}(&|$)"));

            (await admin.GetStringAsync(dialog)).Should().Contain(Address).And.Contain("Test ban");

            (_, body) = await HtmlForms.SubmitAsync(admin, "/Admin/Admin", string.Empty, new Dictionary<string, string> { ["Input.UnverifiedPageSize"] = "20" });

            Regex.Matches(body, "fw-semibold\">\\s*ManyWaiting\\d").Should().HaveCount(6);
        }
        finally
        {
            this.Scalar($"delete from yaf_BannedIP where Mask = '{Address}'; update yaf_User set Flags = Flags | 2 where Name like 'ManyWaiting%'; select 1");
        }
    }
}
