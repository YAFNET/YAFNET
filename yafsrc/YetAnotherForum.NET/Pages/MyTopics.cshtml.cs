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

namespace YAF.Pages;

using System.Collections.Generic;
using System.Linq;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The my topics page.
/// </summary>
public class MyTopicsModel : ForumPageRegistered
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public MyTopicsInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the topic list.
    /// </summary>
    /// <value>The topic list.</value>
    public List<PagedTopic> TopicList { get; set; }

    /// <summary>
    /// Gets or sets the since select items.
    /// </summary>
    /// <value>The since.</value>
    [BindProperty]
    public List<SelectListItem> Since { get; set; }

    /// <summary>
    /// Gets or sets the topic mode.
    /// </summary>
    /// <value>The topic mode.</value>
    [BindProperty]
    public List<SelectListItem> TopicMode { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="MyTopicsModel"/> class.
    /// </summary>
    public MyTopicsModel()
        : base("MYTOPICS", ForumPages.MyTopics)
    {
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.PageBoardContext.PageUser.DisplayOrUserName(), this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));

        this.PageBoardContext.PageLinks.AddLink(this.GetText("MEMBERTITLE"), string.Empty);
    }

    /// <summary>
    /// Shows the page: the active topics since the last visit, or the list of the mode (the Unread button of the
    /// board opens the unread topics).
    /// </summary>
    /// <param name="mode">The list (the value of <see cref="TopicListMode"/>).</param>
    public void OnGet(int? mode = null)
    {
        var listMode = mode.HasValue && Enum.IsDefined(typeof(TopicListMode), mode.Value)
                           ? (TopicListMode)mode.Value
                           : TopicListMode.Active;

        this.Input = new MyTopicsInputModel
        {
            TopicModeValue = (int)listMode,
            SinceValue = GetDefaultSince(listMode)
        };

        this.BindData();
    }

    /// <summary>
    /// Called when [post].
    /// </summary>
    public void OnPost()
    {
        this.BindData();
    }

    /// <summary>
    /// Shows a list (the tabs): the active topics since the last visit, the other lists all topics (most of them are
    /// older than the last visit, the list was empty).
    /// </summary>
    /// <param name="mode">The list (the value of <see cref="TopicListMode"/>, it comes from the client).</param>
    public void OnPostMode(int mode)
    {
        var listMode = Enum.IsDefined(typeof(TopicListMode), mode) ? (TopicListMode)mode : TopicListMode.Active;

        this.ModelState.Clear();

        this.Input.TopicModeValue = (int)listMode;
        this.Input.SinceValue = GetDefaultSince(listMode);

        this.BindData();
    }

    /// <summary>
    /// Shows all topics of the list (the button of an empty list).
    /// </summary>
    public void OnPostShowAll()
    {
        this.ModelState.Clear();

        this.Input.SinceValue = 9999;

        this.BindData();
    }

    /// <summary>
    /// The bind data.
    /// </summary>
    public void BindData()
    {
        this.LoadControls();

        this.TopicList = this.GetTopicsList(
            this.Input.TopicModeValue,
            this.GetSinceDate(this.Input.SinceValue),
            this.PageBoardContext.PageIndex,
            this.Size);
    }

    /// <summary>
    /// Loads more Topics for infinite scrolling.
    /// </summary>
    /// <param name="pageIndex">
    /// The zero-based page index to load ("page" is the route value of the razor page).
    /// </param>
    /// <param name="mode">
    /// The topic list mode, mirrors <see cref="MyTopicsInputModel.TopicModeValue"/>.
    /// </param>
    /// <param name="show">
    /// The since-date filter, mirrors <see cref="MyTopicsInputModel.SinceValue"/>.
    /// </param>
    /// <param name="size">
    /// The page size to load.
    /// </param>
    public IActionResult OnGetLoadMoreTopics(int pageIndex, int mode, int show, int size)
    {
        // the values come from the client (the page offers at most 50 entries)
        // "page" is the route value of the razor page (its path), the query value of the page index is "pageIndex"
        var page = Math.Max(pageIndex, 0);
        size = Math.Clamp(size, 1, 100);

        var topics = this.GetTopicsList(mode, this.GetSinceDate(show), page, size);

        return new PartialViewResult
        {
            ViewName = "_TopicsListItems", ViewData = new ViewDataDictionary<List<PagedTopic>>(this.ViewData, topics)
        };
    }

    /// <summary>
    /// Computes the since-date filter for the given dropdown value.
    /// </summary>
    /// <param name="sinceValue">
    /// The selected "since" dropdown value.
    /// </param>
    private DateTime GetSinceDate(int sinceValue)
    {
        if (sinceValue == 0)
        {
            // filter topics since last visit
            return this.Get<ISessionService>().LastVisit ?? DateTime.UtcNow;
        }

        // the value comes from the client, a huge value would be out of the date range
        return sinceValue switch
        {
            // decrypt selected option
            9999 => DateTimeHelper.SqlDbMinTime(),
            > 0 => DateTime.UtcNow.AddDays(-Math.Min(sinceValue, 36500)),
            < 0 => DateTime.UtcNow.AddHours(Math.Max(sinceValue, -876000)),
            _ => DateTime.UtcNow
        };
    }

    /// <summary>
    /// Gets the topics list for the given mode/filter/paging.
    /// </summary>
    /// <param name="modeValue">
    /// The topic list mode, mirrors <see cref="MyTopicsInputModel.TopicModeValue"/>.
    /// </param>
    /// <param name="sinceDate">
    /// The since-date filter.
    /// </param>
    /// <param name="pageIndex">
    /// The zero-based page index to load.
    /// </param>
    /// <param name="size">
    /// The page size to load.
    /// </param>
    private List<PagedTopic> GetTopicsList(int modeValue, DateTime sinceDate, int pageIndex, int size)
    {
        return modeValue.ToEnum<TopicListMode>() switch
        {
            TopicListMode.Active => this.GetRepository<Topic>()
                .ListActivePaged(this.PageBoardContext.PageUserID, sinceDate, DateTime.UtcNow, pageIndex,
                    size, this.PageBoardContext.BoardSettings.UseReadTrackingByDatabase),
            TopicListMode.Unanswered => this.GetRepository<Topic>()
                .ListUnansweredPaged(this.PageBoardContext.PageUserID, sinceDate, DateTime.UtcNow,
                    pageIndex, size, this.PageBoardContext.BoardSettings.UseReadTrackingByDatabase),
            TopicListMode.Watch => this.GetRepository<Topic>()
                .ListWatchedPaged(this.PageBoardContext.PageUserID, sinceDate, DateTime.UtcNow, pageIndex,
                    size, this.PageBoardContext.BoardSettings.UseReadTrackingByDatabase),
            TopicListMode.User => this.GetRepository<Topic>()
                .ListByUserPaged(this.PageBoardContext.PageUserID, sinceDate, DateTime.UtcNow, pageIndex,
                    size, this.PageBoardContext.BoardSettings.UseReadTrackingByDatabase),
            TopicListMode.Unread => this.PageBoardContext.BoardSettings.UseReadTrackingByDatabase
                                        ? this.GetRepository<Topic>().ListUnreadPaged(
                                            this.PageBoardContext.PageUserID,
                                            sinceDate,
                                            DateTime.UtcNow,
                                            pageIndex,
                                            size,
                                            true)
                                        : this.GetSessionUnreadTopics(sinceDate, pageIndex, size),

            // the mode comes from the client
            _ => []
        };
    }

    /// <summary>
    /// Gets the default time of a list: the active topics since the last visit, the unread topics of the last month
    /// (without a read tracking every older topic is unread), the other lists all topics.
    /// </summary>
    /// <param name="mode">The list.</param>
    /// <returns>The value of the time select.</returns>
    private static int GetDefaultSince(TopicListMode mode)
    {
        return mode switch
        {
            TopicListMode.Active => 0,
            TopicListMode.Unread => 31,
            _ => 9999
        };
    }

    /// <summary>
    /// Gets the unread topics when the read tracking is kept in the session (not in the database): the active topics
    /// (at most 1000) with a last post newer than the time the topic or its forum was read.
    /// </summary>
    /// <param name="sinceDate">The since-date filter.</param>
    /// <param name="pageIndex">The zero-based page index.</param>
    /// <param name="size">The page size.</param>
    /// <returns>The unread topics of the page.</returns>
    private List<PagedTopic> GetSessionUnreadTopics(DateTime sinceDate, int pageIndex, int size)
    {
        var readTracking = this.Get<IReadTrackCurrentUser>();

        var unread = this.GetRepository<Topic>()
            .ListActivePaged(this.PageBoardContext.PageUserID, sinceDate, DateTime.UtcNow, 0, 1000, false)
            .Where(t => t.LastPosted > readTracking.GetForumTopicRead(t.ForumID, t.TopicID, null, null)).ToList();

        var page = unread.Skip(pageIndex * size).Take(size).ToList();

        page.ForEach(t => t.TotalRows = unread.Count);

        return page;
    }

    /// <summary>
    /// Mark all Topics in the List as Read
    /// </summary>
    public void OnPostMarkAll()
    {
        var since = this.GetSinceDate(this.Input.SinceValue);

        // all topics of the list, not only of the first page (the list loads the next pages when it is scrolled)
        var total = this.GetTopicsList(this.Input.TopicModeValue, since, 0, 1).FirstOrDefault()?.TotalRows ?? 0;

        if (total > 0)
        {
            this.GetTopicsList(this.Input.TopicModeValue, since, 0, total).ForEach(
                item => this.Get<IReadTrackCurrentUser>().SetTopicRead(item.TopicID));
        }

        this.BindData();
    }

    /// <summary>
    /// The load and bind controls.
    /// </summary>
    private void LoadControls()
    {
        this.PageSizeList = new SelectList(StaticDataHelper.PageEntries(), nameof(SelectListItem.Value), nameof(SelectListItem.Text));

        // Load Topic Mode
        this.TopicMode = [
            ..new SelectList(StaticDataHelper.TopicListModes(), nameof(SelectListItem.Value),
                nameof(SelectListItem.Text))
        ];

        this.InitSinceDropdown();
    }

    /// <summary>
    /// Initializes dropdown with options to filter results by date.
    /// </summary>
    private void InitSinceDropdown()
    {
        var lastVisit = this.Get<ISessionService>().LastVisit;

        this.Since = [
            new SelectListItem(
                this.GetTextFormatted(
                    "last_visit",
                    this.Get<IDateTimeService>().FormatDateTime(
                        lastVisit.HasValue && lastVisit.Value != DateTimeHelper.SqlDbMinTime()
                            ? lastVisit.Value
                            : DateTime.UtcNow)),
                "0"),
            // negative values for hours backward

            new SelectListItem(this.GetText("last_hour"), "-1"),
            new SelectListItem(this.GetText("last_two_hours"), "-2"),
            new SelectListItem(this.GetText("last_eight_hours"), "-8"),
            // positive values for days backward
            new SelectListItem(this.GetText("last_day"), "1"),
            new SelectListItem(this.GetText("last_two_days"), "2"),
            new SelectListItem(this.GetText("last_week"), "7"),
            new SelectListItem(this.GetText("last_two_weeks"), "14"),
            new SelectListItem(this.GetText("last_month"), "31"),
            new SelectListItem(this.GetText("show_all"), "9999")
        ];
    }
}