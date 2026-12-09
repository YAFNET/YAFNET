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
/// A version of a post in the message history, with its topic and author.
/// </summary>
public class MessageHistoryTopic
{
    /// <summary>
    /// Gets or sets the edit reason.
    /// </summary>
    /// <value>The edit reason.</value>
    public string EditReason { get; set; }

    /// <summary>
    /// Gets or sets the time of the edit.
    /// </summary>
    /// <value>The time of the edit.</value>
    public DateTime Edited { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who edited the post (the author for the current version).
    /// </summary>
    /// <value>The id of the editor.</value>
    public int EditedBy { get; set; }

    /// <summary>
    /// Gets or sets the flags of the message (see <see cref="YAF.Types.Flags.MessageFlags"/>).
    /// </summary>
    /// <value>The flags.</value>
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the IP address of the edit.
    /// </summary>
    /// <value>The IP address of the edit.</value>
    public string IP { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the post was changed by a moderator.
    /// </summary>
    /// <value><c>true</c> if a moderator changed the post; otherwise, <c>false</c> or <see langword="null"/>.</value>
    public bool? IsModeratorChanged { get; set; }

    /// <summary>
    /// Gets or sets the message identifier.
    /// </summary>
    /// <value>The message identifier.</value>
    public int MessageID { get; set; }

    /// <summary>
    /// Gets or sets the text of the post.
    /// </summary>
    /// <value>The text of the post.</value>
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets the name of the user who edited the post (the author for the current version).
    /// </summary>
    /// <value>The user name.</value>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user who edited the post (the author for the current version).
    /// </summary>
    /// <value>The display name.</value>
    public string DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the user style.
    /// </summary>
    /// <value>The user style.</value>
    public string UserStyle { get; set; }

    /// <summary>
    /// Gets or sets the date until the user who edited the post is suspended.
    /// </summary>
    /// <value>The end of the suspension, or <see langword="null"/>.</value>
    public DateTime? Suspended { get; set; }

    /// <summary>
    /// Gets or sets the forum identifier.
    /// </summary>
    /// <value>The forum identifier.</value>
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets the topic identifier.
    /// </summary>
    /// <value>The topic identifier.</value>
    public int TopicID { get; set; }

    /// <summary>
    /// Gets or sets the subject of the topic.
    /// </summary>
    /// <value>The subject.</value>
    public string Topic { get; set; }

    /// <summary>
    /// Gets or sets the date the post was posted.
    /// </summary>
    /// <value>The posted date.</value>
    public DateTime Posted { get; set; }

    /// <summary>
    /// Gets or sets the IP address of the post.
    /// </summary>
    /// <value>The IP address of the post.</value>
    public string MessageIP { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the version is selected (for the comparison).
    /// </summary>
    /// <value><c>true</c> if selected; otherwise, <c>false</c>.</value>
    public bool Selected { get; set; }
}