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

namespace YAF.Types.Objects.Model;

/// <summary>
/// A post as it is shown on the posts page of a topic, with its topic, forum and author.
/// </summary>
[Serializable]
public class PagedMessage
{
    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>
    public int TopicID { get; set; }

    /// <summary>
    /// Gets or sets the subject of the topic.
    /// </summary>
    public string Topic { get; set; }

    /// <summary>
    /// Gets or sets the priority of the topic (normal, sticky, announcement).
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Gets or sets the description of the topic.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the status of the topic.
    /// </summary>
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the CSS styles of the subject of the topic.
    /// </summary>
    public string Styles { get; set; }

    /// <summary>
    /// Gets or sets the poll id.
    /// </summary>
    public int? PollID { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who started the topic.
    /// </summary>
    public int TopicOwnerID { get; set; }

    /// <summary>
    /// Gets or sets the flags of the topic (see <see cref="YAF.Types.Flags.TopicFlags"/>).
    /// </summary>
    public int TopicFlags { get; set; }

    /// <summary>
    /// Gets or sets the forum name.
    /// </summary>
    public string ForumName { get; set; }

    /// <summary>
    /// Gets or sets the flags of the forum (see <see cref="YAF.Types.Flags.ForumFlags"/>).
    /// </summary>
    public int ForumFlags { get; set; }

    /// <summary>
    /// Gets or sets the message id.
    /// </summary>
    public int MessageID { get; set; }

    /// <summary>
    /// Gets or sets the date the post was posted.
    /// </summary>
    public DateTime Posted { get; set; }

    /// <summary>
    /// Gets or sets the text of the post.
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets the id of the author.
    /// </summary>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the IP Address.
    /// </summary>
    public string IP { get; set; }

    /// <summary>
    /// Gets or sets the flags of the post (see <see cref="YAF.Types.Flags.MessageFlags"/>).
    /// </summary>
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the position of the post in the topic.
    /// </summary>
    public int Position { get; set; }

    /// <summary>
    /// Gets or sets the edit reason.
    /// </summary>
    public string EditReason { get; set; }

    /// <summary>
    /// Gets or sets the user who edited the post last.
    /// </summary>
    public int? EditedBy { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the post was changed by a moderator.
    /// </summary>
    public bool IsModeratorChanged { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the post is deleted.
    /// </summary>
    public bool IsDeleted { get; set; }

    /// <summary>
    /// Gets or sets the delete reason.
    /// </summary>
    public string DeleteReason { get; set; }

    /// <summary>
    /// Gets or sets the external message id.
    /// </summary>
    public string ExternalMessageId { get; set; }

    /// <summary>
    /// Gets or sets the id of the post that is marked as the answer of the topic.
    /// </summary>
    public int? AnswerMessageId { get; set; }

    /// <summary>
    /// Gets or sets the user name of the author.
    /// </summary>
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the display name of the author.
    /// </summary>
    public string DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the block flags of the author (see <see cref="YAF.Types.Flags.UserBlockFlags"/>).
    /// </summary>
    public int BlockFlags { get; set; }

    /// <summary>
    /// Gets or sets the date until the author is suspended, or <see langword="null"/>.
    /// </summary>
    public DateTime? Suspended { get; set; }

    /// <summary>
    /// Gets or sets the date the author joined the forum.
    /// </summary>
    public DateTime Joined { get; set; }

    /// <summary>
    /// Gets or sets the avatar of the author.
    /// </summary>
    public string Avatar { get; set; }

    /// <summary>
    /// Gets or sets the signature of the author.
    /// </summary>
    public string Signature { get; set; }

    /// <summary>
    /// Gets or sets the number of posts of the author.
    /// </summary>
    public int Posts { get; set; }

    /// <summary>
    /// Gets or sets the reputation points of the author.
    /// </summary>
    public int Points { get; set; }

    /// <summary>
    /// Gets or sets the date of the reputation vote of the current user for the author.
    /// </summary>
    public DateTime ReputationVoteDate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the author is a guest.
    /// </summary>
    public bool IsGuest { get; set; }

    /// <summary>
    /// Gets or sets the number of views of the topic.
    /// </summary>
    public int Views { get; set; }

    /// <summary>
    /// Gets or sets the forum id.
    /// </summary>
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets the name of the rank of the author.
    /// </summary>
    public string RankName { get; set; }

    /// <summary>
    /// Gets or sets the style of the rank of the author.
    /// </summary>
    public string RankStyle { get; set; }

    /// <summary>
    /// Gets or sets the style of the author.
    /// </summary>
    public string Style { get; set; }

    /// <summary>
    /// Gets or sets the date of the last edit (the posted date if the post was never edited).
    /// </summary>
    public DateTime Edited { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the author uploaded an avatar image.
    /// </summary>
    public bool HasAvatarImage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the current user has thanked the author for the post.
    /// </summary>
    public bool IsThankedByUser { get; set; }

    /// <summary>
    /// Gets or sets the number of thanks for the post.
    /// </summary>
    public int ThanksNumber { get; set; }

    /// <summary>
    /// Gets or sets the total number of posts of the list (for the paging).
    /// </summary>
    public int TotalRows { get; set; }

    /// <summary>
    /// Gets or sets the index of the page.
    /// </summary>
    public int PageIndex { get; set; }
}