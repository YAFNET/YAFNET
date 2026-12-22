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

using FarsiLibrary.Utils;

using Newtonsoft.Json;

using YAF.Web.Controls;

/// <summary>
/// The SPAM Event Log Page.
/// </summary>
public partial class SpamLog : AdminPage
{
    private readonly StackTraceBeautify.StackTraceBeautify beautify;

    /// <summary>
    /// Initializes a new instance of the <see cref="SpamLog"/> class.
    /// </summary>
    public SpamLog()
        : base("ADMIN_EVENTLOG", ForumPages.Admin_SpamLog)
    {
        this.beautify = new StackTraceBeautify.StackTraceBeautify();
    }

    /// <summary>
    /// Delete Selected Event Log Entry
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    protected void DeleteAllClick(object sender, EventArgs e)
    {
        // only the spam entries of the board
        this.GetRepository<Types.Models.EventLog>().DeleteBoardEntries(
            this.PageBoardContext.PageBoardID,
            spamOnly: true,
            includeGlobal: this.PageBoardContext.PageUser.UserFlags.IsHostAdmin);

        // re-bind controls
        this.BindData();
    }

    /// <summary>
    /// Raises the <see cref="E:System.Web.UI.Control.Init" /> event.
    /// </summary>
    /// <param name="e">An <see cref="T:System.EventArgs" /> object that contains the event data.</param>
    protected override void OnInit(EventArgs e)
    {
        this.List.ItemCommand += this.ListItemCommand;

        base.OnInit(e);
    }

    /// <summary>
    /// The On PreRender event.
    /// </summary>
    /// <param name="e">
    /// the Event Arguments
    /// </param>
    protected override void OnPreRender(EventArgs e)
    {
        this.PageBoardContext.PageElements.RegisterJsBlock(
            "collapseToggleJs",
            JavaScriptBlocks.CollapseToggleJs(
                this.GetText("ADMIN_EVENTLOG", "HIDE"),
                this.GetText("ADMIN_EVENTLOG", "SHOW")));

        base.OnPreRender(e);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    protected void Page_Load(object sender, EventArgs e)
    {
        // do it only once, not on post-backs
        if (this.IsPostBack)
        {
            return;
        }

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

        var ci = this.Get<ILocalization>().Culture;

        if (this.PageBoardContext.BoardSettings.UseFarsiCalender && ci.IsFarsiCulture())
        {
            // the smallest persian date (1/01/02) was read as 1401/01/02 (2022)
            this.SinceDate.Text = PersianDateConverter
                .ToPersianDate(DateTime.UtcNow.AddDays(-this.PageBoardContext.BoardSettings.EventLogMaxDays))
                .ToString("d");
            this.ToDate.Text = PersianDateConverter.ToPersianDate(PersianDate.Now).ToString("d");
        }
        else
        {
            this.SinceDate.Text = DateTime.UtcNow.AddDays(-this.PageBoardContext.BoardSettings.EventLogMaxDays).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            this.SinceDate.TextMode = TextBoxMode.Date;

            this.ToDate.Text = DateTime.UtcNow.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            this.ToDate.TextMode = TextBoxMode.Date;
        }

        // bind data to controls
        this.BindData();
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddRoot();

        // administration index second
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_SPAMLOG", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Handles the PageChange event of the PagerTop control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="System.EventArgs" /> instance containing the event data.</param>
    protected void PagerTopPageChange(object sender, EventArgs e)
    {
        // rebind
        this.BindData();
    }

    /// <summary>
    /// Handles the Click event of the ApplyButton control.
    /// </summary>
    /// <param name="source">The source of the event.</param>
    /// <param name="eventArgs">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    protected void ApplyButtonClick(object source, EventArgs eventArgs)
    {
        // the search starts on the first page (the shown page may not exist with it)
        this.PagerTop.CurrentPageIndex = 0;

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
        // the search starts on the first page (the shown page may not exist with it)
        this.PagerTop.CurrentPageIndex = 0;

        this.BindData();
    }

    /// <summary>
    /// Renders the UserLink
    /// </summary>
    /// <param name="item">
    /// The item.
    /// </param>
    /// <returns>
    /// The <see cref="string"/>.
    /// </returns>
    protected string UserLink(PagedEventLog item)
    {
        if (item.UserID == 0 || item.UserID == this.PageBoardContext.GuestUserID)
        {
            return string.Empty;
        }

        var userLink = new UserLink
                           {
                               UserID = item.UserID,
                               Suspended = item.Suspended,
                               Style = item.UserStyle,
                               ReplaceName = this.PageBoardContext.BoardSettings.EnableDisplayName ? item.DisplayName : item.Name
                           };

        return userLink.RenderToString();
    }

    /// <summary>
    /// Formats the stack trace.
    /// </summary>
    /// <param name="input">The json input stack trace string</param>
    /// <returns>System.String.</returns>
    protected string FormatStackTrace(string input)
    {
        try
        {
            dynamic json = JsonConvert.DeserializeObject(input);

            try
            {
                var addressLink = this.HtmlEncode(string.Format(this.PageBoardContext.BoardSettings.IPInfoPageURL, json.UserIP));

                var exceptionSource = ((string)json.ExceptionSource).IsSet() ?
                    $"""<span class="badge text-light-emphasis bg-light-subtle m-1"><i class="fa-solid fa-code me-1"></i>{this.HtmlEncode((string)json.ExceptionSource)}</span>"""
                    : "";

                var url = ((string)json.Url).IsSet()
                              ? $"""<span class="badge text-bg-secondary m-1"><i class="fa-solid fa-globe me-1"></i>{this.HtmlEncode((string)json.Url)}</span>"""
                              : "";

                var userIp = ((string)json.UserIP).IsSet()
                                  ? $"""<span class="badge text-bg-info m-1"><i class="fa-solid fa-desktop me-1"></i><a href="{addressLink}" target="_blank">{this.HtmlEncode((string)json.UserIP)}</a></span>"""
                                  : "";

                var userAgent = ((string)json.UserAgent).IsSet()
                                     ? $"""<span class="badge text-bg-secondary m-1"><i class="fa-solid fa-computer me-1"></i>{this.HtmlEncode((string)json.UserAgent)}</span>"""
                                     : "";

                return $"""
                        <h6 class="card-subtitle">{this.HtmlEncode((string)json.Message)}</h6><h5>{userIp}{url}{exceptionSource}{userAgent}</h5><div>{this.HtmlEncode((string)json.ExceptionMessage)}</div>
                                                 <div>{this.beautify.Beautify(this.HtmlEncode((string)json.ExceptionStackTrace ?? string.Empty))}</div>
                        """;
            }
            catch (Exception)
            {
                return this.beautify.Beautify(this.HtmlEncode(input));
            }
        }
        catch (JsonReaderException)
        {
            return this.beautify.Beautify(this.HtmlEncode(input));
        }
    }

    /// <summary>
    /// Populates data source and binds data to controls.
    /// </summary>
    private void BindData()
    {
        var baseSize = this.PageSize.SelectedValue.ToType<int>();
        var currentPageIndex = this.PagerTop.CurrentPageIndex;
        this.PagerTop.PageSize = baseSize;

        var sinceDate = DateTime.UtcNow.AddDays(-this.PageBoardContext.BoardSettings.EventLogMaxDays);
        var toDate = DateTime.UtcNow;

        var ci = this.Get<ILocalization>().Culture;

        if (this.SinceDate.Text.IsSet())
        {
            if (this.PageBoardContext.BoardSettings.UseFarsiCalender && ci.IsFarsiCulture())
            {
                // a value that is no date keeps the default
                try
                {
                    sinceDate = PersianDateConverter.ToGregorianDateTime(
                        new PersianDate(this.SinceDate.Text.PersianNumberToEnglish()));
                }
                catch (Exception)
                {
                    // the default
                }
            }
            else
            {
                // a value that is no date keeps the default
                if (DateTimeHelper.TryReadDateField(this.SinceDate.Text, ci, out var since))
                {
                    sinceDate = since;
                }
            }
        }

        if (this.ToDate.Text.IsSet())
        {
            if (this.PageBoardContext.BoardSettings.UseFarsiCalender && ci.IsFarsiCulture())
            {
                // a value that is no date keeps the default
                try
                {
                    toDate = PersianDateConverter.ToGregorianDateTime(
                        new PersianDate(this.ToDate.Text.PersianNumberToEnglish()));
                }
                catch (Exception)
                {
                    // the default
                }
            }
            else
            {
                // a value that is no date keeps the default
                if (DateTimeHelper.TryReadDateField(this.ToDate.Text, ci, out var to))
                {
                    toDate = to;
                }
            }
        }

        // list event for this board
        var list = this.GetRepository<Types.Models.EventLog>()
            .ListPaged(
                this.PageBoardContext.PageBoardID,
                this.PageBoardContext.BoardSettings.EventLogMaxMessages,
                this.PageBoardContext.BoardSettings.EventLogMaxDays,
                currentPageIndex,
                baseSize,
                sinceDate,
                toDate.AddDays(1).AddMinutes(-1),
                null,
                true);

        this.List.DataSource = list;

        this.PagerTop.Count = list?.FirstOrDefault()?.TotalRows ?? 0;

        // bind data to controls
        this.DataBind();

        if (this.List.Items.Count == 0)
        {
            this.NoInfo.Visible = true;
        }
    }

    /// <summary>
    /// Handles single record commands in a repeater.
    /// </summary>
    /// <param name="source">The source of the event.</param>
    /// <param name="e">The <see cref="System.Web.UI.WebControls.RepeaterCommandEventArgs"/> instance containing the event data.</param>
    private void ListItemCommand(object source, RepeaterCommandEventArgs e)
    {
        // what command are we serving?
        switch (e.CommandName)
        {
            // delete log entry
            case "delete":

                // delete just this particular log entry
                this.GetRepository<Types.Models.EventLog>().DeleteBoardEntries(
                    this.PageBoardContext.PageBoardID,
                    e.CommandArgument.ToType<int>(),
                    true,
                    this.PageBoardContext.PageUser.UserFlags.IsHostAdmin);

                // re-bind controls
                this.BindData();
                break;
        }
    }
}