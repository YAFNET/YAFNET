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

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the Admin &gt; Test Data page, which creates test users, boards, categories, forums, topics, posts and private messages.
/// </summary>
public class TestDataInputModel
{
    /// <summary>
    /// Gets or sets the prefix of the names of the created forums.
    /// </summary>
    public string ForumPrefixTB { get; set; } = "frm-";

    /// <summary>
    /// Gets or sets the prefix of the subjects of the created topics.
    /// </summary>
    public string TopicPrefixTB { get; set; } = "topic-";

    /// <summary>
    /// Gets or sets the prefix of the texts of the created posts.
    /// </summary>
    public string MessageContentPrefixTB { get; set; } = "msg-";

    /// <summary>
    /// Gets or sets the prefix of the names of the created categories.
    /// </summary>
    public string CategoryPrefixTB { get; set; } = "cat-";

    /// <summary>
    /// Gets or sets the prefix of the names of the created boards.
    /// </summary>
    public string BoardPrefixTB { get; set; } = "brd-";

    /// <summary>
    /// Gets or sets the prefix of the names of the created users.
    /// </summary>
    public string UserPrefixTB { get; set; } = "usr-";

    /// <summary>
    /// Gets or sets the tab of the page that is open (default <c>View1</c>).
    /// </summary>
    public string LastTabId { get; set; } = "View1";

    /// <summary>
    /// Gets or sets the number of users that are created.
    /// </summary>
    public int UsersNumber { get; set; }

    /// <summary>
    /// Gets or sets the id of the board the users are created in.
    /// </summary>
    public int UsersBoardsList { get; set; }

    /// <summary>
    /// Gets or sets the password of the created users.
    /// </summary>
    public string Password { get; set; } = "TestUser1234?";

    /// <summary>
    /// Gets or sets the password of the created users again (shown in the form, not checked when the users are created).
    /// </summary>
    public string Password2 { get; set; } = "TestUser1234?";

    /// <summary>
    /// Gets or sets the security question of the created users. Not used by the page.
    /// </summary>
    public string Question { get; set; }

    /// <summary>
    /// Gets or sets the security answer of the created users. Not used by the page.
    /// </summary>
    public string Answer { get; set; }

    /// <summary>
    /// Gets or sets the location of the created users (shown in the form, not used when the users are created).
    /// </summary>
    public string Location { get; set; }

    /// <summary>
    /// Gets or sets the home page of the created users (shown in the form, not used when the users are created).
    /// </summary>
    public string HomePage { get; set; }

    /// <summary>
    /// Gets or sets the number of boards that are created.
    /// </summary>
    public int BoardNumber { get; set; }

    /// <summary>
    /// Gets or sets the number of users that are created in each new board.
    /// </summary>
    public int BoardsUsersNumber { get; set; }

    /// <summary>
    /// Gets or sets the number of categories that are created.
    /// </summary>
    public int CategoriesNumber { get; set; }

    /// <summary>
    /// Gets or sets the id of the board the categories are created in.
    /// </summary>
    public int CategoriesBoardsList { get; set; }

    /// <summary>
    /// Gets or sets the number of forums that are created in each new category.
    /// </summary>
    public int CategoriesForumsNumber { get; set; }

    /// <summary>
    /// Gets or sets the number of topics that are created in each forum of a new category.
    /// </summary>
    public int CategoriesTopicsNumber { get; set; }

    /// <summary>
    /// Gets or sets the number of posts that are created in each topic of a new category.
    /// </summary>
    public int CategoriesMessagesNumber { get; set; }

    /// <summary>
    /// Gets or sets the number of forums that are created.
    /// </summary>
    public int ForumsNumber { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the posts of the created forums count.
    /// </summary>
    public bool ForumsCountMessages { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the created forums are hidden from users without access (shown in the form, not used when the forums are created).
    /// </summary>
    public bool ForumsHideNoAccess { get; set; } = true;

    /// <summary>
    /// Gets or sets the id of the access mask of the created forums.
    /// </summary>
    public int ForumsStartMask { get; set; }

    /// <summary>
    /// Gets or sets the id of the category the forums are created in.
    /// </summary>
    public int ForumsCategory { get; set; }

    /// <summary>
    /// Gets or sets the id of the parent forum of the created forums.
    /// </summary>
    public int ForumsParent { get; set; }

    /// <summary>
    /// Gets or sets the number of topics that are created in each new forum.
    /// </summary>
    public int ForumsTopicsNumber { get; set; }

    /// <summary>
    /// Gets or sets the number of posts that are created in each topic of a new forum.
    /// </summary>
    public int ForumsMessagesNumber { get; set; }

    /// <summary>
    /// Gets or sets the number of topics that are created.
    /// </summary>
    public int TopicsNumber { get; set; }

    /// <summary>
    /// Gets or sets the priority of the created topics: <c>0</c> normal, <c>1</c> sticky, <c>2</c> announcement.
    /// </summary>
    public int TopicsPriorityList { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the created topics get a poll.
    /// </summary>
    public bool PollCreate { get; set; }

    /// <summary>
    /// Gets or sets the id of the category of the forum the topics are created in.
    /// </summary>
    public int TopicsCategory { get; set; }

    /// <summary>
    /// Gets or sets the id of the forum the topics are created in.
    /// </summary>
    public int TopicsForum { get; set; }

    /// <summary>
    /// Gets or sets the number of posts that are created in each new topic.
    /// </summary>
    public int TopicsMessagesNumber { get; set; }

    /// <summary>
    /// Gets or sets the number of posts that are created.
    /// </summary>
    public int PostsNumber { get; set; }

    /// <summary>
    /// Gets or sets the id of the category of the forum of the topic the posts are created in.
    /// </summary>
    public int PostsCategory { get; set; }

    /// <summary>
    /// Gets or sets the id of the forum of the topic the posts are created in.
    /// </summary>
    public int PostsForum { get; set; }

    /// <summary>
    /// Gets or sets the id of the topic the posts are created in.
    /// </summary>
    public int PostsTopic { get; set; }

    /// <summary>
    /// Gets or sets the text that is added to the created posts.
    /// </summary>
    public string MyMessage { get; set; }

    /// <summary>
    /// Gets or sets the number of private messages that are created.
    /// </summary>
    public int PMessagesNumber { get; set; }

    /// <summary>
    /// Gets or sets the id of the board of the private messages (shown in the form, not used when the messages are created).
    /// </summary>
    public int PMessagesBoardsList { get; set; }

    /// <summary>
    /// Gets or sets the user name of the sender of the private messages.
    /// </summary>
    public string From { get; set; }

    /// <summary>
    /// Gets or sets the user name of the recipient of the private messages.
    /// </summary>
    public string To { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the private messages are sent to all users (a disabled check box, not used).
    /// </summary>
    public bool PMessagesToAll { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the created private messages are marked as read.
    /// </summary>
    public bool MarkRead { get; set; } = true;

    /// <summary>
    /// Gets or sets the text that is added to the created private messages.
    /// </summary>
    public string PMessageText { get; set; }
}