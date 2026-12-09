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

using System;
using System.Collections.Generic;

using YAF.Types.Constants;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Model;

/// <summary>
/// The Forum Repository Extensions
/// </summary>
public static class ForumRepositoryExtensions
{
    /// <summary>
    /// Saves a Forum or if forumId is null creates a new Forum
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    /// <param name="categoryId">
    /// The category id.
    /// </param>
    /// <param name="parentId">
    /// The parent id.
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
    /// The locked.
    /// </param>
    /// <param name="hidden">
    /// The hidden.
    /// </param>
    /// <param name="isTest">
    /// The is test.
    /// </param>
    /// <param name="moderated">
    /// The moderated.
    /// </param>
    /// <param name="moderatedPostCount">
    /// The moderated post count.
    /// </param>
    /// <param name="isModeratedNewTopicOnly">
    /// The is moderated new topic only.
    /// </param>
    /// <param name="remoteUrl">
    /// The remote url.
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
    /// The <see cref="int"/>.
    /// </returns>
    public static int Save(
        this IRepository<Forum> repository,
        int? forumId,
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

            repository.FireNew(newForumId);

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

        repository.FireUpdated(forumId.Value);

        return forumId.Value;
    }

    /// <summary>
    /// Checks if selected forum has already sub forums
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <returns>
    /// The <see cref="bool"/>.
    /// </returns>
    public static bool IsParentsChecker(this IRepository<Forum> repository, int forumId)
    {
        return repository.Exists(f => f.ParentID == forumId);
    }

    /// <summary>
    /// Checks if the new parent is the forum itself or one of its sub forums (the forum can't be moved below itself).
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="forumId">
    /// The forum Id.
    /// </param>
    /// <param name="parentId">
    /// The new parent forum Id.
    /// </param>
    /// <returns>
    /// Returns if the parent is the forum or one of its sub forums.
    /// </returns>
    public static bool IsOwnSubForum(this IRepository<Forum> repository, int forumId, int parentId)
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
    /// Lists all forums by Board Id
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <returns>
    /// Returns all Forums for the selected Board Id
    /// </returns>
    public static List<Tuple<Category,Forum>> ListAll(
        this IRepository<Forum> repository,
        int boardId)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Category>();

        expression.LeftJoin<Category, Forum>((category, forum) => category.ID == forum.CategoryID)
            .Where<Forum, Category>((forum, category) => category.BoardID == boardId)
            .OrderBy<Category>(c => c.SortOrder).ThenBy<Forum>(f => f.SortOrder).ThenBy<Category>(c => c.ID)
            .ThenBy<Forum>(f => f.ID);

        return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Category, Forum>(expression));
    }

    /// <summary>
    /// Lists all forums accessible to a user
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <returns>
    /// Returns all forums accessible to a user
    /// </returns>
    public static List<Tuple<Forum, Category, ActiveAccess>> ListAllWithAccess(
        this IRepository<Forum> repository,
        int boardId,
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
    /// Lists all forums within a given category
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="categoryId">
    /// The category ID.
    /// </param>
    /// <param name="activeCategoryOnly">
    /// Only the forums of an active category (the parent list of Edit Forum lists the forums of an inactive category
    /// too, else the parent of a forum of an inactive category was removed on save).
    /// </param>
    /// <returns>
    /// Returns Sorted Forums
    /// </returns>
    public static List<ForumSorted> ListAllFromCategory(
        this IRepository<Forum> repository,
        int categoryId,
        bool activeCategoryOnly = true)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

        expression.Join<Forum, Category>((forum, category) => category.ID == forum.CategoryID)
            .Where<Forum, Category>(
                (forum, category) => category.BoardID == repository.BoardID && category.ID == categoryId
                                     && forum.ParentID == null);

        if (activeCategoryOnly)
        {
            expression.And<Category>(category => (category.Flags & 1) == 1);
        }

        expression.OrderBy<Forum>(f => f.SortOrder).ThenBy<Forum>(f => f.ID);

        var list = repository.DbAccess.Execute(db => db.Connection.Select(expression));

        var sortedList = new List<ForumSorted>();

        list.ForEach(
            forum =>
                {
                    // import the row into the destination
                    var item = new ForumSorted { ForumID = forum.ID, Forum = forum.Name, Icon = "comments" };

                    sortedList.Add(item);
                });

        return sortedList;
    }

    /// <summary>
    /// Gets the forum list all sorted, with Access and paged, by search term
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="searchTerm">
    /// Filter Forums by Search Term
    /// </param>
    /// <returns>
    /// Returns all Sorted Forums
    /// </returns>
    public static List<SelectGroup> ListAllSorted(
        this IRepository<Forum> repository,
        int boardId,
        int userId,
        string searchTerm)
    {
        var list = BoardContext.Current.Get<IDataCache>().GetOrSet(
            string.Format(Constants.Cache.ForumJump, BoardContext.Current.PageUserID.ToString()),
            () => repository.ListAllWithAccess(boardId, userId),
            TimeSpan.FromMinutes(5));

        return repository.SortList(OrderAsTree(list).Where(x => x.Item.Item1.Name.ToLower().Contains(searchTerm)));
    }

    /// <summary>
    /// Gets the forum list all sorted, with Access and paged, by search term
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="forumId">
    /// Filter Forums by forum Id
    /// </param>
    /// <returns>
    /// Return the selected forum as Select Group
    /// </returns>
    public static List<SelectGroup> ListAllSorted(
        this IRepository<Forum> repository,
        int boardId,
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
    /// Gets the forum list all sorted, with Access and paged.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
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
    /// the pager
    /// </param>
    /// <returns>
    /// Returns Paged list of forums
    /// </returns>
    public static List<SelectGroup> ListAllSorted(
        this IRepository<Forum> repository,
        int boardId,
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
    /// Lists all forums
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="boardId">
    /// The Board ID
    /// </param>
    /// <param name="userId">
    /// The user ID.
    /// </param>
    /// <param name="categoryId">
    /// The category ID.
    /// </param>
    /// <param name="parentId">
    /// The Parent ID.
    /// </param>
    /// <param name="findLastRead">
    /// Indicates if the Table should Contain the last Access Date
    /// </param>
    /// <param name="pageIndex">
    /// The Current Page Index
    /// </param>
    /// <param name="pageSize">
    /// The Number of items to retrieve.
    /// </param>
    /// <returns>
    /// Returns List of Forum Read
    /// </returns>
    public static List<ForumRead> ListRead(
        this IRepository<Forum> repository,
        int boardId,
        int userId,
        int? categoryId,
        int? parentId,
        bool findLastRead, 
        int pageIndex, 
        int pageSize)
    {
        return repository.DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Category>();

                    var countViewsExpression = db.Connection.From<Active>(db.Connection.TableAlias("x"));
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
                            db.Connection.From<TopicReadTracking>(db.Connection.TableAlias("y"));
                        topicAccessExpression.Where(
                            $"""
                             y.{topicAccessExpression.Column<TopicReadTracking>(y => y.TopicID)}={expression.Column<Topic>(x => x.ID, true)}
                                                                 and y.{topicAccessExpression.Column<TopicReadTracking>(y => y.UserID)}={userId}
                             """);
                        lastTopicAccessSql = topicAccessExpression.Select(
                                $" {topicAccessExpression.Column<TopicReadTracking>(x => x.LastAccessDate)}")
                            .ToSelectStatement();

                        var forumAccessExpression =
                            db.Connection.From<ForumReadTracking>(db.Connection.TableAlias("x"));
                        forumAccessExpression.Where(
                            $@"x.{forumAccessExpression.Column<ForumReadTracking>(x => x.ForumID)}={expression.Column<Topic>(x => x.ForumID, true)}
                                    and x.{forumAccessExpression.Column<ForumReadTracking>(x => x.UserID)}={userId}");
                        lastForumAccessSql = forumAccessExpression.Select(
                                $" {forumAccessExpression.Column<ForumReadTracking>(x => x.LastAccessDate)}")
                            .ToSelectStatement();
                    }

                    expression.Join<Forum>((c, f) => c.ID == f.CategoryID)
                        .Join<Forum, ActiveAccess>((f, x) => x.ForumID == f.ID).CustomJoin(
                            $@" left outer join {expression.Table<Topic>()} on {expression.Column<Topic>(t => t.ID, true)} =
                                                                               {expression.Column<Forum>(f => f.LastTopicID, true)} ")
                        .CustomJoin(
                            $@" left outer join {expression.Table<User>()} on {expression.Column<User>(x => x.ID, true)} = {expression.Column<Topic>(t => t.LastUserID, true)} ")
                        .Where<Forum, Category, ActiveAccess>(
                            (forum, category, x) => category.BoardID == boardId && (category.Flags & 1) == 1 && x.UserID == userId
                                                    // a forum without read access is listed (with "no access") unless it is hidden
                                                    && (x.ReadAccess || (forum.Flags & 2) != 2));

                    // -- count sub-forums
                    var countSubForumsExpression = db.Connection.From<Forum>(db.Connection.TableAlias("sub"));

                    countSubForumsExpression.Where(
                        $@"sub.{countSubForumsExpression.Column<Forum>(x => x.ParentID)}={expression.Column<Forum>(x => x.ID, true)}");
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

                    return db.Connection.Select<ForumRead>(expression);
                });
    }

    /// <summary>
    /// Deletes a forum
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="forumId">
    /// The forum ID.
    /// </param>
    /// <returns>
    /// Indicate that forum has been deleted
    /// </returns>
    public static bool Delete(this IRepository<Forum> repository, int forumId)
    {
        if (repository.Exists(f => f.ParentID == forumId))
        {
            repository.UpdateOnly(() => new Forum {ParentID = null}, f => f.ParentID == forumId);
        }

        repository.UpdateOnly(() => new Forum { LastMessageID = null, LastTopicID = null }, f => f.ID == forumId);

        BoardContext.Current.GetRepository<Topic>().UpdateOnly(
            () => new Topic { LastMessageID = null },
            f => f.ForumID== forumId);

        BoardContext.Current.GetRepository<Active>().Delete(x => x.ForumID == forumId);

        BoardContext.Current.GetRepository<WatchForum>().Delete(x => x.ForumID == forumId);
        BoardContext.Current.GetRepository<ForumReadTracking>().Delete(x => x.ForumID == forumId);

        // --- Delete topics, messages and attachments
        var topics = BoardContext.Current.GetRepository<Topic>().Get(g => g.ForumID == forumId);

        topics.ForEach(
            t =>
                {
                    BoardContext.Current.GetRepository<WatchTopic>().Delete(x => x.TopicID == t.ID);

                    BoardContext.Current.GetRepository<Topic>().Delete(forumId, t.ID, true);
                });

        BoardContext.Current.GetRepository<ForumAccess>().Delete(x => x.ForumID == forumId);
        BoardContext.Current.GetRepository<UserForum>().Delete(x => x.ForumID == forumId);
        BoardContext.Current.GetRepository<Forum>().DeleteById(forumId);

        repository.FireDeleted(forumId);

        return true;
    }

    /// <summary>
    /// Deletes a Forum and Moves the Content to a new Forum
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="oldForumId">
    /// The Current Forum ID
    /// </param>
    /// <param name="newForumId">
    /// The New Forum ID
    /// </param>
    /// <returns>
    /// Indicates that forum has been deleted
    /// </returns>
    public static bool Move(this IRepository<Forum> repository, int oldForumId, int newForumId)
    {
        

        if (repository.Exists(f => f.ParentID == oldForumId))
        {
            repository.UpdateOnly(() => new Forum { ParentID = null }, f => f.ParentID == oldForumId);
        }

        BoardContext.Current.GetRepository<Forum>().UpdateOnly(
            () => new Forum { LastMessageID = null, LastTopicID = null },
            f => f.ID == oldForumId);
        BoardContext.Current.GetRepository<Active>().UpdateOnly(
            () => new Active { ForumID = newForumId },
            f => f.ForumID == oldForumId);

        BoardContext.Current.GetRepository<WatchForum>().Delete(x => x.ForumID == oldForumId);
        BoardContext.Current.GetRepository<ForumReadTracking>().Delete(x => x.ForumID == oldForumId);

        // -- the links of moved topics to topics of the new forum are removed (they were shown next to the topic)
        var newForumTopics = new HashSet<int>(
            BoardContext.Current.GetRepository<Topic>().Get(t => t.ForumID == newForumId && t.TopicMovedID == null)
                .Select(t => t.ID));

        var links = BoardContext.Current.GetRepository<Topic>()
            .Get(t => t.ForumID == oldForumId && t.TopicMovedID != null)
            .Where(t => newForumTopics.Contains(t.TopicMovedID.Value)).Select(t => t.ID).ToList();

        if (links.Count != 0)
        {
            BoardContext.Current.GetRepository<Topic>().Delete(t => links.Contains(t.ID));
        }

        // -- Move topics, messages and attachments
        var topics = BoardContext.Current.GetRepository<Topic>().Get(t => t.ForumID == oldForumId);

        topics.ForEach(
            topic => BoardContext.Current.GetRepository<Topic>().Move(topic, oldForumId, newForumId, false, 0));

        BoardContext.Current.GetRepository<ForumAccess>().Delete(x => x.ForumID == oldForumId);

        // a user with an own access mask in both forums keeps the one of the new forum
        // (one access mask per user and forum, the update would fail)
        var usersOfNewForum = BoardContext.Current.GetRepository<UserForum>().Get(x => x.ForumID == newForumId)
            .Select(x => x.UserID).ToList();

        if (usersOfNewForum.Count != 0)
        {
            BoardContext.Current.GetRepository<UserForum>().Delete(
                x => x.ForumID == oldForumId && usersOfNewForum.Contains(x.UserID));
        }

        BoardContext.Current.GetRepository<UserForum>().UpdateOnly(
            () => new UserForum { ForumID = newForumId },
            f => f.ForumID == oldForumId);

        BoardContext.Current.GetRepository<Forum>().Delete(x => x.ID == oldForumId);

        return true;
    }

    /// <summary>
    /// Return admin view of Categories with Forums/Sub-forums ordered accordingly.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="userId">
    /// The User ID
    /// </param>
    /// <param name="boardId">
    /// The Board ID
    /// </param>
    /// <returns>
    /// Returns thee Moderator List for the Board
    /// </returns>
    
    public static List<ModerateForum> ModerateList(
        this IRepository<Forum> repository,
        int userId,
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
                        $@"(m.{countMessagesExpression.Column<Message>(x => x.Flags)} & 16) != 16
                                    and (m.{countMessagesExpression.Column<Message>(x => x.Flags)} & 8) != 8
                                    and (t.{countMessagesExpression.Column<Topic>(x => x.Flags)} & 8) != 8
                                    and t.{countMessagesExpression.Column<Topic>(x => x.ForumID)}=
                                    {expression.Column<Forum>(x => x.ID, true)}");
                    var countMessagesSql = countMessagesExpression
                        .Select(Sql.Count(countMessagesExpression.Column<Message>(x => x.ID))).ToSelectStatement();

                    // -- count reported posts
                    var countReportedExpression = db.Connection.From<Message>(db.Connection.TableAlias("m"));
                    countReportedExpression.Join<Topic>(
                        (m, t) => Sql.TableAlias(t.ID, "t") == Sql.TableAlias(m.TopicID, "m"),
                        db.Connection.TableAlias("t"));

                    countReportedExpression.Where(
                        $@"(m.{countReportedExpression.Column<Message>(x => x.Flags)} & 128) = 128
                                    and (m.{countMessagesExpression.Column<Message>(x => x.Flags)} & 8) != 8
                                    and (t.{countMessagesExpression.Column<Topic>(x => x.Flags)} & 8) != 8
                                    and t.{countReportedExpression.Column<Topic>(x => x.ForumID)}=
                                    {expression.Column<Forum>(x => x.ID, true)}");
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
    /// Updates the Forum Stats (Posts and Topics Count).
    /// </summary>
    /// <param name="repository">The repository.</param>
    /// <param name="forumId">The forum identifier.</param>
    public static void UpdateStats(this IRepository<Forum> repository, int forumId)
    {
        

        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

        expression.Join<Forum>((t, f) => f.ID == t.ForumID)
            .Where<Topic, Forum>((t, f) =>
                (f.ID == forumId || f.ParentID == forumId) && (t.Flags & 8) != 8 && t.NumPosts > 0).Take(1)
            .Select<Topic, Forum>(
                (t, f) => new { PostsCount = Sql.Sum(t.NumPosts), TopicsCount = Sql.Count(t.ID) });

        var (postsCount, topicsCount) = repository.DbAccess
            .Execute(db => db.Connection.Single<(int postsCount, int topicsCount)>(expression));

        repository.UpdateOnly(
            () => new Forum { NumPosts = postsCount, NumTopics = topicsCount },
            f => f.ID == forumId);
    }

    /// <summary>
    /// Updates the Forum Last Post.
    /// </summary>
    /// <param name="repository">The repository.</param>
    /// <param name="forumId">The forum identifier.</param>
    public static void UpdateLastPost(this IRepository<Forum> repository, int forumId)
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
    /// Re-Order all Forums By Name Ascending
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="forums">
    /// The List of forums to be sorted
    /// </param>
    public static void ReOrderAllAscending(this IRepository<Forum> repository, List<Forum> forums)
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
    /// Re-Order all Forums By Name Descending
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="forums">
    /// The List of forums to be sorted
    /// </param>
    public static void ReOrderAllDescending(this IRepository<Forum> repository, List<Forum> forums)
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
    /// The SortList.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="listSource">
    /// The list source.
    /// </param>
    /// <returns>
    /// Returns the Sorted Moderator List
    /// </returns>
    
    public static List<ForumSorted> SortModeratorList(
        this IRepository<Forum> repository,
        IEnumerable<ModeratorsForums> listSource)
    {
        

        return listSource.Select(
            forum => new ForumSorted
                         {
                             Category = forum.CategoryName,
                             Forum = forum.ParentID.HasValue
                                         ? $" - {HttpUtility.HtmlEncode(forum.ForumName)}"
                                         : HttpUtility.HtmlEncode(forum.ForumName),
                             ForumID = forum.ForumID,
                             Icon = "comments",
                             ForumLink = BoardContext.Current.Get<LinkBuilder>().GetForumLink(forum.ForumID, forum.ForumName)
                         }).ToList();
    }

    /// <summary>
    /// The SortList.
    /// </summary>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="listSource">
    /// The list source.
    /// </param>
    /// <returns>
    /// Returns the Sorted List
    /// </returns>
    
    private static List<SelectGroup> SortList(
        this IRepository<Forum> repository,
        IEnumerable<(Tuple<Forum, Category, ActiveAccess> Item, int Depth)> listSource)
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
                                              text = HttpUtility.HtmlEncode(category.Name),
                                              children = forumsByCategory.Select(
                                                  x => new SelectOptions
                                                               {
                                                                   id = x.Item.Item1.ID.ToString(),

                                                                   // a sub forum is indented below its parent (per level)
                                                                   text = x.Depth > 0
                                                                              ? $"{string.Concat(Enumerable.Repeat("&nbsp;&nbsp;&nbsp;", x.Depth - 1))} - {HttpUtility.HtmlEncode(x.Item.Item1.Name)}"
                                                                              : HttpUtility.HtmlEncode(x.Item.Item1.Name),
                                                                   url = BoardContext.Current.Get<LinkBuilder>().GetForumLink(x.Item.Item1)
                                                               }).ToList()
                                          };

                    listDestination.Add(selectGroup);
                });

        return listDestination;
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
            var ids = new HashSet<int>(items.Select(x => x.Item1.ID));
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