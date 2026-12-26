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

using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A moderator warns the author of a post, the warning points suspend the author.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderator_Warns_The_Author_And_The_Points_Suspend_The_Author()
    {
        await this.RegisterAsync("WarnedAuthor");

        var messageId = await this.PostTopicAsync("WarnedAuthor", "A rude topic", "A rude text");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
        var userId = this.Scalar("select UserID from yaf_User where Name = 'WarnedAuthor'");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the menu of the post offers the page
        var (response, body) = await HtmlForms.GetAsync(admin, $"/topic/{topicId}/rude");

        OkPage(response, body);
        body.Should().Contain($"/WarnUser/{messageId}");

        (response, body) = await HtmlForms.GetAsync(admin, $"/WarnUser/{messageId}");

        OkPage(response, body);
        body.Should().Contain("The member has no warnings.");

        // a warning below the limit (10 points by default)
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/WarnUser/{messageId}",
            "Warn",
            new Dictionary<string, string> { ["Input.Reason"] = "Be polite", ["Input.Points"] = "4" });

        OkPage(response, body);
        body.Should().Contain("The member was warned.").And.Contain("Warning for this post: Be polite (4 points)");

        this.Scalar($"select count(*) from yaf_PrivateMessage where ToUserID = {userId}").Should().Be(1, "the member gets a private message");
        this.Scalar($"select count(*) from yaf_User where UserID = {userId} and Suspended is null").Should().Be(1);

        // the author sees the warning of the post
        using (var author = await this.SignInAsync("WarnedAuthor"))
        {
            (response, body) = await HtmlForms.GetAsync(author, $"/topic/{topicId}/rude");

            OkPage(response, body);
            body.Should().Contain("You received a warning for this post: Be polite").And.NotContain($"/WarnUser/{messageId}");
        }

        // the warning that reaches the limit suspends the author
        BoardContext.Current.BoardSettings.LogUserSuspendedUnsuspended = true;

        try
        {
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/WarnUser/{messageId}",
                "Warn",
                new Dictionary<string, string> { ["Input.Reason"] = "Again", ["Input.Points"] = "6", ["Input.SendMessage"] = "false" });
        }
        finally
        {
            BoardContext.Current.BoardSettings.LogUserSuspendedUnsuspended = false;
        }

        OkPage(response, body);

        this.Host.App.Services.FlushEventLog(TimeSpan.FromSeconds(10));
        this.Scalar("select count(*) from yaf_EventLog where Description like '%WarnedAuthor%was suspended until%'").Should().Be(1);
        body.Should().Contain("reached 10 warning points");

        this.Scalar($"select count(*) from yaf_User where UserID = {userId} and Suspended is not null").Should().Be(1);
        this.Scalar($"select count(*) from yaf_PrivateMessage where ToUserID = {userId}").Should().Be(1, "no message this time");
        this.Scalar($"select count(*) from yaf_UserWarning where UserID = {userId}").Should().Be(2);
    }

    [Test]
    public async Task Warning_Does_Not_Shorten_A_Longer_Suspension()
    {
        var userId = await this.RegisterAsync("WarnSuspended");
        var messageId = await this.PostTopicAsync("WarnSuspended", "A topic of a suspended member", "The text");

        // an admin suspended the member for a year
        this.Scalar(
            $"update yaf_User set Suspended = '{DateTime.UtcNow.AddDays(365):yyyy-MM-dd HH:mm:ss}', SuspendedReason = 'Spam' where UserID = {userId}; select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/WarnUser/{messageId}",
            "Warn",
            new Dictionary<string, string> { ["Input.Reason"] = "Old post", ["Input.Points"] = "10", ["Input.SendMessage"] = "false" });

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_UserWarning where UserID = {userId}").Should().Be(1);
        this.Scalar(
                $"select count(*) from yaf_User where UserID = {userId} and SuspendedReason = 'Spam' and Suspended > '{DateTime.UtcNow.AddDays(300):yyyy-MM-dd}'")
            .Should().Be(1, "the longer suspension stays");
    }

    [Test]
    public async Task Members_Cannot_Warn_And_Moderators_Cannot_Warn_Themselves()
    {
        await this.RegisterAsync("WarnMember");
        await this.RegisterAsync("WarnOther");

        var messageId = await this.PostTopicAsync("WarnOther", "A topic to warn", "The text");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        using (var browser = await this.SignInAsync("WarnMember"))
        {
            using var response = await browser.GetAsync($"/WarnUser/{messageId}");

            response.Headers.Location!.OriginalString.Should().Contain("/Info/");

            var (_, body) = await HtmlForms.GetAsync(browser, $"/topic/{topicId}/warn");

            body.Should().NotContain("/WarnUser/");
        }

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var ownId = await this.PostTopicAsync(HostApplication.AdminName, "A topic of the admin", "The text");

        using var own = await admin.GetAsync($"/WarnUser/{ownId}");

        own.Headers.Location!.OriginalString.Should().Contain("/Info/");
    }

    [Test]
    public async Task Moderator_Removes_A_Warning_And_Admins_Are_Not_Warned()
    {
        var authorId = await this.RegisterAsync("WarnRemoved");
        var otherAdminId = await this.RegisterAsync("WarnOtherAdmin");

        this.Scalar($"insert into yaf_UserGroup (UserID, GroupID) values ({otherAdminId}, {this.AdministratorsGroupId()}); select 1");

        var messageId = await this.PostTopicAsync("WarnRemoved", "A warning that is removed", "The text");
        var adminMessageId = await this.PostTopicAsync("WarnOtherAdmin", "A topic of another admin", "The text");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var page = $"/WarnUser/{messageId}";

        // the reason is needed
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            page,
            "Warn",
            new Dictionary<string, string> { ["Input.Reason"] = " ", ["Input.Points"] = "1" },
            button: b => !b.ClassList.Contains("visually-hidden"));

        OkPage(response, body);
        body.Should().Contain("Please enter the reason of the warning.");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            page,
            "Warn",
            new Dictionary<string, string> { ["Input.Reason"] = "Off topic", ["Input.Points"] = "1" },
            button: b => !b.ClassList.Contains("visually-hidden"));

        OkPage(response, body);
        body.Should().Contain("The member was warned.");

        var warning = this.Scalar($"select UserWarningID from yaf_UserWarning where UserID = {authorId}");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            page,
            "Remove",
            button: b => b.GetAttribute("formaction")?.Contains($"id={warning}") == true);

        OkPage(response, body);
        body.Should().Contain("The warning was removed.");
        this.Scalar($"select count(*) from yaf_UserWarning where UserID = {authorId}").Should().Be(0);

        // another admin is not warned
        using var adminPost = await admin.GetAsync($"/WarnUser/{adminMessageId}");

        adminPost.Headers.Location!.OriginalString.Should().Contain("/Info/");
    }
}
