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

using Microsoft.Extensions.Logging;

using YAF.Types.Constants;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Model;

/// <summary>
///     The Message repository extensions.
/// </summary>
public static class MessageRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Message> repository)
    {
        /// <summary>
        /// Checks whether the user has a post in the topic (any post, also deleted or unapproved ones).
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if the user has posted in the topic.
        /// </returns>
        public bool RepliedTopic(int topicId,
            int userId)
        {
            return repository.Count(m => m.TopicID == topicId && m.UserID == userId) > 0;
        }

        /// <summary>
        /// Gets the message with its referenced records loaded (e.g. its topic).
        /// </summary>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        /// <returns>
        /// The message, or <see langword="null"/> when it doesn't exist.
        /// </returns>
        public Message GetMessage(int messageId)
        {
            return repository.DbAccess.Execute(db => db.Connection.LoadSingleById<Message>(messageId));
        }

        /// <summary>
        /// Gets the message with its topic, its author and its forum (no access check).
        /// </summary>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        /// <returns>
        /// The topic, the message, the author and the forum, or <see langword="null"/> when the message doesn't
        /// exist.
        /// </returns>
        public Tuple<Topic, Message, User, Forum> GetMessageAsTuple(int messageId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            expression.Join<Message>((t, m) => m.TopicID == t.ID).Join<Message, User>((m, u) => u.ID == m.UserID)
                .Join<Forum>((t, f) => f.ID == t.ForumID).Where<Message>(m => m.ID == messageId);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Topic, Message, User, Forum>(expression))
                .FirstOrDefault();
        }

        /// <summary>
        /// Gets the message with its topic, its author and its forum, when the user can read the forum.
        /// </summary>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        /// <param name="userId">
        /// The id of the user whose read access is checked.
        /// </param>
        /// <returns>
        /// The topic, the message, the author and the forum, or <see langword="null"/> when the message doesn't
        /// exist or the user can't read it.
        /// </returns>
        public Tuple<Topic, Message, User, Forum> GetMessageWithAccess(int messageId,
            int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            expression.Join<Message>((t, m) => m.TopicID == t.ID).Join<Message, User>((m, u) => u.ID == m.UserID)
                .Join<Forum>((t, f) => f.ID == t.ForumID).LeftJoin<ActiveAccess>((t, x) => x.ForumID == t.ForumID)
                .Where<Message, ActiveAccess>((m, x) => m.ID == messageId && x.UserID == userId && x.ReadAccess);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Topic, Message, User, Forum>(expression))
                .FirstOrDefault();
        }

        /// <summary>
        /// Gets the posts of the board that are flagged as deleted (in active categories).
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <returns>
        /// The deleted posts with their forum and topic.
        /// </returns>
        public List<Tuple<Forum, Topic, Message>> GetDeletedMessages(int boardId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

            expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                .Join<Topic>((f, t) => t.ForumID == f.ID).Join<Topic, Message>((t, m) => m.TopicID == t.ID)
                .Where<Message, Category>((m, category) => category.BoardID == boardId && (m.Flags & 8) == 8 && (category.Flags & 1) == 1);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Forum, Topic, Message>(expression));
        }

        /// <summary>
        /// Gets a page of the posts of the board that are flagged as deleted (in active categories).
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="pageIndex">
        /// The page index.
        /// </param>
        /// <param name="pageSize">
        /// The page size.
        /// </param>
        /// <returns>
        /// The deleted posts of the page with the total number of deleted posts.
        /// </returns>
        public List<PagedMessage> GetDeletedMessagesPaged(int boardId,
            int pageIndex,
            int pageSize)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

            expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                .Join<Topic>((f, t) => t.ForumID == f.ID).Join<Topic, Message>((t, m) => m.TopicID == t.ID)
                .Join<Message, User>((m, u) => u.ID == m.UserID)
                .Where<Message, Category>((m, category) => category.BoardID == boardId && (m.Flags & 8) == 8 && (category.Flags & 1) == 1);

            // -- count total
            var countTotalExpression = expression;

            var countTotalSql = countTotalExpression
                .Select(Sql.Count($"{countTotalExpression.Column<Message>(x => x.ID)}")).ToSelectStatement();

            expression.Select<Forum, Topic, Message, User>(
                (g, d, m, u) => new {
                    m.UserID,
                    UserName = u.Name,
                    u.DisplayName,
                    u.Suspended,
                    TopicID = d.ID,
                    Topic = d.TopicName,
                    d.Priority,
                    d.Description,
                    d.Status,
                    d.Styles,
                    d.PollID,
                    TopicOwnerID = d.UserID,
                    d.AnswerMessageId,
                    TopicFlags = d.Flags,
                    ForumFlags = g.Flags,
                    ForumName = g.Name,
                    MessageID = m.ID,
                    m.Posted,
                    Message = m.MessageText,
                    m.IP,
                    m.Flags,
                    m.EditReason,
                    m.EditedBy,
                    m.IsModeratorChanged,
                    IsDeleted =
                        Sql.Custom<bool>(
                            $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<Message>(x => x.Flags, true)}&8")})"),
                    m.Position,
                    m.DeleteReason,
                    m.ExternalMessageId,
                    d.Views,
                    d.ForumID,
                    Edited = m.Edited ?? m.Posted,
                    TotalRows = Sql.Custom($"({countTotalSql})")
                });

            // Set Paging
            expression.Page(pageIndex + 1, pageSize);

            return repository.DbAccess.Execute(db => db.Connection.Select<PagedMessage>(expression));
        }
    }

    /// <summary>
    /// Gets a page of the approved posts of a topic, in the order they were posted, with their authors, ranks,
    /// thanks and the reputation vote of the user.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="userId">
    /// The id of the user who views the topic (for the thanks and reputation votes of the user).
    /// </param>
    /// <param name="updateViewCount">
    /// Indicates whether the view count of the topic is increased.
    /// </param>
    /// <param name="showDeleted">
    /// Indicates whether the posts that are flagged as deleted are included.
    /// </param>
    /// <param name="sincePostedDate">
    /// Only posts posted at or after this date.
    /// </param>
    /// <param name="toPostedDate">
    /// Only posts posted at or before this date.
    /// </param>
    /// <param name="pageIndex">
    /// The page index.
    /// </param>
    /// <param name="pageSize">
    /// The Page size.
    /// </param>
    /// <param name="messagePosition">
    /// The position of a post in the topic; when above 0 the page that contains this post is returned instead of
    /// <paramref name="pageIndex"/>.
    /// </param>
    /// <returns>
    /// The posts of the page with the total number of posts and the page index (the last page when the
    /// requested page is out of range).
    /// </returns>
    public static List<PagedMessage> PostListPaged(
        this IRepository<Message> repository,
        int topicId,
        int userId,
        bool updateViewCount,
        bool showDeleted,
        DateTime sincePostedDate,
        DateTime toPostedDate,
        int pageIndex,
        int pageSize,
        int messagePosition)
    {
        if (updateViewCount)
        {
            BoardContext.Current.GetRepository<Topic>().UpdateAdd(
                () => new Topic { Views = 1 },
                t => t.ID == topicId);
        }

        // Get Total Rows
        var totalRows = GetMessageCount(topicId, showDeleted, sincePostedDate, toPostedDate);

        // the (0-based) page that is queried
        var queryPageIndex = pageIndex;

        if (messagePosition > 0)
        {
            // Change index to the page containing the message
            queryPageIndex = messagePosition / pageSize;

            // the returned PageIndex is used as the (1-based) page number in the url, 0 is the first page
            pageIndex = queryPageIndex > 0 ? queryPageIndex + 1 : 0;
        }

        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

        return repository.DbAccess.Execute(
            db =>
                {
                    expression.Join<User>((m, u) => u.ID == m.UserID).Join<Topic>((m, t) => t.ID == m.TopicID)
                        .Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                        .Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                        .Join<User, Rank>((u, r) => r.ID == u.RankID);

                    expression.Where<Message>(
                        m => m.TopicID == topicId && (m.Flags & 16) == 16 && m.Posted >= sincePostedDate &&
                             m.Posted <= toPostedDate);

                    if (!showDeleted)
                    {
                        expression.And(m => (m.Flags & 8) != 8);
                    }

                    var pageIndexCheck = queryPageIndex + 1;
                    var totalPages = IPagerExtensions.PageCount(totalRows, pageSize);

                    if (totalPages == 0)
                    {
                        totalPages = 1;
                    }

                    if (pageIndexCheck > totalPages)
                    {
                        // Fix if position is wrong
                        expression.OrderBy<Message>(m => m.Posted).ThenBy<Message>(m => m.ID).Page(totalPages, pageSize);
                    }
                    else
                    {
                        // posts of the same second (MySQL saves whole seconds) in the order they were posted
                        expression.OrderBy<Message>(m => m.Posted).ThenBy<Message>(m => m.ID).Page(queryPageIndex + 1, pageSize);
                    }

                    var reputationExpression = db.Connection.From<ReputationVote>(db.Connection.TableAlias("x"));
                    reputationExpression.Where(
                        $"""
                         x.{reputationExpression.Column<ReputationVote>(x => x.ReputationToUserID)}={expression.Column<User>(b => b.ID, true)}
                                                                 and x.{reputationExpression.Column<ReputationVote>(x => x.ReputationFromUserID)}={userId}
                         """);
                    var reputationSql = reputationExpression
                        .Select($"{reputationExpression.Column<ReputationVote>(x => x.VoteDate)}").Limit(1)
                        .ToSelectStatement();

                    var isThankByUserExpression = db.Connection.From<Thanks>(db.Connection.TableAlias("ta"));
                    isThankByUserExpression.Where(
                        $"""
                         ta.{isThankByUserExpression.Column<Thanks>(x => x.ThanksFromUserID)}={userId}
                                                             and ta.{isThankByUserExpression.Column<Thanks>(x => x.MessageID)}={expression.Column<Message>(x => x.ID, true)}
                         """);
                    var isThankByUserSql = isThankByUserExpression.Select(Sql.Count("1")).ToSelectStatement();

                    var thanksCountExpression = db.Connection.From<Thanks>(db.Connection.TableAlias("ta"));
                    thanksCountExpression.Where(
                        $"ta.{thanksCountExpression.Column<Thanks>(x => x.MessageID)}={expression.Column<Message>(x => x.ID, true)}");
                    var thanksCountSql = thanksCountExpression
                        .Select(Sql.Count($"{thanksCountExpression.Column<Thanks>(x => x.ID)}")).ToSelectStatement();

#pragma warning disable IDE0075
#pragma warning disable S1125 // Boolean literals should not be redundant
                    expression.Select<Message, User, Topic, Forum, Category, Rank>(
                        (m, b, d, g, h, c) => new
                                                  {
                                                      TopicID = d.ID,
                                                      Topic = d.TopicName,
                                                      d.Priority,
                                                      d.Description,
                                                      d.Status,
                                                      d.Styles,
                                                      d.PollID,
                                                      TopicOwnerID = d.UserID,
                                                      d.AnswerMessageId,
                                                      TopicFlags = d.Flags,
                                                      ForumFlags = g.Flags,
                                                      ForumName = g.Name,
                                                      MessageID = m.ID,
                                                      m.Posted,
                                                      m.MessageText,
                                                      UserID = b.ID,
                                                      m.IP,
                                                      m.Flags,
                                                      m.EditReason,
                                                      m.EditedBy,
                                                      m.IsModeratorChanged,
                                                      IsDeleted =
                                                          Sql.Custom<bool>(
                                                              $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<Message>(x => x.Flags, true)}&8")})"),
                                                      m.Position,
                                                      m.DeleteReason,
                                                      m.ExternalMessageId,
                                                      UserName = m.UserName ?? b.Name,
                                                      DisplayName = m.UserDisplayName ?? b.DisplayName,
                                                      b.BlockFlags,
                                                      b.Suspended,
                                                      b.Joined,
                                                      b.Avatar,
                                                      b.Signature,
                                                      Posts = b.NumPosts,
                                                      b.Points,
                                                      ReputationVoteDate =
                                                          Sql.Custom<DateTime>(
                                                              $"{OrmLiteConfig.DialectProvider.IsNullFunction(reputationSql, "null")}"),
                                                      IsGuest =
                                                          Sql.Custom<bool>(
                                                              $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&4")})"),
                                                      d.Views,
                                                      d.ForumID,
                                                      RankName = c.Name,
                                                      RankStyle = c.Style,
                                                      Style = b.UserStyle,
                                                      Edited = m.Edited ?? m.Posted,
                                                      HasAvatarImage = b.AvatarImage != null ? true : false,
                                                      IsThankedByUser = Sql.Custom($"({isThankByUserSql})"),
                                                      ThanksNumber = Sql.Custom($"({thanksCountSql})"),
                                                      PageIndex = pageIndex,
                                                      TotalRows = totalRows
                                                  });
#pragma warning restore S1125 // Boolean literals should not be redundant
#pragma warning restore IDE0075

                    return db.Connection.Select<PagedMessage>(expression);
                });
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Message> repository)
    {
        /// <summary>
        /// Gets the 10 newest approved, not deleted posts of a topic, the newest first.
        /// </summary>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        /// <returns>
        /// The posts with their authors.
        /// </returns>
        public List<Tuple<Message, User>> LastPosts(int topicId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<Message, User>((m, u) => m.UserID == u.ID)
                .Where<Message>(m => m.TopicID == topicId && (m.Flags & 24) == 16).OrderByDescending(m => m.Posted)
                .Take(10);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Message, User>(expression));
        }

        /// <summary>
        /// Gets all posts of a user (also deleted and unapproved ones, of all boards) with their referenced records
        /// loaded, the newest first.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <returns>
        /// The posts of the user.
        /// </returns>
        public IOrderedEnumerable<Message> GetAllUserMessages(int userId)
        {
            return repository.DbAccess.Execute(db => db.Connection.LoadSelect<Message>(m => m.UserID == userId)
                .OrderByDescending(m => m.Posted));
        }

        /// <summary>
        /// Gets the newest approved, not deleted posts of a user in the forums the page user can read.
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <param name="userId">
        /// The id of the author.
        /// </param>
        /// <param name="pageUserId">
        /// The id of the user whose read access is checked.
        /// </param>
        /// <param name="count">
        /// The maximum number of posts.
        /// </param>
        /// <returns>
        /// The posts with their topics and authors, the newest first.
        /// </returns>
        public List<Tuple<Message, Topic, User>> GetAllUserMessagesWithAccess(int boardId,
            int userId,
            int pageUserId,
            int count)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<User>((a, b) => b.ID == a.UserID)
                .Join<Topic>((a, c) => c.ID == a.TopicID)
                .Join<Topic, Forum>((c, d) => d.ID == c.ForumID)
                .Join<Forum, Category>((d, e) => e.ID == d.CategoryID)
                .Join<Forum, ActiveAccess>((forum, access) => access.ForumID == forum.ID)
                .Where<Topic, Message, ActiveAccess, Category>(
                    (topic, message, x, e) => message.UserID == userId && x.UserID == pageUserId && x.ReadAccess &&
                                              e.BoardID == boardId && (e.Flags & 1) == 1 && (topic.Flags & 8) != 8 &&
                                              (message.Flags & 8) != 8 && (message.Flags & 16) == 16).OrderByDescending<Message>(x => x.Posted)
                .Take(count);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Message, Topic, User>(expression));
        }

        /// <summary>
        /// Gets the approved, not deleted posts of a forum for the search index (no links to moved topics), the newest
        /// first.
        /// </summary>
        /// <param name="forumId">
        ///     The forum Id.
        /// </param>
        /// <param name="topicTags">The tags that are passed to each <see cref="SearchMessage"/>.</param>
        /// <param name="changedSince">
        ///     Only the messages posted or edited after this time (utc), or all messages if not set.
        /// </param>
        /// <returns>
        /// The posts as search messages.
        /// </returns>
        public IEnumerable<SearchMessage> GetAllSearchMessagesByForum(int forumId, List<Tag> topicTags, DateTime? changedSince = null)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

            expression.Join<Topic>((forum, topic) => topic.ForumID == forum.ID)
                .Join<Topic, Message>((topic, message) => message.TopicID == topic.ID)
                .Join<Message, User>((message, user) => user.ID == message.UserID).Where<Forum, Topic, Message>(
                    (forum, topic, message) => forum.ID == forumId && (topic.Flags & 8) != 8 &&
                                               (message.Flags & 8) != 8 && (message.Flags & 16) == 16 &&
                                               topic.TopicMovedID == null);

            if (changedSince.HasValue)
            {
                var since = changedSince.Value;

                expression.And<Message>(message => message.Posted > since || message.Edited > since);
            }

            expression.OrderByDescending<Message>(x => x.Posted);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Forum, Topic, Message, User>(expression))
                .ConvertAll(x => new SearchMessage(x, topicTags));
        }

        /// <summary>
        /// Approves the message: sets the approved flag, increases the post count of the author (not in forums that
        /// don't count posts) and promotes the author, makes it the last post of its topic and forum, updates the search
        /// index and raises the events for the forum statistics and the real-time update of the pages.
        /// </summary>
        /// <param name="messageId">
        /// The message identifier.
        /// </param>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task ApproveAsync(int messageId, int forumId)
        {
            var message = repository.GetMessage(messageId);

            var flags = message.MessageFlags;

            flags.IsApproved = true;

            // -- update Message table, set message flag to approved
            await repository.UpdateFlagsAsync(messageId, flags.BitValue);

            if (!await BoardContext.Current.GetRepository<Forum>().ExistsAsync(f => f.ID == forumId && (f.Flags & 4) == 4))
            {
                // -- update User table to increase post count
                await BoardContext.Current.GetRepository<User>().UpdateAddAsync(
                    () => new User { NumPosts = 1 },
                    u => u.ID == message.UserID);

                await BoardContext.Current.GetRepository<User>().PromoteAsync(message.UserID);
            }

            // -- update Forum table with last topic/post info
            await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
                () => new Forum
                {
                    LastPosted = message.Posted,
                    LastTopicID = message.TopicID,
                    LastMessageID = message.ID,
                    LastUserID = message.UserID,
                    LastUserName = message.UserName,
                    LastUserDisplayName = message.UserDisplayName
                },
                x => x.ID == message.Topic.ForumID);

            var numPostsCount = (await repository.CountAsync(m => m.TopicID == message.TopicID && (m.Flags & 8) != 8))
                .ToType<int>();

            // -- update Topic table with info about last post in topic
            await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic
                {
                    LastPosted = message.Posted,
                    LastMessageID = message.ID,
                    LastUserID = message.UserID,
                    LastUserName = message.UserName,
                    LastUserDisplayName = message.UserDisplayName,
                    LastMessageFlags = flags.BitValue,
                    NumPosts = numPostsCount
                },
                x => x.ID == message.TopicID);

            // the search index has the flags of the post (not approved posts are only found by moderators)
            await repository.UpdateSearchIndexAsync(message, forumId, flags.BitValue);

            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forumId));

            // the post is visible now (saved approved or approved by a moderator): real-time update of the pages
            BoardContext.Current.Get<IRaiseEvent>().Raise(
                new PostPublishedEvent(message.Topic.ForumID, message.TopicID, message.ID, message.Position == 0));
        }

        /// <summary>
        /// Saves new flags of the message.
        /// </summary>
        /// <param name="messageId">The message identifier.</param>
        /// <param name="flags">The new flags (bit value of <see cref="MessageFlags"/>).</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task UpdateFlagsAsync(int messageId,
            int flags)
        {
            return repository.UpdateOnlyAsync(() => new Message { Flags = flags }, u => u.ID == messageId);
        }

        /// <summary>
        /// Deletes the message (and its replies when <paramref name="deleteLinked"/> is set), then updates the last
        /// post of the topic and the forum statistics.
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="isModeratorChanged">
        /// Indicates whether a moderator deletes the message.
        /// </param>
        /// <param name="deleteReason">
        /// The delete reason.
        /// </param>
        /// <param name="deleteLinked">
        /// Indicates whether the replies to the message are deleted too.
        /// </param>
        /// <param name="eraseMessage">
        /// Erase the message from the database instead of only setting the deleted flag.
        /// </param>
        /// <param name="isTopicDeleteAction">
        /// Indicates whether the message is deleted because the whole topic is deleted.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task DeleteAsync(int forumId,
            int topicId,
            Message message,
            bool isModeratorChanged,
            string deleteReason,
            bool deleteLinked,
            bool eraseMessage,
            bool isTopicDeleteAction = false)
        {
            var forum = await BoardContext.Current.GetRepository<Forum>().GetByIdAsync(forumId);

            await repository.DeleteRecursivelyAsync(
                forum,
                topicId,
                message,
                isModeratorChanged,
                deleteReason,
                deleteLinked,
                eraseMessage,
                isTopicDeleteAction);

            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(forumId, topicId));

            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forumId));
        }

        /// <summary>
        /// Restores a deleted message (and its replies when <paramref name="restoreLinked"/> is set), then updates the last post of the topic and the forum
        /// statistics.
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="restoreLinked">
        /// Restore the replies (quotes) of the message too.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task RestoreAsync(int forumId,
            int topicId,
            Message message,
            bool restoreLinked = true)
        {
            await repository.RestoreRecursivelyAsync(
                forumId,
                topicId,
                message,
                restoreLinked);

            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(forumId, topicId));

            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forumId));
        }

        /// <summary>
        /// Moves a message to another topic, optionally with its replies; removes the answer of the old topic when it
        /// was moved, updates the search index, the last posts of both topics and the forum statistics.
        /// </summary>
        /// <param name="oldTopic">
        /// The topic of the message.
        /// </param>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="moveToTopicId">
        /// The id of the topic that gets the message.
        /// </param>
        /// <param name="moveAll">
        /// Indicates whether the replies to the message (and their replies) are moved too.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task MoveAsync(Topic oldTopic,
            Message message,
            int moveToTopicId,
            bool moveAll)
        {
            await repository.MoveAsync(message, moveToTopicId);

            if (moveAll)
            {
                // moveAll=true anyway
                // it's in charge of moving answers of moved post
                var replies = await repository.GetAsync(m => m.ReplyTo == message.ID);

                foreach (var reply in replies)
                {
                    await repository.MoveRecursivelyAsync(reply, moveToTopicId);
                }
            }

            // the answer of the old topic was moved: the old topic has no answer anymore, the message is no
            // answer in the new topic
            if (oldTopic.AnswerMessageId is { } answerId
                && await repository.ExistsAsync(m => m.ID == answerId && m.TopicID != oldTopic.ID))
            {
                await BoardContext.Current.GetRepository<Topic>().RemoveAnswerMessageAsync(oldTopic.ID);

                var answer = await repository.GetByIdAsync(answerId);
                var answerFlags = answer.MessageFlags;

                answerFlags.IsAnswer = false;

                await repository.UpdateFlagsAsync(answerId, answerFlags.BitValue);
            }

            // the moved posts are in the other topic (and maybe forum) now
            await repository.UpdateSearchIndexOfTopicAsync(moveToTopicId);

            var topic = await BoardContext.Current.GetRepository<Topic>().GetByIdAsync(moveToTopicId);

            var newForumId = topic.ForumID;

            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(newForumId, moveToTopicId));
            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(oldTopic.ForumID, oldTopic.ID));

            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(newForumId));
            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(oldTopic.ForumID));
        }

        /// <summary>
        /// Splits posts from a topic: the posts are moved to the other topic (in the order of their dates), the
        /// first post of the topic stays.
        /// </summary>
        /// <param name="oldTopic">The topic of the posts.</param>
        /// <param name="messageIds">The posts to move.</param>
        /// <param name="moveToTopicId">The topic that gets the posts.</param>
        /// <returns>The number of moved posts.</returns>
        public async Task<int> SplitAsync(Topic oldTopic,
            ICollection<int> messageIds,
            int moveToTopicId)
        {
            var posts = (await repository.GetAsync(
                    m => m.TopicID == oldTopic.ID && m.Position > 0 && Sql.In(m.ID, messageIds)))
                .OrderBy(m => m.Posted).ThenBy(m => m.ID).ToList();

            if (posts.Count == 0)
            {
                return 0;
            }

            foreach (var post in posts)
            {
                await repository.MoveAsync(post, moveToTopicId);
            }

            // the answer of the old topic was moved: the old topic has no answer anymore, the post is no
            // answer in the new topic
            if (oldTopic.AnswerMessageId is { } answerId && posts.Exists(p => p.ID == answerId))
            {
                await BoardContext.Current.GetRepository<Topic>().RemoveAnswerMessageAsync(oldTopic.ID);

                var answer = await repository.GetByIdAsync(answerId);
                var answerFlags = answer.MessageFlags;

                answerFlags.IsAnswer = false;

                await repository.UpdateFlagsAsync(answerId, answerFlags.BitValue);
            }

            await repository.UpdateSearchIndexOfTopicAsync(moveToTopicId);

            var topic = await BoardContext.Current.GetRepository<Topic>().GetByIdAsync(moveToTopicId);

            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(topic.ForumID, moveToTopicId));
            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(oldTopic.ForumID, oldTopic.ID));

            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(topic.ForumID));
            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(oldTopic.ForumID));

            return posts.Count;
        }

        /// <summary>
        /// Gets the approved replies to a message with their referenced records loaded.
        /// </summary>
        /// <param name="messageId">
        /// The message Id.
        /// </param>
        /// <returns>
        /// The replies to the message.
        /// </returns>
        public List<Message> Replies(int messageId)
        {
            return repository.DbAccess.Execute(
                db => db.Connection.LoadSelect<Message>(m => (m.Flags & 16) == 16 && m.ReplyTo == messageId));
        }

        /// <summary>
        /// Finds the post of the topic that is shown: the given message if it is in the topic, otherwise the first
        /// post newer than <paramref name="lastRead"/>, otherwise the newest post (or the first post when
        /// <paramref name="lastRead"/> is not set). Only approved posts are used.
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <param name="messageId">
        /// The id of the message to find, or <see langword="null"/>.
        /// </param>
        /// <param name="lastRead">
        /// The date the user last read the topic (a date before the minimum database date means not set).
        /// </param>
        /// <param name="showDeleted">
        /// Indicates whether the posts that are flagged as deleted are included.
        /// </param>
        /// <returns>
        /// The position of the post among the posts the user sees and its id (id 0 when the topic has no such post).
        /// </returns>
        public (int MessagePosition, int MessageID) FindUnread(int topicId,
            int? messageId,
            DateTime lastRead,
            bool showDeleted)
        {
            var minDateTime = DateTimeHelper.SqlDbMinTime().AddYears(-1);

            // the position of the message among the posts the user sees (the pages list only these), the stored
            // position also counts the deleted and not approved posts: the page of the message was wrong
            (int MessagePosition, int MessageID) VisiblePosition((int MessagePosition, int MessageID) found)
            {
                if (found.MessageID <= 0)
                {
                    return found;
                }

                var posted = repository.GetById(found.MessageID).Posted;
                var id = found.MessageID;

                // the posts are listed by date and id (posts of the same second, MySQL saves whole seconds)
                var position = showDeleted
                                   ? repository.Count(
                                       m => m.TopicID == topicId && (m.Flags & 16) == 16
                                            && (m.Posted < posted || m.Posted == posted && m.ID < id))
                                   : repository.Count(
                                       m => m.TopicID == topicId && (m.Flags & 16) == 16 && (m.Flags & 8) != 8
                                            && (m.Posted < posted || m.Posted == posted && m.ID < id));

                return ((int)position, found.MessageID);
            }

            (int MessagePosition, int MessageID) message;

            if (messageId.HasValue)
            {
                message = repository.DbAccess.Execute(
                    db =>
                    {
                        var expression = db.Connection.From<Message>();

                        if (showDeleted)
                        {
                            expression.Where<Message>(
                                m => m.ID == messageId && m.TopicID == topicId && (m.Flags & 16) == 16);
                        }
                        else
                        {
                            expression.Where<Message>(
                                m => m.ID == messageId && m.TopicID == topicId && (m.Flags & 16) == 16 &&
                                     (m.Flags & 8) != 8);
                        }

                        expression.OrderBy(m => m.Posted);

                        expression.Limit(1);

                        expression.Select(m => new { MessagePosition = m.Position, MessageID = m.ID });

                        return db.Connection.Single<(int MessagePosition, int MessageID)>(expression);
                    });

                if (message.MessageID > 0)
                {
                    return VisiblePosition(message);
                }
            }

            // -- if value > yaf db min value (1-1-1903) we are looking for first unread
            if (lastRead > minDateTime)
            {
                // -- a message with the id was not found, or we are looking for first unread or last post
                message = repository.DbAccess.Execute(
                    db =>
                    {
                        var expression = db.Connection.From<Message>();

                        if (showDeleted)
                        {
                            expression.Where<Message>(
                                m => m.TopicID == topicId && (m.Flags & 16) == 16 && m.Posted > lastRead);
                        }
                        else
                        {
                            expression.Where<Message>(
                                m => m.TopicID == topicId && (m.Flags & 16) == 16 && (m.Flags & 8) != 8 &&
                                     m.Posted > lastRead);
                        }

                        expression.OrderBy(m => m.Posted);

                        expression.Limit(1);

                        expression.Select(m => new { MessagePosition = m.Position, MessageID = m.ID });

                        return db.Connection.Single<(int MessagePosition, int MessageID)>(expression);
                    });

                if (message.MessageID > 0)
                {
                    return VisiblePosition(message);
                }
            }

            // -- if first unread was not found, or we're looking for last posted
            message = repository.DbAccess.Execute(
                db =>
                {
                    var expression = db.Connection.From<Message>();

                    if (showDeleted)
                    {
                        expression.Where<Message>(m => m.TopicID == topicId && (m.Flags & 16) == 16);
                    }
                    else
                    {
                        expression.Where<Message>(
                            m => m.TopicID == topicId && (m.Flags & 16) == 16 && (m.Flags & 8) != 8);
                    }

                    if (lastRead > minDateTime)
                    {
                        expression.OrderByDescending(m => m.Posted);
                    }
                    else
                    {
                        expression.OrderBy(m => m.Posted);
                    }

                    expression.Limit(1);

                    expression.Select(m => new { MessagePosition = m.Position, MessageID = m.ID });

                    return db.Connection.Single<(int MessagePosition, int MessageID)>(expression);
                });

            return VisiblePosition(message);
        }

        /// <summary>
        /// Resolves the report of a message: marks the report as resolved by the user and removes the reported flag
        /// of the message.
        /// </summary>
        /// <param name="messageId">
        /// The message Id.
        /// </param>
        /// <param name="userId">
        /// The id of the user who resolves the report.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task ReportResolveAsync(int messageId,
            int userId)
        {
            await BoardContext.Current.GetRepository<MessageReported>().UpdateOnlyAsync(
                () => new MessageReported { Resolved = true, ResolvedBy = userId, ResolvedDate = DateTime.UtcNow },
                m => m.ID == messageId);

            var flags = new MessageFlags(
                await repository.DbAccess.ExecuteAsync(
                    db => db.ScalarAsync<Message, int>(m => m.Flags, m => m.ID == messageId)))
            {
                IsReported = false
            };

            await repository.UpdateFlagsAsync(messageId, flags.BitValue);

            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));
        }

        /// <summary>
        /// Saves a new post at the end of the topic: gives the author (not a guest) reputation points, adds the post to
        /// the search index and approves it when the approved flag is set.
        /// </summary>
        /// <param name="forum">
        /// The forum.
        /// </param>
        /// <param name="topic">
        /// The topic.
        /// </param>
        /// <param name="user">
        /// The author.
        /// </param>
        /// <param name="message">
        /// The text of the post.
        /// </param>
        /// <param name="guestUserName">
        /// The guest user name.
        /// </param>
        /// <param name="ipAddress">
        /// The IP Address.
        /// </param>
        /// <param name="posted">
        /// The date of the post.
        /// </param>
        /// <param name="replyTo">
        /// The id of the message this post replies to, or <see langword="null"/>.
        /// </param>
        /// <param name="flags">
        /// The Message flags.
        /// </param>
        /// <returns>
        /// The new message (with its id).
        /// </returns>
        public async Task<Message> SaveNewAsync(Forum forum,
            Topic topic,
            User user,
            string message,
            string guestUserName,
            string ipAddress,
            DateTime posted,
            int? replyTo,
            MessageFlags flags)
        {
            int position;

            var maxPosition = repository.DbAccess.Execute(
                db => db.Connection.Scalar<Message, int?>(m => Sql.Max(m.Position), m => m.TopicID == topic.ID));

            if (maxPosition.HasValue)
            {
                // Normal Reply
                position = maxPosition.Value + 1;
            }
            else
            {
                // New Topic
                position = 0;
            }

            // Add points to Users total reputation points (the user who posts: also a scheduled topic, the task has no
            // page user)
            if (!user.UserFlags.IsGuest)
            {
                await BoardContext.Current.GetRepository<User>().UpdateAddAsync(
                    () => new User { Points = 3 },
                    u => u.ID == user.ID);
            }

            var replaceName = user.UserFlags.IsGuest ? guestUserName : user.DisplayName;

            var newMessage = new Message
            {
                UserID = user.ID,
                MessageText = message,
                TopicID = topic.ID,
                Posted = posted,
                UserName = guestUserName,
                UserDisplayName = replaceName,
                IP = ipAddress,
                ReplyTo = replyTo,
                Position = position,
                Indent = 0,
                Flags = flags.BitValue,
                ExternalMessageId = null
            };

            var newMessageId = await repository.InsertAsync(
                newMessage);

            newMessage.ID = newMessageId;

            // Add to search index (a reply gets the tags and the description of the topic, the tags of a new topic are
            // added to its index entries when they are saved)
            var newSearchMessage = new SearchMessage
            {
                MessageId = newMessageId,
                Message = message,
                Flags = flags.BitValue,
                Posted = posted.ToString(CultureInfo.InvariantCulture),
                UserName = user.Name,
                UserDisplayName = user.DisplayName,
                UserStyle = user.UserStyle,
                UserId = user.ID,
                TopicId = topic.ID,
                Topic = topic.TopicName,
                ForumId = forum.ID,
                TopicTags = BoardContext.Current.GetRepository<TopicTag>().ListAsDelimitedString(topic.ID),
                ForumName = forum.Name,
                Description = topic.Description
            };

            try
            {
                BoardContext.Current.Get<ISearch>().AddSearchIndexItem(newSearchMessage);
            }
            catch (Exception ex)
            {
                BoardContext.Current.Get<ILogger<IRepository<Message>>>().Error(ex, ex.Message);
            }

            if (flags.IsApproved)
            {
                await repository.ApproveAsync(newMessageId, forum.ID);
                BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(forum.ID));
            }

            return newMessage;
        }

        /// <summary>
        /// Gets the posts of a forum that wait for the approval (not deleted, in topics that are not deleted).
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <returns>
        /// The unapproved posts with their topics and authors.
        /// </returns>
        public Task<List<Tuple<Topic, Message, User>>> UnapprovedAsync(int forumId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            expression.Join<Message>((topic, message) => message.TopicID == topic.ID)
                .Join<Message, User>((message, user) => message.UserID == user.ID).Where<Topic, Message>(
                    (topic, message) => topic.ForumID == forumId && (message.Flags & 16) != 16 &&
                                        (topic.Flags & 8) != 8 && (message.Flags & 8) != 8);

            return repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<Topic, Message, User>(expression));
        }

        /// <summary>
        /// Saves an edited post: the previous version is saved in the message history, the approval is set (or
        /// removed for spam), the topic (priority, subject, description, status, styles) is updated when given and
        /// the search index is updated.
        /// </summary>
        /// <param name="priority">
        /// The new priority of the topic, or <see langword="null"/> to keep it.
        /// </param>
        /// <param name="message">
        /// The new text of the post.
        /// </param>
        /// <param name="description">
        /// The description of the topic (saved when <paramref name="subject"/> is set).
        /// </param>
        /// <param name="status">
        /// The status of the topic (saved when <paramref name="subject"/> is set).
        /// </param>
        /// <param name="styles">
        /// The styles of the topic (saved when <paramref name="subject"/> is set).
        /// </param>
        /// <param name="subject">
        /// The new subject of the topic, not set to keep the topic unchanged.
        /// </param>
        /// <param name="reasonOfEdit">
        /// The reason of edit.
        /// </param>
        /// <param name="isModeratorChanged">
        /// Indicates whether a moderator edited the post.
        /// </param>
        /// <param name="overrideApproval">
        /// Indicates whether the post is approved also in a moderated forum.
        /// </param>
        /// <param name="topic">
        /// The Topic
        /// </param>
        /// <param name="originalMessage">
        /// The original Message.
        /// </param>
        /// <param name="originalMessageUser">
        /// The Original Message User.
        /// </param>
        /// <param name="editedBy">
        /// UserId of who edited the message.
        /// </param>
        /// <param name="forum">
        /// The Forum.
        /// </param>
        /// <param name="isPossibleSpam">
        /// The edit was found as spam: the post is hidden until a moderator approves it.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task UpdateAsync(short? priority,
            string message,
            string description,
            string status,
            string styles,
            string subject,
            string reasonOfEdit,
            bool isModeratorChanged,
            bool overrideApproval,
            Topic topic,
            Message originalMessage,
            Forum forum,
            User originalMessageUser,
            int editedBy,
            bool isPossibleSpam = false)
        {
            // MessageFlags returns a new instance on every get, so keep a local copy to modify
            var flags = originalMessage.MessageFlags;

            var wasApproved = flags.IsApproved;

            if (isPossibleSpam)
            {
                // an edit that is found as spam is hidden until a moderator approves it,
                // the approval counts the post of the user again
                if (flags.IsApproved && !forum.ForumFlags.IsTest)
                {
                    await BoardContext.Current.GetRepository<User>().UpdateAddAsync(
                        () => new User { NumPosts = -1 },
                        u => u.ID == originalMessage.UserID);
                }

                flags.IsApproved = false;
            }
            else if (overrideApproval || !forum.ForumFlags.IsModerated)
            {
                flags.IsApproved = true;
            }

            // -- the newest version in the history (the key of a version is the message and the time of the edit)
            var lastEdited = BoardContext.Current.GetRepository<MessageHistory>().DbAccess.Execute(
                db => db.Connection.Scalar<MessageHistory, DateTime?>(
                    m => Sql.Max(m.Edited),
                    m => m.MessageID == originalMessage.ID));

            if (lastEdited.HasValue)
            {
                // -- MySQL saves whole seconds: an edit in the same second as the newest version gets the next second
                var edited = DateTime.UtcNow;

                if (edited < lastEdited.Value.AddSeconds(1))
                {
                    edited = lastEdited.Value.AddSeconds(1);
                }

                // -- insert current message variant - use OriginalMessage in future
                await BoardContext.Current.GetRepository<MessageHistory>().InsertAsync(
                    new MessageHistory
                    {
                        MessageID = originalMessage.ID,
                        Message = originalMessage.MessageText,
                        IP = originalMessage.IP,
                        Edited = edited,
                        EditedBy = editedBy,
                        EditReason = reasonOfEdit,
                        IsModeratorChanged = originalMessage.IsModeratorChanged.Value,
                        Flags = originalMessage.Flags
                    });
            }
            else
            {
                // -- save original message in the history if this is the first edit
                await BoardContext.Current.GetRepository<MessageHistory>().InsertAsync(
                    new MessageHistory
                    {
                        MessageID = originalMessage.ID,
                        Message = originalMessage.MessageText,
                        IP = originalMessage.IP,
                        Edited = originalMessage.Posted,
                        EditedBy = originalMessage.UserID,
                        EditReason = null,
                        IsModeratorChanged = originalMessage.IsModeratorChanged.Value,
                        Flags = originalMessage.Flags
                    });
            }

            await repository.UpdateOnlyAsync(
                () => new Message
                {
                    MessageText = message,
                    Edited = DateTime.UtcNow,
                    EditedBy = editedBy,
                    Flags = flags.BitValue,
                    IsModeratorChanged = isModeratorChanged,
                    EditReason = reasonOfEdit
                },
                m => m.ID == originalMessage.ID);

            // the first post of the topic is hidden now: the topic counts only its visible posts, so a topic without
            // one is hidden like a new topic that waits for the approval (the approval counts the posts again)
            if (isPossibleSpam && wasApproved && originalMessage.Position == 0)
            {
                var visiblePosts = (await repository.CountAsync(
                    m => m.TopicID == originalMessage.TopicID && (m.Flags & 8) != 8 && (m.Flags & 16) == 16)).ToType<int>();

                await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                    () => new Topic { NumPosts = visiblePosts },
                    t => t.ID == originalMessage.TopicID);
            }

            if (priority.HasValue)
            {
                await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                    () => new Topic { Priority = priority.Value },
                    t => t.ID == originalMessage.TopicID);
            }

            if (subject.IsSet())
            {
                await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                    () => new Topic
                    {
                        TopicName = subject, Description = description, Status = status, Styles = styles
                    },
                    t => t.ID == originalMessage.TopicID);
            }

            // Update Search index Item
            var updateMessage = new SearchMessage
            {
                MessageId = originalMessage.ID,
                Message = message,
                Flags = flags.BitValue,
                Posted = originalMessage.Posted.ToString(CultureInfo.InvariantCulture),
                UserName = originalMessageUser.Name,
                UserDisplayName = originalMessageUser.DisplayName,
                UserStyle = originalMessageUser.UserStyle,
                UserId = originalMessage.UserID,
                TopicId = originalMessage.TopicID,
                Topic = subject.IsSet() ? subject  : topic.TopicName,
                ForumId = forum.ID,
                ForumName = forum.Name,
                Description = description,
                TopicTags = BoardContext.Current.GetRepository<TopicTag>().ListAsDelimitedString(originalMessage.TopicID)
            };

            BoardContext.Current.Get<ISearch>().UpdateSearchIndexItem(updateMessage, true);

            if (forum.ForumFlags.IsModerated)
            {
                // If forum is moderated, make sure last post pointers are correct
                await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(
                    new UpdateTopicLastPostEvent(forum.ID, originalMessage.TopicID));
            }
        }

        /// <summary>
        /// Gets the date of the newest post of the user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="ip">Only the posts of this address (all guests are the same user), null for all posts.</param>
        /// <returns>The date of the newest post, or <see langword="null"/> when the user has no posts.</returns>
        public DateTime? GetUserLastPosted(int userId, string ip = null)
        {
            // No try/catch here: a genuine DB failure must propagate rather than being treated as
            // "user has no post history", which callers use to skip the anti-flood posting delay.
            var lastPostedExpression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            lastPostedExpression.Where(a => a.UserID == userId);

            if (ip is not null)
            {
                lastPostedExpression.And(a => a.IP == ip);
            }

            lastPostedExpression.Select(x => x.Posted).OrderByDescending(x => x.Posted)
                .Take(1)
                .ToMergedParamsSelectStatement();

            return repository.DbAccess
                .Execute(db => db.Connection.Column<DateTime?>(lastPostedExpression))
                .FirstOrDefault();
        }

        /// <summary>
        /// Deletes the message and, when <paramref name="deleteLinked"/> is set, its replies recursively; the
        /// messages are removed from the search index.
        /// </summary>
        /// <param name="forum">
        /// The forum.
        /// </param>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="isModeratorChanged">
        /// Indicates whether a moderator deletes the message.
        /// </param>
        /// <param name="deleteReason">
        /// The delete reason.
        /// </param>
        /// <param name="deleteLinked">
        /// Indicates whether the replies to the message are deleted too.
        /// </param>
        /// <param name="eraseMessages">
        /// Erase the messages from the database instead of only setting the deleted flag.
        /// </param>
        /// <param name="isTopicDeleteAction">
        /// Indicates whether the messages are deleted because the whole topic is deleted.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        private async Task DeleteRecursivelyAsync(Forum forum,
            int topicId,
            Message message,
            bool isModeratorChanged,
            string deleteReason,
            bool deleteLinked,
            bool eraseMessages,
            bool isTopicDeleteAction)
        {
            if (deleteLinked)
            {
                // Delete replies
                var replies = await repository.GetAsync(m => m.ReplyTo == message.ID);

                if (replies.HasItems())
                {
                    foreach (var reply in replies)
                    {
                        await repository.DeleteRecursivelyAsync(
                            forum,
                            topicId,
                            reply,
                            isModeratorChanged,
                            deleteReason,
                            true,
                            eraseMessages,
                            isTopicDeleteAction);
                    }
                }
            }

            // Ederon : erase message for good
            if (eraseMessages && BoardContext.Current.CurrentForumPage != null)
            {
                BoardContext.Current.Get<ILogger<IRepository<Message>>>().Log(
                    BoardContext.Current.PageUserID,
                    "YAF",
                    BoardContext.Current.Get<ILocalization>().GetTextFormatted("DELETED_MESSAGE", message.ID),
                    EventLogTypes.Information);
            }

            await repository.DeleteInternalAsync(
                forum,
                topicId,
                message,
                isModeratorChanged,
                deleteReason,
                eraseMessages,
                isTopicDeleteAction);

            // Delete Message from Search Index
            BoardContext.Current.Get<ISearch>().DeleteSearchIndexRecordByMessageId(message.ID);
        }

        /// <summary>
        /// Restores the message and, when <paramref name="restoreLinked"/> is set, its replies recursively; the
        /// messages are added to the search index again.
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="restoreLinked">
        /// Restore the replies (quotes) of the message too.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        private async Task RestoreRecursivelyAsync(int forumId,
            int topicId,
            Message message,
            bool restoreLinked)
        {
            // Restore replies
            var replies = restoreLinked ? (await repository.GetAsync(m => m.ReplyTo == message.ID)).ToList() : [];

            if (replies.HasItems())
            {
                foreach (var reply in replies)
                {
                    await repository.RestoreRecursivelyAsync(forumId, topicId, reply, true);
                }
            }

            await repository.RestoreInternalAsync(forumId,
                topicId,
                message);

            // deleted posts are removed from the search index, the restored post is added again
            var restored = await repository.GetByIdAsync(message.ID);

            if (restored != null)
            {
                await repository.UpdateSearchIndexAsync(restored, forumId, restored.Flags);
            }
        }

        /// <summary>
        /// Counts the posts of a user again (approved, not deleted, not in test forums), e.g. after a topic was
        /// deleted.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task UpdateUserPostCountAsync(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<Topic>((m, t) => t.ID == m.TopicID);
            expression.Join<Topic, Forum>((t, f) => f.ID == t.ForumID);

            expression.Where<Message, Topic, Forum>(
                (m, t, f) => m.UserID == userId && (m.Flags & 8) != 8 && (m.Flags & 16) == 16
                             && (f.Flags & 4) != 4);

            var postCount = repository.DbAccess.Execute(db => db.Connection.Count(expression)).ToType<int>();

            await BoardContext.Current.GetRepository<User>().UpdateOnlyAsync(
                () => new User { NumPosts = postCount },
                u => u.ID == userId);
        }

        /// <summary>
        /// Updates the search index entries of the posts of a topic after the topic or posts were moved: the entries
        /// keep the topic and the forum, the read access is checked with the forum of the entry (a topic moved to a
        /// forum the users can't read was still found).
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task UpdateSearchIndexOfTopicAsync(int topicId)
        {
            var topic = await BoardContext.Current.GetRepository<Topic>().GetByIdAsync(topicId);

            if (topic is null)
            {
                return;
            }

            // deleted posts are removed from the index
            var messages = await repository.GetAsync(m => m.TopicID == topicId && (m.Flags & 8) != 8);

            foreach (var message in messages)
            {
                await repository.UpdateSearchIndexAsync(message, topic.ForumID, message.Flags);
            }
        }

        /// <summary>
        /// Adds or updates the message in the search index (errors are logged).
        /// </summary>
        /// <param name="message">The message.</param>
        /// <param name="forumId">The forum identifier.</param>
        /// <param name="flags">The current flags of the message.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        private async Task UpdateSearchIndexAsync(Message message, int forumId, int flags)
        {
            var topic = await BoardContext.Current.GetRepository<Topic>().GetByIdAsync(message.TopicID);
            var forum = await BoardContext.Current.GetRepository<Forum>().GetByIdAsync(forumId);
            var user = await BoardContext.Current.GetRepository<User>().GetByIdAsync(message.UserID);

            if (topic is null || forum is null || user is null)
            {
                return;
            }

            try
            {
                BoardContext.Current.Get<ISearch>().UpdateSearchIndexItem(
                    new SearchMessage
                    {
                        MessageId = message.ID,
                        Message = message.MessageText,
                        Flags = flags,
                        Posted = message.Posted.ToString(CultureInfo.InvariantCulture),
                        UserName = user.Name,
                        UserDisplayName = user.DisplayName,
                        UserStyle = user.UserStyle,
                        UserId = message.UserID,
                        TopicId = message.TopicID,
                        Topic = topic.TopicName,
                        ForumId = forum.ID,
                        ForumName = forum.Name,
                        Description = topic.Description,
                        TopicTags = BoardContext.Current.GetRepository<TopicTag>().ListAsDelimitedString(message.TopicID)
                    },
                    true);
            }
            catch (Exception ex)
            {
                BoardContext.Current.Get<ILogger<IRepository<Message>>>().Error(ex, ex.Message);
            }
        }

        /// <summary>
        /// Moves the message and its replies (recursively) to another topic.
        /// </summary>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="moveToTopicId">
        /// The id of the topic that gets the messages.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        private async Task MoveRecursivelyAsync(Message message,
            int moveToTopicId)
        {
            var replies = await repository.GetAsync(m => m.ReplyTo == message.ID);

            foreach (var reply in replies)
            {
                await repository.MoveRecursivelyAsync(reply, moveToTopicId);
            }

            await repository.MoveAsync(message, moveToTopicId);
        }

        /// <summary>
        /// Deletes a single message: clears the last post of the topic and the forum when it is this message, then
        /// either erases the message with its attachments, activities, reports, thanks, bookmarks and history (an
        /// empty topic is erased too) or sets its deleted flag; finally the post counts of the author and the topic
        /// are updated.
        /// </summary>
        /// <param name="forum">
        /// The forum.
        /// </param>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="isModeratorChanged">
        /// Indicates whether a moderator deletes the message.
        /// </param>
        /// <param name="deleteReason">
        /// The delete Reason.
        /// </param>
        /// <param name="eraseMessage">
        /// Erase the message from the database instead of only setting the deleted flag.
        /// </param>
        /// <param name="isTopicDeleteAction">
        /// Indicates whether the message is deleted because the whole topic is deleted (the positions and the post
        /// count of the topic are not updated).
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        private async Task DeleteInternalAsync(Forum forum,
            int topicId,
            Message message,
            bool isModeratorChanged,
            string deleteReason,
            bool eraseMessage,
            bool isTopicDeleteAction)
        {
            // -- Update LastMessageID in Topic
            await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic
                {
                    LastPosted = null,
                    LastMessageID = null,
                    LastUserID = null,
                    LastUserName = null,
                    LastUserDisplayName = null,
                    LastMessageFlags = null
                },
                x => x.LastMessageID == message.ID);

            // -- Update LastMessageID in Forum
            await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
                () => new Forum
                {
                    LastPosted = null,
                    LastMessageID = null,
                    LastUserID = null,
                    LastUserName = null,
                    LastUserDisplayName = null
                },
                x => x.LastMessageID == message.ID);

            // -- should it be physically deleter or not?
            if (eraseMessage)
            {
                await BoardContext.Current.GetRepository<Attachment>().DeleteWithFilesAsync(x => x.MessageID == message.ID);
                await BoardContext.Current.GetRepository<Activity>().DeleteAsync(x => x.MessageID == message.ID);
                await BoardContext.Current.GetRepository<MessageReportedAudit>().DeleteAsync(x => x.MessageID == message.ID);
                await BoardContext.Current.GetRepository<MessageReported>().DeleteAsync(x => x.ID == message.ID);
                await BoardContext.Current.GetRepository<Thanks>().DeleteAsync(x => x.MessageID == message.ID);
                await BoardContext.Current.GetRepository<Bookmark>().DeleteAsync(x => x.MessageID == message.ID);

                // the warning stays (its points count), without the post
                await BoardContext.Current.GetRepository<UserWarning>().UpdateOnlyAsync(
                    () => new UserWarning { MessageID = null },
                    x => x.MessageID == message.ID);
                await BoardContext.Current.GetRepository<MessageHistory>().DeleteAsync(x => x.MessageID == message.ID);

                // -- update message positions inside the topic
                if (!isTopicDeleteAction)
                {
                    try
                    {
                        await repository.UpdateAddAsync(
                            () => new Message { Position = -1 },
                            x => x.TopicID == topicId && x.Posted > message.Posted && x.ID != message.ID);
                    }
                    catch (Exception)
                    {
                        // ignore
                    }
                }

                // -- update ReplyTo: the replies of the erased message become replies of the first message
                var replyMessage = await repository.GetSingleAsync(
                    x => x.TopicID == topicId && x.Position == 0 && x.ID != message.ID);

                if (replyMessage != null)
                {
                    await repository.UpdateOnlyAsync(
                        () => new Message { ReplyTo = replyMessage.ID },
                        x => x.TopicID == topicId && x.ReplyTo == message.ID);

                    // -- fix Reply To if equal with MessageID
                    await repository.UpdateOnlyAsync(
                        () => new Message { ReplyTo = null },
                        x => x.TopicID == topicId && x.ID == replyMessage.ID);
                }

                // -- the topic has no answer anymore (the link to the answer showed an error)
                await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                    () => new Topic { AnswerMessageId = null },
                    x => x.ID == topicId && x.AnswerMessageId == message.ID);

                // -- finally delete the message we want to delete
                await repository.DeleteByIdAsync(message.ID);

                if (await repository.CountAsync(x => x.TopicID == topicId && (x.Flags & 8) != 8) == 0)
                {
                    await BoardContext.Current.GetRepository<Topic>().DeleteAsync(
                        forum.ID,
                        topicId,
                        true);
                }
            }
            else
            {
                var flags = message.MessageFlags;

                flags.IsDeleted = true;

                // -- "Delete" it only by setting deleted flag message
                await repository.UpdateOnlyAsync(
                    () => new Message
                    {
                        IsModeratorChanged = isModeratorChanged, DeleteReason = deleteReason, Flags = flags.BitValue
                    },
                    x => x.TopicID == topicId && x.ID == message.ID);
            }

            // -- update user post count
            if (!forum.ForumFlags.IsTest)
            {
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

                expression.Join<Topic>((m, t) => t.ID == m.TopicID);
                expression.Join<Topic, Forum>((t, f) => f.ID == t.ForumID);

                expression.Where<Message, Topic, Forum>(
                    (m, t, f) => m.UserID == message.UserID && (m.Flags & 8) != 8 && (m.Flags & 16) == 16
                                 && (f.Flags & 4) != 4);

                var postCount = repository.DbAccess.Execute(db => db.Connection.Count(expression)).ToType<int>();

                await BoardContext.Current.GetRepository<User>().UpdateOnlyAsync(
                    () => new User { NumPosts = postCount },
                    u => u.ID == message.UserID);
            }

            try
            {
                // -- update topic Post Count
                if (!isTopicDeleteAction)
                {
                    await repository.UpdateTopicPostCountAsync(topicId);
                }
            }
            catch (Exception)
            {
                // Ignore if Post count is wrong
            }
        }

        /// <summary>
        /// Restores a single message: removes its deleted flag and delete reason, then updates the post counts of the
        /// author and the topic.
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        private async Task RestoreInternalAsync(int forumId,
            int topicId,
            Message message)
        {
            var flags = message.MessageFlags;

            flags.IsDeleted = false;

            // -- "Delete" it only by setting deleted flag message
            await repository.UpdateOnlyAsync(
                () => new Message
                {
                    IsModeratorChanged = false, DeleteReason = null, Flags = flags.BitValue
                },
                x => x.TopicID == topicId && x.ID == message.ID);

            // -- update user post count
            if (!await BoardContext.Current.GetRepository<Forum>()
                    .ExistsAsync(f => f.ID == forumId && (f.Flags & 4) == 4))
            {
                // the same count as after a delete (the posts of test forums are not counted)
                var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

                expression.Join<Topic>((m, t) => t.ID == m.TopicID);
                expression.Join<Topic, Forum>((t, f) => f.ID == t.ForumID);

                expression.Where<Message, Topic, Forum>(
                    (m, t, f) => m.UserID == message.UserID && (m.Flags & 8) != 8 && (m.Flags & 16) == 16
                                 && (f.Flags & 4) != 4);

                var postCount = repository.DbAccess.Execute(db => db.Connection.Count(expression)).ToType<int>();

                await BoardContext.Current.GetRepository<User>().UpdateOnlyAsync(
                    () => new User { NumPosts = postCount },
                    u => u.ID == message.UserID);
            }

            try
            {
                // -- update topic Post Count
                await repository.UpdateTopicPostCountAsync(topicId);
            }
            catch (Exception)
            {
                // Ignore if Post count is wrong
            }
        }

        /// <summary>
        /// Moves a single message to another topic: places it by its date among the posts of the topic (the positions
        /// of both topics are updated), clears the last post of the topic and the forum when it is this message,
        /// erases the old topic when it has no posts left and updates the post counts of both topics.
        /// </summary>
        /// <param name="message">
        /// The message.
        /// </param>
        /// <param name="moveToTopicId">
        /// The id of the topic that gets the message.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        private async Task MoveAsync(Message message,
            int moveToTopicId)
        {
            var moveToMessage = await repository.GetSingleAsync(x => x.Position == 0 && x.TopicID == moveToTopicId);

            var replyToId = moveToMessage?.ID;

            int position;

            try
            {
                position = await repository.DbAccess.ExecuteAsync(
                    db => db.ScalarAsync<Message, int>(
                        x => Sql.Max(x.Position) + 1,
                        x => x.TopicID == moveToTopicId && x.Posted < message.Posted));
            }
            catch (Exception)
            {
                position = 0;
            }

            await repository.UpdateAddAsync(
                () => new Message { Position = 1 },
                x => x.TopicID == moveToTopicId && x.Posted > message.Posted);

            await repository.UpdateAddAsync(
                () => new Message { Position = -1 },
                x => x.TopicID == message.TopicID && x.Posted > message.Posted);

            // -- Update LastMessageID in Topic & Forum
            await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic
                {
                    LastPosted = null,
                    LastMessageID = null,
                    LastUserID = null,
                    LastUserName = null,
                    LastUserDisplayName = null,
                    LastMessageFlags = null
                },
                x => x.LastMessageID == message.ID);

            await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
                () => new Forum
                {
                    LastPosted = null,
                    LastMessageID = null,
                    LastUserID = null,
                    LastUserName = null,
                    LastUserDisplayName = null
                },
                x => x.LastMessageID == message.ID);

            if (position == 0)
            {
                await repository.UpdateOnlyAsync(
                    () => new Message { ReplyTo = message.ID },
                    x => x.TopicID == moveToTopicId && x.ReplyTo == null);

                replyToId = null;
            }

            await repository.UpdateOnlyAsync(
                () => new Message { TopicID = moveToTopicId, ReplyTo = replyToId, Position = position },
                x => x.ID == message.ID);

            // -- Delete topic if there are no more messages
            if (await repository.CountAsync(x => x.TopicID == message.TopicID && (x.Flags & 8) != 8) == 0)
            {
                var topic = await BoardContext.Current.GetRepository<Topic>().GetByIdAsync(message.TopicID);
                var forumId = topic.ForumID;

                await BoardContext.Current.GetRepository<Topic>().DeleteAsync(forumId, message.TopicID, true);
            }

            // -- update topic Post Count
            await repository.UpdateTopicPostCountAsync(message.TopicID);
            await repository.UpdateTopicPostCountAsync(moveToTopicId);
        }

        /// <summary>
        /// Updates the post count of the topic: the posts that are not deleted (like after approving a post).
        /// Counting up and down got wrong numbers when a deleted post was deleted again, erased later,
        /// moved or restored with its replies (a topic with 0 posts is not listed anymore).
        /// </summary>
        /// <param name="topicId">The topic identifier.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        private async Task UpdateTopicPostCountAsync(int topicId)
        {
            var numPosts = (await repository.CountAsync(m => m.TopicID == topicId && (m.Flags & 8) != 8)).ToType<int>();

            await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { NumPosts = numPosts },
                x => x.ID == topicId);
        }

        /// <summary>
        /// Gets the times of the approved posts of the board since a date (the activity chart of the dashboard).
        /// </summary>
        /// <param name="boardId">The board id.</param>
        /// <param name="since">The first time (UTC).</param>
        /// <param name="firstPostsOnly">Only the first posts of the topics (the new topics).</param>
        /// <returns>The times of the posts.</returns>
        public Task<List<DateTime>> GetPostTimesAsync(int boardId, DateTime since, bool firstPostsOnly)
        {
            return repository.DbAccess.ExecuteAsync(
                db =>
                {
                    var expression = db.From<Message>()
                        .Join<Topic>((m, t) => t.ID == m.TopicID)
                        .Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                        .Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                        .Where<Message, Category>(
                            (m, c) => c.BoardID == boardId && m.Posted >= since && (m.Flags & 16) == 16 &&
                                      (m.Flags & 8) != 8);

                    if (firstPostsOnly)
                    {
                        expression.And(m => m.Position == 0);
                    }

                    return db.ColumnAsync<DateTime>(expression.Select(m => m.Posted));
                });
        }

        /// <summary>
        /// Gets the forums of the approved posts of the board since a date, one id for every post (the most active
        /// forums of the dashboard).
        /// </summary>
        /// <param name="boardId">The board id.</param>
        /// <param name="since">The first time (UTC).</param>
        /// <returns>The forum ids.</returns>
        public Task<List<int>> GetPostForumsAsync(int boardId, DateTime since)
        {
            return repository.DbAccess.ExecuteAsync(
                db =>
                {
                    var expression = db.From<Message>()
                        .Join<Topic>((m, t) => t.ID == m.TopicID)
                        .Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                        .Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                        .Where<Message, Category>(
                            (m, c) => c.BoardID == boardId && m.Posted >= since && (m.Flags & 16) == 16 &&
                                      (m.Flags & 8) != 8);

                    return db.ColumnAsync<int>(expression.Select<Topic>(t => t.ForumID));
                });
        }
    }

    private static int GetMessageCount(
        int topicId,
        bool showDeleted,
        DateTime sincePostedDate,
        DateTime toPostedDate)
    {
        // -- find total returned count
        return BoardContext.Current.GetRepository<Message>().DbAccess.Execute(
            db =>
                {
                    var countTotalExpression = db.Connection.From<Message>();

                    countTotalExpression.Where<Message>(
                        m => m.TopicID == topicId && (m.Flags & 16) == 16 && m.Posted >= sincePostedDate &&
                             m.Posted <= toPostedDate);

                    if (!showDeleted)
                    {
                        countTotalExpression.And(m => (m.Flags & 8) != 8);
                    }

                    countTotalExpression.Select(Sql.Count($"{countTotalExpression.Column<Message>(x => x.ID)}"));

                    return db.Connection.SqlScalar<int>(countTotalExpression);
                });
    }
}