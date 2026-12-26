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

using YAF.Types.EventProxies;
using YAF.Types.Interfaces.Events;
using YAF.Types.Models;

namespace YAF.Controls;

using YAF.Core.Services.CheckForSpam;
using YAF.Types.Models.Identity;

/// <summary>
/// The edit users kill.
/// </summary>
public partial class EditUsersKill : BaseUserControl
{
    /// <summary>
    /// Gets or sets the User Data.
    /// </summary>
    
    public Tuple<User, AspNetUsers, Rank, VAccess> User { get; set; }

    /// <summary>
    ///   Gets AllPostsByUser.
    /// </summary>
    public IOrderedEnumerable<Message> AllPostsByUser =>
        field ??= this.GetRepository<Message>().GetAllUserMessages(this.User.Item1.ID);

    /// <summary>
    /// Gets the IP addresses of the posts of the user, without posts with an address the last address of the user.
    /// </summary>
    public List<string> IPAddresses
    {
        get
        {
            // a post can have no address (e.g. an imported post)
            var list = this.AllPostsByUser.Select(m => m.IP).Where(ip => ip.IsSet()).OrderBy(x => x).Distinct().ToList();

            if (list.Count.Equals(0) && this.User.Item1.IP.IsSet())
            {
                list.Add(this.User.Item1.IP);
            }

            return list;
        }
    }

    /// <summary>
    /// Gets or sets the current user.
    /// </summary>
    /// <value>
    /// The current user.
    /// </value>
    private User CurrentUser { get; set; }

    /// <summary>
    /// Kills the User
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void Kill_OnClick(object sender, EventArgs e)
    {
        // the checks come first: nothing is banned or deleted for yourself, the guest, an admin or a host admin
        if (!this.CanKillUser())
        {
            return;
        }

        // Ban User Email?
        if (this.BanEmail.Checked)
        {
            // the masks are regular expressions: only this address (not every address containing it)
            this.GetRepository<BannedEmail>().Save(
                null,
                $"^{System.Text.RegularExpressions.Regex.Escape(this.User.Item1.Email)}$",
                $"Email was reported by: {this.PageBoardContext.PageUser.DisplayOrUserName()}");
        }

        // Ban User IP?
        if (this.BanIps.Checked && this.IPAddresses.Any())
        {
            this.BanUserIps();
        }

        // Ban User IP?
        if (this.BanName.Checked)
        {
            // the masks are regular expressions: only this name (not every name containing it)
            this.GetRepository<BannedName>().Save(
                null,
                $"^{System.Text.RegularExpressions.Regex.Escape(this.User.Item1.Name)}$",
                $"Name was reported by: {this.PageBoardContext.PageUser.DisplayOrUserName()}");
        }

        this.DeleteAllUserMessages();

        if (this.ReportUser.Checked && this.PageBoardContext.BoardSettings.StopForumSpamApiKey.IsSet() &&
            this.IPAddresses.Any())
        {
            this.ReportUserAsBot();
        }

        switch (this.SuspendOrDelete.SelectedValue)
        {
            case "delete":
                if (this.User.Item1.ID > 0)
                {
                    // all is good, user can be deleted
                    this.Get<IAspNetUsersHelper>().DeleteUser(this.User.Item1.ID);

                    this.PageBoardContext.LoadMessage.AddSession(
                        this.GetTextFormatted("MSG_USER_KILLED", this.User.Item1.Name),
                        MessageTypes.success);

                    this.Get<LinkBuilder>().Redirect(ForumPages.Admin_Users);
                }

                break;
            case "suspend":
                if (this.User.Item1.ID > 0)
                {
                    this.GetRepository<User>().Suspend(
                        this.User.Item1.ID,
                        DateTime.UtcNow.AddYears(5));

                    // the cached data of the user (otherwise the suspension works only after the cache expires)
                    this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.User.Item1.ID));
                }

                break;
        }

        // update the displayed data...
        this.BindData();
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void Page_Load(object sender, EventArgs e)
    {
        // this needs to be done just once, not during post-backs
        if (this.IsPostBack)
        {
            return;
        }

        this.SuspendOrDelete.Items.Add(new ListItem(this.GetText("ADMIN_EDITUSER", "DELETE_ACCOUNT"), "delete"));
        this.SuspendOrDelete.Items.Add(
            new ListItem(this.GetText("ADMIN_EDITUSER", "SUSPEND_ACCOUNT_USER"), "suspend"));

        this.SuspendOrDelete.Items[0].Selected = true;

        // bind data
        this.BindData();
    }

    /// <summary>
    /// Checks if the user can be killed (deleted or suspended): not yourself, not the guest,
    /// not an admin and not a host admin.
    /// </summary>
    /// <returns>Returns if the user can be killed.</returns>
    private bool CanKillUser()
    {
        if (this.PageBoardContext.PageUserID == this.User.Item1.ID)
        {
            // deleting yourself isn't an option
            this.PageBoardContext.Notify(this.GetText("ADMIN_USERS", "MSG_SELF_DELETE"), MessageTypes.danger);
            return false;
        }

        if (this.User.Item1.UserFlags.IsGuest)
        {
            // we cannot delete guest
            this.PageBoardContext.Notify(this.GetText("ADMIN_USERS", "MSG_DELETE_GUEST"), MessageTypes.danger);
            return false;
        }

        if (this.User.Item1.UserFlags.IsHostAdmin || this.GetRepository<VAccess>()
                .Exists(v => v.UserID == this.User.Item1.ID && v.IsAdmin > 0))
        {
            // admins are not deletable either
            this.PageBoardContext.Notify(this.GetText("ADMIN_USERS", "MSG_DELETE_ADMIN"), MessageTypes.danger);
            return false;
        }

        return true;
    }

    /// <summary>
    /// Reports the user to StopForumSpam.com. If the report fails (the API key is refused or the service can't be
    /// reached) the admin is told.
    /// </summary>
    private void ReportUserAsBot()
    {
        var user = this.User.Item1;
        var ipAddress = this.IPAddresses.FirstOrDefault();

        try
        {
            // the reason why the report is refused is logged by the service
            if (new StopForumSpam().ReportUserAsBot(ipAddress, user.Email, user.Name))
            {
                this.GetRepository<Registry>().IncrementReportedSpammers();

                this.Logger.Log(
                    this.PageBoardContext.PageUserID,
                    "User Reported to StopForumSpam.com",
                    $"User (Name:{user.Name}/ID:{user.ID}/IP:{ipAddress}/Email:{user.Email}) Reported to StopForumSpam.com by {this.PageBoardContext.PageUser.DisplayOrUserName()}",
                    EventLogTypes.SpamBotReported);

                return;
            }
        }
        catch (Exception exception)
        {
            this.Logger.Log(
                this.PageBoardContext.PageUserID,
                $"User (Name:{user.Name}/ID:{user.ID}) Report to StopForumSpam.com Failed",
                exception);
        }

        var message = this.GetText("ADMIN_EDITUSER", "BOT_REPORTED_FAILED");

        if (this.SuspendOrDelete.SelectedValue == "delete")
        {
            // the page is left after the user is deleted
            this.PageBoardContext.LoadMessage.AddSession(message, MessageTypes.danger);
        }
        else
        {
            this.PageBoardContext.Notify(message, MessageTypes.danger);
        }
    }

    /// <summary>
    /// Bans the user IP Addresses.
    /// </summary>
    private void BanUserIps()
    {
        var allIps = this.GetRepository<BannedIP>().Get(x => x.BoardID == this.PageBoardContext.PageBoardID)
            .Select(x => x.Mask).ToList();

        // ban user ips...
        var name = this.User.Item1.DisplayOrUserName();

        // not the own address of the admin (e.g. a user of the same network), the admin would lock himself out
        var ownIp = this.Get<HttpRequestBase>().GetUserRealIPAddress();

        this.IPAddresses.Except(allIps).Where(i => i.IsSet() && i != ownIp).ForEach(
            ip =>
                {
                    // the text of the page ADMIN_EDITUSER (the reason was the text of the tag ADMIN_EDITUSER), it is a
                    // text without the link (the list shows the reason encoded, the user is deleted) that fits into the column
                    var linkUserBan = HttpUtility.HtmlDecode(
                        HtmlTagHelper.StripHtml(
                            string.Format(
                                this.GetText("ADMIN_EDITUSER", "LINK_USER_BAN"),
                                this.User.Item1.ID,
                                this.Get<LinkBuilder>().GetUserProfileLink(this.User.Item1.ID, name),
                                this.HtmlEncode(name)))).Truncate(128);

                    this.GetRepository<BannedIP>().Save(null, ip, linkUserBan, this.PageBoardContext.PageUserID);
                });
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private void BindData()
    {
        this.ViewPostsLink.NavigateUrl = this.Get<LinkBuilder>().GetLink(
            ForumPages.Search,
            new
                {
                    postedby = !this.User.Item1.UserFlags.IsGuest
                                   ? this.User.Item1.DisplayOrUserName()
                                   : this.Get<IAspNetUsersHelper>().GuestUser(this.PageBoardContext.PageBoardID).Name
                });

        this.ReportUserRow.Visible = this.PageBoardContext.BoardSettings.StopForumSpamApiKey.IsSet();

        // load ip address history for user (the view state has the list of the page before)...
        this.IpAddresses.Text = string.Empty;

        this.IPAddresses.Take(5).ForEach(
            ipAddress => this.IpAddresses.Text +=
                             $@"<a href=""{string.Format(this.PageBoardContext.BoardSettings.IPInfoPageURL, ipAddress)}""
                                       target=""_blank""
                                       title=""{this.GetText("COMMON", "TT_IPDETAILS")}"">
                                       {ipAddress}
                                    </a>
                                    <br />");

        // if no ip disable BanIp checkbox
        if (!this.IPAddresses.Any())
        {
            this.BanIps.Checked = false;
            this.BanIps.Enabled = false;
            this.ReportUserRow.Visible = false;
        }

        // show post count...
        this.PostCount.Text = this.AllPostsByUser.Count().ToString();

        // get user's info
        this.CurrentUser = this.GetRepository<User>().GetById(
            this.User.Item1.ID);

        if (this.CurrentUser.Suspended.HasValue)
        {
            this.SuspendedTo.Visible = true;

            // is user suspended?
            this.SuspendedTo.Text =
                $"<div class=\"alert alert-info\" role=\"alert\">{this.GetText("PROFILE", "ENDS")} {this.Get<IDateTimeService>().FormatDateTime(this.CurrentUser.Suspended.Value)}</div>";
        }

        this.DataBind();
    }

    /// <summary>
    /// Deletes all user messages.
    /// </summary>
    private void DeleteAllUserMessages()
    {
        // delete posts...
        var messages = this.AllPostsByUser.Distinct().ToList();

        messages.ForEach(
            x => this.GetRepository<Message>().Delete(
                x.Topic.ForumID,
                x.Topic.ID,
                x,
                true,
                string.Empty,
                true,
                true));
    }
}