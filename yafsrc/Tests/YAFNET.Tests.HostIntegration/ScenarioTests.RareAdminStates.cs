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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using YAF.Types.Flags;
using YAF.Types.Objects;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// States of the admin and moderation pages: the start rank, a changed spam word that exists, a disabled user and a user
/// with a Persian culture in the editor, the mails of the last hour, a post of a new member in the queue, the decided
/// appeal, the note of a deleted moderator, an old page size, the achievements that are turned off, a locked forum.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Pages_With_Rare_States()
    {
        var disabledId = await this.RegisterAsync("RareDisabled");
        var persianId = await this.RegisterAsync("RarePersian");

        this.Scalar(
            $"""
             update yaf_User set Flags = Flags | 32 where UserID = {disabledId};
             update yaf_User set Culture = 'fa-IR', LanguageFile = 'persian.json' where UserID = {persianId};
             insert into yaf_Rank (BoardID, Name, Flags, SortOrder, UsrSigChars, UsrAlbums, UsrAlbumImages) values (1, 'Second start rank', 1, 9, 0, 0, 0);
             insert into yaf_Spam_Words (BoardID, SpamWord) values (1, 'firstspamword');
             insert into yaf_Spam_Words (BoardID, SpamWord) values (1, 'secondspamword');
             insert into yaf_UserNote (UserID, AuthorID, Note, Created) values ({persianId}, 99999, 'A note of nobody', '2026-01-01');
             select 1
             """);

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the start rank stays
        var rankId = this.Scalar("select RankID from yaf_Rank where Name = 'Second start rank'");
        var form = await AntiforgeryAsync(admin, "/Admin/Ranks");

        using (var deleted = await admin.PostAsync($"/Admin/Ranks/Delete?id={rankId}", new FormUrlEncodedContent(form)))
        {
            (await deleted.Content.ReadAsStringAsync()).Should().Contain("You cannot delete the start rank of the new users.");
        }

        this.Scalar($"select count(*) from yaf_Rank where RankID = {rankId}").Should().Be(1);
        this.Scalar($"delete from yaf_Rank where RankID = {rankId}; select 1");

        // a spam word that is changed to another one
        var wordId = this.Scalar("select ID from yaf_Spam_Words where SpamWord = 'secondspamword'");
        var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/SpamWords");

        using (var exists = await PostJsonAsync(admin, body, "/api/SpamWords/Edit", new { Id = wordId, SpamWord = " firstspamword " }))
        {
            (await exists.Content.ReadAsStringAsync()).Should().Contain("The spam word already exists!");
        }

        this.Value($"select SpamWord from yaf_Spam_Words where ID = {wordId}").Should().Be("secondspamword");
        this.Scalar("delete from yaf_Spam_Words where SpamWord in ('firstspamword', 'secondspamword'); select 1");

        // the editor of the users
        (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditUser/{disabledId}");

        OkPage(response, body);
        body.Should().MatchRegex(@"badge text-bg-warning"">\s*User Disabled");

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseFarsiCalender"] = "true", ["Input.EnableAchievements"] = "false" });

        try
        {
            (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditUser/{persianId}");

            OkPage(response, body);
            body.Should().Contain("persianPicker", "the birthday has the Persian calendar");

            (response, body) = await HtmlForms.GetAsync(admin, "/Help/achievements");

            OkPage(response, body);
            body.Should().MatchRegex(@"alert alert-info"" role=""status"">[^<]*chievements");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseFarsiCalender"] = "false", ["Input.EnableAchievements"] = "true" });
        }

        // the note of a moderator that was deleted
        (response, body) = await HtmlForms.GetAsync(admin, $"/UserProfile/{persianId}/RarePersian");

        OkPage(response, body);
        body.Should().Contain("A note of nobody").And.Contain("Deleted user");

        // the limit of the mails
        var mails = this.Host.App.Services.GetRequiredService<IOptions<MailConfiguration>>().Value;

        try
        {
            mails.MaxMailsPerHour = 1234;

            (response, body) = await HtmlForms.GetAsync(admin, "/Admin/MailQueue");

            OkPage(response, body);
            body.Should().Contain("1234");
        }
        finally
        {
            mails.MaxMailsPerHour = 0;
        }
    }

    [Test]
    public async Task Moderation_Pages_With_Rare_States()
    {
        var memberId = await this.RegisterAsync("RareQueued");
        var messageId = await this.PostTopicAsync("RareQueued", "Rare queued topic", "Not [b]formatted[/b]");
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var adminId = this.UserId(HostApplication.AdminName);

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.NewMemberPosts"] = "50" });

        // the post waits for the approval and is shown as it was written
        this.Scalar(
            $"""
             update yaf_Message set Flags = (Flags & ~16) | {this.NotFormattedFlag()} where MessageID = {messageId};
             insert into yaf_ModerationAction (BoardID, Action, ModeratorID, UserID, ForumID, Created, AppealStatus, AppealText, Appealed, DecidedBy, Decided, Answer)
             values (1, 1, {adminId}, {memberId}, {forumId}, '2026-01-01', 2, 'A decided appeal', '2026-01-02', {adminId}, '2026-01-03', 'You were right');
             select 1
             """);

        try
        {
            var (response, body) = await HtmlForms.GetAsync(admin, $"/Moderate/UnapprovedPosts/{forumId}");

            OkPage(response, body);
            body.Should().Contain("Not [b]formatted[/b]").And.Contain("New member");

            (response, body) = await HtmlForms.GetAsync(admin, "/ModerationLog");

            OkPage(response, body);
            body.Should().Contain("A decided appeal").And.MatchRegex(@"You were right\s*<span class=""text-body-secondary"">\(");

            // a locked forum
            this.Scalar($"update yaf_Forum set Flags = Flags | 1 where ForumID = {forumId}; select 1");

            (response, body) = await HtmlForms.GetAsync(admin, $"/Topics/{forumId}/name");

            OkPage(response, body);
            body.Should().Contain("title=\"The forum is closed.\"");
        }
        finally
        {
            this.Scalar(
                $"""
                 update yaf_Forum set Flags = Flags & ~1 where ForumID = {forumId};
                 delete from yaf_ModerationAction where AppealText = 'A decided appeal';
                 select 1
                 """);

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.NewMemberPosts"] = "0" });
        }
    }

    [Test]
    public async Task Pages_That_Are_Turned_Off_For_Everyone()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var guest = this.Host.CreateBrowser();

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.ShowCalendarTo"] = "0", ["Input.ActiveUsersViewPermissions"] = "0", ["Input.DisableRegistrations"] = "true"
            });

        var configuration = this.Host.App.Services.GetRequiredService<IOptions<BoardConfiguration>>().Value;

        try
        {
            foreach (var page in new[] { "/calendar", "/active-users/0" })
            {
                using var denied = await guest.GetAsync(page);

                denied.StatusCode.Should().Be(HttpStatusCode.Found, page);
                denied.Headers.Location!.OriginalString.Should().StartWith("/Info", page);
            }

            // no registration and no login (the accounts of a host)
            configuration.AllowLoginAndLogoff = false;

            var (response, body) = await HtmlForms.GetAsync(guest, "/");

            OkPage(response, body);
            body.Should().Contain("log in or register.").And.NotContain("/Account/Register");
        }
        finally
        {
            configuration.AllowLoginAndLogoff = true;

            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string>
                {
                    ["Input.ShowCalendarTo"] = "2", ["Input.ActiveUsersViewPermissions"] = "2", ["Input.DisableRegistrations"] = "false"
                });
        }
    }

    [Test]
    public async Task Old_Page_Size_And_Settings_History_Of_Two_Boards()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/Settings";

        // the page size of an old version
        this.Scalar(
            """
            insert into yaf_Board (Name) values ('Second history board');
            delete from yaf_Registry where lower(Name) = 'pagesizedefault';
            insert into yaf_Registry (Name, Value, BoardID) values ('pagesizedefault', '37', 1);
            select 1
            """);

        try
        {
            // a change of a setting of this board (this page loads the settings again before it saves them)
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Save",
                new Dictionary<string, string> { ["Input.DigestSendEveryXHours"] = "77", ["Input.DefaultPageSize"] = "37" });

            OkPage(response, body);

            (response, body) = await HtmlForms.GetAsync(admin, Page);

            OkPage(response, body);
            body.Should().Contain("value=\"37\">37</option>", "the size is kept, it is not one of the list");

            (response, body) = await HtmlForms.GetAsync(admin, "/Admin/SettingsHistory");

            OkPage(response, body);
            body.Should().MatchRegex(@"fa-globe[^>]*></i>Host Integration Forum</span>", "with two boards the board is shown");
        }
        finally
        {
            this.Scalar(
                """
                delete from yaf_Board where Name = 'Second history board';
                delete from yaf_Registry where lower(Name) = 'pagesizedefault';
                select 1
                """);

            await HtmlForms.SubmitAsync(admin, Page, "Save", new Dictionary<string, string> { ["Input.DigestSendEveryXHours"] = "24" });
        }
    }

    private int NotFormattedFlag()
    {
        return new MessageFlags(0) { NotFormatted = true }.BitValue;
    }
}
