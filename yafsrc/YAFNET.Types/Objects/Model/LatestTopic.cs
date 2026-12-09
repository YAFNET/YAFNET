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
/// A topic with its last post, as it is listed in the latest topics and the RSS feeds.
/// </summary>
public class LatestTopic
{
    /// <summary>
    /// Gets or sets the date of the last post.
    /// </summary>
    public DateTime? LastPosted { get; set; }

    /// <summary>
    /// Gets or sets the forum id.
    /// </summary>
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets the name of the forum.
    /// </summary>
    /// <value>The name of the forum.</value>
    public string Forum { get; set; }

    /// <summary>
    /// Gets or sets the subject of the topic.
    /// </summary>
    /// <value>The subject.</value>
    public string Topic { get; set; }

    /// <summary>
    /// Gets or sets the status.
    /// </summary>
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the CSS styles of the subject.
    /// </summary>
    public string Styles { get; set; }

    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>
    public int TopicID { get; set; }

    /// <summary>
    /// Gets or sets the id of the moved topic, if the topic is the link of a moved topic.
    /// </summary>
    public int? TopicMovedID { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who started the topic.
    /// </summary>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the name of the user who started the topic.
    /// </summary>
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user who started the topic.
    /// </summary>
    public string UserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the last message id.
    /// </summary>
    public int? LastMessageID { get; set; }

    /// <summary>
    /// Gets or sets the last message flags.
    /// </summary>
    public int? LastMessageFlags { get; set; }

    /// <summary>
    /// Gets or sets the last user id.
    /// </summary>
    public int? LastUserID { get; set; }

    /// <summary>
    /// Gets or sets the number of posts.
    /// </summary>
    public int NumPosts { get; set; }

    /// <summary>
    /// Gets or sets the number of views.
    /// </summary>
    public int Views { get; set; }

    /// <summary>
    /// Gets or sets the date the topic was started.
    /// </summary>
    public DateTime Posted { get; set; }

    /// <summary>
    /// Gets or sets the text of the last post.
    /// </summary>
    /// <value>The text of the last post.</value>
    public string LastMessage { get; set; }

    /// <summary>
    /// Gets or sets the name of the author of the last post.
    /// </summary>
    public string LastUserName { get; set; }

    /// <summary>
    /// Gets or sets the display name of the author of the last post.
    /// </summary>
    public string LastUserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the date until the author of the last post is suspended.
    /// </summary>
    public DateTime? LastUserSuspended { get; set; }

    /// <summary>
    /// Gets or sets the style of the author of the last post.
    /// </summary>
    /// <value>The style of the author of the last post.</value>
    public string LastUserStyle { get; set; }

    /// <summary>
    /// Gets or sets the time the user last read the forum.
    /// </summary>
    public DateTime? LastForumAccess { get; set; }

    /// <summary>
    /// Gets or sets the time the user last read the topic.
    /// </summary>
    public DateTime? LastTopicAccess { get; set; }
}