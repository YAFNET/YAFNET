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

namespace YAF.Core.Model;

using System;
using System.Collections.Generic;
using System.Linq.Expressions;

using Microsoft.Extensions.Logging;

using YAF.Types.Constants;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
///     The Topic repository extensions.
/// </summary>
public static class TopicRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Topic> repository)
    {
        /// <summary>
        /// Gets the topic that contains the message.
        /// </summary>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        /// <returns>
        /// The topic of the message, or <see langword="null"/> when the message doesn't exist.
        /// </returns>
        public Task<Topic> GetTopicFromMessageAsync(int messageId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<Topic>((m, t) => t.ID == m.TopicID).Where<Message>(m => m.ID == messageId).Take(1);

            return repository.DbAccess.ExecuteAsync(db => db.SingleAsync<Topic>(expression));
        }

        /// <summary>
        /// Attaches a poll to a topic.
        /// </summary>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        /// <param name="pollId">
        /// The poll id.
        /// </param>
        public void AttachPoll(int topicId, int pollId)
        {
            repository.UpdateOnly(() => new Topic { PollID = pollId }, t => t.ID == topicId);
        }

        /// <summary>
        /// Marks a message as the answer of the topic (replaces the current answer).
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        /// <param name="messageId">The message identifier.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task SetAnswerMessageAsync(int topicId,
            int messageId)
        {
            return repository.UpdateOnlyAsync(() => new Topic { AnswerMessageId = messageId }, t => t.ID == topicId);
        }

        /// <summary>
        /// Removes the answer message of the topic.
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task RemoveAnswerMessageAsync(int topicId)
        {
            return repository.UpdateOnlyAsync(() => new Topic { AnswerMessageId = null }, t => t.ID == topicId);
        }

        /// <summary>
        /// Gets the id of the message that is marked as the answer of the topic.
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        /// <returns>The answer message id, or <see langword="null"/> when the topic has no answer or doesn't exist.</returns>
        public int? GetAnswerMessage(int topicId)
        {
            var topic = repository.GetById(topicId);

            return topic?.AnswerMessageId;
        }

        /// <summary>
        /// Locks or unlocks the topic by saving its new flags.
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        /// <param name="flags">The new topic flags (with or without the locked flag).</param>
        public void Lock(int topicId, int flags)
        {
            repository.UpdateOnly(() => new Topic { Flags = flags }, t => t.ID == topicId);
        }

        /// <summary>
        /// Gets a page of the topics without replies (only the first post) in the forums the user can read,
        /// the newest first.
        /// </summary>
        /// <param name="pageUserId">
        /// The page user id.
        /// </param>
        /// <param name="sinceDate">
        /// Only topics with a last post after this date.
        /// </param>
        /// <param name="toDate">
        /// Only topics with a last post before this date.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates whether the list should contain the dates the user last read the topic and its forum.
        /// </param>
        /// <returns>
        /// The unanswered topics of the page.
        /// </returns>
        public List<PagedTopic> ListUnansweredPaged(int pageUserId,
            DateTime sinceDate,
            DateTime toDate,
            int pageIndex,
            int pageSize,
            bool findLastRead)
        {
            return repository.ListPaged(
                pageUserId,
                pageIndex,
                pageSize,
                findLastRead,
                (t, x, c) => x.UserID == pageUserId && x.ReadAccess && (t.Flags & 8) != 8 && t.TopicMovedID == null &&
                             t.LastPosted != null && t.LastPosted > sinceDate && t.LastPosted < toDate &&
                             t.NumPosts == 1);
        }

        /// <summary>
        /// Gets a page of the topics with a post in the given period (active topics) in the forums the user can read,
        /// the newest first.
        /// </summary>
        /// <param name="pageUserId">
        /// The page user id.
        /// </param>
        /// <param name="sinceDate">
        /// Only topics with a last post after this date.
        /// </param>
        /// <param name="toDate">
        /// Only topics with a last post before this date.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates whether the list should contain the dates the user last read the topic and its forum.
        /// </param>
        /// <returns>
        /// The active topics of the page.
        /// </returns>
        public List<PagedTopic> ListActivePaged(int pageUserId,
            DateTime sinceDate,
            DateTime toDate,
            int pageIndex,
            int pageSize,
            bool findLastRead)
        {
            return repository.ListPaged(
                pageUserId,
                pageIndex,
                pageSize,
                findLastRead,
                (t, x, c) => x.UserID == pageUserId && x.ReadAccess &&
                             (t.Flags & 8) != 8 && t.TopicMovedID == null && t.LastPosted != null && t.LastPosted > sinceDate && t.LastPosted < toDate);
        }

        /// <summary>
        /// Gets a page of the topics with posts the user has not read (newer than the read tracking of the topic and
        /// its forum) in the forums the user can read.
        /// </summary>
        /// <param name="pageUserId">
        /// The user id.
        /// </param>
        /// <param name="sinceDate">
        /// Only topics with a last post after this date.
        /// </param>
        /// <param name="toDate">
        /// Only topics with a last post before this date.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates whether the list should contain the dates the user last read the topic and its forum.
        /// </param>
        /// <returns>
        /// The unread topics of the page, the newest first.
        /// </returns>
        public List<PagedTopic> ListUnreadPaged(int pageUserId,
            DateTime sinceDate,
            DateTime toDate,
            int pageIndex,
            int pageSize,
            bool findLastRead)
        {
            return repository.ListPaged(
                pageUserId,
                pageIndex,
                pageSize,
                findLastRead,
                (t, x, c) => x.UserID == pageUserId && x.ReadAccess &&
                             (t.Flags & 8) != 8 && t.TopicMovedID == null && t.LastPosted != null && t.LastPosted > sinceDate && t.LastPosted < toDate,
                true);
        }

        /// <summary>
        /// Gets a page of the topics the user watches (only in forums the user can still read), the newest first.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="sinceDate">
        /// Only topics with a last post after this date.
        /// </param>
        /// <param name="toDate">
        /// Only topics with a last post before this date.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates whether the list should contain the dates the user last read the topic and its forum.
        /// </param>
        /// <returns>
        /// The watched topics of the page.
        /// </returns>
        public List<PagedTopic> ListWatchedPaged(int userId,
            DateTime sinceDate,
            DateTime toDate,
            int pageIndex,
            int pageSize,
            bool findLastRead = false)
        {
            Expression<Func<Topic, bool>> whereCriteria = t =>
                (t.Flags & 8) != 8 && t.TopicMovedID == null && t.LastPosted != null && t.LastPosted > sinceDate
                && t.LastPosted < toDate;

            var expression = OrmLiteConfig.DialectProvider.SqlExpression<WatchTopic>();

            return repository.DbAccess.Execute(
                db =>
                {
                    // only topics of forums the user (still) can read, the list shows the last post
                    expression.Join<Topic>((a, b) => b.ID == a.TopicID)
                        // the starter of the topic (not the user who watches it)
                        .Join<Topic, User>((t, u) => u.ID == t.UserID).Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                        .Join<Topic, ActiveAccess>((t, x) => x.ForumID == t.ForumID)
                        .Where<WatchTopic>(b => b.UserID == userId)
                        .And<ActiveAccess>(x => x.UserID == userId && x.ReadAccess);

                    expression.Where(whereCriteria);

                    // -- count total (the user's watched topics, same filter as the list).
                    // The parameters are inlined, otherwise they would be bound to the outer query's parameters.
                    var countTotalExpression = db.Connection.From<WatchTopic>().Join<Topic>((w, t) => t.ID == w.TopicID)
                        .Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                        .Join<Topic, ActiveAccess>((t, x) => x.ForumID == t.ForumID)
                        .Where<WatchTopic>(w => w.UserID == userId)
                        .And<ActiveAccess>(x => x.UserID == userId && x.ReadAccess);

                    countTotalExpression.Where(whereCriteria);

                    expression.OrderByDescending<Topic>(t => t.LastPosted).Page(pageIndex + 1, pageSize);

                    var countTotalSql = countTotalExpression
                        .Select(Sql.Count($"{countTotalExpression.Column<Topic>(x => x.ID, true)}"))
                        .ToMergedParamsSelectStatement();

                    // -- count deleted posts
                    var countDeletedExpression = db.Connection.From<Message>(db.Connection.TableAlias("mes"));
                    countDeletedExpression.Where(
                        $"""
                         mes.{countDeletedExpression.Column<Message>(x => x.TopicID)}={expression.Column<Topic>(x => x.ID, true)}
                                                             and (mes.{countDeletedExpression.Column<Message>(x => x.Flags)} & 8) = 8
                                                             and mes.{countDeletedExpression.Column<Message>(x => x.UserID)}={userId}
                         """);
                    var countDeletedSql = countDeletedExpression.Select(Sql.Count("1")).ToSelectStatement();

                    var lastTopicAccessSql = "NULL";
                    var lastForumAccessSql = "NULL";

                    if (findLastRead)
                    {
                        var topicAccessExpression =
                            db.Connection.From<TopicReadTracking>(db.Connection.TableAlias("y"));
                        topicAccessExpression.Where(
                            $"""
                             y.{topicAccessExpression.Column<TopicReadTracking>(y => y.TopicID)}={expression.Column<Topic>(x => x.ID, true)}
                                                                 and y.{topicAccessExpression.Column<TopicReadTracking>(y => y.UserID)}={userId}
                             """);
                        lastTopicAccessSql = topicAccessExpression.Select(
                                $"{topicAccessExpression.Column<TopicReadTracking>(x => x.LastAccessDate)}").Limit(1)
                            .ToSelectStatement();

                        var forumAccessExpression =
                            db.Connection.From<ForumReadTracking>(db.Connection.TableAlias("x"));
                        forumAccessExpression.Where(
                            $"""
                             x.{forumAccessExpression.Column<ForumReadTracking>(x => x.ForumID)}={expression.Column<Topic>(x => x.ForumID, true)}
                                                                 and x.{forumAccessExpression.Column<ForumReadTracking>(x => x.UserID)}={userId}
                             """);
                        lastForumAccessSql = forumAccessExpression.Select(
                                $"{forumAccessExpression.Column<ForumReadTracking>(x => x.LastAccessDate)}").Limit(1)
                            .ToSelectStatement();
                    }

                    // -- last user
                    var lastUserNameExpression = db.Connection.From<User>(db.Connection.TableAlias("usr"));
                    lastUserNameExpression.Where(
                        $"""
                         usr.{lastUserNameExpression.Column<User>(x => x.ID)}=
                                                            {expression.Column<Topic>(x => x.LastUserID, true)}
                         """);
                    var lastUserNameSql = lastUserNameExpression.Select(
                        $"{lastUserNameExpression.Column<User>(x => x.Name)}").Limit(1).ToSelectStatement();

                    var lastUserDisplayNameSql = lastUserNameExpression.Select(
                        $"{lastUserNameExpression.Column<User>(x => x.DisplayName)}").Limit(1).ToSelectStatement();

                    var lastUserSuspendedSql = lastUserNameExpression.Select(
                        $"{lastUserNameExpression.Column<User>(x => x.Suspended)}").Limit(1).ToSelectStatement();

                    var lastUserStyleSql = lastUserNameExpression.Select(
                        $"{lastUserNameExpression.Column<User>(x => x.UserStyle)}").Limit(1).ToSelectStatement();

                    // -- last message
                    var lastMessageExpression = db.Connection.From<Message>(db.Connection.TableAlias("fm"));
                    lastMessageExpression.Where(
                        $"""
                         fm.{lastMessageExpression.Column<Message>(x => x.ID)}=
                         {OrmLiteConfig.DialectProvider.IsNullFunction(expression.Column<Topic>(x => x.TopicMovedID, true), expression.Column<Topic>(x => x.LastMessageID, true))}
                         """);

                    var lastMessageSql = lastMessageExpression.Select(
                        $"{lastMessageExpression.Column<Message>(x => x.MessageText)}").Limit(1).ToSelectStatement();

                    expression.Select<Topic, User, Forum>(
                        (c, b, d) => new
                        {
                            ForumID = d.ID,
                            ForumName = d.Name,
                            TopicID = c.ID,
                            c.Posted,
                            LinkTopicID = c.TopicMovedID ?? c.ID,
                            c.TopicMovedID,
                            Subject = c.TopicName,
                            c.Description,
                            c.Status,
                            c.Styles,
                            c.UserID,
                            Starter = c.UserName ?? b.Name,
                            StarterDisplay =
                                c.UserDisplayName ?? b.DisplayName,
                            Replies = c.NumPosts - 1,
                            NumPostsDeleted = Sql.Custom($"({countDeletedSql})"),
                            c.Views,
                            c.LastPosted,
                            c.LastUserID,
                            LastUserName = Sql.Custom($"({lastUserNameSql})"),
                            LastUserDisplayName = Sql.Custom($"({lastUserDisplayNameSql})"),
                            LastUserSuspended = Sql.Custom($"({lastUserSuspendedSql})"),
                            LastUserStyle = Sql.Custom($"({lastUserStyleSql})"),
                            c.LastMessageFlags,
                            c.LastMessageID,
                            LastTopicID = c.ID,
                            c.LinkDate,
                            TopicFlags = c.Flags,
                            c.Priority,
                            c.PollID,
                            ForumFlags = d.Flags,
                            LastMessage = Sql.Custom($"({lastMessageSql})"),
                            StarterStyle = b.UserStyle,
                            StarterSuspended = b.Suspended,
                            LastForumAccess = Sql.Custom($"({lastForumAccessSql})"),
                            LastTopicAccess = Sql.Custom($"({lastTopicAccessSql})"),
                            c.TopicImage,
                            c.Version,
                            ForumVersions = d.Versions,
                            TotalRows = Sql.Custom($"({countTotalSql})")
                        });

                    return db.Connection.Select<PagedTopic>(expression);
                });
        }

        /// <summary>
        /// Gets a page of the topics the user has started, in the forums the user can read, the newest first.
        /// </summary>
        /// <param name="pageUserId">
        /// The page user id.
        /// </param>
        /// <param name="sinceDate">
        /// Only topics with a last post after this date.
        /// </param>
        /// <param name="toDate">
        /// Only topics with a last post before this date.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates whether the list should contain the dates the user last read the topic and its forum.
        /// </param>
        /// <returns>
        /// The topics of the user on the page.
        /// </returns>
        public List<PagedTopic> ListByUserPaged(int pageUserId,
            DateTime sinceDate,
            DateTime toDate,
            int pageIndex,
            int pageSize,
            bool findLastRead = false)
        {
            return repository.ListPaged(
                pageUserId,
                pageIndex,
                pageSize,
                findLastRead,
                (t, x, c) => x.UserID == pageUserId && x.ReadAccess && (t.Flags & 8) != 8 && t.TopicMovedID == null &&
                             t.LastPosted != null && t.LastPosted > sinceDate && t.LastPosted < toDate &&
                             t.UserID == pageUserId);
        }

        /// <summary>
        /// Creates a new, empty topic (no posts) in the forum with the author and the date of the message.
        /// </summary>
        /// <param name="messageId">
        /// The message Id.
        /// </param>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        /// <param name="newTopicSubject">
        /// The new topic subject.
        /// </param>
        /// <returns>
        /// The id of the new topic.
        /// </returns>
        public async Task<int> CreateByMessageAsync(int messageId,
            int forumId,
            string newTopicSubject)
        {
            var message = await BoardContext.Current.GetRepository<Message>().GetByIdAsync(messageId);

            var topic = new Topic
            {
                ForumID = forumId,
                TopicName = newTopicSubject,
                UserID = message.UserID,
                Posted = message.Posted,
                Views = 0,
                Priority = 0,
                PollID = null,
                UserName = null,
                NumPosts = 0
            };

            return await repository.InsertAsync(topic);
        }

        /// <summary>
        /// Gets the latest topics of the board for the RSS feed: the last post of each topic in the active categories
        /// and the forums the user can read, the newest first.
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <param name="numOfPostsToRetrieve">
        /// The number of posts to retrieve.
        /// </param>
        /// <param name="pageUserId">
        /// The id of the user whose read access is checked.
        /// </param>
        /// <returns>
        /// The last post of each topic with its topic and the author of the post.
        /// </returns>
        public List<Tuple<Message, Topic, User>> RssLatest(int boardId,
            int numOfPostsToRetrieve,
            int pageUserId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<Topic>((m, t) => m.ID == t.LastMessageID).Join<Topic, User>((t, u) => u.ID == t.LastUserID)
                .Join<Topic, Forum>((c, d) => d.ID == c.ForumID).Join<Forum, Category>((d, e) => e.ID == d.CategoryID)
                .Join<Forum, ActiveAccess>((d, x) => x.ForumID == d.ID)
                .Where<Topic, Message, ActiveAccess, Category>(
                    (topic, message, x, e) => e.BoardID == boardId && (e.Flags & 1) == 1 && topic.TopicMovedID == null &&
                                              x.UserID == pageUserId && x.ReadAccess && (topic.Flags & 8) != 8 &&
                                              (message.Flags & 8) != 8 && topic.LastPosted != null)
                .OrderByDescending<Message>(x => x.Posted).Take(numOfPostsToRetrieve);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Message, Topic, User>(expression));
        }

        /// <summary>
        /// Gets the topics of a forum for the RSS feed (topics with posts, only when the user can read the forum),
        /// the topic with the newest post first.
        /// </summary>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        /// <param name="pageUserId">
        /// The id of the user whose read access is checked.
        /// </param>
        /// <param name="topicLimit">
        /// The maximum number of topics.
        /// </param>
        /// <returns>
        /// The topics with their last post.
        /// </returns>
        public List<LatestTopic> RssList(int forumId,
            int pageUserId,
            int topicLimit)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            return repository.DbAccess.Execute(
                db =>
                {
                    expression.Join<Forum>((t, f) => f.ID == t.ForumID).Join<Message>((t, m) => m.ID == t.LastMessageID)
                        .Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                        .Join<Forum, ActiveAccess>((f, x) => x.ForumID == f.ID);

                    expression.Where<Topic, Forum, ActiveAccess, Category>(
                        (topic, f, x, c) => c.BoardID == repository.BoardID && (c.Flags & 1) == 1 && topic.TopicMovedID == null &&
                                            x.UserID == pageUserId && x.ReadAccess && (topic.Flags & 8) != 8 &&
                                            topic.LastPosted != null && topic.NumPosts > 0 && f.ID == forumId);

                    expression.OrderByDescending<Topic>(t => t.LastPosted);

                    expression.Take(topicLimit).Select<Topic, Message, Forum>(
                        (t, m, f) => new
                        {
                            Topic = t.TopicName,
                            TopicID = t.ID,
                            Forum = f.Name,
                            LastPosted = t.LastPosted ?? t.Posted,
                            LastUserID = t.LastUserID ?? t.UserID,
                            t.LastMessageID,
                            LastMessage = m.MessageText,
                            LastMessageFlags = m.Flags
                        });

                    return db.Connection.Select<LatestTopic>(expression);
                });
        }

        /// <summary>
        /// Gets the latest topics of the board in the active categories and the forums the user can read.
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <param name="categoryId">
        /// The category Id, 0 for all categories.
        /// </param>
        /// <param name="numOfPostsToRetrieve">
        /// The maximum number of topics.
        /// </param>
        /// <param name="pageUserId">
        /// The id of the user whose read access is checked.
        /// </param>
        /// <param name="showNoCountPosts">
        /// Indicates whether the topics of the forums that don't count posts (test forums) are included.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates whether the list should contain the dates the user last read the topic and its forum.
        /// </param>
        /// <param name="sortOrder">
        /// The sort order, always descending: 0 = last post, 1 = views, 2 = number of posts.
        /// </param>
        /// <returns>
        /// The latest topics with their last post.
        /// </returns>
        public List<LatestTopic> Latest(int boardId,
            int categoryId,
            int numOfPostsToRetrieve,
            int pageUserId,
            bool showNoCountPosts,
            bool findLastRead,
            int sortOrder = 0)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            return repository.DbAccess.Execute(
                db =>
                {
                    expression.Join<Message>((t, m) => m.ID == t.LastMessageID).Join<Forum>((t, f) => f.ID == t.ForumID)
                        .Join<User>((t, u) => u.ID == t.UserID)
                        .Join<User>(
                            (t, lastUser) => Sql.TableAlias(lastUser.ID, "lastUser") == t.LastUserID,
                            db.Connection.TableAlias("lastUser")).Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                        .Join<Forum, VAccess>((f, x) => x.ForumID == f.ID);

                    if (showNoCountPosts)
                    {
                        expression.Where<Topic, Forum, VAccess, Category>(
                            (topic, f, x, c) => c.BoardID == boardId && (c.Flags & 1) == 1 && topic.TopicMovedID == null &&
                                                x.UserID == pageUserId && x.ReadAccess > 0 && (topic.Flags & 8) != 8 &&
                                                topic.LastPosted != null);
                    }
                    else
                    {
                        expression.Where<Topic, Forum, VAccess, Category>(
                            (topic, f, x, c) => c.BoardID == boardId && (c.Flags & 1) == 1 && topic.TopicMovedID == null &&
                                                x.UserID == pageUserId && x.ReadAccess > 0 && (topic.Flags & 8) != 8 &&
                                                topic.LastPosted != null && (f.Flags & 4) != 4);
                    }

                    if (categoryId > 0)
                    {
                        expression.And<Category>(c => c.ID == categoryId);
                    }

                    switch (sortOrder)
                    {
                        case 0:
                            expression.OrderByDescending<Topic>(t => t.LastPosted);
                            break;
                        case 1:
                            expression.OrderByDescending<Topic>(t => t.Views);
                            break;
                        case 2:
                            expression.OrderByDescending<Topic>(t => t.NumPosts);
                            break;
                    }

                    if (findLastRead)
                    {
                        var forumReadTrackExpression =
                            db.Connection.From<ForumReadTracking>(db.Connection.TableAlias("x"));
                        forumReadTrackExpression.Where(
                            $"""
                             x.{forumReadTrackExpression.Column<ForumReadTracking>(x => x.ForumID)}={expression.Column<Forum>(f => f.ID, true)}
                                                                     and x.{forumReadTrackExpression.Column<ForumReadTracking>(x => x.UserID)}={pageUserId}
                             """);
                        var forumReadTrackSql = forumReadTrackExpression
                            .Select($"{forumReadTrackExpression.Column<ForumReadTracking>(x => x.LastAccessDate)}")
                            .Limit(1).ToSelectStatement();

                        var topicReadTrackExpression =
                            db.Connection.From<TopicReadTracking>(db.Connection.TableAlias("x"));
                        topicReadTrackExpression.Where(
                            $"""
                             x.{topicReadTrackExpression.Column<TopicReadTracking>(x => x.TopicID)}={expression.Column<Topic>(t => t.ID, true)}
                                                                    and x.{topicReadTrackExpression.Column<TopicReadTracking>(x => x.UserID)}={pageUserId}
                             """);
                        var topicReadTrackSql = topicReadTrackExpression
                            .Select($"{topicReadTrackExpression.Column<TopicReadTracking>(x => x.LastAccessDate)}")
                            .Limit(1).ToSelectStatement();

                        expression.Take(numOfPostsToRetrieve).Select<Topic, Message, Forum, User, User>(
                            (t, m, f, u, lastUser) => new
                            {
                                t.LastPosted,
                                t.ForumID,
                                Forum = f.Name,
                                t.TopicName,
                                t.Status,
                                t.Styles,
                                TopicID = t.ID,
                                t.TopicMovedID,
                                t.UserID,
                                UserName = t.UserName ?? u.Name,
                                UserDisplayName = t.UserDisplayName ?? u.Name,
                                t.LastMessageID,
                                t.LastMessageFlags,
                                t.LastUserID,
                                t.NumPosts,
                                t.Views,
                                t.Posted,
                                LastMessage = m.MessageText,
                                LastUserName = Sql.TableAlias(lastUser.Name, "lastUser"),
                                LastUserDisplayName = Sql.TableAlias(lastUser.DisplayName, "lastUser"),
                                LastUserStyle = Sql.TableAlias(lastUser.UserStyle, "lastUser"),
                                LastUserSuspended = Sql.TableAlias(lastUser.Suspended, "lastUser"),
                                LastForumAccess = Sql.Custom($"({forumReadTrackSql})"),
                                LastTopicAccess = Sql.Custom($"({topicReadTrackSql})")
                            });
                    }
                    else
                    {
                        expression.Take(numOfPostsToRetrieve).Select<Topic, Message, Forum, User, User>(
                            (t, m, f, u, lastUser) => new
                            {
                                t.LastPosted,
                                t.ForumID,
                                Forum = f.Name,
                                t.TopicName,
                                t.Status,
                                t.Styles,
                                TopicID = t.ID,
                                t.TopicMovedID,
                                t.UserID,
                                UserName = t.UserName ?? u.Name,
                                UserDisplayName = t.UserDisplayName ?? u.Name,
                                t.LastMessageID,
                                t.LastMessageFlags,
                                t.LastUserID,
                                t.NumPosts,
                                t.Views,
                                t.Posted,
                                LastMessage = m.MessageText,
                                LastUserName = Sql.TableAlias(lastUser.Name, "lastUser"),
                                LastUserDisplayName = Sql.TableAlias(lastUser.DisplayName, "lastUser"),
                                LastUserStyle = Sql.TableAlias(lastUser.UserStyle, "lastUser"),
                                LastUserSuspended = Sql.TableAlias(lastUser.Suspended, "lastUser"),
                                LastForumAccess = Sql.Custom("(NULL)"),
                                LastTopicAccess = Sql.Custom("(NULL)")
                            });
                    }

                    return db.Connection.Select<LatestTopic>(expression);
                });
        }

        /// <summary>
        /// Gets a page of the normal topics (no announcements or sticky topics) of a forum, when the user can read
        /// the forum; the topic with the newest post first.
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="sinceDate">
        /// Only topics with a last post at or after this date.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates whether the list should contain the dates the user last read the topic and its forum.
        /// </param>
        /// <returns>
        /// The topics of the page.
        /// </returns>
        public List<PagedTopic> ListPaged(int forumId,
            int userId,
            DateTime? sinceDate,
            int pageIndex,
            int pageSize,
            bool findLastRead)
        {
            return repository.ListPaged(
                userId,
                pageIndex,
                pageSize,
                findLastRead,
                (t, x, c) => t.ForumID == forumId && t.Priority == 0 && t.LastPosted >= sinceDate && (t.Flags & 8) != 8
                             && x.UserID == userId && x.ReadAccess && (t.TopicMovedID != null || t.NumPosts > 0));
        }

        /// <summary>
        /// Gets a page of topics that match the criteria, the topic with the newest post first, with the starter,
        /// the last post and its author, the first post and the total number of matching topics.
        /// </summary>
        /// <param name="userId">
        /// The user id (for the read tracking and the count of own deleted posts).
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates whether the list should contain the dates the user last read the topic and its forum.
        /// </param>
        /// <param name="whereCriteria">
        /// The filter on the topic, the access of the user to its forum and its category.
        /// </param>
        /// <param name="onlyUnread">
        /// Only the topics with posts the user has not read (the read tracking in the database).
        /// </param>
        /// <returns>
        /// The topics of the page.
        /// </returns>
        public List<PagedTopic> ListPaged(int userId,
            int pageIndex,
            int pageSize,
            bool findLastRead,
            Expression<Func<Topic, ActiveAccess, Category, bool>> whereCriteria,
            bool onlyUnread = false)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            return repository.DbAccess.Execute(
                db =>
                {
                    expression.Join<User>((t, u) => u.ID == t.UserID).Join<Forum>((t, f) => f.ID == t.ForumID)
                        .Join<Forum, ActiveAccess>((f, x) => x.ForumID == f.ID)
                        .Join<Forum, Category>((f, c) => c.ID == f.CategoryID);

                    expression.Where(whereCriteria);

                    // -- count total
                    var countTotalExpression = db.Connection.From<Topic>().Join<Forum>((t, f) => f.ID == t.ForumID)
                        .Join<Forum, ActiveAccess>((f, x) => x.ForumID == f.ID)
                        .Join<Forum, Category>((f, c) => c.ID == f.CategoryID);

                    countTotalExpression.Where(whereCriteria);

                    if (onlyUnread)
                    {
                        // the last post is newer than the time the user read the topic and the forum (the read tracking
                        // in the database, like the icons of the topics)
                        var unreadSql = GetUnreadSql(db, expression, userId);

                        // a sub query (only columns and the user id, no input of the user)
                        expression.UnsafeAnd(unreadSql);
                        countTotalExpression.UnsafeAnd(unreadSql);
                    }

                    expression.OrderByDescending<Topic>(t => t.LastPosted).Page(pageIndex + 1, pageSize);

                    var countTotalSql = countTotalExpression
                        .Select(Sql.Count($"{countTotalExpression.Column<Topic>(x => x.ID)}")).ToSelectStatement();

                    // -- count deleted posts
                    var countDeletedExpression = db.Connection.From<Message>(db.Connection.TableAlias("mes"));
                    countDeletedExpression.Where(
                        $"""
                         mes.{countDeletedExpression.Column<Message>(x => x.TopicID)}={expression.Column<Topic>(x => x.ID, true)}
                                                             and (mes.{countDeletedExpression.Column<Message>(x => x.Flags)} & 8) = 8
                                                             and mes.{countDeletedExpression.Column<Message>(x => x.UserID)}={userId}
                         """);
                    var countDeletedSql = countDeletedExpression.Select(Sql.Count("1")).ToSelectStatement();

                    var lastTopicAccessSql = "NULL";
                    var lastForumAccessSql = "NULL";

                    if (findLastRead)
                    {
                        var topicAccessExpression =
                            db.Connection.From<TopicReadTracking>(db.Connection.TableAlias("y"));
                        topicAccessExpression.Where(
                            $"""
                             y.{topicAccessExpression.Column<TopicReadTracking>(y => y.TopicID)}={expression.Column<Topic>(x => x.ID, true)}
                                                                 and y.{topicAccessExpression.Column<TopicReadTracking>(y => y.UserID)}={userId}
                             """);
                        lastTopicAccessSql = topicAccessExpression.Select(
                                $"{topicAccessExpression.Column<TopicReadTracking>(x => x.LastAccessDate)}").Limit(1)
                            .ToSelectStatement();

                        var forumAccessExpression =
                            db.Connection.From<ForumReadTracking>(db.Connection.TableAlias("x"));
                        forumAccessExpression.Where(
                            $"""
                             x.{forumAccessExpression.Column<ForumReadTracking>(x => x.ForumID)}={expression.Column<Topic>(x => x.ForumID, true)}
                                                                 and x.{forumAccessExpression.Column<ForumReadTracking>(x => x.UserID)}={userId}
                             """);
                        lastForumAccessSql = forumAccessExpression.Select(
                                $"{forumAccessExpression.Column<ForumReadTracking>(x => x.LastAccessDate)}").Limit(1)
                            .ToSelectStatement();
                    }

                    // -- last user
                    var lastUserNameExpression = db.Connection.From<User>(db.Connection.TableAlias("usr"));
                    lastUserNameExpression.Where(
                        $"""
                         usr.{lastUserNameExpression.Column<User>(x => x.ID)}=
                                                            {expression.Column<Topic>(x => x.LastUserID, true)}
                         """);
                    var lastUserNameSql = lastUserNameExpression.Select(
                        $"{lastUserNameExpression.Column<User>(x => x.Name)}").Limit(1).ToSelectStatement();

                    var lastUserDisplayNameSql = lastUserNameExpression.Select(
                        $"{lastUserNameExpression.Column<User>(x => x.DisplayName)}").Limit(1).ToSelectStatement();

                    var lastUserSuspendedSql = lastUserNameExpression.Select(
                        $"{lastUserNameExpression.Column<User>(x => x.Suspended)}").Limit(1).ToSelectStatement();

                    var lastUserStyleSql = lastUserNameExpression.Select(
                        $"{lastUserNameExpression.Column<User>(x => x.UserStyle)}").Limit(1).ToSelectStatement();

                    // -- last message
                    var lastMessageExpression = db.Connection.From<Message>(db.Connection.TableAlias("fm"));
                    lastMessageExpression.Where(
                        $"""
                         fm.{lastMessageExpression.Column<Message>(x => x.ID)}=
                         {OrmLiteConfig.DialectProvider.IsNullFunction(expression.Column<Topic>(x => x.TopicMovedID, true), expression.Column<Topic>(x => x.LastMessageID, true))}
                         """);

                    var lastMessageSql = lastMessageExpression.Select(
                        $"{lastMessageExpression.Column<Message>(x => x.MessageText)}").Limit(1).ToSelectStatement();

                    // -- first message
                    var firstMessageExpression = db.Connection.From<Message>(db.Connection.TableAlias("fm"));
                    firstMessageExpression.Where(
                        $"""
                         fm.{firstMessageExpression.Column<Message>(x => x.TopicID)}=
                                                            {OrmLiteConfig.DialectProvider.IsNullFunction(expression.Column<Topic>(x => x.TopicMovedID, true),expression.Column<Topic>(x => x.ID, true))}
                                                            and fm.{firstMessageExpression.Column<Message>(x => x.Position)} = 0
                         """);
                    var firstMessageSql = firstMessageExpression.Select(
                        $"{firstMessageExpression.Column<Message>(x => x.MessageText)}").Limit(1).ToSelectStatement();

                    expression.Select<Topic, User, Forum>(
                        (c, b, d) => new
                        {
                            ForumID = d.ID,
                            TopicID = c.ID,
                            c.Posted,
                            LinkTopicID = c.TopicMovedID ?? c.ID,
                            c.TopicMovedID,
                            Subject = c.TopicName,
                            c.Description,
                            c.Status,
                            c.Styles,
                            c.UserID,
                            Starter = c.UserName ?? b.Name,
                            StarterDisplay = c.UserDisplayName ?? b.DisplayName,
                            Replies = c.NumPosts - 1,
                            NumPostsDeleted = Sql.Custom($"({countDeletedSql})"),
                            c.Views,
                            c.LastPosted,
                            c.LastUserID,
                            LastUserName = Sql.Custom($"({lastUserNameSql})"),
                            LastUserDisplayName = Sql.Custom($"({lastUserDisplayNameSql})"),
                            LastUserSuspended = Sql.Custom($"({lastUserSuspendedSql})"),
                            LastUserStyle = Sql.Custom($"({lastUserStyleSql})"),
                            LastMessage = Sql.Custom($"({lastMessageSql})"),
                            c.LastMessageFlags,
                            c.LastMessageID,
                            LastTopicID = c.ID,
                            c.LinkDate,
                            TopicFlags = c.Flags,
                            c.Priority,
                            c.PollID,
                            ForumFlags = d.Flags,
                            ForumName = d.Name,
                            FirstMessage = Sql.Custom($"({firstMessageSql})"),
                            StarterStyle = b.UserStyle,
                            StarterSuspended = b.Suspended,
                            LastForumAccess = Sql.Custom($"({lastForumAccessSql})"),
                            LastTopicAccess = Sql.Custom($"({lastTopicAccessSql})"),
                            c.TopicImage,
                            c.Version,
                            ForumVersions = d.Versions,
                            TotalRows = Sql.Custom($"({countTotalSql})")
                        });

                    return db.Connection.Select<PagedTopic>(expression);
                });
        }

        /// <summary>
        /// Gets a page of the announcements and sticky topics (priority above 0) of a forum, when the user can read
        /// the forum.
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <param name="findLastRead">
        /// Indicates whether the list should contain the dates the user last read the topic and its forum.
        /// </param>
        /// <returns>
        /// The announcements and sticky topics of the page.
        /// </returns>
        public List<PagedTopic> ListAnnouncementsPaged(int forumId,
            int userId,
            int pageIndex,
            int pageSize,
            bool findLastRead)
        {
            return repository.ListPaged(
                userId,
                pageIndex,
                pageSize,
                findLastRead,
                (t, x, c) => t.ForumID == forumId && t.Priority > 0 && (t.Flags & 8) != 8 &&
                             (t.TopicMovedID != null || t.NumPosts > 0) && x.UserID == userId && x.ReadAccess);
        }

        /// <summary>
        /// Creates a new topic with its first post.
        /// </summary>
        /// <param name="forum">
        /// The forum of the topic.
        /// </param>
        /// <param name="subject">
        /// The subject.
        /// </param>
        /// <param name="status">
        /// The status.
        /// </param>
        /// <param name="styles">
        /// The styles.
        /// </param>
        /// <param name="description">
        /// The description.
        /// </param>
        /// <param name="message">
        /// The text of the first post.
        /// </param>
        /// <param name="user">
        /// The author.
        /// </param>
        /// <param name="priority">
        /// The priority (0 = normal topic, above 0 = sticky topic or announcement).
        /// </param>
        /// <param name="userName">
        /// The user name of the author.
        /// </param>
        /// <param name="userDisplayName">
        /// The display name of the author.
        /// </param>
        /// <param name="ip">
        /// The IP Address.
        /// </param>
        /// <param name="posted">
        /// The date of the topic and the post.
        /// </param>
        /// <param name="flags">
        /// The flags of the first post (the persistent flag is also used for the topic).
        /// </param>
        /// <returns>
        /// The new topic and its first post.
        /// </returns>
        public async Task<Tuple<Topic, Message>> SaveNewAsync(Forum forum,
            string subject,
            string status,
            string styles,
            string description,
            string message,
            User user,
            short priority,
            string userName,
            string userDisplayName,
            string ip,
            DateTime posted,
            MessageFlags flags)
        {
            var topicFlags = new TopicFlags { IsPersistent = flags.IsPersistent };

            var topic = new Topic
            {
                ForumID = forum.ID,
                TopicName = subject,
                UserID = user.ID,
                Posted = posted,
                Views = 0,
                Priority = priority,
                UserName = userName,
                UserDisplayName = userDisplayName,
                NumPosts = 0,
                Description = description,
                Status = status,
                Styles = styles,
                Flags = topicFlags.BitValue
            };

            var topicId = await repository.InsertAsync(topic);

            topic.ID = topicId.ToType<int>();

            var newMessage = await BoardContext.Current.GetRepository<Message>().SaveNewAsync(
                forum,
                topic,
                user,
                message,
                userName,
                ip,
                posted,
                null,
                flags);

            return new Tuple<Topic, Message>(topic, newMessage);
        }

        /// <summary>
        /// Moves the topic to another forum.
        /// </summary>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        /// <param name="oldForumId">
        /// The old Forum Id.
        /// </param>
        /// <param name="newForumId">
        /// The new Forum Id.
        /// </param>
        /// <param name="showMoved">
        /// Indicates whether a link to the moved topic is left in the old forum.
        /// </param>
        /// <param name="linkDays">
        /// The number of days the link is shown.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task MoveAsync(int topicId,
            int oldForumId,
            int newForumId,
            bool showMoved,
            int linkDays)
        {
            var topic = await repository.GetByIdAsync(topicId);

            await repository.MoveAsync(topic, oldForumId, newForumId, showMoved, linkDays);
        }

        /// <summary>
        /// Moves the topic to another forum, optionally leaves a link to it in the old forum (an older link to the
        /// topic is replaced), updates the search index and the statistics of both forums.
        /// </summary>
        /// <param name="topic">
        /// The topic.
        /// </param>
        /// <param name="oldForumId">
        /// The old Forum Id.
        /// </param>
        /// <param name="newForumId">
        /// The new Forum Id.
        /// </param>
        /// <param name="showMoved">
        /// Indicates whether a link to the moved topic is left in the old forum.
        /// </param>
        /// <param name="linkDays">
        /// The number of days the link is shown (1 to 36500).
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task MoveAsync(Topic topic,
            int oldForumId,
            int newForumId,
            bool showMoved,
            int linkDays)
        {
            if (showMoved)
            {
                // -- delete an old link if exists
                await repository.DeleteAsync(t => t.TopicMovedID == topic.ID);

                // the days are sent by the client: at least one day, a huge value would fail
                var linkDate = DateTime.UtcNow.AddDays(Math.Clamp(linkDays, 1, 36500));

                // -- create a moved message
                await repository.InsertAsync(
                    new Topic
                    {
                        ForumID = topic.ForumID,
                        UserID = topic.UserID,
                        UserName = topic.UserName,
                        UserDisplayName = topic.UserDisplayName,
                        Posted = topic.Posted,
                        TopicName = topic.TopicName,
                        Views = 0,
                        Flags = topic.Flags,
                        Priority = topic.Priority,
                        PollID = topic.PollID,
                        TopicMovedID = topic.ID,
                        LastPosted = topic.LastPosted,
                        NumPosts = 0,
                        LinkDate = linkDate
                    });
            }

            // -- move the topic
            await repository.UpdateOnlyAsync(() => new Topic { ForumID = newForumId }, t => t.ID == topic.ID);

            // the search index has the forum of the posts (the read access is checked with it)
            await BoardContext.Current.GetRepository<Message>().UpdateSearchIndexOfTopicAsync(topic.ID);

            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(newForumId));
            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(oldForumId));
        }

        /// <summary>
        /// Deletes the topics that had no new posts for the given number of days
        /// (sticky and persistent topics are kept).
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="forumId">
        /// The forum id, 0 for all forums of the board.
        /// </param>
        /// <param name="days">
        /// The number of days without a new post (at least 1).
        /// </param>
        /// <param name="permDelete">
        /// Erase the topics instead of flagging them as deleted.
        /// </param>
        /// <returns>
        /// The number of pruned topics.
        /// </returns>
        public async Task<int> PruneAsync(int boardId,
            int forumId,
            int days,
            bool permDelete)
        {
            // 0 or a negative number of days would remove all topics
            days = Math.Max(days, 1);

            var topics = repository.DbAccess.Execute(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

                    expression.Join<Forum>((t, f) => f.ID == t.ForumID).Join<Forum, Category>((f, c) => c.ID == f.CategoryID);

                    if (forumId == 0)
                    {
                        expression.Where<Topic, Forum, Category>(
                            (t, f, c) => c.BoardID == boardId && (c.Flags & 1) == 1 && t.Priority == 0);
                    }
                    else
                    {
                        expression.Where<Topic, Forum, Category>(
                            (t, f, c) => c.BoardID == boardId && (c.Flags & 1) == 1 && f.ID == forumId && t.Priority == 0);
                    }

                    expression.And(
                        $"""
                         ({expression.Column<Topic>(x => x.Flags, true)} & 512) = 0
                                                                and {OrmLiteConfig.DialectProvider.DateDiffFunction("dd",
                                                                    expression.Column<Topic>(x => x.LastPosted, true),
                                                                    OrmLiteConfig.DialectProvider.GetUtcDateFunction())} > {days}
                         """);

                    if (!permDelete)
                    {
                        // already soft deleted topics are only removed for good
                        expression.And(t => (t.Flags & 8) != 8);
                    }

                    return db.Connection.Select(expression);
                });

            foreach (var topic in topics)
            {
                await repository.DeleteAsync(topic.ForumID, topic.ID, permDelete);
            }

            return topics.Count;
        }

        /// <summary>
        /// Restores a deleted topic with its first post and the links of the moved topic in the old forums.
        /// </summary>
        /// <param name="topic">The deleted topic.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task RestoreAsync(Topic topic)
        {
            var firstMessage = await BoardContext.Current.GetRepository<Message>()
                .GetSingleAsync(m => m.TopicID == topic.ID && m.Position == 0);

            if (firstMessage != null)
            {
                await BoardContext.Current.GetRepository<Message>().RestoreAsync(topic.ForumID, topic.ID, firstMessage);
            }

            var flags = topic.TopicFlags;

            flags.IsDeleted = false;

            await repository.UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, t => t.ID == topic.ID);

            // the links of the moved topic in the old forums were deleted with it
            await repository.UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, t => t.TopicMovedID == topic.ID);
        }

        /// <summary>
        /// Flags the topic and its posts as deleted (soft delete).
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task DeleteAsync(int forumId, int topicId)
        {
            return repository.DeleteAsync(forumId, topicId, false);
        }

        /// <summary>
        /// Deletes the topic: either flags the topic, its links and its posts as deleted (the post counts of the
        /// authors are updated), or erases the topic with its posts, links, tags, events, activities, drafts, watches
        /// and read tracking. The search index entries of the topic are removed and the forum statistics updated.
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        /// <param name="eraseTopic">
        /// Erase the topic from the database instead of flagging it as deleted.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task DeleteAsync(int forumId,
            int topicId,
            bool eraseTopic)
        {
            var topic = await repository.GetByIdAsync(topicId);

            await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
                () => new Forum
                {
                    LastPosted = null,
                    LastTopicID = null,
                    LastMessageID = null,
                    LastUserID = null,
                    LastUserName = null,
                    LastUserDisplayName = null
                },
                x => x.LastTopicID == topicId);

            await BoardContext.Current.GetRepository<Active>().UpdateOnlyAsync(
                () => new Active { TopicID = null },
                t => t.TopicID == topicId);

            // -- delete messages and topics
            if (eraseTopic)
            {
                await repository.DeleteAsync(x => x.TopicMovedID == topicId);

                await BoardContext.Current.GetRepository<Message>().UpdateOnlyAsync(
                    () => new Message { ReplyTo = null },
                    t => t.TopicID == topicId);

                // -- remove all messages
                var messages = await BoardContext.Current.GetRepository<Message>().GetAsync(x => x.TopicID == topicId);

                foreach (var x in messages)
                {
                    await BoardContext.Current.GetRepository<Message>().DeleteAsync(
                        forumId,
                        topicId,
                        x,
                        false,
                        string.Empty,
                        true,
                        true,
                        true);
                }

                await BoardContext.Current.GetRepository<TopicTag>().DeleteAsync(x => x.TopicID == topicId);
                await BoardContext.Current.GetRepository<TopicEvent>().DeleteEventAsync(topicId);
                await BoardContext.Current.GetRepository<Activity>().DeleteAsync(x => x.TopicID == topicId);
                await BoardContext.Current.GetRepository<Draft>().DeleteAsync(x => x.TopicID == topicId);
                await BoardContext.Current.GetRepository<WatchTopic>().DeleteAsync(x => x.TopicID == topicId);
                await BoardContext.Current.GetRepository<TopicReadTracking>().DeleteAsync(x => x.TopicID == topicId);
                await BoardContext.Current.GetRepository<Topic>().DeleteAsync(x => x.TopicMovedID == topicId);
                await BoardContext.Current.GetRepository<Topic>().DeleteAsync(x => x.ID == topicId);
            }
            else
            {
                var flags = topic.TopicFlags;

                flags.IsDeleted = true;

                await repository.UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, x => x.TopicMovedID == topicId);

                await repository.UpdateOnlyAsync(() => new Topic { Flags = flags.BitValue }, x => x.ID == topicId);

                await BoardContext.Current.GetRepository<Message>().DbAccess.ExecuteAsync(
                    db =>
                    {
                        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

                        return db.ExecuteSqlAsync(
                            $" update {expression.Table<Message>()} set {expression.Column<Message>(x => x.Flags)} = {expression.Column<Message>(x => x.Flags)} | 8 where {expression.Column<Message>(x => x.TopicID)} = {topicId}");
                    });

                // the deleted posts are not counted anymore (like when a post is deleted)
                var authors = (await BoardContext.Current.GetRepository<Message>().GetAsync(m => m.TopicID == topicId))
                    .Select(m => m.UserID).Distinct().ToList();

                foreach (var authorId in authors)
                {
                    await BoardContext.Current.GetRepository<Message>().UpdateUserPostCountAsync(authorId);
                }
            }

            BoardContext.Current.Get<ISearch>().DeleteSearchIndexRecordByTopicId(topicId);

            if (BoardContext.Current.CurrentForumPage != null)
            {
                BoardContext.Current.Get<ILogger<IRepository<Topic>>>().Log(
                    BoardContext.Current.PageUserID,
                    "YAF",
                    BoardContext.Current.Get<ILocalization>().GetTextFormatted("DELETED_TOPIC", topicId),
                    EventLogTypes.Information);
            }

            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forumId));
        }

        /// <summary>
        /// Checks whether a topic of the current board with the same subject (ignoring the case) exists; deleted topics,
        /// links to moved topics and the topics of other boards don't count.
        /// </summary>
        /// <param name="topicSubject">
        /// The topic subject.
        /// </param>
        /// <param name="topicId">
        /// The topic id of an edited topic, the topic itself doesn't count.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if another topic of the current board has the same subject.
        /// </returns>
        public bool CheckForDuplicate(string topicSubject, int? topicId = null)
        {
            // the same subject (ignoring the case), not a subject that only contains it; deleted topics and
            // the topics of other boards don't count
            var subject = topicSubject.Trim().ToUpperInvariant();
            var excludedId = topicId ?? 0;
            var boardId = repository.BoardID;

            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            expression.Join<Forum>((t, f) => f.ID == t.ForumID).Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                .Where<Topic, Category>(
                    (t, c) => c.BoardID == boardId && t.TopicName.ToUpper() == subject && t.TopicMovedID == null &&
                              (t.Flags & 8) != 8 && t.ID != excludedId);

            return repository.DbAccess.Execute(db => db.Connection.Count(expression)) > 0;
        }

        /// <summary>
        /// Finds the next topic of the forum: the topic with the next newer last post (deleted topics and links to
        /// moved topics are skipped).
        /// </summary>
        /// <param name="currentTopic">
        /// The current topic.
        /// </param>
        /// <returns>
        /// The next topic, or <see langword="null"/> when the current topic has the newest post.
        /// </returns>
        public Topic FindNext(Topic currentTopic)
        {
            return repository.Get(
                t => t.LastPosted > currentTopic.LastPosted && t.ForumID == currentTopic.ForumID &&
                     (t.Flags & 8) != 8 && t.TopicMovedID == null).MinBy(t => t.LastPosted);
        }

        /// <summary>
        /// Finds the previous topic of the forum: the topic with the next older last post (deleted topics and links to
        /// moved topics are skipped).
        /// </summary>
        /// <param name="currentTopic">
        /// The current topic.
        /// </param>
        /// <returns>
        /// The previous topic, or <see langword="null"/> when the current topic has the oldest post.
        /// </returns>
        public Topic FindPrevious(Topic currentTopic)
        {
            return repository.Get(
                t => t.LastPosted < currentTopic.LastPosted && t.ForumID == currentTopic.ForumID &&
                     (t.Flags & 8) != 8 && t.TopicMovedID == null).MaxBy(t => t.LastPosted);
        }

        /// <summary>
        /// Gets the topics (of all boards) with an id in the range from <paramref name="startId"/> to
        /// <paramref name="startId"/> + <paramref name="limit"/> - 1, ordered by id.
        /// </summary>
        /// <param name="startId">
        /// The first topic id.
        /// </param>
        /// <param name="limit">
        /// The size of the id range.
        /// </param>
        /// <returns>
        /// The topics in the id range.
        /// </returns>
        public List<Topic> SimpleList(int startId = 0,
            int limit = 500)
        {
            return [.. repository.Get(t => t.ID >= startId && t.ID < startId + limit).OrderBy(t => t.ID)];
        }

        /// <summary>
        /// Decodes the subjects of all topics with the function and saves the subjects that changed (errors are
        /// ignored).
        /// </summary>
        /// <param name="decodeTopicFunc">
        /// The function that decodes a subject.
        /// </param>
        public void UnEncodeAllTopicsSubjects(Func<string, string> decodeTopicFunc)
        {
            var topics = repository.SimpleList(0, 99999999);

            topics.Where(t => t.TopicName.IsSet()).ForEach(
                topic =>
                {
                    try
                    {
                        var decodedTopic = decodeTopicFunc(topic.TopicName);

                        if (!decodedTopic.Equals(topic.TopicName))
                        {
                            // un-encode it and update.
                            repository.UpdateOnly(() => new Topic { TopicName = decodedTopic }, t => t.ID == topic.ID);
                        }
                    }
                    catch
                    {
                        // soft-fail...
                    }
                });
        }

        /// <summary>
        /// Gets the topics of the board that are flagged as deleted (in active categories); the links of a deleted
        /// moved topic are left out, they go with their topic.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="filter">
        /// Only topics whose subject contains this text (not set: all deleted topics).
        /// </param>
        /// <returns>
        /// The deleted topics with their forum.
        /// </returns>
        public Task<List<Tuple<Forum, Topic>>> GetDeletedTopicsAsync(int boardId,
            string filter)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

            // the links of a deleted moved topic are not listed, they are restored or erased with their topic
            var deletedTargets = OrmLiteConfig.DialectProvider.SqlExpression<Topic>().Where(x => (x.Flags & 8) == 8)
                .Select(x => x.ID);

            if (filter.IsSet())
            {
                expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                    .Join<Topic>((f, t) => t.ForumID == f.ID).Where<Topic, Category>(
                        (t, category) =>
                            category.BoardID == boardId && (category.Flags & 1) == 1 && (t.Flags & 8) == 8 && t.TopicName.Contains(filter) &&
                            (t.TopicMovedID == null || !Sql.In(t.TopicMovedID, deletedTargets)));
            }
            else
            {
                expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                    .Join<Topic>((f, t) => t.ForumID == f.ID).Where<Topic, Category>(
                        (t, category) => category.BoardID == boardId && (category.Flags & 1) == 1 && (t.Flags & 8) == 8 &&
                                         (t.TopicMovedID == null || !Sql.In(t.TopicMovedID, deletedTargets)));
            }

            return repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<Forum, Topic>(expression));
        }

        /// <summary>
        /// Gets a page of the topics of the board that are flagged as deleted (in active categories); the links of a
        /// deleted moved topic are left out, they go with their topic.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="filter">
        /// Only topics whose subject contains this text (not set: all deleted topics).
        /// </param>
        /// <param name="pageIndex">
        /// The page index.
        /// </param>
        /// <param name="pageSize">
        /// The page size.
        /// </param>
        /// <returns>
        /// The deleted topics of the page with the total number of deleted topics.
        /// </returns>
        public List<PagedTopic> GetDeletedTopicsPaged(int boardId,
            string filter,
            int pageIndex,
            int pageSize)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

            // the links of a deleted moved topic are not listed, they are restored or erased with their topic
            var deletedTargets = OrmLiteConfig.DialectProvider.SqlExpression<Topic>().Where(x => (x.Flags & 8) == 8)
                .Select(x => x.ID);

            if (filter.IsSet())
            {
                expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                    .Join<Topic>((f, t) => t.ForumID == f.ID).Where<Topic, Category>(
                        (t, category) =>
                            category.BoardID == boardId && (category.Flags & 1) == 1 && (t.Flags & 8) == 8 && t.TopicName.Contains(filter) &&
                            (t.TopicMovedID == null || !Sql.In(t.TopicMovedID, deletedTargets)));
            }
            else
            {
                expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                    .Join<Topic>((f, t) => t.ForumID == f.ID).Where<Topic, Category>(
                        (t, category) => category.BoardID == boardId && (category.Flags & 1) == 1 && (t.Flags & 8) == 8 &&
                                         (t.TopicMovedID == null || !Sql.In(t.TopicMovedID, deletedTargets)));
            }

            // -- count total
            var countTotalExpression = expression;

            var countTotalSql = countTotalExpression
                .Select(Sql.Count($"{countTotalExpression.Column<Topic>(x => x.ID)}")).ToSelectStatement();

            expression.Select<Forum, Topic>(
                (forum, topic) => new {
                    ForumID = forum.ID,
                    ForumName = forum.Name,
                    TopicID = topic.ID,
                    topic.Posted,
                    LinkTopicID = topic.TopicMovedID ?? topic.ID,
                    topic.TopicMovedID,
                    Subject = topic.TopicName,
                    topic.Description,
                    topic.Status,
                    topic.Styles,
                    topic.UserID,
                    Replies = topic.NumPosts - 1,
                    topic.Views,
                    topic.LastPosted,
                    topic.LastUserID,
                    topic.LastMessageFlags,
                    topic.LastMessageID,
                    LastTopicID = topic.ID,
                    topic.LinkDate,
                    TopicFlags = topic.Flags,
                    topic.Priority,
                    topic.PollID,
                    ForumFlags = forum.Flags,
                    topic.TopicImage,
                    topic.NumPosts,
                    TotalRows = Sql.Custom($"({countTotalSql})")
                });

            // Set Paging
            expression.Page(pageIndex + 1, pageSize);

            return repository.DbAccess.Execute(db => db.Connection.Select<PagedTopic>(expression));
        }

        /// <summary>
        /// Updates the last post of the topic (date, message, author and flags) from its newest approved, not deleted
        /// post; nothing changes when the topic has no such post.
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task UpdateLastPostAsync(int topicId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<Topic>((m, t) => t.ID == m.TopicID).Where<Message>(m => (m.Flags & 24) == 16 && m.TopicID == topicId)
                .OrderByDescending<Message>(m => m.Posted);

            var message = repository.DbAccess.Execute(db => db.Connection.Single(expression));

            if (message == null)
            {
                // Don't update if there are no more messages
                return;
            }

            await repository.UpdateOnlyAsync(
                () => new Topic
                {
                    LastPosted = message.Posted,
                    LastMessageID = message.ID,
                    LastUserID = message.UserID,
                    LastUserName = message.UserName,
                    LastUserDisplayName = message.UserDisplayName,
                    LastMessageFlags = message.Flags
                },
                t => t.ID == topicId);
        }

        /// <summary>
        /// Gets the topic with its referenced records loaded.
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <returns>
        /// The topic, or <see langword="null"/> when it doesn't exist.
        /// </returns>
        public Topic GetTopic(int topicId)
        {
            return repository.DbAccess.Execute(db => db.Connection.LoadSelect<Topic>(t => t.ID == topicId)).FirstOrDefault();
        }
    }

    /// <summary>
    /// Gets the SQL condition of the unread topics: no read tracking of the user for the topic or its forum is as new as
    /// the last post of the topic.
    /// </summary>
    /// <param name="db">The database command.</param>
    /// <param name="expression">The topic expression (the condition refers to its topic).</param>
    /// <param name="userId">The user id.</param>
    /// <returns>The SQL condition.</returns>
    private static string GetUnreadSql(System.Data.IDbCommand db, SqlExpression<Topic> expression, int userId)
    {
        var topicId = expression.Column<Topic>(t => t.ID, true);
        var forumId = expression.Column<Topic>(t => t.ForumID, true);
        var lastPosted = expression.Column<Topic>(t => t.LastPosted, true);

        var topicRead = db.Connection.From<TopicReadTracking>(db.Connection.TableAlias("utr"));
        topicRead.Where(
            $"utr.{topicRead.Column<TopicReadTracking>(r => r.TopicID)}={topicId} and utr.{topicRead.Column<TopicReadTracking>(r => r.UserID)}={userId} and utr.{topicRead.Column<TopicReadTracking>(r => r.LastAccessDate)}>={lastPosted}");

        var forumRead = db.Connection.From<ForumReadTracking>(db.Connection.TableAlias("ufr"));
        forumRead.Where(
            $"ufr.{forumRead.Column<ForumReadTracking>(r => r.ForumID)}={forumId} and ufr.{forumRead.Column<ForumReadTracking>(r => r.UserID)}={userId} and ufr.{forumRead.Column<ForumReadTracking>(r => r.LastAccessDate)}>={lastPosted}");

        return $"not exists ({topicRead.Select("1").ToSelectStatement()}) and not exists ({forumRead.Select("1").ToSelectStatement()})";
    }
}
