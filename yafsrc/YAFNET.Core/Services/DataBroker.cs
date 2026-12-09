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

using System.Threading.Tasks;

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.Data.Common;

using Microsoft.Extensions.Logging;

using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Model;

/// <summary>
///     Database operations of several steps, some of them cached: the page load data of a request, the lazy data
///     of a user, the board layout, the topics of the digest and the moderators.
/// </summary>
public class DataBroker : IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="DataBroker"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    /// <param name="boardSettings">
    /// The board settings.
    /// </param>
    /// <param name="dataCache">
    /// The data cache.
    /// </param>
    public DataBroker(
        IServiceLocator serviceLocator,
        BoardSettings boardSettings,
        IDataCache dataCache)
    {
        this.ServiceLocator = serviceLocator;
        this.BoardSettings = boardSettings;
        this.DataCache = dataCache;
    }

    /// <summary>
    /// Gets or sets the board settings.
    /// </summary>
    /// <value>
    /// The board settings.
    /// </value>
    public BoardSettings BoardSettings { get; set; }

    /// <summary>
    ///     Gets or sets the data cache.
    /// </summary>
    public IDataCache DataCache { get; set; }

    /// <summary>
    ///     Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    ///     Gets the lazy loaded data of a user (unread messages and notifications, friend requests, suspension,
    ///     time zone...), cached for the lazy data cache timeout of the board.
    /// </summary>
    /// <param name="userId"> The user ID. </param>
    /// <returns> The lazy data of the user. </returns>
    public Task<UserLazyData> ActiveUserLazyDataAsync(int userId)
    {
        // get a row with user lazy data...
        return this.DataCache.GetOrSetAsync(
            string.Format(Constants.Cache.ActiveUserLazyData, userId),
            () =>
                this.GetRepository<User>().LazyDataAsync(
                    userId,
                    BoardContext.Current.PageBoardID,
                    this.BoardSettings.EnableBuddyList,
                    this.BoardSettings.AllowPrivateMessages,
                    this.BoardSettings.EnableAlbum),
            TimeSpan.FromMinutes(this.BoardSettings.ActiveUserLazyDataCacheTimeout));
    }

    /// <summary>
    /// Gets the forums of the forum index (with their read state) a user can see. An error returns an empty list.
    /// </summary>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <param name="pageIndex">
    /// The Current Page Index
    /// </param>
    /// <param name="pageSize">
    /// The Number of items to retrieve.
    /// </param>
    /// <param name="categoryId">
    /// The id of the category; <see langword="null"/> or 0 for all categories.
    /// </param>
    /// <param name="parentId">
    /// The id of the parent forum (for its sub forums); <see langword="null"/> for the forums of the categories.
    /// </param>
    /// <returns>
    /// The forums of the page; an empty list if they can't be loaded (the error is logged).
    /// </returns>
    public async Task<List<ForumRead>> BoardLayoutAsync(
        int boardId,
        int userId,
        int pageIndex,
        int pageSize,
        int? categoryId,
        int? parentId)
    {
        try
        {
            if (categoryId is 0)
            {
                categoryId = null;
            }

            return await this.GetRepository<Forum>().ListReadAsync(
                boardId,
                userId,
                categoryId,
                parentId,
                this.BoardSettings.UseReadTrackingByDatabase,
                pageIndex,
                pageSize);
        }
        catch (Exception ex)
        {
            // the page shows no forums, the reason is in the event log
            this.Get<ILogger<DataBroker>>().Error(ex, "Loading the forums of the board failed");

            return [];
        }
    }

    /// <summary>
    /// Gets the page load data of a request and updates the active user: the user (the guest user if
    /// <paramref name="userKey"/> is not set or not found), the access rights and the category, forum, topic and
    /// message of the page (the forum and topic are taken from the message, the category from the forum).
    /// </summary>
    /// <param name="sessionId">
    /// The session id.
    /// </param>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="userKey">
    /// The id of the ASP.NET Identity user, <see langword="null"/> for a guest.
    /// </param>
    /// <param name="ip">
    /// The IP Address.
    /// </param>
    /// <param name="path">
    ///  The portion of the request path that identifies the requested resource.
    /// </param>
    /// <param name="referer">
    /// The referer.
    /// </param>
    /// <param name="country">
    /// The country.
    /// </param>
    /// <param name="forumPage">
    /// The forum page name.
    /// </param>
    /// <param name="browser">
    /// The browser.
    /// </param>
    /// <param name="platform">
    /// The platform.
    /// </param>
    /// <param name="userAgent">
    /// The user agent string.
    /// </param>
    /// <param name="categoryId">
    /// The category Id.
    /// </param>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    /// <param name="messageId">
    /// The message Id.
    /// </param>
    /// <param name="isCrawler">
    /// Whether the request comes from a search engine crawler.
    /// </param>
    /// <param name="doNotTrack">
    /// Whether the request is not tracked in the active users.
    /// </param>
    /// <param name="keepLocation">
    /// The request is no visit of a page (a request of the script of an open page, e.g. the api): the active user
    /// keeps the page, the forum and the topic of the last visit.
    /// </param>
    /// <returns>
    /// The page load data (access rights), the user, category, forum, topic and message of the page.
    /// </returns>
    public Tuple<PageLoad, User, Category, Forum, Topic, Message> GetPageLoad(
        string sessionId,
        int boardId,
        string userKey,
        string ip,
        string path,
        string referer,
        string country,
        string forumPage,
        string browser,
        string platform,
        string userAgent,
        int? categoryId,
        int? forumId,
        int? topicId,
        int? messageId,
        bool isCrawler,
        bool doNotTrack,
        bool keepLocation = false)
    {
        int userId;
        bool isGuest;
        DateTime? previousVisit = null;
        User currentUser;
        var activeUpdate = false;

        // -- set IsActiveNow ActiveFlag - it's a default
        var activeFlags = new ActiveFlags { IsActiveNow = true };

        // -- find a guest id should do it every time to be sure that guest access rights are in ActiveAccess table
        var guestUser = this.Get<IAspNetUsersHelper>().GuestUser(boardId);

        if (userKey == null)
        {
            currentUser = guestUser;

            // -- this is a guest
            userId = guestUser.ID;
            previousVisit = guestUser.LastVisit;
            isGuest = true;

            // -- set IsGuest ActiveFlag  1 | 2
            activeFlags.IsGuest = true;

            // -- crawlers are always guests
            if (isCrawler)
            {
                // -- set IsCrawler ActiveFlag
                activeFlags.IsCrawler = true;
            }
        }
        else
        {
            currentUser = this.GetRepository<User>()
                .GetSingle(u => u.BoardID == boardId && u.ProviderUserKey == userKey);

            if (currentUser != null)
            {
                userId = currentUser.ID;

                isGuest = false;

                // make sure that registered users are not crawlers
                isCrawler = false;

                // -- set IsRegistered ActiveFlag
                activeFlags.IsRegistered = true;
            }
            else
            {
                currentUser = guestUser;

                // -- this is a guest
                userId = guestUser.ID;
                previousVisit = guestUser.LastVisit;
                isGuest = true;

                // -- set IsGuest ActiveFlag  1 | 2
                activeFlags = 3;

                // -- crawlers are always guests
                if (isCrawler)
                {
                    // -- set IsCrawler ActiveFlag
                    activeFlags.IsCrawler = true;
                }
            }
        }

        // -- Check valid ForumID
        var forum = forumId is > 0 ? this.GetRepository<Forum>().GetById(forumId.Value) : null;

        if (forum == null)
        {
            forumId = null;
        }

        // -- Check valid CategoryID
        var category = categoryId is > 0 ? this.GetRepository<Category>().GetById(categoryId.Value) : null;

        if (category == null)
        {
            categoryId = null;
        }

        // -- Check valid MessageID
        if (messageId is 0)
        {
            messageId = null;
        }

        // -- Check valid TopicID
        if (topicId is 0)
        {
            topicId = null;
        }

        Topic topic = null;
        Message message = null;

        // -- update active access
        // -- ensure that access right are in place
        this.GetRepository<ActiveAccess>().InsertPageAccess(boardId, userId, isGuest);

        if (userId != guestUser.ID)
        {
            // -- ensure that guest access right are in place
            this.GetRepository<ActiveAccess>().InsertPageAccess(boardId, guestUser.ID, true);
        }

        // -- find the ForumID/TopicID of the message (also when the request sends others: the access is
        // -- checked for the forum, a forum id of another forum must not give access to the message/topic)
        if (messageId.HasValue)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            var id = messageId;
            expression.Join<Topic>((m, t) => t.ID == m.TopicID).Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                .Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                .Where<Message, Category>((m, c) => m.ID == id.Value && c.BoardID == boardId && (c.Flags & 1) == 1);

            var result = this.GetRepository<ActiveAccess>().DbAccess.Execute(
                db => db.Connection.SelectMulti<Message, Topic, Forum, Category>(expression)).FirstOrDefault();

            if (result != null)
            {
                message = result.Item1;

                categoryId = result.Item3.CategoryID;
                category = result.Item4;

                forumId = result.Item3.ID;
                forum = result.Item3;

                topicId = result.Item1.TopicID;
                topic = result.Item2;
            }
        }

        if (topicId.HasValue && topic is null)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            var id = topicId;
            expression.Join<Forum>((t, f) => f.ID == t.ForumID)
                .Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                .Where<Topic, Category>((t, c) => t.ID == id.Value && c.BoardID == boardId && (c.Flags & 1) == 1)
                .Select<Topic, Forum, Message>((t, f, m) => new { f.CategoryID, t.ForumID });

            var result = this.GetRepository<ActiveAccess>().DbAccess
                .Execute(db => db.Connection.SelectMulti<Topic, Forum, Category>(expression)).FirstOrDefault();

            if (result != null)
            {
                categoryId = result.Item2.CategoryID;
                category = result.Item3;

                forumId = result.Item1.ForumID;
                forum = result.Item2;

                topic = result.Item1;
            }
            else
            {
                topicId = null;
            }
        }

        if (forumId.HasValue && !categoryId.HasValue)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

            var id = forumId;
            expression.Join<Category>((f, c) => c.ID == f.CategoryID)
                .Where<Forum, Category>((f, c) => f.ID == id.Value && c.BoardID == boardId).Take(1);

            var result = this.GetRepository<ActiveAccess>().DbAccess
                .Execute(db => db.Connection.Single<Category>(expression));

            if (result != null)
            {
                category = result;
            }
            else
            {
                forumId = null;
            }
        }

        // -- get previous visit
        if (!isGuest)
        {
            previousVisit = currentUser.LastVisit;

            if (forumId is null or 0)
            {
                // -- update last visit
                this.GetRepository<User>().UpdateOnly(
                    () => new User { LastVisit = DateTime.UtcNow, IP = ip },
                    u => u.ID == userId);
            }
        }

        if (!doNotTrack)
        {
            void UpdateSession()
            {
                // a request that is no visit of a page (e.g. the hover card of a user name, the refresh of the board
                // index) keeps the location of the last page (the user stays in "users browsing this topic")
                if (keepLocation)
                {
                    this.GetRepository<Active>().UpdateOnly(
                        () => new Active {
                            UserID = userId,
                            IP = ip,
                            LastActive = DateTime.UtcNow,
                            Browser = browser,
                            Platform = platform,
                            UserAgent = userAgent,
                            Flags = activeFlags.BitValue
                        },
                        a => a.SessionID == sessionId && a.BoardID == boardId);

                    return;
                }

                this.GetRepository<Active>().UpdateOnly(
                    () => new Active {
                        UserID = userId,
                        IP = ip,
                        LastActive = DateTime.UtcNow,
                        Referer = referer,
                        Path = path,
                        Country = country,
                        ForumID = forumId,
                        TopicID = topicId,
                        Browser = browser,
                        Platform = platform,
                        UserAgent = userAgent,
                        ForumPage = forumPage,
                        Flags = activeFlags.BitValue
                    },
                    a => a.SessionID == sessionId && a.BoardID == boardId);
            }

            // -- crawlers send a new session id with every request, they are found by browser and ip
            var exists = isCrawler
                ? this.GetRepository<Active>().Exists(
                    x => x.BoardID == boardId && x.Browser == browser && x.IP == ip && (x.Flags & 8) == 8)
                : this.GetRepository<Active>().Exists(x => x.BoardID == boardId && x.SessionID == sessionId);

            if (exists)
            {
                if (!isCrawler)
                {
                    // -- user is not a crawler - use his session id
                    UpdateSession();
                }
                else
                {
                    // -- search crawler by other parameters then session id
                    this.GetRepository<Active>().UpdateOnly(
                        () => new Active {
                            UserID = userId,
                            IP = ip,
                            LastActive = DateTime.UtcNow,
                            Referer = referer,
                            Path = path,
                            Country = country,
                            ForumID = forumId,
                            TopicID = topicId,
                            Browser = browser,
                            Platform = platform,
                            UserAgent = userAgent,
                            ForumPage = forumPage,
                            Flags = activeFlags.BitValue
                        },
                        a => a.Browser == browser && a.IP == ip && a.BoardID == boardId && (a.Flags & 8) == 8);
                }
            }
            else
            {
                try
                {
                    // -- we set @ActiveFlags ready flags
                    this.GetRepository<Active>().Insert(
                        new Active {
                            UserID = userId,
                            SessionID = sessionId,
                            BoardID = boardId,
                            IP = ip,
                            Login = DateTime.UtcNow,
                            LastActive = DateTime.UtcNow,
                            Referer = referer,
                            Path = path,
                            Country = country,
                            ForumID = forumId,
                            TopicID = topicId,
                            Browser = browser,
                            Platform = platform,
                            UserAgent = userAgent,
                            ForumPage = forumPage,
                            Flags = activeFlags.BitValue
                        });
                }
                catch (DbException) when (!isCrawler && this.GetRepository<Active>().Exists(
                                              x => x.BoardID == boardId && x.SessionID == sessionId))
                {
                    // -- a parallel request of the same session (e.g. the first page and its requests)
                    // -- inserted the row after the check above
                    UpdateSession();
                }

                // -- update max user stats
                this.GetRepository<Registry>().UpdateMaxStats(boardId);

                // -- parameter to update active users cache if this is a new user
                if (!isGuest)
                {
                    activeUpdate = true;
                }
            }

            // -- remove duplicate users
            if (!isGuest)
            {
                this.GetRepository<Active>().Delete(
                    x => x.UserID == userId && x.BoardID == boardId && x.SessionID != sessionId);
            }
        }

        // -- return information
        var pageLoad = this.SelectPageLoad(userId, forumId, activeUpdate, previousVisit, isCrawler, guestUser.ID);

        if (pageLoad is null)
        {
            // -- the access rows were cleared (by a change of the groups/access masks) after they were checked
            this.GetRepository<ActiveAccess>().InsertPageAccess(boardId, userId, isGuest);

            pageLoad = this.SelectPageLoad(userId, forumId, activeUpdate, previousVisit, isCrawler, guestUser.ID);
        }

        return Tuple.Create(pageLoad, currentUser, category, forum, topic, message);
    }

    /// <summary>
    /// Selects the page load data (the access rights) of the user.
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="activeUpdate">if set to <c>true</c> the active users cache needs to be updated.</param>
    /// <param name="previousVisit">The previous visit.</param>
    /// <param name="isCrawler">if set to <c>true</c> the user is a crawler.</param>
    /// <param name="guestUserId">The guest user identifier.</param>
    /// <returns>Returns the page load data, or null if the user has no access rows.</returns>
    private PageLoad SelectPageLoad(
        int userId,
        int? forumId,
        bool activeUpdate,
        DateTime? previousVisit,
        bool isCrawler,
        int guestUserId)
    {
        return this.GetRepository<ActiveAccess>().DbAccess.Execute(
            db =>
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<ActiveAccess>();

                if (forumId.HasValue)
                {
                    expression.Where<ActiveAccess>(x => x.UserID == userId && x.ForumID == forumId.Value);
                }
                else
                {
                    expression.Where<ActiveAccess>(x => x.UserID == userId && x.ForumID == 0);
                }

                // -- is Moderator Any
                var isModeratorAnyExpression = OrmLiteConfig.DialectProvider.SqlExpression<ActiveAccess>();

                isModeratorAnyExpression.Where(x => x.UserID == userId && x.ModeratorAccess);

                var isModeratorAnySql = isModeratorAnyExpression.Select(Sql.Count("1"))
                    .ToMergedParamsSelectStatement();

                // -- Upload Access
                var uploadAccessExpression = OrmLiteConfig.DialectProvider.SqlExpression<UserGroup>();

                var uploadAccessSql = uploadAccessExpression
                    .Join<Group>((a, b) => b.ID == a.GroupID && (b.Flags & 64) == 64)
                    .Where<UserGroup>(a => a.UserID == userId).Select(Sql.Count("1"))
                    .ToMergedParamsSelectStatement();

                // -- Download Access
                var downloadAccessExpression = OrmLiteConfig.DialectProvider.SqlExpression<UserGroup>();

                var downloadAccessSql = downloadAccessExpression
                    .Join<Group>((a, b) => b.ID == a.GroupID && (b.Flags & 128) == 128)
                    .Where<UserGroup>(a => a.UserID == userId).Select(Sql.Count("1"))
                    .ToMergedParamsSelectStatement();

                // -- Last Posted
                var lastPostedExpression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

                var lastPostedExpressionSql = lastPostedExpression
                    .Where(a => a.UserID == userId).Select(x => x.Posted).OrderByDescending(x => x.Posted).Take(1)
                    .ToMergedParamsSelectStatement();

                expression.Take(1).Select<ActiveAccess>(
                    x => new {
                        ActiveUpdate = activeUpdate,
                        PreviousVisit = previousVisit,
                        x.BoardID,
                        x.DeleteAccess,
                        x.EditAccess,
                        x.ForumID,
                        x.IsAdmin,
                        x.IsForumModerator,
                        x.IsGuestX,
                        x.LastActive,
                        x.ModeratorAccess,
                        x.PollAccess,
                        x.PostAccess,
                        x.PriorityAccess,
                        x.ReadAccess,
                        x.ReplyAccess,
                        x.UserID,
                        x.VoteAccess,
                        IsModeratorAny =
                            Sql.Custom(
                                $"sign({OrmLiteConfig.DialectProvider.IsNullFunction(isModeratorAnySql, 0)})"),
                        IsCrawler = isCrawler,
                        GuestUserId = guestUserId,
                        UploadAccess =
                            Sql.Custom(
                                $"sign({OrmLiteConfig.DialectProvider.IsNullFunction(uploadAccessSql, 0)})"),
                        DownloadAccess = Sql.Custom(
                            $"sign({OrmLiteConfig.DialectProvider.IsNullFunction(downloadAccessSql, 0)})"),
                        LastPosted = Sql.Custom($"({lastPostedExpressionSql})")
                    });

                return db.Connection.Single<PageLoad>(expression);
            });
    }

    /// <summary>
    /// Gets the topics of the digest email of a user: the topics of the forums the user can read with posts since a date.
    /// </summary>
    /// <param name="boardId"> The board Id. </param>
    /// <param name="userId"> The user Id. </param>
    /// <param name="timeFrame"> The date since when the topics have new posts. </param>
    /// <param name="maxCount"> The maximum number of topics per forum. </param>
    /// <returns> The topics. </returns>
    public List<PagedTopic> GetDigestTopics(int boardId, int userId, DateTime timeFrame, int maxCount)
    {
        // If the user is not logged in (Active Access Table is empty), we need to make sure the Active Access Tables are set
        this.GetRepository<ActiveAccess>().InsertPageAccess(boardId, userId, false);

        var forums = this.GetRepository<Forum>().ListAllWithAccess(boardId, userId);

        var topics = new List<PagedTopic>();

        // get topics for all forums...
        forums.ForEach(
            forum =>
                {
                    var forum1 = forum.Item1;

                    // add topics
                    var forumTopics = this.GetRepository<Topic>().ListPaged(
                        forum1.ID,
                        userId,
                        timeFrame,
                        0,
                        maxCount,
                        false);

                    // filter first...
                    topics.AddRange([.. forumTopics.Where(x => x.LastPosted >= timeFrame)]);
                });

        return topics;
    }

    /// <summary>
    ///     Gets the moderators of the forums (users and groups), cached for the moderators cache timeout of the board.
    /// </summary>
    /// <returns> The moderators. </returns>
    public Task<List<SimpleModerator>> GetModeratorsAsync()
    {
        return this.DataCache.GetOrSetAsync(
            Constants.Cache.ForumModerators,
            () => this.GetRepository<User>().GetForumModeratorsAsync(),
            TimeSpan.FromMinutes(this.Get<BoardSettings>().BoardModeratorsCacheTimeout));
    }
}