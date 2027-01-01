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

namespace YAF.Pages.Admin.EditUser;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;

using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services.CheckForSpam;
using YAF.Types.EventProxies;
using YAF.Types.Extensions;
using YAF.Types.Interfaces.Events;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// Class UsersKillModel.
/// Implements the <see cref="YAF.Core.BasePages.AdminPage" />
/// </summary>
/// <seealso cref="YAF.Core.BasePages.AdminPage" />
public class UsersKillModel : AdminPage
{
    /// <summary>
    /// Gets or sets the User Data.
    /// </summary>
    public User EditUser { get; set; }

    /// <summary>
    /// Gets or sets the suspend or delete list.
    /// </summary>
    /// <value>The suspend or delete list.</value>
    [BindProperty]
    public List<SelectListItem> SuspendOrDeleteList { get; set; }

    /// <summary>
    ///   Gets AllPostsByUser.
    /// </summary>
    public IOrderedEnumerable<Message> AllPostsByUser =>
        field ??= this.GetRepository<Message>().GetAllUserMessages(this.EditUser.ID);

    /// <summary>
    /// Gets the IP addresses of the posts of the user, without posts with an address the last address of the user.
    /// </summary>
    public List<string> IpAddresses {
        get {
            // a post can have no address (e.g. an imported post)
            var list = this.AllPostsByUser.Select(m => m.IP).Where(ip => ip.IsSet()).OrderBy(x => x).Distinct().ToList();

            if (list.Count.Equals(0) && this.EditUser.IP.IsSet())
            {
                list.Add(this.EditUser.IP);
            }

            return list;
        }
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public UsersKillInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersKillModel"/> class.
    /// </summary>
    public UsersKillModel()
        : base("ADMIN_EDITUSER", ForumPages.Admin_EditUser)
    {
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>IActionResult.</returns>
    public Task<IActionResult> OnGetAsync(int userId)
    {
        this.Input = new UsersKillInputModel
        {
                         UserId = userId
                     };

        return this.BindDataAsync(userId);
    }

    /// <summary>
    /// Kills the User
    /// </summary>
    public async Task<IActionResult> OnPostKillAsync()
    {
        var user = await this.GetEditUserAsync(this.Input.UserId);

        if (user is null)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId });
        }

        this.EditUser = user.Item1;

        // the checks come first, the bans and the deleted posts can not be undone
        string notAllowed = null;

        if (this.PageBoardContext.PageUserID == user.Item1.ID)
        {
            // deleting or suspending yourself isn't an option
            notAllowed = this.GetText("ADMIN_USERS", "MSG_SELF_DELETE");
        }
        else if (user.Item1.UserFlags.IsGuest)
        {
            notAllowed = this.GetText("ADMIN_USERS", "MSG_DELETE_GUEST");
        }
        else if (user.Item1.UserFlags.IsHostAdmin || user.Item4.IsAdmin > 0)
        {
            // admins are not deletable either
            notAllowed = this.GetText("ADMIN_USERS", "MSG_DELETE_ADMIN");
        }

        if (notAllowed != null)
        {
            this.PageBoardContext.SessionNotify(notAllowed, MessageTypes.danger);

            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new { u = this.Input.UserId, tab = "View9" });
        }

        // Ban User Email? (the mask only matches this address, a ban mask is a regular expression)
        if (this.Input.BanEmail && ValidationHelper.ExactBanMask(user.Item1.Email) is { } emailMask)
        {
            this.GetRepository<BannedEmail>().Save(
                null,
                emailMask,
                $"Email was reported by: {this.PageBoardContext.PageUser.DisplayOrUserName()}");
        }

        // Ban User IP?
        if (this.Input.BanIps && this.IpAddresses.Count != 0)
        {
            this.BanUserIps(user.Item1);
        }

        // Ban User Name? (the mask only matches this name, not every name that contains it)
        if (this.Input.BanName && ValidationHelper.ExactBanMask(user.Item1.Name) is { } nameMask)
        {
            this.GetRepository<BannedName>().Save(
                null,
                nameMask,
                $"Name was reported by: {this.PageBoardContext.PageUser.DisplayOrUserName()}");
        }

        await this.DeleteAllUserMessagesAsync();

        if (this.Input.ReportUser && this.PageBoardContext.BoardSettings.StopForumSpamApiKey.IsSet() &&
            this.IpAddresses.Count != 0)
        {
            await this.ReportUserAsync(user.Item1);
        }

        switch (this.Input.SuspendOrDelete)
        {
            case "delete":
                if (user.Item1.ID > 0)
                {
                    // all is good, user can be deleted
                    await this.Get<IAspNetUsersHelper>().DeleteUserAsync(this.Input.UserId);

                    this.PageBoardContext.SessionNotify(
                        this.GetTextFormatted("MSG_USER_KILLED", this.HtmlEncode(user.Item1.Name)),
                        MessageTypes.success);

                    return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Users);
                }

                break;
            case "suspend":
                if (this.Input.UserId > 0)
                {
                    var until = DateTime.UtcNow.AddYears(5);

                    await this.GetRepository<User>().SuspendAsync(
                        this.Input.UserId,
                        until,
                        suspendBy: this.PageBoardContext.PageUserID);

                    await this.Get<IModerationLog>().AddAsync(
                        ModerationActionType.Suspend,
                        this.Input.UserId,
                        details: until.ToString("o", System.Globalization.CultureInfo.InvariantCulture));

                    if (this.PageBoardContext.BoardSettings.LogUserSuspendedUnsuspended)
                    {
                        this.Get<ILogger<UsersKillModel>>().Log(
                            this.PageBoardContext.PageUserID,
                            "YAF.Controls.EditUsersKill",
                            $"User {user.Item1.DisplayOrUserName()} was suspended by {this.PageBoardContext.PageUser.DisplayOrUserName()} until: {until} (UTC)",
                            EventLogTypes.UserSuspended);
                    }

                    // the cached data of the user (otherwise the suspension works only after the cache expires)
                    this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.Input.UserId));
                }

                break;
        }

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View9" });
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task<IActionResult> BindDataAsync(int userId)
    {
        if (await this.GetEditUserAsync(userId) is not { } user)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = userId });
        }

        this.EditUser = user.Item1;

        this.SuspendOrDeleteList = [
            new SelectListItem(
                this.GetText("ADMIN_EDITUSER", "DELETE_ACCOUNT"),
                "delete"),

            new SelectListItem(
                this.GetText(
                    "ADMIN_EDITUSER",
                    "SUSPEND_ACCOUNT_USER"),
                "suspend")
        ];

        return this.Page();
    }

    /// <summary>
    /// Reports the user to StopForumSpam.com. If the report fails (the API key is refused or the service can't be
    /// reached) the admin is told; the user is suspended or deleted anyway, the posts are already deleted.
    /// </summary>
    /// <param name="user">The user.</param>
    private async Task ReportUserAsync(User user)
    {
        var ipAddress = this.IpAddresses.FirstOrDefault();

        try
        {
            // the reason why the report is refused is logged by the service
            if (await new StopForumSpam().ReportUserAsBotAsync(ipAddress, user.Email, user.Name))
            {
                this.GetRepository<Registry>().IncrementReportedSpammers(this.PageBoardContext.BoardSettings);

                this.Get<ILogger<UsersKillModel>>().Log(
                    this.PageBoardContext.PageUserID,
                    "User Reported to StopForumSpam.com",
                    $"User (Name:{user.Name}/ID:{user.ID}/IP:{ipAddress}/Email:{user.Email}) Reported to StopForumSpam.com by {this.PageBoardContext.PageUser.DisplayOrUserName()}",
                    EventLogTypes.SpamBotReported);

                return;
            }
        }
        catch (Exception exception)
        {
            this.Get<ILogger<UsersKillModel>>().Log(
                this.PageBoardContext.PageUserID,
                $"User (Name:{user.Name}/ID:{user.ID}) Report to StopForumSpam.com Failed",
                exception);
        }

        this.PageBoardContext.SessionNotify(
            this.GetText("ADMIN_EDITUSER", "BOT_REPORTED_FAILED"),
            MessageTypes.danger);
    }

    /// <summary>
    /// Deletes all user messages.
    /// </summary>
    private async Task DeleteAllUserMessagesAsync()
    {
        // delete posts...
        var messages = this.AllPostsByUser.Distinct().ToList();

        foreach (var x in messages)
        {
            await this.GetRepository<Message>().DeleteAsync(
                x.Topic.ForumID,
                x.Topic.ID,
                x,
                true,
                string.Empty,
                true,
                true);
        }
    }

    /// <summary>
    /// Bans the user IP Addresses.
    /// </summary>
    private void BanUserIps(User user)
    {
        var allIps = this.GetRepository<BannedIP>().Get(x => x.BoardID == this.PageBoardContext.PageBoardID)
            .Select(x => x.Mask).ToList();

        // ban user ips...
        var name = user.DisplayOrUserName();

        // not the own address of the admin (e.g. a user of the same network), the admin would lock himself out
        var ownIp = this.HttpContext.GetUserRealIPAddress();

        this.IpAddresses.Except(allIps).Where(i => i.IsSet() && i != ownIp).ForEach(
            ip =>
            {
                // the text of the page ADMIN_EDITUSER (the reason was the text of the tag ADMIN_EDITUSER), it is a
                // text without the link (the list shows the reason encoded, the user is deleted) that fits into the column
                var linkUserBan = System.Net.WebUtility.HtmlDecode(
                    HtmlTagHelper.StripHtml(
                        string.Format(
                            this.GetText("ADMIN_EDITUSER", "LINK_USER_BAN"),
                            user.ID,
                            this.Get<ILinkBuilder>().GetUserProfileLink(user.ID, name),
                            this.HtmlEncode(name)))).Truncate(128);

                this.GetRepository<BannedIP>().Save(null, ip, linkUserBan, this.PageBoardContext.PageUserID);
            });
    }
}