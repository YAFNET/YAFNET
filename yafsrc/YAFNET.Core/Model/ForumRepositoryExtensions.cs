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
using System.Web;

using YAF.Types.Constants;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Model;

/// <summary>
/// The Forum repository extensions: save, list, move and delete forums, and keep their stats up to date.
/// </summary>
public static class ForumRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Forum> repository)
    {
        /// <summary>
        /// Saves a forum, or creates a new forum if <paramref name="forumId"/> is <c>null</c>. When an existing forum
        /// is moved to another category its sub forums are moved with it.
        /// </summary>
        /// <param name="forumId">
        /// The forum id, <c>null</c> for a new forum.
        /// </param>
        /// <param name="categoryId">
        /// The category id.
        /// </param>
        /// <param name="parentId">
        /// The id of the parent forum, <c>null</c> or <c>0</c> for a forum without parent.
        /// </param>
        /// <param name="name">
        /// The name.
        /// </param>
        /// <param name="description">
        /// The description.
        /// </param>
        /// <param name="sortOrder">
        /// The sort order.
        /// </param>
        /// <param name="locked">
        /// If set to <c>true</c> the forum is locked.
        /// </param>
        /// <param name="hidden">
        /// If set to <c>true</c> the forum is hidden from users without read access.
        /// </param>
        /// <param name="isTest">
        /// If set to <c>true</c> the forum is a test forum (its posts don't count).
        /// </param>
        /// <param name="moderated">
        /// If set to <c>true</c> the posts of the forum are moderated.
        /// </param>
        /// <param name="moderatedPostCount">
        /// The number of posts after which the posts of a user are no longer moderated, or <c>null</c>.
        /// </param>
        /// <param name="isModeratedNewTopicOnly">
        /// If set to <c>true</c> only new topics are moderated.
        /// </param>
        /// <param name="remoteUrl">
        /// The url of the forum if it is a link to another site, or empty.
        /// </param>
        /// <param name="themeUrl">
        /// The theme url.
        /// </param>
        /// <param name="imageUrl">
        /// The image url.
        /// </param>
        /// <param name="styles">
        /// The styles.
        /// </param>
        /// <returns>
        /// The id of the saved or new forum.
        /// </returns>
        public int Save(int? forumId,
            int categoryId,
            int? parentId,
            string name,
            string description,
            int sortOrder,
            bool locked,
            bool hidden,
            bool isTest,
            bool moderated,
            int? moderatedPostCount,
            bool isModeratedNewTopicOnly,
            string remoteUrl,
            string themeUrl,
            string imageUrl,
            string styles)
        {
            if (parentId is 0)
            {
                parentId = null;
            }

            if (remoteUrl.IsNotSet())
            {
                remoteUrl = null;
            }

            var flags = new ForumFlags
            {
                IsLocked = locked, IsHidden = hidden, IsTest = isTest, IsModerated = moderated
            };

            if (!forumId.HasValue)
            {
                var newForumId = repository.Insert(
                    new Forum
                    {
                        ParentID = parentId,
                        Name = name,
                        Description = description,
                        SortOrder = sortOrder,
                        CategoryID = categoryId,
                        RemoteURL = remoteUrl,
                        ThemeURL = themeUrl,
                        ImageURL = imageUrl,
                        Styles = styles,
                        Flags = flags.BitValue,
                        ModeratedPostCount = moderatedPostCount,
                        IsModeratedNewTopicOnly = isModeratedNewTopicOnly
                    });

                return newForumId;
            }

            var oldCategoryId = repository.GetById(forumId.Value)?.CategoryID;

            repository.UpdateOnly(
                () => new Forum
                {
                    ParentID = parentId,
                    Name = name,
                    Description = description,
                    SortOrder = sortOrder,
                    CategoryID = categoryId,
                    RemoteURL = remoteUrl,
                    ThemeURL = themeUrl,
                    ImageURL = imageUrl,
                    Styles = styles,
                    Flags = flags.BitValue,
                    ModeratedPostCount = moderatedPostCount,
                    IsModeratedNewTopicOnly = isModeratedNewTopicOnly
                },
                f => f.ID == forumId);

            // the sub forums are moved with the forum to the other category (they are shown below the forum)
            if (oldCategoryId.HasValue && oldCategoryId != categoryId)
            {
                var forums = repository.Get(f => f.CategoryID == oldCategoryId.Value);

                var moved = new HashSet<int> { forumId.Value };
                var parents = new List<int> { forumId.Value };

                while (parents.Count > 0)
                {
                    parents = [.. forums.Where(f => f.ParentID.HasValue && parents.Contains(f.ParentID.Value) && moved.Add(f.ID))
                                  .Select(f => f.ID)];

                    foreach (var subForumId in parents)
                    {
                        repository.UpdateOnly(() => new Forum { CategoryID = categoryId }, f => f.ID == subForumId);
                    }
                }
            }

            return forumId.Value;
        }

        /// <summary>
        /// Checks if the forum has sub forums.
        /// </summary>
        /// <param name="forumId">
        /// The forum Id.
        /// </param>
        /// <returns>
        /// <c>true</c> if the forum has at least one sub forum.
        /// </returns>
        public bool IsParentsChecker(int forumId)
        {
            return repository.Exists(f => f.ParentID == forumId);
        }

        /// <summary>
        /// Checks if a forum would be its own (indirect) parent: the new parent is the forum itself
        /// or one of its sub forums (the forums would be a loop).
        /// </summary>
        /// <param name="forumId">The forum identifier.</param>
        /// <param name="parentId">The new parent forum identifier.</param>
        /// <returns>Returns if the parent is the forum or one of its sub forums.</returns>
        public bool IsOwnSubForum(int forumId, int parentId)
        {
            var visited = new HashSet<int>();
            int? current = parentId;

            // up the parents of the new parent (an existing loop ends the search)
            while (current.HasValue && visited.Add(current.Value))
            {
                if (current.Value == forumId)
                {
                    return true;
                }

                current = repository.GetById(current.Value)?.ParentID;
            }

            return false;
        }

        /// <summary>
        /// Lists all categories of the board with their forums, sorted by the sort order of the categories and forums.
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <returns>
        /// The categories with their forums; a category without forums is listed once with an empty forum.
        /// </returns>
        public List<Tuple<Category,Forum>> ListAll(int boardId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Category>();

            expression.LeftJoin<Category, Forum>((category, forum) => category.ID == forum.CategoryID)
                .Where<Forum, Category>((forum, category) => category.BoardID == boardId)
                .OrderBy<Category>(c => c.SortOrder).ThenBy<Forum>(f => f.SortOrder).ThenBy<Category>(c => c.ID)
                .ThenBy<Forum>(f => f.ID);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Category, Forum>(expression));
        }

        /// <summary>
        /// Lists the forums of the active categories of the board that the user can read, without the forums that
        /// are links to other sites.
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <returns>
        /// The forums with their category and the access of the user.
        /// </returns>
        public List<Tuple<Forum, Category, ActiveAccess>> ListAllWithAccess(int boardId,
            int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

            expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                .Join<ActiveAccess>((forum, active) => active.ForumID == forum.ID)
                .Where<Forum, Category, ActiveAccess>(
                    (forum, category, active) =>
                        active.UserID == userId && category.BoardID == boardId && active.ReadAccess && forum.RemoteURL == null && (category.Flags & 1) == 1)
                .OrderBy<Category>(c => c.SortOrder).ThenBy<Forum>(f => f.SortOrder).ThenBy<Category>(c => c.ID)
                .ThenBy<Forum>(f => f.ID);

            return repository.DbAccess.Execute(
                db => db.Connection.SelectMulti<Forum, Category, ActiveAccess>(expression));
        }

        /// <summary>
        /// Lists the forums of a category that can be the parent of a forum: all forums of the category (also of an
        /// inactive category) as a tree, indented per level, without the forum and its sub forums.
        /// </summary>
        /// <param name="categoryId">The category identifier.</param>
        /// <param name="forumId">The edited forum (null for a new forum).</param>
        /// <returns>The forums in the order of the tree.</returns>
        public List<ForumSorted> ListParentForums(int categoryId, int? forumId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

            expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                .Where<Forum, Category>(
                    (forum, category) => category.BoardID == repository.BoardID && category.ID == categoryId)
                .OrderBy<Forum>(f => f.SortOrder).ThenBy<Forum>(f => f.ID);

            var forums = repository.DbAccess.Execute(db => db.Connection.Select(expression));

            var ids = forums.Select(f => f.ID).ToHashSet();
            var children = forums.Where(f => f.ParentID.HasValue).ToLookup(f => f.ParentID.Value);
            var added = new HashSet<int>();
            var sortedList = new List<ForumSorted>();

            void Add(Forum forum, int depth)
            {
                // the forum itself and its sub forums can't be its parent, a broken hierarchy is listed once
                if (forum.ID == forumId || !added.Add(forum.ID))
                {
                    return;
                }

                sortedList.Add(
                    new ForumSorted
                    {
                        ForumID = forum.ID,
                        Forum = depth > 0
                            ? $"{string.Concat(Enumerable.Repeat("\u00A0\u00A0\u00A0", depth - 1))} - {forum.Name}"
                            : forum.Name,
                        Icon = "layer-group"
                    });

                foreach (var child in children[forum.ID])
                {
                    Add(child, depth + 1);
                }
            }

            foreach (var forum in forums.Where(f => !f.ParentID.HasValue || !ids.Contains(f.ParentID.Value)))
            {
                Add(forum, 0);
            }

            return sortedList;
        }

        /// <summary>
        /// Lists the forums without parent of a category of the current board (only if the category is active).
        /// </summary>
        /// <param name="categoryId">
        /// The category ID.
        /// </param>
        /// <returns>
        /// The forums, sorted by their sort order.
        /// </returns>
        public List<ForumSorted> ListAllFromCategory(int categoryId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

            expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
                .Where<Forum, Category>(
                    (forum, category) => category.BoardID == repository.BoardID && category.ID == categoryId && (category.Flags & 1) == 1
                                         && forum.ParentID == null).OrderBy<Forum>(f => f.SortOrder)
                .ThenBy<Forum>(f => f.ID);

            var list = repository.DbAccess.Execute(db => db.Connection.Select(expression));

            var sortedList = new List<ForumSorted>();

            list.ForEach(
                forum =>
                {
                    // import the row into the destination
                    var item = new ForumSorted { ForumID = forum.ID, Forum = forum.Name, Icon = "layer-group" };

                    sortedList.Add(item);
                });

            return sortedList;
        }

        /// <summary>
        /// Gets the forums the user can read whose name contains the search term, grouped by category and ordered
        /// as a tree (for a forum select). The forum list is cached per page user for 5 minutes.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="searchTerm">
        /// The text the forum names must contain (case is ignored).
        /// </param>
        /// <returns>
        /// The matching forums grouped by category.
        /// </returns>
        public List<SelectGroup> ListAllSorted(int boardId,
            int userId,
            string searchTerm)
        {
            var list = BoardContext.Current.Get<IDataCache>().GetOrSet(
                string.Format(Constants.Cache.ForumJump, BoardContext.Current.PageUserID.ToString()),
                () => repository.ListAllWithAccess(boardId, userId),
                TimeSpan.FromMinutes(5));

            return repository.SortList(OrderAsTree(list).Where(x =>
                x.Item.Item1.Name.Contains(searchTerm, StringComparison.InvariantCultureIgnoreCase)));
        }

        /// <summary>
        /// Gets a forum the user can read as a select group of its category (for a forum select). The forum list is
        /// cached per page user for 5 minutes.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="forumId">
        /// The id of the forum.
        /// </param>
        /// <returns>
        /// The forum in the group of its category, or an empty list if the user can't read the forum.
        /// </returns>
        public List<SelectGroup> ListAllSorted(int boardId,
            int userId,
            int forumId)
        {
            var list = BoardContext.Current.Get<IDataCache>().GetOrSet(
                string.Format(Constants.Cache.ForumJump, BoardContext.Current.PageUserID.ToString()),
                () => repository.ListAllWithAccess(boardId, userId),
                TimeSpan.FromMinutes(5));

            return repository.SortList(OrderAsTree(list).Where(x => x.Item.Item1.ID == forumId));
        }

        /// <summary>
        /// Gets one page of the forums the user can read, grouped by category and ordered as a tree (for a forum
        /// select). The forum list is cached per page user for 5 minutes.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="pageIndex">
        /// The page index
        /// </param>
        /// <param name="pageSize">
        /// The page size
        /// </param>
        /// <param name="pager">
        /// Returns the pager with the page index, page size and total number of forums.
        /// </param>
        /// <returns>
        /// The forums of the page grouped by category.
        /// </returns>
        public List<SelectGroup> ListAllSorted(int boardId,
            int userId,
            int pageIndex,
            int pageSize,
            out Paging pager)
        {
            pager = new Paging { CurrentPageIndex = pageIndex, PageSize = pageSize };

            var forums = BoardContext.Current.Get<IDataCache>().GetOrSet(
                string.Format(Constants.Cache.ForumJump, BoardContext.Current.PageUserID.ToString()),
                () => repository.ListAllWithAccess(boardId, userId),
                TimeSpan.FromMinutes(5));

            // the pages of the tree (a sub forum follows its parent)
            var list = OrderAsTree(forums).GetPaged(pager);

            return repository.SortList(list);
        }

        /// <summary>
        /// Lists one page of the forums of the active categories of the board for the forum index, with their
        /// stats, last post, number of viewers and number of sub forums. A forum without read access is listed
        /// unless it is hidden.
        /// </summary>
        /// <param name="boardId">
        /// The Board ID
        /// </param>
        /// <param name="userId">
        /// The user ID.
        /// </param>
        /// <param name="categoryId">
        /// The category ID, or <c>null</c> for all categories.
        /// </param>
        /// <param name="parentId">
        /// The Parent ID, or <c>null</c> for the forums of all levels.
        /// </param>
        /// <param name="findLastRead">
        /// If set to <c>true</c> the last access dates of the user to the forum and to its last topic are read.
        /// </param>
        /// <param name="pageIndex">
        /// The Current Page Index
        /// </param>
        /// <param name="pageSize">
        /// The Number of items to retrieve.
        /// </param>
        /// <returns>
        /// The forums of the page (each row has the total number of forums).
        /// </returns>
        public async Task<List<ForumRead>> ListReadAsync(int boardId,
            int userId,
            int? categoryId,
            int? parentId,
            bool findLastRead,
            int pageIndex,
            int pageSize)
        {
            return await repository.DbAccess.ExecuteAsync(async db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Category>();

                    var countViewsExpression = db.From<Active>(db.TableAlias("x"));
                    countViewsExpression.Where(
                        $"""
                         x.{countViewsExpression.Column<Active>(x => x.ForumID)}=
                                                            {expression.Column<Forum>(x => x.ID, true)}
                         """);
                    var countViewsSql = countViewsExpression.Select(Sql.Count("1")).ToSelectStatement();

                    var lastTopicAccessSql = "NULL";
                    var lastForumAccessSql = "NULL";

                    if (findLastRead)
                    {
                        var topicAccessExpression =
                            db.From<TopicReadTracking>(db.TableAlias("y"));
                        topicAccessExpression.Where(
                            $"""
                             y.{topicAccessExpression.Column<TopicReadTracking>(y => y.TopicID)}={expression.Column<Topic>(x => x.ID, true)}
                                                                 and y.{topicAccessExpression.Column<TopicReadTracking>(y => y.UserID)}={userId}
                             """);
                        lastTopicAccessSql = topicAccessExpression.Select(
                                $" {topicAccessExpression.Column<TopicReadTracking>(x => x.LastAccessDate)}")
                            .ToSelectStatement();

                        var forumAccessExpression =
                            db.From<ForumReadTracking>(db.TableAlias("x"));
                        forumAccessExpression.Where(
                            $"""
                             x.{forumAccessExpression.Column<ForumReadTracking>(x => x.ForumID)}={expression.Column<Topic>(x => x.ForumID, true)}
                                                                 and x.{forumAccessExpression.Column<ForumReadTracking>(x => x.UserID)}={userId}
                             """);
                        lastForumAccessSql = forumAccessExpression.Select(
                                $" {forumAccessExpression.Column<ForumReadTracking>(x => x.LastAccessDate)}")
                            .ToSelectStatement();
                    }

                    expression.Join<Forum>((c, f) => c.ID == f.CategoryID)
                        .Join<Forum, ActiveAccess>((f, x) => x.ForumID == f.ID).CustomJoin(
                            $"""
                              left outer join {expression.Table<Topic>()} on {expression.Column<Topic>(t => t.ID, true)} =
                                                                                                            {expression.Column<Forum>(f => f.LastTopicID, true)}
                             """)
                        .CustomJoin(
                            $" left outer join {expression.Table<User>()} on {expression.Column<User>(x => x.ID, true)} = {expression.Column<Topic>(t => t.LastUserID, true)} ")
                        .Where<Forum, Category, ActiveAccess>(
                            (forum, category, x) => category.BoardID == boardId && (category.Flags & 1) == 1 && x.UserID == userId
                                                    // a forum without read access is listed (with "no access") unless it is hidden
                                                    && (x.ReadAccess || (forum.Flags & 2) != 2));

                    // -- count sub-forums
                    var countSubForumsExpression = db.From<Forum>(db.TableAlias("sub"));

                    countSubForumsExpression.Where(
                        $"sub.{countSubForumsExpression.Column<Forum>(x => x.ParentID)}={expression.Column<Forum>(x => x.ID, true)}");
                    var countSubForumsSql = countSubForumsExpression.Select(Sql.Count("1")).ToSelectStatement();

                    if (categoryId.HasValue)
                    {
                        expression.And<Category>(a => a.ID == categoryId.Value);
                    }

                    if (parentId.HasValue)
                    {
                        expression.And<Forum>(f => f.ParentID == parentId.Value);
                    }

                    // -- count total
                    var countTotalExpression = expression;

                    var countTotalSql = countTotalExpression
                        .Select(Sql.Count($"{countTotalExpression.Column<Forum>(x => x.ID, true)}")).ToSelectStatement();

                    // the ids break the ties of the sort orders, otherwise the pages can overlap and leave out forums
                    expression.OrderBy<Category>(a => a.SortOrder).ThenBy<Category>(a => a.ID).ThenBy<Forum>(b => b.SortOrder)
                        .ThenBy<Forum>(b => b.ID).Page(pageIndex + 1, pageSize);

                    expression.Select<Category, Forum, ActiveAccess, Topic, User>(
                        (a, b, x, t, lastUser) => new
                        {
                            CategoryID = a.ID,
                            Category = a.Name,
                            a.CategoryImage,
                            ForumID = b.ID,
                            Forum = b.Name,
                            b.Description,
                            b.ImageURL,
                            b.Styles,
                            b.ParentID,
                            Topics = b.NumTopics,
                            Posts = b.NumPosts,
                            t.LastPosted,
                            t.LastMessageID,
                            t.LastMessageFlags,
                            t.LastUserID,
                            LastUser = lastUser.Name,
                            LastUserDisplayName = lastUser.DisplayName,
                            LastUserSuspended = lastUser.Suspended,
                            LastTopicID = t.ID,
                            t.TopicMovedID,
                            LastTopicName = t.TopicName,
                            LastTopicStyles = t.Styles,
                            b.Flags,
                            Viewing = Sql.Custom($"({countViewsSql})"),
                            b.RemoteURL,
                            x.ReadAccess,
                            Style = lastUser.UserStyle,
                            LastForumAccess = Sql.Custom($"({lastForumAccessSql})"),
                            LastTopicAccess = Sql.Custom($"({lastTopicAccessSql})"),
                            SubForums = Sql.Custom($"({countSubForumsSql})"),
                            Total = Sql.Custom($"({countTotalSql})")
                        });

                    return await db.SelectAsync<ForumRead>(expression);
                });
        }

        /// <summary>
        /// Deletes a forum with its topics, posts and all other data of the forum; its sub forums become forums
        /// without parent.
        /// </summary>
        /// <param name="forumId">
        /// The forum ID.
        /// </param>
        /// <returns>
        /// Always <c>true</c>.
        /// </returns>
        public async Task<bool> DeleteAsync(int forumId)
        {
            if (await repository.ExistsAsync(f => f.ParentID == forumId))
            {
                await repository.UpdateOnlyAsync(() => new Forum { ParentID = null }, f => f.ParentID == forumId);
            }

            await repository.UpdateOnlyAsync(() => new Forum { LastMessageID = null, LastTopicID = null }, f => f.ID == forumId);

            await BoardContext.Current.GetRepository<Topic>().UpdateOnlyAsync(
                () => new Topic { LastMessageID = null },
                t => t.ForumID == forumId);

            await BoardContext.Current.GetRepository<Active>().DeleteAsync(x => x.ForumID == forumId);

            await BoardContext.Current.GetRepository<WatchForum>().DeleteAsync(x => x.ForumID == forumId);
            await BoardContext.Current.GetRepository<Draft>().DeleteAsync(x => x.ForumID == forumId);
            await BoardContext.Current.GetRepository<ScheduledTopic>().DeleteAsync(x => x.ForumID == forumId);
            await BoardContext.Current.GetRepository<ForumReadTracking>().DeleteAsync(x => x.ForumID == forumId);

            // --- Delete topics, messages and attachments
            var topics = await BoardContext.Current.GetRepository<Topic>().GetAsync(g => g.ForumID == forumId);

            foreach (var topicId in topics.Select(t => t.ID))
            {
                await BoardContext.Current.GetRepository<WatchTopic>().DeleteAsync(x => x.TopicID == topicId);

                await BoardContext.Current.GetRepository<Topic>().DeleteAsync(forumId, topicId, true);
            }

            await BoardContext.Current.GetRepository<ForumAccess>().DeleteAsync(x => x.ForumID == forumId);
            await BoardContext.Current.GetRepository<UserForum>().DeleteAsync(x => x.ForumID == forumId);
            await BoardContext.Current.GetRepository<Forum>().DeleteByIdAsync(forumId);

            return true;
        }

        /// <summary>
        /// Deletes a forum and moves its topics, drafts, scheduled topics and user access masks to another forum;
        /// its sub forums become forums without parent.
        /// </summary>
        /// <param name="oldForumId">
        /// The Current Forum ID
        /// </param>
        /// <param name="newForumId">
        /// The New Forum ID
        /// </param>
        /// <returns>
        /// Always <c>true</c>.
        /// </returns>
        public async Task<bool> MoveAsync(int oldForumId, int newForumId)
        {
            if (await repository.ExistsAsync(f => f.ParentID == oldForumId))
            {
                await repository.UpdateOnlyAsync(() => new Forum { ParentID = null }, f => f.ParentID == oldForumId);
            }

            await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
                () => new Forum { LastMessageID = null, LastTopicID = null },
                f => f.ID == oldForumId);
            await BoardContext.Current.GetRepository<Active>().UpdateOnlyAsync(
                () => new Active { ForumID = newForumId },
                f => f.ForumID == oldForumId);

            await BoardContext.Current.GetRepository<WatchForum>().DeleteAsync(x => x.ForumID == oldForumId);

            // the drafts of new topics in the old forum are drafts of the new forum
            await BoardContext.Current.GetRepository<Draft>().UpdateOnlyAsync(
                () => new Draft { ForumID = newForumId },
                x => x.ForumID == oldForumId);
            await BoardContext.Current.GetRepository<ScheduledTopic>().UpdateOnlyAsync(
                () => new ScheduledTopic { ForumID = newForumId },
                x => x.ForumID == oldForumId);
            await BoardContext.Current.GetRepository<ForumReadTracking>().DeleteAsync(x => x.ForumID == oldForumId);

            // -- the links of moved topics to topics of the new forum are removed (they were shown next to the topic)
            var newForumTopics = (await BoardContext.Current.GetRepository<Topic>().GetAsync(
                    t => t.ForumID == newForumId && t.TopicMovedID == null)).Select(t => t.ID).ToHashSet();

            var links = (await BoardContext.Current.GetRepository<Topic>().GetAsync(
                    t => t.ForumID == oldForumId && t.TopicMovedID != null))
                .Where(t => newForumTopics.Contains(t.TopicMovedID!.Value)).Select(t => t.ID).ToList();

            if (links.Count != 0)
            {
                await BoardContext.Current.GetRepository<Topic>().DeleteAsync(t => links.Contains(t.ID));
            }

            // -- Move topics, messages and attachments
            var topics = await BoardContext.Current.GetRepository<Topic>().GetAsync(t => t.ForumID == oldForumId);

            foreach (var topic in topics)
            {
                await BoardContext.Current.GetRepository<Topic>().MoveAsync(topic, oldForumId, newForumId, false, 0);
            }

            await BoardContext.Current.GetRepository<ForumAccess>().DeleteAsync(x => x.ForumID == oldForumId);

            // a user with an own access mask in both forums keeps the one of the new forum
            // (one access mask per user and forum, the update would fail)
            var usersOfNewForum = (await BoardContext.Current.GetRepository<UserForum>().GetAsync(x => x.ForumID == newForumId))
                .Select(x => x.UserID).ToList();

            if (usersOfNewForum.Count != 0)
            {
                await BoardContext.Current.GetRepository<UserForum>().DeleteAsync(
                    x => x.ForumID == oldForumId && usersOfNewForum.Contains(x.UserID));
            }

            await BoardContext.Current.GetRepository<UserForum>().UpdateOnlyAsync(
                () => new UserForum { ForumID = newForumId },
                f => f.ForumID == oldForumId);

            await BoardContext.Current.GetRepository<Forum>().DeleteAsync(x => x.ID == oldForumId);

            return true;
        }

        /// <summary>
        /// Lists the forums of the board the user can moderate that have unapproved or reported posts, with the
        /// number of these posts, sorted by category and forum.
        /// </summary>
        /// <param name="userId">
        /// The User ID
        /// </param>
        /// <param name="boardId">
        /// The Board ID
        /// </param>
        /// <returns>
        /// The forums with unapproved or reported posts.
        /// </returns>
        public List<ModerateForum> ModerateList(int userId,
            int boardId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Category>();

            var forums = repository.DbAccess.Execute(
                db =>
                {
                    expression.Join<Forum>((c, f) => c.ID == f.CategoryID)
                        .Join<Forum, ActiveAccess>((f, x) => x.ForumID == f.ID);

                    expression.Where<Category, ActiveAccess>(
                        (c, x) => c.BoardID == boardId && x.ModeratorAccess && x.UserID == userId);

                    expression.OrderBy<Category>(c => c.SortOrder).ThenBy<Forum>(f => f.SortOrder);

                    // -- count unapproved posts
                    var countMessagesExpression = db.Connection.From<Message>(db.Connection.TableAlias("m"));
                    countMessagesExpression.Join<Topic>(
                        (m, t) => Sql.TableAlias(t.ID, "t") == Sql.TableAlias(m.TopicID, "m"),
                        db.Connection.TableAlias("t"));

                    countMessagesExpression.Where(
                        $"""
                         (m.{countMessagesExpression.Column<Message>(x => x.Flags)} & 16) != 16
                                                             and (m.{countMessagesExpression.Column<Message>(x => x.Flags)} & 8) != 8
                                                             and (t.{countMessagesExpression.Column<Topic>(x => x.Flags)} & 8) != 8
                                                             and t.{countMessagesExpression.Column<Topic>(x => x.ForumID)}=
                                                             {expression.Column<Forum>(x => x.ID, true)}
                         """);
                    var countMessagesSql = countMessagesExpression
                        .Select(Sql.Count(countMessagesExpression.Column<Message>(x => x.ID))).ToSelectStatement();

                    // -- count reported posts
                    var countReportedExpression = db.Connection.From<Message>(db.Connection.TableAlias("m"));
                    countReportedExpression.Join<Topic>(
                        (m, t) => Sql.TableAlias(t.ID, "t") == Sql.TableAlias(m.TopicID, "m"),
                        db.Connection.TableAlias("t"));

                    countReportedExpression.Where(
                        $"""
                         (m.{countReportedExpression.Column<Message>(x => x.Flags)} & 128) = 128
                                                             and (m.{countMessagesExpression.Column<Message>(x => x.Flags)} & 8) != 8
                                                             and (t.{countMessagesExpression.Column<Topic>(x => x.Flags)} & 8) != 8
                                                             and t.{countReportedExpression.Column<Topic>(x => x.ForumID)}=
                                                             {expression.Column<Forum>(x => x.ID, true)}
                         """);
                    var countReportedSql = countReportedExpression
                        .Select(Sql.Count(countReportedExpression.Column<Message>(x => x.ID))).ToSelectStatement();

                    expression.Select<Category, Forum>(
                        (c, f) => new
                        {
                            Category = c.Name,
                            f.CategoryID,
                            f.Name,
                            f.ParentID,
                            ForumID = f.ID,
                            ReportedCount = Sql.Custom($"({countReportedSql})"),
                            MessageCount = Sql.Custom($"({countMessagesSql})")
                        });

                    return db.Connection.Select<ModerateForum>(expression);
                });

            // Remove all forums with no reports. Would be better to do it in query...
            forums.RemoveAll(f => f.MessageCount == 0 && f.ReportedCount == 0);

            return forums;
        }

        /// <summary>
        /// Updates the number of posts and topics of the forum, counted from the topics of the forum and of its
        /// direct sub forums (not deleted, with posts).
        /// </summary>
        /// <param name="forumId">The forum identifier.</param>
        public void UpdateStats(int forumId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            expression.Join<Forum>((t, f) => f.ID == t.ForumID)
                .Where<Topic, Forum>((t, f) => (f.ID == forumId || f.ParentID == forumId) && (t.Flags & 8) != 8 && t.NumPosts > 0).Take(1)
                .Select<Topic, Forum>(
                    (t, f) => new { PostsCount = Sql.Sum(t.NumPosts), TopicsCount = Sql.Count(t.ID) });

            var (postsCount, topicsCount) = repository.DbAccess
                .Execute(db => db.Connection.Single<(int postsCount, int topicsCount)>(expression));

            repository.UpdateOnly(
                () => new Forum { NumPosts = postsCount, NumTopics = topicsCount },
                f => f.ID == forumId);
        }

        /// <summary>
        /// Updates the last post of the forum to the latest approved, not deleted post of the forum, or clears it
        /// when there is none.
        /// </summary>
        /// <param name="forumId">The forum identifier.</param>
        public void UpdateLastPost(int forumId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

            expression.Join<Message>((t, m) => m.TopicID == t.ID)
                .Where<Topic, Message>((t, m) => t.ForumID == forumId && (t.Flags & 8) != 8 && (m.Flags & 24) == 16)
                .OrderByDescending<Message>(m => m.Posted).Take(1);

            var message = repository.DbAccess.Execute(db => db.Connection.Single<Message>(expression));

            if (message != null)
            {
                repository.UpdateOnly(
                    () => new Forum
                    {
                        LastPosted = message.Posted,
                        LastTopicID = message.TopicID,
                        LastMessageID = message.ID,
                        LastUserID = message.UserID,
                        LastUserName = message.UserName,
                        LastUserDisplayName = message.UserDisplayName
                    },
                    f => f.ID == forumId);
            }
            else
            {
                repository.UpdateOnly(
                    () => new Forum
                    {
                        LastPosted = null,
                        LastTopicID = null,
                        LastMessageID = null,
                        LastUserID = null,
                        LastUserName = null,
                        LastUserDisplayName = null
                    },
                    f => f.ID == forumId);
            }
        }

        /// <summary>
        /// Sets the sort order of the forums by their name, ascending.
        /// </summary>
        /// <param name="forums">
        /// The List of forums to be sorted
        /// </param>
        public void ReOrderAllAscending(List<Forum> forums)
        {
            short sortOrder = 0;

            forums.OrderBy(x => x.Name).ForEach(
                forum =>
                {
                    repository.UpdateOnly(
                        () => new Forum
                        {
                            SortOrder = sortOrder
                        },
                        f => f.ID == forum.ID);

                    sortOrder++;
                });
        }

        /// <summary>
        /// Sets the sort order of the forums by their name, descending.
        /// </summary>
        /// <param name="forums">
        /// The List of forums to be sorted
        /// </param>
        public void ReOrderAllDescending(List<Forum> forums)
        {
            short sortOrder = 0;

            forums.OrderByDescending(x => x.Name).ForEach(
                forum =>
                {
                    repository.UpdateOnly(
                        () => new Forum
                        {
                            SortOrder = sortOrder
                        },
                        f => f.ID == forum.ID);

                    sortOrder++;
                });
        }

        /// <summary>
        /// Converts the forums of a moderator to sorted forum items with category, link and icon; a sub forum
        /// name gets a leading dash.
        /// </summary>
        /// <param name="listSource">
        /// The forums of the moderator.
        /// </param>
        /// <returns>
        /// The forum items in the order of the source.
        /// </returns>
        public List<ForumSorted> SortModeratorList(IEnumerable<ModeratorsForums> listSource)
        {
            return [.. listSource.Select(
                forum => new ForumSorted
                {
                    Category = forum.CategoryName,
                    // text, the select encodes it
                    Forum = forum.ParentID.HasValue ? $" - {forum.ForumName}" : forum.ForumName,
                    ForumID = forum.ForumID,
                    Icon = "layer-group",
                    ForumLink = BoardContext.Current.Get<ILinkBuilder>().GetForumLink(forum.ForumID, forum.ForumName)
                })];
        }

        /// <summary>
        /// Groups the forums (ordered as a tree) by category as select groups; the names are html encoded and sub
        /// forums are indented per level.
        /// </summary>
        /// <param name="listSource">
        /// The forums with their depth in the tree.
        /// </param>
        /// <returns>
        /// One select group per category with its forums.
        /// </returns>
        private List<SelectGroup> SortList(IEnumerable<(Tuple<Forum, Category, ActiveAccess> Item, int Depth)> listSource)
        {
            var enumerable = listSource.ToList();
            var categories = enumerable.Select(x => x.Item.Item2).DistinctBy(x => x.ID);

            var listDestination = new List<SelectGroup>();

            categories.ForEach(
                category =>
                {
                    var forumsByCategory = enumerable.Where(x => x.Item.Item1.CategoryID == category.ID);

                    var selectGroup = new SelectGroup
                    {
                        id = -category.ID,

                        // the select shows the texts as html (like the names of the forums)
                        text = HttpUtility.HtmlEncode(category.Name),
                        children = [.. forumsByCategory.Select(
                            x => new SelectOptions
                            {
                                id = x.Item.Item1.ID.ToString(),

                                // a sub forum is indented below its parent (per level)
                                text = x.Depth > 0
                                    ? $"{string.Concat(Enumerable.Repeat("&nbsp;&nbsp;&nbsp;", x.Depth - 1))} - {HttpUtility.HtmlEncode(x.Item.Item1.Name)}"
                                    : HttpUtility.HtmlEncode(x.Item.Item1.Name),
                                url = BoardContext.Current.Get<ILinkBuilder>().GetForumLink(x.Item.Item1)
                            })]
                    };

                    listDestination.Add(selectGroup);
                });

            return listDestination;
        }
    }

    /// <summary>
    /// Orders the forums (sorted by category and sort order) as a tree: each forum is followed by its sub forums
    /// (at any depth), the forums of a level keep their order. A forum whose parent is not in the list (no access,
    /// another category) is shown as a forum without parent.
    /// </summary>
    /// <param name="forums">The forums with their category and access.</param>
    /// <returns>The forums in the order of the tree with their depth.</returns>
    private static List<(Tuple<Forum, Category, ActiveAccess> Item, int Depth)> OrderAsTree(
        IList<Tuple<Forum, Category, ActiveAccess>> forums)
    {
        var ordered = new List<(Tuple<Forum, Category, ActiveAccess> Item, int Depth)>(forums.Count);
        var added = new HashSet<int>();

        foreach (var categoryForums in forums.GroupBy(x => x.Item2.ID))
        {
            var items = categoryForums.ToList();
            var ids = items.Select(x => x.Item1.ID).ToHashSet();
            var children = items.Where(x => x.Item1.ParentID.HasValue).ToLookup(x => x.Item1.ParentID.Value);

            void Add(Tuple<Forum, Category, ActiveAccess> item, int depth)
            {
                // a broken hierarchy (a forum below its own sub forum) is listed only once
                if (!added.Add(item.Item1.ID))
                {
                    return;
                }

                ordered.Add((item, depth));

                foreach (var child in children[item.Item1.ID])
                {
                    Add(child, depth + 1);
                }
            }

            foreach (var item in items.Where(x => !x.Item1.ParentID.HasValue || !ids.Contains(x.Item1.ParentID.Value)))
            {
                Add(item, 0);
            }

            // forums of a broken hierarchy that were not reached
            foreach (var item in items.Where(x => !added.Contains(x.Item1.ID)))
            {
                Add(item, 0);
            }
        }

        return ordered;
    }
}