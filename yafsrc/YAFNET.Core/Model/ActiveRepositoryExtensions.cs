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

namespace YAF.Core.Model;

using System.Collections.Generic;

using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
///     The active repository extensions.
/// </summary>
public static class ActiveRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Active> repository)
    {
        /// <summary>
        /// Lists the users that are browsing the forum (each user once, ordered by name, with the number of their
        /// sessions in the forum).
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <returns>
        /// The active users of the forum.
        /// </returns>
        public List<ActiveUser> ListForum(int forumId)
        {
            return repository.DbAccess.Execute(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Active>();

                    var countExpression = db.Connection.From<Active>(db.Connection.TableAlias("ac"));
                    countExpression.Where(
                        $"""
                         ac.{countExpression.Column<Active>(ac => ac.UserID)}={expression.Column<Active>(a => a.UserID, true)}
                                                             and ac.{countExpression.Column<Active>(ac => ac.ForumID)}={forumId}
                         """);
                    var countSql = countExpression.Select(Sql.Count($"{countExpression.Column<Active>(x => x.UserID)}"))
                        .ToSelectStatement();

                    // the active flags (guest, crawler) and the hidden flag of the user ("hide me")
                    expression.Join<User>((a, u) => u.ID == a.UserID).Where(a => a.ForumID == forumId)
                        .Select<Active, User>(
                            (a, b) => new
                            {
                                a.UserID,
                                UserName = b.Name,
                                UserDisplayName = b.DisplayName,
                                a.Flags,
                                IsActiveExcluded =
                                    Sql.Custom<bool>(
                                        $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&16")})"),
                                b.UserStyle,
                                b.Suspended,
                                UserCount = Sql.Custom<int>($"({countSql})"),
                                a.Browser
                            }).GroupBy<Active, User>(
                            (a, b) => new
                            {
                                a.UserID,
                                b.DisplayName,
                                b.Name,
                                b.ID,
                                a.Flags,
                                UserFlags = b.Flags,
                                b.UserStyle,
                                b.Suspended,
                                a.Browser
                            }).OrderBy<User>(u => u.Name);

                    return db.Connection.Select<ActiveUser>(expression).DistinctBy(x => x.UserID).ToList();
                });
        }

        /// <summary>
        /// Lists the users that are browsing the topic (each user once, ordered by name, with the number of their
        /// sessions in the topic).
        /// </summary>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        /// <returns>
        /// The active users of the topic.
        /// </returns>
        public List<ActiveUser> ListTopic(int topicId)
        {
            return repository.DbAccess.Execute(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Active>();

                    var countExpression = db.Connection.From<Active>(db.Connection.TableAlias("ac"));
                    countExpression.Where(
                        $"""
                         ac.{countExpression.Column<Active>(ac => ac.UserID)}={expression.Column<Active>(a => a.UserID, true)}
                                                             and ac.{countExpression.Column<Active>(ac => ac.TopicID)}={topicId}
                         """);
                    var countSql = countExpression.Select(Sql.Count($"{countExpression.Column<Active>(x => x.UserID)}"))
                        .ToSelectStatement();

                    // the active flags (guest, crawler) and the hidden flag of the user ("hide me"), the user flags
                    // are no active flags (an approved user was a guest)
                    expression.Join<User>((a, u) => u.ID == a.UserID).Where(a => a.TopicID == topicId)
                        .Select<Active, User>(
                            (a, b) => new
                            {
                                a.UserID,
                                UserName = b.Name,
                                UserDisplayName = b.DisplayName,
                                b.UserStyle,
                                a.Flags,
                                IsActiveExcluded =
                                    Sql.Custom<bool>(
                                        $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&16")})"),
                                b.Suspended,
                                UserCount = Sql.Custom<int>($"({countSql})"),
                                a.Browser
                            }).GroupBy<Active, User>(
                            (a, b) => new
                            {
                                a.UserID,
                                b.DisplayName,
                                b.Name,
                                b.ID,
                                a.Flags,
                                UserFlags = b.Flags,
                                b.UserStyle,
                                b.Suspended,
                                a.Browser
                            }).OrderBy<User>(u => u.Name);

                    return db.Connection.Select<ActiveUser>(expression).DistinctBy(x => x.UserID).ToList();
                });
        }

        /// <summary>
        /// Lists the active sessions of the registered users of the board (and of the crawlers when
        /// <paramref name="showCrawlers"/> is set) with the names of the forum and topic they are in, the last
        /// active first; the sessions and active access rows that were inactive for longer than
        /// <paramref name="activeTime"/> minutes are deleted first.
        /// </summary>
        /// <param name="showCrawlers">
        /// A value indicating whether the sessions of crawlers are listed too.
        /// </param>
        /// <param name="activeTime">
        /// The active time in minutes.
        /// </param>
        /// <param name="boardId">
        /// The board Id (default: the current board).
        /// </param>
        /// <returns>
        /// The active sessions.
        /// </returns>
        public List<ActiveUser> List(bool showCrawlers,
            int activeTime,
            int? boardId = null)
        {
            repository.DeleteActive(activeTime);

            // -- we don't delete guest access
            BoardContext.Current.GetRepository<ActiveAccess>().Delete(activeTime);

            var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

            return repository.DbAccess.Execute(
                db =>
                {
                    expression.Join<Rank>((u, r) => r.ID == u.RankID).Join<Active>((u, a) => a.UserID == u.ID);

                    if (showCrawlers)
                    {
                        expression.Where<User, Active>(
                            (u, a) => a.BoardID == (boardId ?? repository.BoardID) &&
                                      ((a.Flags & 4) == 4 || (a.Flags & 8) == 8));
                    }
                    else
                    {
                        expression.Where<User, Active>(
                            (u, a) => a.BoardID == (boardId ?? repository.BoardID) && (a.Flags & 4) == 4 && (a.Flags & 8) != 8);
                    }

                    expression.OrderByDescending<Active>(a => a.LastActive);

                    var forumExpression = db.Connection.From<Forum>(db.Connection.TableAlias("f"));
                    forumExpression.Where(
                        $"f.{forumExpression.Column<Forum>(f => f.ID)}={expression.Column<Active>(a => a.ForumID, true)}");
                    var forumSql = forumExpression.Select($"{forumExpression.Column<Forum>(x => x.Name)}")
                        .ToSelectStatement();

                    var topicExpression = db.Connection.From<Topic>(db.Connection.TableAlias("t"));
                    topicExpression.Where(
                        $"t.{topicExpression.Column<Topic>(f => f.ID)}={expression.Column<Active>(a => a.TopicID, true)}");
                    var topicSql = topicExpression.Select($"{topicExpression.Column<Topic>(x => x.TopicName)}")
                        .ToSelectStatement();

                    expression.Select<User, Rank, Active>(
                        (u, r, a) => new
                        {
                            a.UserID,
                            UserName = u.Name,
                            UserDisplayName = u.DisplayName,
                            a.IP,
                            a.SessionID,
                            a.ForumID,
                            a.TopicID,
                            a.Flags,
                            ForumName = Sql.Custom($"({forumSql})"),
                            TopicName = Sql.Custom($"({topicSql})"),
                            IsGuest =
                                Sql.Custom<bool>(
                                    $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&4")})"),
                            IsActiveExcluded =
                                Sql.Custom<bool>(
                                    $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(x => x.Flags, true)}&16")})"),
                            u.UserStyle,
                            u.Suspended,
                            UserCount = 1,
                            a.Login,
                            a.LastActive,
                            a.Referer,
                            a.Path,
                            a.Country,
                            Active = Sql.Custom(
                                $"{OrmLiteConfig.DialectProvider.DateDiffFunction("minute", expression.Column<Active>(x => x.Login, true), expression.Column<Active>(x => x.LastActive, true))}"),
                            a.Browser,
                            a.Platform,
                            a.UserAgent,
                            a.ForumPage
                        });

                    return db.Connection.Select<ActiveUser>(expression);
                });
        }

        /// <summary>
        /// Gets a page of the active sessions of the current board (the last active first) with the names of the
        /// forum and topic they are in and whether <paramref name="userId"/> can read that forum.
        /// </summary>
        /// <param name="userId">
        /// The id of the user who views the list.
        /// </param>
        /// <param name="showGuests">
        /// A value indicating whether guest sessions are listed.
        /// </param>
        /// <param name="showCrawlers">
        /// A value indicating whether crawler sessions are listed.
        /// </param>
        /// <param name="pageIndex">
        /// The page Index.
        /// </param>
        /// <param name="pageSize">
        /// The page Size.
        /// </param>
        /// <param name="guestsOnly">
        /// Only the guests (and crawlers when shown).
        /// </param>
        /// <param name="hiddenOnly">
        /// Only the hidden users ("hide me" of the active users).
        /// </param>
        /// <param name="hideHidden">
        /// Without the hidden users, the user who views the list sees the own session.
        /// </param>
        /// <returns>
        /// The active sessions of the page; <c>UserCount</c> holds the total number of listed sessions.
        /// </returns>
        public List<ActiveUser> ListUsersPaged(int userId,
            bool showGuests,
            bool showCrawlers,
            int pageIndex,
            int pageSize,
            bool guestsOnly = false,
            bool hiddenOnly = false,
            bool hideHidden = false)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

            return repository.DbAccess.Execute(
                db =>
                {
                    expression.Join<Rank>((u, r) => r.ID == u.RankID).Join<Active>((u, a) => a.UserID == u.ID)
                        .Join<Active, ActiveAccess>((a, x) => x.ForumID == (a.ForumID ?? 0));

                    expression.Where<Active, ActiveAccess>(
                        (a, x) => a.BoardID == repository.BoardID && x.UserID == userId);

                    // crawlers are guest sessions flagged as crawler (ActiveFlags.IsCrawler)
                    if (showGuests)
                    {
                        if (!showCrawlers)
                        {
                            // members and guests without crawlers
                            expression.And<Active>(a => ((a.Flags ?? 0) & 8) != 8);
                        }
                    }
                    else if (showCrawlers)
                    {
                        // members and crawlers
                        expression.And<User, Active>(
                            (u, a) => (u.Flags & 4) != 4 || ((a.Flags ?? 0) & 8) == 8);
                    }
                    else
                    {
                        // members only
                        expression.And<User>(u => (u.Flags & 4) != 4);
                    }

                    // the filters are part of the query: the page and the count only have the listed users
                    if (guestsOnly)
                    {
                        expression.And<User>(u => (u.Flags & 4) == 4);
                    }

                    if (hiddenOnly)
                    {
                        expression.And<User>(u => (u.Flags & 16) == 16);
                    }

                    if (hideHidden)
                    {
                        expression.And<User>(u => (u.Flags & 16) != 16 || u.ID == userId);
                    }

                    var countExpression = expression;
                    var countSql = countExpression.Select(Sql.Count($"{countExpression.Column<Active>(x => x.UserID, true)}"))
                        .ToSelectStatement();

                    expression.OrderByDescending<Active>(a => a.LastActive).Page(pageIndex, pageSize);

                    var forumExpression = db.Connection.From<Forum>(db.Connection.TableAlias("f"));
                    forumExpression.Where(
                        $"f.{forumExpression.Column<Forum>(f => f.ID)}={expression.Column<Active>(a => a.ForumID, true)}");
                    var forumSql = forumExpression.Select($"{forumExpression.Column<Forum>(x => x.Name)}")
                        .ToSelectStatement();

                    var topicExpression = db.Connection.From<Topic>(db.Connection.TableAlias("t"));
                    topicExpression.Where(
                        $"t.{topicExpression.Column<Topic>(f => f.ID)}={expression.Column<Active>(a => a.TopicID, true)}");
                    var topicSql = topicExpression.Select($"{topicExpression.Column<Topic>(x => x.TopicName)}")
                        .ToSelectStatement();

                    expression.Select<User, Rank, Active, ActiveAccess>(
                        (u, r, a, x) => new
                        {
                            a.UserID,
                            UserName = u.Name,
                            UserDisplayName = u.DisplayName,
                            a.IP,
                            a.SessionID,
                            a.ForumID,
                            HasForumAccess = x.ReadAccess,
                            a.TopicID,
                            a.Flags,
                            ForumName = Sql.Custom($"({forumSql})"),
                            TopicName = Sql.Custom($"({topicSql})"),
                            IsGuest =
                                Sql.Custom<bool>(
                                    $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(user => user.Flags, true)}&4")})"),
                            IsCrawler = a.Flags & 8,
                            IsActiveExcluded =
                                Sql.Custom<bool>(
                                    $"({OrmLiteConfig.DialectProvider.ConvertFlag($"{expression.Column<User>(user => user.Flags, true)}&16")})"),
                            u.UserStyle,
                            u.Suspended,
                            UserCount = Sql.Custom<int>($"({countSql})"),
                            a.Login,
                            a.LastActive,
                            a.Country,
                            a.Referer,
                            a.Path,
                            Active = Sql.Custom(
                                $"{OrmLiteConfig.DialectProvider.DateDiffFunction("minute", expression.Column<Active>(ac => ac.Login, true), expression.Column<Active>(ac => ac.LastActive, true))}"),
                            a.Browser,
                            a.Platform,
                            a.UserAgent,
                            a.ForumPage
                        });

                    return db.Connection.Select<ActiveUser>(expression);
                });
        }

        /// <summary>
        /// Counts the active sessions of the board.
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <returns>
        /// The number of sessions without hidden users, of registered members (not hidden), of guests and of
        /// hidden members.
        /// </returns>
        public (int ActiveUsers, int ActiveMembers, int ActiveGuests, int ActiveHidden) Stats(int boardId)
        {
            return repository.DbAccess.Execute(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Active>();

                    expression.Join<User>((x, u) => u.ID == x.UserID);

                    expression.Where<User>(u => u.BoardID == boardId && (u.Flags & 16) != 16);

                    // -- count Members
                    var countMembersExpression = OrmLiteConfig.DialectProvider.SqlExpression<Active>();

                    countMembersExpression.Join<User>((x, u) => u.ID == x.UserID);

                    countMembersExpression.Where<Active, User>(
                        (x, u) => x.BoardID == boardId && (u.Flags & 16) != 16 && (u.Flags & 2) == 2 && (u.Flags & 4) != 4);

                    var countMembersSql = countMembersExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    // -- count Guests
                    var countGuestsExpression = OrmLiteConfig.DialectProvider.SqlExpression<Active>();

                    countGuestsExpression.Join<User>((x, u) => u.ID == x.UserID);

                    countGuestsExpression.Where<Active, User>((x, u) => x.BoardID == boardId && (u.Flags & 4) == 4);

                    var countGuestsSql = countGuestsExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    // -- count Hidden
                    var countHiddenExpression = OrmLiteConfig.DialectProvider.SqlExpression<Active>();

                    countHiddenExpression.Join<User>((x, u) => u.ID == x.UserID);

                    countHiddenExpression.Where<Active, User>(
                        (x, u) => x.BoardID == boardId && (u.Flags & 2) == 2 && (u.Flags & 16) == 16);

                    var countHiddenSql = countHiddenExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    expression.Take(1).Select<Active>(
                        x => new
                        {
                            ActiveUsers = Sql.Count("1"),
                            ActiveMembers = Sql.Custom($"({countMembersSql})"),
                            ActiveGuests = Sql.Custom($"({countGuestsSql})"),
                            ActiveHidden = Sql.Custom($"({countHiddenSql})")
                        });

                    return db.Connection
                        .Single<(int ActiveUsers, int ActiveMembers, int ActiveGuests, int ActiveHidden)>(expression);
                });
        }

        /// <summary>
        /// Deletes the sessions that were not active in the last <paramref name="activeTime"/> minutes.
        /// </summary>
        /// <param name="activeTime">
        /// The active time in minutes.
        /// </param>
        private void DeleteActive(int activeTime)
        {
            repository.DbAccess.Execute(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Active>();

                    expression.Where(
                        $"{OrmLiteConfig.DialectProvider.DateDiffFunction("minute", expression.Column<Active>(x => x.LastActive, true), OrmLiteConfig.DialectProvider.GetUtcDateFunction())} > {activeTime}");

                    return db.Connection.Delete(expression);
                });
        }
    }
}