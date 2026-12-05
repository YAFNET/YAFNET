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

namespace YAF.Pages.Admin;

using System.Xml.Serialization;

using YAF.Types.Models;

/// <summary>
/// Admin Members Page.
/// </summary>
public partial class Users : AdminPage
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Users"/> class.
    /// </summary>
    public Users()
        : base("ADMIN_USERS", ForumPages.Admin_Users)
    {
    }

    /// <summary>
    /// Redirects to the Create User Page
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    public void NewUserClick(object sender, EventArgs e)
    {
        // redirect to create new user page
        this.Get<LinkBuilder>().Redirect(ForumPages.Admin_RegisterUser);
    }

    /// <summary>
    /// The user list_ item command.
    /// </summary>
    /// <param name="source">The source of the event.</param>
    /// <param name="e">The <see cref="System.Web.UI.WebControls.RepeaterCommandEventArgs"/> instance containing the event data.</param>
    public void UserListItemCommand(object source, RepeaterCommandEventArgs e)
    {
        switch (e.CommandName)
        {
            case "edit":

                // we are going to edit user - redirect to edit page
                this.Get<LinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = e.CommandArgument });
                break;
            case "delete":

                // we are deleting user
                if (this.PageBoardContext.PageUserID == int.Parse(e.CommandArgument.ToString()))
                {
                    // deleting yourself isn't an option
                    this.PageBoardContext.Notify(
                        this.GetText("ADMIN_USERS", "MSG_SELF_DELETE"),
                        MessageTypes.danger);
                    return;
                }

                // get user(s) we are about to delete
                var userToDelete = this.Get<IAspNetUsersHelper>().GetBoardUser(
                    e.CommandArgument.ToType<int>(),
                    this.PageBoardContext.PageBoardID,
                    true);

                if (userToDelete.Item1.UserFlags.IsGuest)
                {
                    // we cannot delete guest
                    this.PageBoardContext.Notify(
                        this.GetText("ADMIN_USERS", "MSG_DELETE_GUEST"),
                        MessageTypes.danger);
                    return;
                }

                if (userToDelete.Item4.IsAdmin > 0 || userToDelete.Item1.UserFlags.IsHostAdmin)
                {
                    // admin are not deletable either
                    this.PageBoardContext.Notify(
                        this.GetText("ADMIN_USERS", "MSG_DELETE_ADMIN"),
                        MessageTypes.danger);
                    return;
                }

                // all is good, user can be deleted
                this.Get<IAspNetUsersHelper>().DeleteUser(e.CommandArgument.ToType<int>());

                // rebind data
                this.BindData();

                // quit case
                break;
        }
    }

    /// <summary>
    /// The search_ click.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    public void SearchClick(object sender, EventArgs e)
    {
        // re-bind data
        this.BindData();
    }

    /// <summary>
    /// Handles the Click event of the Reset control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    public void Reset_Click(object sender, EventArgs e)
    {
        // re-direct to self.
        this.Get<LinkBuilder>().Redirect(ForumPages.Admin_Users);
    }

    /// <summary>
    /// Export all Users as XML
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    protected void ExportUsersXmlClick(object sender, EventArgs e)
    {
        this.ExportAllUsers();
    }

    /// <summary>
    /// Gets the suspended string.
    /// </summary>
    /// <param name="suspendedUntil">The suspended until.</param>
    /// <returns>Returns the suspended string</returns>
    protected string GetSuspendedString(string suspendedUntil)
    {
        return suspendedUntil.IsNotSet()
                   ? this.GetText("COMMON", "NO")
                   : this.GetTextFormatted(
                       "USERSUSPENDED",
                       this.Get<IDateTimeService>().FormatDateTime(suspendedUntil.ToType<DateTime>()));
    }

    /// <summary>
    /// Get Label if user is Unapproved or Disabled (Soft-Deleted)
    /// </summary>
    /// <param name="userFlag">
    /// The user Flag.
    /// </param>
    /// <returns>
    /// The <see cref="string"/>.
    /// </returns>
    protected string GetIsUserDisabledLabel(int userFlag)
    {
        var flag = new UserFlags(userFlag);

        // the disabled check first (a disabled user is still approved)
        if (flag.IsApproved && flag.IsDeleted)
        {
            return $@"<span class=""badge text-bg-warning"">{this.GetText("ADMIN_EDITUSER","DISABLED")}</span>";
        }

        if (flag.IsApproved)
        {
            return string.Empty;
        }

        return $@"<span class=""badge text-bg-danger"">{this.GetText("NOT_APPROVED")}</span>";
    }

    /// <summary>
    /// Creates navigation page links on top of forum (breadcrumbs).
    /// </summary>
    public override void CreatePageLinks()
    {
        // link to board index
        this.PageBoardContext.PageLinks.AddRoot();

        // link to administration index
        this.PageBoardContext.PageLinks.AddAdminIndex();

        // current page label (no link)
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_USERS", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Initializes dropdown with options to filter results by date.
    /// </summary>
    protected void InitSinceDropdown()
    {
        var lastVisit = this.Get<ISession>().LastVisit;

        // value 0, for since last visit (the texts of my topics: the options were english, the date of the last visit
        // was missing)
        this.Since.Items.Add(
            new ListItem(
                string.Format(
                    this.GetText("MYTOPICS", "LAST_VISIT"),
                    this.Get<IDateTimeService>().FormatDateTime(
                        lastVisit.HasValue && lastVisit.Value != DateTimeHelper.SqlDbMinTime()
                            ? lastVisit.Value
                            : DateTime.UtcNow)),
                "0"));

        // negative values for hours backward
        this.Since.Items.Add(new ListItem(this.GetText("MYTOPICS", "LAST_HOUR"), "-1"));
        this.Since.Items.Add(new ListItem(this.GetText("MYTOPICS", "LAST_TWO_HOURS"), "-2"));

        // positive values for days backward
        this.Since.Items.Add(new ListItem(this.GetText("MYTOPICS", "LAST_DAY"), "1"));
        this.Since.Items.Add(new ListItem(this.GetText("MYTOPICS", "LAST_TWO_DAYS"), "2"));
        this.Since.Items.Add(new ListItem(this.GetText("MYTOPICS", "LAST_WEEK"), "7"));
        this.Since.Items.Add(new ListItem(this.GetText("MYTOPICS", "LAST_TWO_WEEKS"), "14"));
        this.Since.Items.Add(new ListItem(this.GetText("MYTOPICS", "LAST_MONTH"), "31"));

        // all time (i.e. no filter)
        this.Since.Items.Add(new ListItem(this.GetText("MYTOPICS", "SHOW_ALL"), "9999"));
    }

    /// <summary>
    /// The page_ load.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    protected void Page_Load(object sender, EventArgs e)
    {
        if (this.IsPostBack)
        {
            return;
        }

        if (Config.IsAnyPortal)
        {
            this.ImportAndSyncHolder.Visible = false;
        }

        // initialize since filter items
        this.InitSinceDropdown();

        // set since filter to last item "All time"
        this.Since.SelectedIndex = this.Since.Items.Count - 1;

        // get list of user groups for filtering
        var groups = this.GetRepository<Group>().List(boardId: this.PageBoardContext.PageBoardID);

        groups.Insert(0, new Group { Name = this.GetText("FILTER_NO"), ID = 0 });

        this.group.DataTextField = "Name";
        this.group.DataValueField = "ID";
        this.group.DataSource = groups;

        this.group.DataBind();

        // get list of user ranks for filtering
        var ranks = this.GetRepository<Rank>().GetByBoardId().OrderBy(r => r.SortOrder).ToList();

        // add empty for for no filtering
        ranks.Insert(0, new Rank { Name = this.GetText("FILTER_NO"), ID = 0 });

        this.rank.DataSource = ranks;
        this.rank.DataTextField = "Name";
        this.rank.DataValueField = "ID";
        this.rank.DataBind();

        this.PageSize.DataSource = StaticDataHelper.PageEntries();
        this.PageSize.DataTextField = "Name";
        this.PageSize.DataValueField = "Value";
        this.PageSize.DataBind();

        try
        {
            this.PageSize.SelectedValue = this.PageBoardContext.PageUser.PageSize.ToString();
        }
        catch (Exception)
        {
            this.PageSize.SelectedValue = "5";
        }

        this.PagerTop.PageSize = this.PageSize.SelectedValue.ToType<int>();

        // Hide "New User" & Sync Button on DotNetNuke
        this.ImportAndSyncHolder.Visible = !Config.IsAnyPortal;

        this.BindData();
    }

    /// <summary>
    /// The page size on selected index changed.
    /// </summary>
    /// <param name="sender">
    /// The sender.
    /// </param>
    /// <param name="e">
    /// The e.
    /// </param>
    protected void PageSizeSelectedIndexChanged(object sender, EventArgs e)
    {
        this.PagerTop.PageSize = this.PageSize.SelectedValue.ToType<int>();

        this.BindData();
    }

    /// <summary>
    /// The pager top_ page change.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    protected void PagerTopPageChange(object sender, EventArgs e)
    {
        // rebind
        this.BindData();
    }

    /// <summary>
    /// The lock accounts click.
    /// </summary>
    /// <param name="sender">
    /// The sender.
    /// </param>
    /// <param name="e">
    /// The e.
    /// </param>
    protected void LockAccountsClick(object sender, EventArgs e)
    {
        // at least one year (0 or less would lock almost all users), at most 100 years (a date overflow)
        if (!int.TryParse(this.YearsOld.Text.Trim(), out var years) || years < 1)
        {
            return;
        }

        this.Get<IAspNetUsersHelper>().LockInactiveAccounts(DateTime.UtcNow.AddYears(-Math.Min(years, 100)));
    }

    /// <summary>
    /// The bind data.
    /// </summary>
    private void BindData()
    {
        // default since date is now
        DateTime? sinceDate = null;

        // default since option is "since last visit"
        var sinceValue = 0;

        // is any "since"option selected
        if (this.Since.SelectedItem != null)
        {
            // get selected value
            sinceValue = int.Parse(this.Since.SelectedItem.Value);

            if (sinceValue > 0)
            {
                // days
                // get posts newer then defined number of days
                sinceDate = DateTime.UtcNow - TimeSpan.FromDays(sinceValue);
            }
            else if (sinceValue < 0)
            {
                // hours
                // get posts newer then defined number of hours
                sinceDate = DateTime.UtcNow + TimeSpan.FromHours(sinceValue);
            }
        }

        // we want to filter topics since last visit
        if (sinceValue == 0)
        {
            sinceDate = this.Get<ISession>().LastVisit ?? DateTime.UtcNow;
        }

        // get users, eventually filter by groups or ranks
        var users = this.Get<IAspNetUsersHelper>().GetUsersPaged(
            this.PageBoardContext.PageBoardID,
            this.PagerTop.CurrentPageIndex,
            this.PagerTop.PageSize,
            this.name.Text.Trim(),
            this.Email.Text.Trim(),
            sinceDate,
            this.SuspendedOnly.Checked,
            this.group.SelectedIndex <= 0 ? null : this.group.SelectedValue.ToType<int?>(),
            this.rank.SelectedIndex <= 0 ? null : this.rank.SelectedValue.ToType<int?>());

        var firstUser = users?.FirstOrDefault();

        if (firstUser != null)
        {
            this.PagerTop.Count = firstUser.TotalRows;
        }

        // bind list
        this.UserList.DataSource = users;
        this.UserList.DataBind();

        if (this.UserList.Items.Count != 0)
        {
            return;
        }

        this.NoInfo.Visible = true;
        this.PagerTop.Count = 0;
    }

    /// <summary>
    /// Export All Users
    /// </summary>
    private void ExportAllUsers()
    {
        var usersList = this.GetRepository<User>().GetByBoardId(this.PageBoardContext.PageBoardID);

        this.ExportAsXml(usersList);
    }

    /// <summary>
    /// Export As Xml
    /// </summary>
    /// <param name="usersList">
    /// The users list.
    /// </param>
    private void ExportAsXml(IList<User> usersList)
    {
        this.Get<HttpResponseBase>().ContentType = "text/xml";

        this.Get<HttpResponseBase>().AppendHeader(
            "Content-Disposition",
            $"attachment; filename=YafUsersExport-{HttpUtility.UrlEncode(DateTime.Now.ToString("yyyy'-'MM'-'dd'-'HHmm", CultureInfo.InvariantCulture))}.xml");

        var xmlSerializer = new XmlSerializer(typeof(List<User>));
        xmlSerializer.Serialize(this.Get<HttpResponseBase>().OutputStream, usersList);

        this.Get<HttpResponseBase>().Flush();
        this.Get<HttpResponseBase>().End();
    }
}