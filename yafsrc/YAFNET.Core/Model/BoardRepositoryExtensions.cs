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

using System.Collections.Generic;
using System.Threading.Tasks;

namespace YAF.Core.Model;

using System;

using YAF.Core.Helpers;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
///     The board repository extensions: create, save, delete boards and read their stats.
/// </summary>
public static class BoardRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Board> repository)
    {
        /// <summary>
        /// Creates a new board with its default data: culture and language settings, ranks, achievements, access
        /// masks, groups, the guest user, the admin user, a test category and forum with their access and a welcome topic.
        /// </summary>
        /// <param name="boardName">
        /// The board name.
        /// </param>
        /// <param name="boardDescription">
        /// Description of the board.
        /// </param>
        /// <param name="boardEmail">
        /// The board Email.
        /// </param>
        /// <param name="culture">
        /// The culture.
        /// </param>
        /// <param name="languageFile">
        /// The language file.
        /// </param>
        /// <param name="userName">
        /// The name of the admin user.
        /// </param>
        /// <param name="userEmail">
        /// The email of the admin user.
        /// </param>
        /// <param name="userKey">
        /// The provider user key of the admin user.
        /// </param>
        /// <param name="isHostAdmin">
        /// If set to <c>true</c> the admin user is a host admin.
        /// </param>
        /// <param name="rolePrefix">
        /// The prefix of the names of the administrators and registered users groups.
        /// </param>
        /// <returns>
        /// The id of the new board.
        /// </returns>
        public async Task<int> CreateAsync(string boardName,
            string boardDescription,
            string boardEmail,
            string culture,
            string languageFile,
            string userName,
            string userEmail,
            string userKey,
            bool isHostAdmin,
            string rolePrefix)
        {
            // -- Board
            var newBoardId = await repository.InsertAsync(new Board { Name = boardName, Description = boardDescription });

            BoardContext.Current.GetRepository<Registry>().Save("culture", culture, newBoardId);
            BoardContext.Current.GetRepository<Registry>().Save("language", languageFile, newBoardId);

            // -- Rank
            var rankIdAdmin = await BoardContext.Current.GetRepository<Rank>().InsertAsync(
                new Rank
                {
                    BoardID = newBoardId,
                    Name = "Administration",
                    Flags = 0,
                    MinPosts = 0,
                    Style = "color: #811334",
                    SortOrder = 0
                });

            var rankIdGuest = await BoardContext.Current.GetRepository<Rank>().InsertAsync(
                new Rank
                {
                    BoardID = newBoardId,
                    Name = "Guest",
                    Flags = 0,
                    MinPosts = 0,
                    SortOrder = 100
                });

            await BoardContext.Current.GetRepository<Rank>().InsertAsync(
                new Rank
                {
                    BoardID = newBoardId,
                    Name = "Newbie",

                    // the start rank is on the ladder, the users are promoted to the next ranks (flags start + ladder)
                    Flags = 3,
                    MinPosts = 0,
                    SortOrder = 3
                });

            await BoardContext.Current.GetRepository<Rank>().InsertAsync(
                new Rank
                {
                    BoardID = newBoardId,
                    Name = "Member",
                    Flags = 2,
                    MinPosts = 10,
                    SortOrder = 2
                });

            await BoardContext.Current.GetRepository<Rank>().InsertAsync(
                new Rank
                {
                    BoardID = newBoardId,
                    Name = "Advanced Member",
                    Flags = 2,
                    MinPosts = 30,
                    SortOrder = 1
                });

            // -- Achievement (the default achievements, their texts are in the language files)
            foreach (var achievement in AchievementDefaults.Create(newBoardId))
            {
                await BoardContext.Current.GetRepository<Achievement>().InsertAsync(achievement);
            }

            // -- AccessMask
            var adminAccessFlag = new AccessFlags
            {
                DeleteAccess = true,
                EditAccess = true,
                ModeratorAccess = true,
                PollAccess = true,
                PostAccess = true,
                PriorityAccess = true,
                ReadAccess = true,
                ReplyAccess = true,
                VoteAccess = true
            };

            var accessMaskIdAdmin = await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
                new AccessMask { BoardID = newBoardId, Name = "Admin Access", Flags = adminAccessFlag.BitValue, SortOrder = 4 });

            await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
                new AccessMask { BoardID = newBoardId, Name = "Moderator Access", Flags = adminAccessFlag.BitValue, SortOrder = 3 });

            var accessMaskIdMember = await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
                new AccessMask { BoardID = newBoardId, Name = "Member Access", Flags = 423, SortOrder = 2 });

            var accessMaskIdReadOnly = await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
                new AccessMask { BoardID = newBoardId, Name = "Read Only Access", Flags = 1, SortOrder = 1 });

            await BoardContext.Current.GetRepository<AccessMask>().InsertAsync(
                new AccessMask { BoardID = newBoardId, Name = "No Access", Flags = 0, SortOrder = 0 });

            // the default access mask of new forums is the member access of this board (the default of the
            // setting is the id of the first board)
            BoardContext.Current.GetRepository<Registry>().Save("ForumDefaultAccessMask", accessMaskIdMember, newBoardId);

            // -- Group
            var adminGroupFlag = new GroupFlags
            {
                IsAdmin = true,
                AllowUpload = true,
                AllowDownload = true
            };

            var groupIdAdmin = await BoardContext.Current.GetRepository<Group>().InsertAsync(
                new Group
                {
                    BoardID = newBoardId,
                    Name = $"{rolePrefix}Administrators",
                    Flags = adminGroupFlag.BitValue,
                    Style = "color: red",
                    SortOrder = 0,
                    UsrSigChars = 256,
                    UsrSigBBCodes = "URL,IMG,SPOILER,QUOTE",
                    UsrAlbums = 10,
                    UsrAlbumImages = 120
                });

            var guestGroupFlag = new GroupFlags
            {
                IsGuest = true
            };

            var groupIdGuest = await BoardContext.Current.GetRepository<Group>().InsertAsync(
                new Group
                {
                    BoardID = newBoardId,
                    Name = "Guests",
                    Flags = guestGroupFlag.BitValue,
                    Style = "font-style: italic; font-weight: bold; color: #0c7333",
                    SortOrder = 1,
                    UsrSigChars = 0,
                    UsrSigBBCodes = null,
                    UsrAlbums = 0,
                    UsrAlbumImages = 0
                });

            var memberGroupFlag = new GroupFlags
            {
                AllowDownload = true,
                IsStart = true
            };

            var groupIdMember = await BoardContext.Current.GetRepository<Group>().InsertAsync(
                new Group
                {
                    BoardID = newBoardId,
                    Name = $"{rolePrefix}Registered Users",
                    Flags = memberGroupFlag.BitValue,
                    SortOrder = 2,
                    UsrSigChars = 128,
                    UsrSigBBCodes = "URL,IMG,SPOILER,QUOTE",
                    UsrAlbums = 5,
                    UsrAlbumImages = 30
                });

            // -- User (GUEST)
            var userIdGuest = await BoardContext.Current.GetRepository<User>().InsertAsync(
                new User
                {
                    BoardID = newBoardId,
                    RankID = rankIdGuest,
                    Name = "Guest",
                    DisplayName = "Guest",
                    Joined = DateTime.UtcNow,
                    LastVisit = DateTime.UtcNow,
                    NumPosts = 0,
                    TimeZone = TimeZoneInfo.Local.Id,
                    Email = boardEmail,
                    Flags = 6,
                    PageSize = 5
                });

            var userFlags = 2;

            if (isHostAdmin)
            {
                userFlags = 3;
            }

            // -- User (ADMIN)
            var adminUser = new User
            {
                BoardID = newBoardId,
                RankID = rankIdAdmin,
                Name = userName,
                DisplayName = userName,
                ProviderUserKey = userKey,
                Joined = DateTime.UtcNow,
                LastVisit = DateTime.UtcNow,
                NumPosts = 0,
                TimeZone = TimeZoneInfo.Local.Id,
                Email = userEmail,
                Flags = userFlags,
                PageSize = 5
            };

            adminUser.ID = await BoardContext.Current.GetRepository<User>().InsertAsync(adminUser);

            // -- UserGroup
            await BoardContext.Current.GetRepository<UserGroup>().InsertAsync(
                new UserGroup { UserID = adminUser.ID, GroupID = groupIdAdmin });

            await BoardContext.Current.GetRepository<UserGroup>().InsertAsync(
                new UserGroup { UserID = userIdGuest, GroupID = groupIdGuest });

            var categoryFlags = new CategoryFlags {IsActive = true};

            // -- Category
            var categoryId = await BoardContext.Current.GetRepository<Category>().InsertAsync(
                new Category { BoardID = newBoardId, Name = "Test Category", SortOrder = 1, Flags = categoryFlags.BitValue});

            // -- Forum
            var forum = new Forum
            {
                CategoryID = categoryId,
                Name = "Test Forum",
                Description = "A test forum",
                SortOrder = 1,
                NumTopics = 0,
                NumPosts = 0,
                Flags = 4
            };

            forum.ID = await BoardContext.Current.GetRepository<Forum>().InsertAsync(
                forum);

            // -- ForumAccess
            await BoardContext.Current.GetRepository<ForumAccess>().InsertAsync(
                new ForumAccess { GroupID = groupIdAdmin, ForumID = forum.ID, AccessMaskID = accessMaskIdAdmin });

            await BoardContext.Current.GetRepository<ForumAccess>().InsertAsync(
                new ForumAccess { GroupID = groupIdGuest, ForumID = forum.ID, AccessMaskID = accessMaskIdReadOnly });

            await BoardContext.Current.GetRepository<ForumAccess>().InsertAsync(
                new ForumAccess { GroupID = groupIdMember, ForumID = forum.ID, AccessMaskID = accessMaskIdMember });

            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateUserStylesEvent(newBoardId));

            // -- Create Welcome Topic
            var messageFlags = new MessageFlags
            {
                IsHtml = false, IsBBCode = true, IsPersistent = true, IsApproved = true
            };

            await BoardContext.Current.GetRepository<Topic>().SaveNewAsync(
                forum,
                "🎉 Hello from YAF.NET",
                string.Empty,
                string.Empty,
                "Welcome to the New YAF.NET Installation",
                """
                😎 Thank you for installing YetAnotherForum.

                If you have any questions use our [url=https://yetanotherforum.net/forum/]Support Forum[/url] or if you found any issues or have problems use the GitHub Issue tracker on our [url=https://github.com/YAFNET/YAFNET/issues]Project Site[/url]
                """,
                adminUser,
                0,
                userName,
                userName,
                BoardContext.Current.Get<IHttpContextAccessor>().HttpContext.GetUserRealIPAddress(),
                DateTime.UtcNow,
                messageFlags);

            return newBoardId;
        }

        /// <summary>
        /// Gets the number of posts, topics and forums of the board, read from the row of the latest approved post
        /// in an active category. When the board has no such post the stats of <see cref="StatsAsync"/> are returned.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="showNoCountPosts">
        /// If set to <c>false</c> the latest post is not taken from test forums (forums whose posts don't count).
        /// </param>
        /// <returns>
        /// The board stats.
        /// </returns>
        public async Task<BoardStat> PostStatsAsync(int boardId, bool showNoCountPosts)
        {
            var data = await repository.DbAccess.ExecuteAsync(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

                    expression.Join<Topic>((a, b) => b.ID == a.TopicID).Join<Topic, Forum>((b, c) => c.ID == b.ForumID)
                        .Join<Forum, Category>((c, d) => d.ID == c.CategoryID);

                    expression.Where<Message, Topic, Forum, Category>(
                        (a, b, c, d) => (a.Flags & 16) == 16 && (b.Flags & 8) != 8 && d.BoardID == boardId && (d.Flags & 1) == 1);

                    if (!showNoCountPosts)
                    {
                        expression.And<Forum>(c => (c.Flags & 4) != 4);
                    }

                    expression.OrderByDescending(a => a.Posted).Limit(1);

                    // -- count Posts
                    var countPostsExpression = db.From<Message>();

                    countPostsExpression.Join<Topic>((a, b) => b.ID == a.TopicID)
                        .Join<Topic, Forum>((b, c) => c.ID == b.ForumID)
                        .Join<Forum, Category>((b, c) => c.ID == b.CategoryID);

                    countPostsExpression.Where<Message, Topic, Category>(
                        (a, b, c) => (a.Flags & 8) != 8 && (b.Flags & 8) != 8 && c.BoardID == boardId && (c.Flags & 1) == 1);

                    var countPostsSql = countPostsExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    // -- count Topics
                    var countTopicsExpression = db.From<Topic>();

                    countTopicsExpression.Join<Forum>((a, b) => b.ID == a.ForumID)
                        .Join<Forum, Category>((b, c) => c.ID == b.CategoryID);

                    countTopicsExpression.Where<Topic, Category>(
                        (a, c) => (a.Flags & 8) != 8 && a.NumPosts > 0 && c.BoardID == boardId && (c.Flags & 1) == 1);

                    var countTopicsSql = countTopicsExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    // -- count Forums
                    var countForumsExpression = db.From<Forum>();

                    countForumsExpression.Join<Category>((a, b) => b.ID == a.CategoryID);

                    countForumsExpression.Where<Category>(x => x.BoardID == boardId);

                    var countForumsSql = countForumsExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    expression.Take(1).Select<Message>(
                        a => new
                        {
                            Posts = Sql.Custom<int>($"({countPostsSql})"),
                            Topics = Sql.Custom<int>($"({countTopicsSql})"),
                            Forums = Sql.Custom<int>($"({countForumsSql})")
                        });

                    return db.SingleAsync<BoardStat>(expression);
                });

            return data ?? await repository.StatsAsync(boardId);
        }

        /// <summary>
        /// Saves the board settings: name, description, culture and language file.
        /// </summary>
        /// <param name="boardId">The board id.</param>
        /// <param name="name">The name.</param>
        /// <param name="description">Description of the board.</param>
        /// <param name="languageFile">The language file.</param>
        /// <param name="culture">The culture.</param>
        public void Save(int boardId,
            string name,
            string description,
            string languageFile,
            string culture)
        {
            BoardContext.Current.GetRepository<Registry>().Save("culture", culture, boardId);
            BoardContext.Current.GetRepository<Registry>().Save("language", languageFile, boardId);

            repository.UpdateOnly(() => new Board { Name = name, Description = description }, board => board.ID == boardId);
        }

        /// <summary>
        /// Gets the stats of the board: the number of categories, forums, topics, posts (not deleted, in active
        /// categories) and approved users (no guests, not deleted), and the join date of the first user as board start.
        /// </summary>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <returns>
        /// The board stats.
        /// </returns>
        public Task<BoardStat> StatsAsync(int boardId)
        {
            return repository.DbAccess.ExecuteAsync(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

                    expression.Where(u => u.BoardID == boardId);

                    // -- count Posts
                    var countPostsExpression = db.From<Message>();

                    countPostsExpression.Join<Topic>((a, b) => b.ID == a.TopicID && (a.Flags & 8) != 8 && (b.Flags & 8) != 8)
                        .Join<Topic, Forum>((b, c) => c.ID == b.ForumID)
                        .Join<Forum, Category>((b, c) => c.ID == b.CategoryID);

                    countPostsExpression.Where<Category>(c => c.BoardID == boardId && (c.Flags & 1) == 1);

                    var countPostsSql = countPostsExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    // -- count Topics
                    var countTopicsExpression = db.From<Topic>();

                    countTopicsExpression.Join<Forum>((a, b) => b.ID == a.ForumID && (a.Flags & 8) != 8 && a.NumPosts > 0)
                        .Join<Forum, Category>((b, c) => c.ID == b.CategoryID && (c.Flags & 1) == 1);

                    countTopicsExpression.Where<Category>(c => c.BoardID == boardId);

                    var countTopicsSql = countTopicsExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    // -- count Forums
                    var countForumsExpression = db.From<Forum>();

                    countForumsExpression.Join<Category>((a, b) => b.ID == a.CategoryID);

                    countForumsExpression.Where<Category>(x => x.BoardID == boardId);

                    var countForumsSql = countForumsExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    // -- count Users
                    var countUsersExpression = expression;

                    countUsersExpression.Where(u => (u.Flags & 4) != 4 && (u.Flags & 32) != 32 && (u.Flags & 2) == 2);

                    var countUsersSql = countUsersExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    // -- count Categories
                    var countCategoriesExpression = db.From<Category>();

                    countCategoriesExpression.Where<Category>(x => x.BoardID == boardId);

                    var countCategoriesSql = countCategoriesExpression.Select(Sql.Count("1")).ToMergedParamsSelectStatement();

                    expression.Take(1).Select<User>(
                        x => new
                        {
                            Categories = Sql.Custom<int>($"({countCategoriesSql})"),
                            Posts = Sql.Custom<int>($"({countPostsSql})"),
                            Forums = Sql.Custom<int>($"({countForumsSql})"),
                            Topics = Sql.Custom<int>($"({countTopicsSql})"),
                            Users = Sql.Custom<int>($"({countUsersSql})"),
                            BoardStart = Sql.Min(x.Joined)
                        });

                    return db.SingleAsync<BoardStat>(expression);
                });
        }

        /// <summary>
        /// Deletes the board with its forums, users, groups and all other data of the board.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task DeleteBoardAsync(int boardId)
        {
            // --- Delete all forums of the board
            var forums = BoardContext.Current.GetRepository<Forum>().ListAll(boardId);

            foreach (var f in forums)
            {
                await BoardContext.Current.GetRepository<Forum>().DeleteAsync(f.Item2.ID);
            }

            // --- Delete user(s)
            var users = await BoardContext.Current.GetRepository<User>().GetAsync(u => u.BoardID == boardId);

            foreach (var user in users)
            {
                await BoardContext.Current.GetRepository<User>().DeleteAsync(user);
            }

            // --- Delete Group
            var groups = await BoardContext.Current.GetRepository<Group>().GetAsync(g => g.BoardID == boardId);

            foreach (var groupId in groups.Select(g => g.ID))
            {
                await BoardContext.Current.GetRepository<GroupMedal>().DeleteAsync(x => x.GroupID == groupId);
                await BoardContext.Current.GetRepository<ForumAccess>().DeleteAsync(x => x.GroupID == groupId);
                await BoardContext.Current.GetRepository<UserGroup>().DeleteAsync(x => x.GroupID == groupId);
                await BoardContext.Current.GetRepository<Group>().DeleteAsync(x => x.ID == groupId);
            }

            await BoardContext.Current.GetRepository<Category>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<ActiveAccess>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<Active>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<Rank>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<CannedReply>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<ModerationAction>().DeleteAsync(x => x.BoardID == boardId);

            var settingsVersions = (await BoardContext.Current.GetRepository<SettingsVersion>().GetAsync(x => x.BoardID == boardId))
                .Select(x => x.ID).ToList();

            if (settingsVersions.Count > 0)
            {
                await BoardContext.Current.GetRepository<SettingsChange>()
                    .DeleteAsync(x => settingsVersions.Contains(x.SettingsVersionID));
                await BoardContext.Current.GetRepository<SettingsVersion>().DeleteAsync(x => x.BoardID == boardId);
            }

            await BoardContext.Current.GetRepository<AccessMask>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<BBCode>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<Medal>().DeleteAsync(x => x.BoardID == boardId);

            // the awards of the users are deleted with the users
            await BoardContext.Current.GetRepository<Achievement>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<ReplaceWords>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<SpamWords>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<BannedIP>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<BannedName>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<BannedEmail>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<BannedCountry>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<BannedUserAgent>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<Tag>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<ProfileDefinition>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<DeviceSubscription>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<Registry>().DeleteAsync(x => x.BoardID == boardId);
            await BoardContext.Current.GetRepository<EventLog>().DeleteAsync(x => x.BoardID == boardId);

            await repository.DeleteAsync(x => x.ID == boardId);
        }

        /// <summary>
        /// Gets all existing board ids.
        /// </summary>
        /// <returns>The ids of all boards.</returns>
        public Task<List<int>> GetAllBoardIdsAsync()
        {
            return repository.DbAccess.ExecuteAsync(
                db =>
                {
                    return db.ColumnAsync<int>(db.From<Board>().Select(x => x.ID));
                });
        }
    }
}