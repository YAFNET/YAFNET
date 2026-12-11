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

using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;

using ServiceStack.OrmLite;

using YAF.Configuration;
using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Flags;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models.Identity;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The control generates test data for different data layers.
/// </summary>
public class TestDataModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public TestDataInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the categories.
    /// </summary>
    /// <value>The categories.</value>
    public SelectList Categories { get; set; }

    /// <summary>
    /// Gets or sets the forums start masks.
    /// </summary>
    /// <value>The forums start masks.</value>
    public SelectList ForumsStartMasks { get; set; }

    /// <summary>
    /// Gets or sets the board list.
    /// </summary>
    /// <value>The board list.</value>
    public SelectList BoardList { get; set; }

    /// <summary>
    /// Gets or sets the forums parent list.
    /// </summary>
    /// <value>The forums parent list.</value>
    public SelectList ForumsParentList { get; set; }

    /// <summary>
    /// Gets or sets the topics forum list.
    /// </summary>
    /// <value>The topics forum list.</value>
    public SelectList TopicsForumList { get; set; }

    /// <summary>
    /// Gets or sets the posts forum list.
    /// </summary>
    /// <value>The posts forum list.</value>
    public SelectList PostsForumList { get; set; }

    /// <summary>
    /// Gets or sets the posts topics list.
    /// </summary>
    /// <value>The posts topics list.</value>
    public SelectList PostsTopicsList { get; set; }

    /// <summary>
    /// Gets or sets the topic priorities.
    /// </summary>
    /// <value>The topic priorities.</value>
    public List<SelectListItem> TopicPriorities { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="TestDataModel"/> class.
    /// </summary>
    public TestDataModel()
        : base("ADMIN_TESTDATA", ForumPages.Admin_TestData)
    {
    }

    /// <summary>
    /// The test data generator is only available in debug builds and only for the host admin
    /// (it creates boards and users, private messages and categories in any board), for all handlers.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
#if RELEASE
        context.Result = this.Get<ILinkBuilder>().AccessDenied();
#else
        if (!this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
#endif
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();

        this.PageBoardContext.PageLinks.AddLink("TEST DATA GENERATOR", string.Empty);

        this.PageTitle = "TEST DATA GENERATOR";
    }

    /// <summary>
    ///   The board create limit.
    /// </summary>
    private const int BoardCreateLimit = 100;

    /// <summary>
    ///   The category create limit.
    /// </summary>
    private const int CategoryCreateLimit = 100;

    /// <summary>
    ///   The create common limit.
    /// </summary>
    private const int CreateCommonLimit = 9999;

    /// <summary>
    ///   The Private Message prefix.
    /// </summary>
    private const string PMessagePrefix = "pmsg-";

    /// <summary>
    /// The warning of a part that was not created (shown with the report, a notification of its own was replaced by it).
    /// </summary>
    private string warning;

    /// <summary>
    /// The create test data click: creates the users, boards, categories, forums, topics, posts and private messages
    /// of the form; nothing is created if the two passwords of the users differ.
    /// </summary>
    public async Task<IActionResult> OnPostCreateTestDataAsync()
    {
        // the password of the created users is typed twice, nothing is created if they differ
        if (this.Input.Password != this.Input.Password2)
        {
            await this.BindDataAsync();

            return this.PageBoardContext.Notify(this.GetText("ADMIN_EDITBOARD", "MSG_PASS_MATCH"), MessageTypes.warning);
        }

        // the home page of the users like on the profile: https:// is added to an address without a scheme
        if (this.Input.HomePage.IsSet())
        {
            this.Input.HomePage = this.Input.HomePage.Trim();

            if (!this.Input.HomePage.Contains("://"))
            {
                this.Input.HomePage = $"https://{this.Input.HomePage}";
            }

            if (!ValidationHelper.IsValidUrl(this.Input.HomePage))
            {
                await this.BindDataAsync();

                return this.PageBoardContext.Notify(this.GetText("PROFILE", "BAD_HOME"), MessageTypes.warning);
            }
        }

        var sb = new StringBuilder();

        sb.AppendLine("Test Data Generator reports: ");

        sb.AppendLine("Created:");

        sb.Append(await this.CreateUsersAsync());
        sb.Append(await this.CreateBoardsAsync());
        sb.Append(await this.CreateCategoriesAsync());
        sb.Append("; ");

        sb.AppendFormat("{0} Forums, ", await this.CreateForumsAsync());

        sb.AppendFormat(
            "{0} Topics, ",
            await this.CreateTopicsAsync(
                this.Input.TopicsForum,
                this.Input.TopicsNumber,
                this.Input.TopicsMessagesNumber));

        var topic = await this.GetRepository<Topic>().GetByIdAsync(this.Input.PostsTopic);

        sb.AppendFormat(
            "{0} Messages, ",
            await this.CreatePostsAsync(this.Input.PostsForum, topic, this.Input.PostsNumber));

        sb.AppendFormat("{0} Private Messages, ", await this.CreatePMessagesAsync());

        if (this.warning.IsSet())
        {
            sb.Append(this.warning);
        }

        var mesRetStr = sb.ToString();

        this.Get<ILogger<TestDataModel>>().Log(this.PageBoardContext.PageUserID, this, mesRetStr, EventLogTypes.Information);

        // the lists are shown again (the selects were empty, a second launch used no board)
        await this.BindDataAsync();

        return this.PageBoardContext.Notify(mesRetStr, this.warning.IsSet() ? MessageTypes.warning : MessageTypes.success);
    }

    /// <summary>
    /// The page load.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        this.Input = new TestDataInputModel {
                                        UsersBoardsList = this.PageBoardContext.PageBoardID,
                                        CategoriesBoardsList = this.PageBoardContext.PageBoardID,
                                        PMessagesBoardsList = this.PageBoardContext.PageBoardID,
                                        ForumsStartMask = this.PageBoardContext.BoardSettings.ForumDefaultAccessMask,
                                        From = this.PageBoardContext.PageUser.Name,
                                        To = this.PageBoardContext.PageUser.Name,
                                        TopicsPriorityList = 0
                                    };

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Called when [post].
    /// </summary>
    public Task OnPostAsync()
    {
        return this.BindDataAsync();
    }

    private async Task BindDataAsync()
    {
        this.Categories = new SelectList(
            this.GetRepository<Category>().List(),
            nameof(Category.ID),
            nameof(Category.Name));

        // Access Mask Lists
        this.ForumsStartMasks = new SelectList(
            await this.GetRepository<AccessMask>().GetByBoardIdAsync(),
            nameof(AccessMask.ID),
            nameof(AccessMask.Name));

        // Board lists
        this.BoardList = new SelectList(await this.GetRepository<Board>().GetAllAsync(), nameof(Board.ID), nameof(Board.Name));

        this.TopicPriorities = [
            new SelectListItem("Normal", "0"),
            new SelectListItem("Sticky", "1"),
            new SelectListItem("Announcement", "2")
        ];

        if (this.Input.ForumsCategory != 0)
        {
            this.ForumsParentList = new SelectList(
                this.GetRepository<Forum>().ListAllFromCategory(this.Input.ForumsCategory),
                nameof(ForumSorted.ForumID),
                nameof(ForumSorted.Forum));
        }

        if (this.Input.TopicsCategory != 0)
        {
            this.TopicsForumList = new SelectList(
                this.GetRepository<Forum>().ListAllFromCategory(this.Input.TopicsCategory),
                nameof(ForumSorted.ForumID),
                nameof(ForumSorted.Forum));
        }

        if (this.Input.PostsCategory != 0)
        {
            this.PostsForumList = new SelectList(
                this.GetRepository<Forum>().ListAllFromCategory(this.Input.PostsCategory),
                nameof(ForumSorted.ForumID),
                nameof(ForumSorted.Forum));
        }

        if (this.Input.PostsForum != 0)
        {
            var topics = this.GetRepository<Topic>().ListPaged(
                this.Input.PostsForum,
                this.PageBoardContext.PageUserID,
                DateTimeHelper.SqlDbMinTime(),
                0,
                100,
                false);

            this.PostsTopicsList = new SelectList(topics, nameof(PagedTopic.TopicID), nameof(PagedTopic.Subject));
        }
    }

    /// <summary>
    /// Create the board(s).
    /// </summary>
    /// <returns>
    /// The number of created boards.
    /// </returns>
    private async Task<string> CreateBoardsAsync()
    {
        var boardNumber = this.Input.BoardNumber;
        var usersNumber = this.Input.BoardsUsersNumber;

        if (boardNumber <= 0)
        {
            return null;
        }

        if (usersNumber < 0)
        {
            return null;
        }

        if (boardNumber > BoardCreateLimit)
        {
            boardNumber = BoardCreateLimit;
        }

        int i;

        for (i = 0; i < boardNumber; i++)
        {
            var boardName = this.Input.BoardPrefixTB + Guid.NewGuid();

            var newBoardId = await this.GetRepository<Board>().CreateAsync(
                boardName,
                "",
                this.PageBoardContext.BoardSettings.ForumEmail,
                "en-US",
                "english.json",
                this.PageBoardContext.PageUser.Name,
                this.PageBoardContext.PageUser.Email,
                this.PageBoardContext.PageUser.ProviderUserKey,
                this.PageBoardContext.PageUser.UserFlags.IsHostAdmin,
                string.Empty);

            await this.CreateUsersAsync(newBoardId, usersNumber);
        }

        return $"{i} Boards, {usersNumber} Users in each Board; ";
    }

    /// <summary>
    /// Create categories from Categories
    /// </summary>
    /// <returns>
    /// The create categories.
    /// </returns>
    private async Task<string> CreateCategoriesAsync()
    {
        const string NoCategories = "0 categories";

        var numForums = this.Input.CategoriesForumsNumber;
        var numTopics = this.Input.CategoriesTopicsNumber;
        var numMessages = this.Input.CategoriesMessagesNumber;
        var numCategories = this.Input.CategoriesNumber;

        if (numForums < 0 || numTopics < 0 || numMessages < 0)
        {
            return NoCategories;
        }

        switch (numCategories)
        {
            case <= 0:
                return NoCategories;
            case > CategoryCreateLimit:
                numCategories = CategoryCreateLimit;
                break;
        }

        return await this.CreateCategoriesBaseAsync(
            this.Input.CategoriesBoardsList,
            numForums,
            numTopics,
            numMessages,
            numCategories);
    }

    /// <summary>
    /// The create categories base.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="numForums">
    /// The num forums.
    /// </param>
    /// <param name="numTopics">
    /// The num topics.
    /// </param>
    /// <param name="numMessages">
    /// The num messages.
    /// </param>
    /// <param name="numCategories">
    /// The num categories.
    /// </param>
    /// <returns>
    /// The create categories base.
    /// </returns>
    private async Task<string> CreateCategoriesBaseAsync(int boardId, int numForums, int numTopics, int numMessages, int numCategories)
    {
        int i;

        for (i = 0; i < numCategories; i++)
        {
            var catName = this.Input.CategoryPrefixTB + Guid.NewGuid();

            var categoryFlags = new CategoryFlags {IsActive = true};

            var newCategoryId = await this.GetRepository<Category>().SaveAsync(null, catName, null, 100, categoryFlags, boardId);

            await this.CreateForumsAsync(boardId, newCategoryId, null, numForums, numTopics, numMessages);
        }

        return $"{i} Categories, ";
    }

    /// <summary>
    /// Create forums from Forums page
    /// </summary>
    /// <returns>
    /// The create forums.
    /// </returns>
    private async Task<int> CreateForumsAsync()
    {
        int? parentId = null;

        if (this.Input.ForumsParent > 0)
        {
            parentId = this.Input.ForumsParent;
        }

        var numTopics = this.Input.ForumsTopicsNumber;
        var numPosts = this.Input.ForumsMessagesNumber;
        var numForums = this.Input.ForumsNumber;

        var categoryId = this.Input.ForumsCategory;

        if (numTopics < 0)
        {
            return 0;
        }

        if (numPosts < 0)
        {
            return 0;
        }

        switch (numForums)
        {
            case <= 0:
                return 0;
            case > CreateCommonLimit:
                numForums = CreateCommonLimit;
                break;
        }

        return await this.CreateForumsAsync(
            this.PageBoardContext.PageBoardID,
            categoryId,
            parentId,
            numForums,
            numTopics,
            numPosts);
    }

    /// <summary>
    /// Create forums from Categories
    /// </summary>
    /// <param name="boardId">
    /// The Board ID
    /// </param>
    /// <param name="categoryId">
    /// </param>
    /// <param name="parentId">
    /// The parent ID.
    /// </param>
    /// <param name="numForums">
    /// The num Forums.
    /// </param>
    /// <param name="topicsToCreate">
    /// Number of topics to create.
    /// </param>
    /// <param name="messagesToCreate">
    /// Number of messages to create.
    /// </param>
    /// <returns>
    /// The create forums.
    /// </returns>
    private async Task<int> CreateForumsAsync(
        int boardId,
        int categoryId,
        int? parentId,
        int numForums,
        int topicsToCreate,
        int messagesToCreate)
    {
        var countMessagesInStatistics = this.Input.ForumsCountMessages;

        int forums;

        for (forums = 0; forums < numForums; forums++)
        {
            var randomGuid = Guid.NewGuid().ToString();

            var newForumId = this.GetRepository<Forum>().Save(
                null,
                categoryId,
                parentId,
                this.Input.ForumPrefixTB + randomGuid,
                $"Description of {this.Input.ForumPrefixTB}{randomGuid}",
                100,
                false,
                this.Input.ForumsHideNoAccess,
                !countMessagesInStatistics,
                false,
                null,
                false,
                null,
                null,
                null,
                null);

            var groups = this.GetRepository<Group>().List(null, boardId);

            // the selected mask is a mask of the current board, a forum of another board gets the mask with the same
            // name of that board (or its first mask), it failed with an error
            var mask = await this.GetRepository<AccessMask>().GetSingleAsync(
                           m => m.BoardID == boardId && m.ID == this.Input.ForumsStartMask);

            if (mask is null)
            {
                var selected = await this.GetRepository<AccessMask>().GetByIdAsync(this.Input.ForumsStartMask);
                var boardMasks = await this.GetRepository<AccessMask>().GetAsync(m => m.BoardID == boardId);

                mask = boardMasks.Find(m => m.Name == selected?.Name) ?? boardMasks.FirstOrDefault();
            }

            if (mask is null)
            {
                continue;
            }

            groups.ForEach(group => this.GetRepository<ForumAccess>().Create(newForumId, group.ID, mask.ID));

            if (topicsToCreate <= 0)
            {
                continue;
            }

            await this.CreateTopicsAsync(newForumId, topicsToCreate, messagesToCreate);
        }

        return forums;
    }

    /// <summary>
    /// The create p messages: the number of private messages from the 'from' user to the 'to' user, or (send to all)
    /// to every user of the board, the users are those of the selected board.
    /// </summary>
    /// <returns>
    /// The number of created p messages.
    /// </returns>
    private async Task<int> CreatePMessagesAsync()
    {
        var numPMessages = this.Input.PMessagesNumber;

        if (numPMessages <= 0)
        {
            return 0;
        }

        var boardId = this.Input.PMessagesBoardsList > 0
                          ? this.Input.PMessagesBoardsList
                          : this.PageBoardContext.PageBoardID;

        var fromUser = await this.GetRepository<User>().GetSingleAsync(
                           u => u.BoardID == boardId && u.Name == this.Input.From);

        if (fromUser is null)
        {
            this.warning = "You should enter valid 'from' user name.";
            return 0;
        }

        List<User> toUsers;

        if (this.Input.PMessagesToAll)
        {
            // all users of the board but the guest and the sender
            toUsers = await this.GetRepository<User>().GetAsync(
                          u => u.BoardID == boardId && (u.Flags & 4) != 4 && u.ID != fromUser.ID);
        }
        else
        {
            var toUser = await this.GetRepository<User>().GetSingleAsync(
                             u => u.BoardID == boardId && u.Name == this.Input.To);

            if (toUser is null)
            {
                this.warning = "You should enter valid 'to' user name.";

                return 0;
            }

            toUsers = [toUser];
        }

        if (numPMessages > CreateCommonLimit)
        {
            numPMessages = CreateCommonLimit;
        }

        var created = 0;

        foreach (var toUserId in toUsers.Select(u => u.ID))
        {
            for (var i = 0; i < numPMessages; i++)
            {
                var randomGuid = Guid.NewGuid().ToString();

                _ = await this.GetRepository<PrivateMessage>().InsertAsync(
                    new PrivateMessage
                    {
                        Created = DateTime.UtcNow,
                        Flags = 0,
                        FromUserId = fromUser.ID,
                        ToUserId = toUserId,
                        Body = $"{PMessagePrefix}{randomGuid}   {this.Input.PMessageText}"
                    });

                created++;
            }

            if (!this.Input.MarkRead)
            {
                continue;
            }

            await BoardContext.Current.GetRepository<PrivateMessage>().DbAccess.ExecuteAsync(
                db =>
                {
                    var updateExpression = OrmLiteConfig.DialectProvider.SqlExpression<PrivateMessage>();

                    return db.ExecuteSqlAsync(
                        $" update {updateExpression.Table<PrivateMessage>()} set {updateExpression.Column<PrivateMessage>(x => x.Flags)} = {updateExpression.Column<PrivateMessage>(x => x.Flags)} | 1 where {updateExpression.Column<PrivateMessage>(x => x.ToUserId)} = {toUserId}");
                });

            // Clearing cache with old permissions data...
            this.Get<IDataCache>().Remove(string.Format(Constants.Cache.ActiveUserLazyData, toUserId));
        }

        return created;
    }

    /// <summary>
    /// The create posts.
    /// </summary>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    /// <param name="topic">
    /// The topic.
    /// </param>
    /// <param name="numMessages">
    /// The num messages.
    /// </param>
    /// <returns>
    /// The number of created posts.
    /// </returns>
    private async Task<int> CreatePostsAsync(int forumId, Topic topic, int numMessages)
    {
        var forum = await this.GetRepository<Forum>().GetByIdAsync(forumId);

        if (numMessages <= 0)
        {
            return 0;
        }

        if (forumId <= 0)
        {
            return 0;
        }

        // no topic is selected (the topics of the forum were not loaded, it failed with an error)
        if (topic is null || topic.ID <= 0)
        {
            return 0;
        }

        int posts;

        for (posts = 0; posts < numMessages; posts++)
        {
            var randomGuid = Guid.NewGuid().ToString();

            await this.GetRepository<Message>().SaveNewAsync(
                forum,
                topic,
                this.PageBoardContext.PageUser,
                $"msgd-{randomGuid}  {this.Input.MyMessage}",
                null,
                this.Request.GetUserRealIPAddress(),
                DateTime.UtcNow,
                null,
                this.GetMessageFlags());
        }

        return posts;
    }

    /// <summary>
    /// The create topics.
    /// </summary>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    /// <param name="numTopics">
    /// The num topics.
    /// </param>
    /// <param name="messagesToCreate">
    /// The _messages to create.
    /// </param>
    /// <returns>
    /// Number of created topics.
    /// </returns>
    private async Task<int> CreateTopicsAsync(int forumId, int numTopics, int messagesToCreate)
    {
        var forum = await this.GetRepository<Forum>().GetByIdAsync(forumId);

        // the selected priority (normal, sticky, announcement), it was only used without a forum (never)
        var priority = this.Input.TopicsPriorityList;

        if (numTopics <= 0)
        {
            return 0;
        }

        // no forum is selected (the forums are only listed after a category was selected, it failed with an error)
        if (forum is null)
        {
            return 0;
        }

        if (messagesToCreate < 0)
        {
            return 0;
        }

        int topics;

        for (topics = 0; topics < numTopics; topics++)
        {
            var randomGuid = Guid.NewGuid().ToString();

            // every topic has its own name (all topics had the same name)
            var topicName = this.Input.TopicPrefixTB + randomGuid;

            var (topic, _) = await this.GetRepository<Topic>().SaveNewAsync(
                forum,
                topicName,
                string.Empty,
                string.Empty,
                $"{this.Input.TopicPrefixTB}{randomGuid}descr",
                $"{this.Input.MessageContentPrefixTB}{randomGuid}",
                this.PageBoardContext.PageUser,
                priority.ToType<short>(),
                this.PageBoardContext.PageUser.Name,
                this.PageBoardContext.PageUser.DisplayName,
                this.Request.GetUserRealIPAddress(),
                DateTime.UtcNow,
                this.GetMessageFlags());

            if (this.Input.PollCreate)
            {
                var pollId = this.GetRepository<Poll>().Create(
                    this.PageBoardContext.PageUserID,
                    $"quest-{randomGuid}",
                    null,
                    false,
                    false,
                    true,
                    null);

                this.GetRepository<Choice>().AddChoice(pollId, $"ans1-{randomGuid}", null);
                this.GetRepository<Choice>().AddChoice(pollId, $"ans2-{randomGuid}", null);
                this.GetRepository<Choice>().AddChoice(pollId, $"ans3-{randomGuid}", null);

                // Attach Poll to topic
                this.GetRepository<Topic>().AttachPoll(topic.ID, pollId);
            }

            if (messagesToCreate > 0)
            {
                await this.CreatePostsAsync(forumId, topic, messagesToCreate);
            }
        }

        return topics;
    }

    /// <summary>
    /// From Users Tab
    /// </summary>
    /// <returns>
    /// The create users.
    /// </returns>
    private async Task<string> CreateUsersAsync()
    {
        var usersNumber = this.Input.UsersNumber;

        return usersNumber <= 0
                   ? null
                   : await this.CreateUsersAsync(this.Input.UsersBoardsList, usersNumber);
    }

    /// <summary>
    /// The create users.
    /// </summary>
    /// <param name="boardId">
    /// The board id.
    /// </param>
    /// <param name="countLimit">
    /// The count limit.
    /// </param>
    /// <returns>
    /// The string with number of created users.
    /// </returns>
    private async Task<string> CreateUsersAsync(int boardId, int countLimit)
    {
        var outCounter = 0;

        for (var i = 0; i < countLimit; i++)
        {
            var randomGuid = Guid.NewGuid().ToString();
            var newEmail = $"{this.Input.UserPrefixTB}{randomGuid}@test.info";
            var newUsername = this.Input.UserPrefixTB + randomGuid;

            if (this.Get<IAspNetUsersHelper>().UserExists(newUsername, newEmail))
            {
                continue;
            }

            var user = new AspNetUsers {
                Id = Guid.NewGuid().ToString(),
                ApplicationId = this.Get<BoardSettings>().ApplicationId,
                UserName = newUsername,
                LoweredUserName = newUsername.ToLower(),
                Email = newEmail,
                LoweredEmail = newEmail.ToLower(),
                IsApproved = true,
                EmailConfirmed = true,
                Profile_Location = this.Input.Location.IsSet() ? this.Input.Location.Trim() : null,
                Profile_Homepage = this.Input.HomePage.IsSet() ? this.Input.HomePage : null
            };

            var result = await this.Get<IAspNetUsersHelper>().CreateUserAsync(user, this.Input.Password);

            if (!result.Succeeded)
            {
                this.PageBoardContext.Notify(result.Errors.FirstOrDefault()?.Description, MessageTypes.warning);

                continue;
            }

            // setup initial roles (if any) for this user
            await this.Get<IAspNetRolesHelper>().SetupUserRolesAsync(boardId, user);

            // create the user in the YAF DB as well as sync roles...
            await this.Get<IAspNetRolesHelper>().CreateForumUserAsync(user, newUsername, boardId);

            outCounter++;
        }

        return $"{outCounter} Users in {boardId} Board(s); ";
    }

    /// <summary>
    /// The get message flags.
    /// </summary>
    /// <returns>
    /// The method returns message flags.
    /// </returns>
    private MessageFlags GetMessageFlags()
    {
        var messageFlags = new MessageFlags {
                                                IsHtml = false, IsBBCode = true, IsPersistent = false,
                                                IsApproved = this.PageBoardContext.IsAdmin
                                            };

        // Bypass Approval if Admin or Moderator.
        return messageFlags;
    }
}