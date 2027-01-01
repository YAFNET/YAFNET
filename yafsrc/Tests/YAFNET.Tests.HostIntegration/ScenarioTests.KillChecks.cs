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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Edit User > Kill: the own account, the guest and an admin are not killed; a spammer is reported to
/// StopForumSpam (the service of the host), the addresses of the posts are banned and the account is suspended or
/// deleted, also if the report fails (the key is refused or the service can't be reached); the admin is told then.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Kills_Spammers_And_Reports_Them()
    {
        var otherAdminId = await this.RegisterAsync("KillAdmin");

        this.Scalar($"insert into yaf_UserGroup (UserID, GroupID) values ({otherAdminId}, {this.AdministratorsGroupId()}); select 1");

        var adminId = this.UserId(HostApplication.AdminName);
        var guestId = (int)this.Scalar("select min(UserID) from yaf_User where BoardID = 1 and (Flags & 4) = 4");

        async Task<(HttpResponseMessage Response, string Body)> KillAsync(int userId, Dictionary<string, string> values)
        {
            using var admin = await this.OpenEditUserAsync(userId);

            return await HtmlForms.SubmitAsync(admin, $"/Admin/EditUser/UsersKill?userId={userId}", "Kill", values);
        }

        // not killed
        foreach (var (userId, text) in new[]
                 {
                     (adminId, "delete yourself."), (guestId, "delete the Guest."), (otherAdminId, "delete the Admin.")
                 })
        {
            var (response, body) = await KillAsync(userId, new Dictionary<string, string> { ["Input.SuspendOrDelete"] = "delete" });

            OkPage(response, body);

            body.Should().Contain(text);
            this.Scalar($"select count(*) from yaf_User where UserID = {userId}").Should().Be(1);
        }

        using var host = await this.SignInAsync(HostApplication.AdminName);

        const string Reported = "select count(*) from yaf_EventLog where Description like '%Reported to StopForumSpam.com by%'";

        await this.HostSettingsAsync(host, new Dictionary<string, string> { ["Input.StopForumSpamApiKey"] = "test-key" });

        try
        {
            // reported, the address of the posts is banned, suspended
            var suspendedId = await this.RegisterAsync("SuspendedSpammer");

            await this.PostTopicAsync("SuspendedSpammer", "Spam to suspend", "Spam");

            // the second post has no address (e.g. of an import), the address of the other one is reported
            this.Scalar(
                $"""
                 update yaf_Message set IP = '192.0.2.66' where UserID = {suspendedId};
                 insert into yaf_Message (TopicID, Position, Indent, UserID, Posted, Message, IP, Flags, IsModeratorChanged)
                 select TopicID, 1, 1, UserID, Posted, 'No address', '', Flags, IsModeratorChanged from yaf_Message where UserID = {suspendedId};
                 select 1
                 """);

            var (response, body) = await KillAsync(
                suspendedId,
                new Dictionary<string, string>
                {
                    ["Input.BanIps"] = "true", ["Input.ReportUser"] = "true", ["Input.SuspendOrDelete"] = "suspend"
                });

            OkPage(response, body);

            this.Scalar(Reported).Should().Be(1, $"the spammer is reported: {Shorten(body)}");
            this.Scalar($"{Reported} and Description like '%IP:192.0.2.66/%'").Should().Be(1, "the address of the posts is reported");
            this.Scalar("select count(*) from yaf_BannedIP where Mask = '192.0.2.66'").Should().Be(1, "the address is banned");
            Convert.ToDateTime(this.Value($"select Suspended from yaf_User where UserID = {suspendedId}"))
                .Should().BeAfter(DateTime.UtcNow.AddYears(4), "the account is suspended");
            this.Scalar($"select count(*) from yaf_ModerationAction where UserID = {suspendedId}")
                .Should().Be(1, "the suspension is in the moderation log");

            // a refused key is logged, the account is deleted
            await this.HostSettingsAsync(host, new Dictionary<string, string> { ["Input.StopForumSpamApiKey"] = HostApplication.RefusedStopForumSpamKey });

            var deletedId = await this.RegisterAsync("DeletedSpammer");

            await this.PostTopicAsync("DeletedSpammer", "Spam to delete", "Spam");

            this.Scalar($"update yaf_Message set IP = '192.0.2.67' where UserID = {deletedId}; select 1");

            (response, body) = await KillAsync(
                deletedId,
                new Dictionary<string, string> { ["Input.ReportUser"] = "true", ["Input.SuspendOrDelete"] = "delete" });

            OkPage(response, body);

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Admin/Users");
            body.Should().Contain("User DeletedSpammer Killed!").And.Contain("User Reporting was not successful", "the admin is told that the key is refused");

            this.Scalar($"select count(*) from yaf_User where UserID = {deletedId}").Should().Be(0, "the account is deleted");
            this.Scalar(Reported).Should().Be(1, "the refused report is not counted");
            this.Scalar("select count(*) from yaf_EventLog where Description like '%invalid api key%'").Should().Be(1, "the refusal is logged");

            // the service can't be reached: the posts are deleted, so the account must not stay active
            await this.HostSettingsAsync(host, new Dictionary<string, string> { ["Input.StopForumSpamApiKey"] = HostApplication.BrokenStopForumSpamKey });

            var unreportedId = await this.RegisterAsync("UnreportedSpammer");

            // without posts the last address of the user is reported
            this.Scalar($"update yaf_User set IP = '192.0.2.68' where UserID = {unreportedId}; select 1");

            (response, body) = await KillAsync(
                unreportedId,
                new Dictionary<string, string> { ["Input.ReportUser"] = "true", ["Input.SuspendOrDelete"] = "delete" });

            OkPage(response, body);

            body.Should().Contain("User UnreportedSpammer Killed!").And.Contain("User Reporting was not successful");
            this.Scalar($"select count(*) from yaf_User where UserID = {unreportedId}").Should().Be(0, "the account is deleted");
            this.Scalar(Reported).Should().Be(1, "the failed report is not counted");
        }
        finally
        {
            await this.HostSettingsAsync(host, new Dictionary<string, string> { ["Input.StopForumSpamApiKey"] = string.Empty });

            this.Scalar("delete from yaf_EventLog where Description like '%invalid api key%' or Source like '%UnreportedSpammer%'; delete from yaf_BannedIP where Mask = '192.0.2.66'; select 1");
        }
    }
}
