/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using System.Collections.Generic;
using System.Net;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// States of the pages that are rare in a forum: the reset of the password of a protected or disabled account, a link
/// for another address, signatures that are turned off, a quoted HTML post, a banned bot, a forum name that is used in
/// another category, notifications without their data.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    [Description("The link of the mail is not enough to sign in: the code of the two factor authentication is asked, a disabled account stays signed out")]
    public async Task Reset_Password_Does_Not_Sign_In_Protected_Or_Disabled_Accounts()
    {
        const string NewOne = "Reset-Password-9876";

        async Task<(string Path, string User)> ResetAsync(string name, string change)
        {
            await this.RegisterAsync(name);

            var address = $"{name.ToLowerInvariant()}@example.com";

            using var guest = this.Host.CreateBrowser();

            var (response, body) = await HtmlForms.SubmitAsync(
                guest,
                "/Account/ForgotPassword",
                values: new Dictionary<string, string> { ["Input.UserName"] = name });

            OkPage(response, body);

            var mail = this.Mails.Sent.Last(m => m.To.Mailboxes.Any(a => a.Address == address));
            var match = Regex.Match(
                mail.HtmlBody ?? mail.TextBody,
                """https?://[^\s"'<>]*/Account/ResetPassword\?code=[^\s"'<>]+""",
                RegexOptions.IgnoreCase);

            match.Success.Should().BeTrue("the mail has the link");

            this.Scalar($"update yaf_AspNetUsers set {change} where UserName = '{name}'; select 1");

            (response, body) = await HtmlForms.SubmitAsync(
                guest,
                new Uri(WebUtility.HtmlDecode(match.Value)).PathAndQuery,
                values: new Dictionary<string, string>
                {
                    ["Input.Email"] = address, ["Input.Password"] = NewOne, ["Input.ConfirmPassword"] = NewOne
                });

            OkPage(response, body);

            return (response.RequestMessage!.RequestUri!.AbsolutePath, await this.WhoAmIAsync(guest));
        }

        var (path, user) = await ResetAsync("ResetGuarded", "TwoFactorEnabled = 1, MobilePIN = 'A-key-of-the-reset-user'");

        path.Should().StartWithEquivalentOf("/Account/Authorize");
        user.Should().BeNull("the code is needed too");

        (path, user) = await ResetAsync("ResetDisabled", "IsApproved = 0");

        path.Should().StartWithEquivalentOf("/Account/Login");
        user.Should().BeNull("the account is disabled");
    }

    [Test]
    [Description("The link of an email change is only valid for the address it was sent for")]
    public async Task Email_Change_Link_Is_Only_Valid_For_Its_Address()
    {
        await this.RegisterAsync("AddressSwapper");

        using var member = await this.SignInAsync("AddressSwapper");

        var (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/EditSettings",
            values: new Dictionary<string, string>
            {
                ["Email"] = "swapper.new@example.com", ["CurrentPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        var link = this.VerificationLink("swapper.new@example.com");

        this.Scalar("update yaf_CheckEmail set Email = 'swapper.other@example.com' where Email = 'swapper.new@example.com'; select 1");

        (response, body) = await HtmlForms.GetAsync(member, link);

        OkPage(response, body);

        body.Should().Contain("alert-danger", "the token is for the other address");
        this.Value("select Email from yaf_AspNetUsers where UserName = 'AddressSwapper'").Should().Be("addressswapper@example.com");

        this.Scalar("delete from yaf_CheckEmail where Email = 'swapper.other@example.com'; select 1");
    }

    [Test]
    [Description("With the signatures turned off only the moderators and admins can edit theirs")]
    public async Task Signature_Page_Is_Denied_When_Signatures_Are_Off()
    {
        await this.RegisterAsync("SignatureOff");

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var member = await this.SignInAsync("SignatureOff");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowSignatures"] = "false" });

        try
        {
            var (response, _) = await HtmlForms.GetAsync(member, "/Profile/EditSignature");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/Info");

            (response, _) = await HtmlForms.GetAsync(admin, "/Profile/EditSignature");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/Profile/EditSignature");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowSignatures"] = "true" });
        }
    }

    [Test]
    [Description("A post of an old version with HTML is quoted as BB code; the reply of a new member has the limits of the new members")]
    public async Task Html_Post_Is_Quoted_And_The_Reply_Of_A_New_Member_Is_Limited()
    {
        await this.RegisterAsync("HtmlQuoter");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var messageId = await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Html quote topic");
        var topicId = this.TopicOf((int)messageId);

        // IsHtml, IsApproved
        this.Scalar($"update yaf_Message set Message = '<strong>bold words</strong> of a post', Flags = 17 where MessageID = {messageId}; select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var member = await this.SignInAsync("HtmlQuoter");

        var (response, body) = await HtmlForms.GetAsync(member, $"/PostMessage?t={topicId}&f={forumId}&q={messageId}");

        OkPage(response, body);
        body.Should().Contain("[b]bold words[/b] of a post").And.NotContain("&lt;strong&gt;bold words");

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string> { ["Input.NewMemberPosts"] = "5", ["Input.NewMemberNoLinks"] = "true" });

        try
        {
            (response, body) = await HtmlForms.SubmitAsync(
                member,
                $"/PostMessage?t={topicId}&f={forumId}",
                "PostReply",
                new Dictionary<string, string> { ["Input.Editor"] = "Visit www.example.com now" });

            OkPage(response, body);

            body.Should().Contain("you can not post links or images from other sites yet");
            this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId}").Should().Be(1, "the reply is refused");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.NewMemberPosts"] = "0", ["Input.NewMemberNoLinks"] = "false" });
        }
    }

    [Test]
    [Description("A bot that is detected at the registration is banned with its name and address when the forum bans bots")]
    public async Task Detected_Bot_Is_Banned()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        this.Scalar("insert into yaf_BannedEmail (BoardID, Mask, Since, Reason) values (1, '.*@banned-bots\\.example', '2026-12-01 10:00:00', 'Banned bots'); select 1");

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = "2", ["Input.BanBotIpOnDetection"] = "true" });

        try
        {
            using var guest = this.Host.CreateBrowser(IPAddress.Parse("198.51.100.77"));

            var (response, body) = await HtmlForms.SubmitAsync(
                guest,
                "/Account/Register",
                values: new Dictionary<string, string>
                {
                    ["Input.UserName"] = "BannedBot",
                    ["Input.Email"] = "bannedbot@banned-bots.example",
                    ["Input.Password"] = HostApplication.Password,
                    ["Input.ConfirmPassword"] = HostApplication.Password
                });

            response.Should().NotBeNull();

            this.Scalar("select count(*) from yaf_User where Name = 'BannedBot'").Should().Be(0, Shorten(body));
            this.Scalar("select count(*) from yaf_BannedIP where Mask = '198.51.100.77'").Should().Be(1, "the address is banned");
            this.Scalar("select count(*) from yaf_BannedName where Mask like '%BannedBot%'").Should().Be(1, "the name is banned");
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = "0", ["Input.BanBotIpOnDetection"] = "false" });

            this.Scalar(
                """
                delete from yaf_BannedEmail where Mask like '%banned-bots%';
                delete from yaf_BannedIP where Mask = '198.51.100.77';
                delete from yaf_BannedName where Mask like '%BannedBot%';
                select 1
                """);
        }
    }

    [Test]
    [Description("A new forum can't have the name of a forum in another category, unless the forum allows it")]
    public async Task Forum_Name_Of_Another_Category()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        this.Scalar("insert into yaf_Category (BoardID, Name, SortOrder, Flags) values (1, 'Same name category', 90, 1); select 1");

        var categoryId = this.Scalar("select CategoryID from yaf_Category where Name = 'Same name category'");
        var name = this.Value("select Name from yaf_Forum where ForumID = (select min(ForumID) from yaf_Forum)").ToString();

        async Task<string> CreateAsync()
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/EditForum/false",
                "Save",
                new Dictionary<string, string>
                {
                    ["Input.Name"] = name, ["Input.Description"] = "Same name", ["Input.CategoryID"] = categoryId.ToString()
                });

            OkPage(response, body);

            return body;
        }

        var forums = $"select count(*) from yaf_Forum where CategoryID = {categoryId}";

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowForumsWithSameName"] = "false" });

        try
        {
            (await CreateAsync()).Should().Contain("A forum with such a name already exists.");
            this.Scalar(forums).Should().Be(0);

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowForumsWithSameName"] = "true" });

            var body = await CreateAsync();

            this.Scalar(forums).Should().Be(1, Shorten(body));
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AllowForumsWithSameName"] = "false" });

            this.Scalar(
                $"""
                 delete from yaf_ForumAccess where ForumID in (select ForumID from yaf_Forum where CategoryID = {categoryId});
                 delete from yaf_Forum where CategoryID = {categoryId};
                 delete from yaf_Category where CategoryID = {categoryId};
                 select 1
                 """);
        }
    }

    [Test]
    [Description("Notifications without their data (a deleted moderation action, no user, no post) are left out, new friends are shown")]
    public async Task Notifications_Without_Data_Are_Left_Out()
    {
        var userId = await this.RegisterAsync("RowsNotified");
        var friendId = await this.RegisterAsync("RowsFriend");

        this.Scalar(
            $"""
             insert into yaf_Activity (UserID, Created, Flags, FromUserID, Notification) values ({userId}, '2026-12-01 10:00:00Z', 131072, {friendId}, 1);
             insert into yaf_Activity (UserID, Created, Flags, Notification) values ({userId}, '2026-12-01 10:00:00Z', 512, 1);
             insert into yaf_Activity (UserID, Created, Flags, FromUserID, Notification) values ({userId}, '2026-12-01 10:00:00Z', 512, {friendId}, 1);
             insert into yaf_Activity (UserID, Created, Flags, FromUserID, Notification) values ({userId}, '2026-12-01 10:00:00Z', 32768, {friendId}, 0);
             select 1
             """);

        using var member = await this.SignInAsync("RowsNotified");

        var (response, body) = await HtmlForms.GetAsync(
            member,
            "/Notification?handler=LoadMoreNotifications&pageIndex=0&size=20&wasMentioned=true&becomeFriends=true&unlockedAchievement=true");

        OkPage(response, body);

        Regex.Count(body, "<li").Should().Be(1, "only the new friend is shown");
        body.Should().Contain("RowsFriend").And.Contain("fa-user-group").And.NotContain("BUDDYAPPROVED", "the text is translated");
    }
}
