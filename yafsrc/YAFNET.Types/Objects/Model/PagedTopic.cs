/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

using YAF.Orm.Attributes;

namespace YAF.Types.Objects.Model;

/// <summary>
/// A topic as it is listed in a topic list (e.g. the topics of a forum), with its last post.
/// </summary>
[Serializable]
public class PagedTopic
{
    /// <summary>
    /// Gets or sets the forum name.
    /// </summary>
    public string ForumName { get; set; }

    /// <summary>
    /// Gets or sets the forum id.
    /// </summary>
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>
    public int TopicID { get; set; }

    /// <summary>
    /// Gets or sets the date the topic was started.
    /// </summary>
    public DateTime Posted { get; set; }

    /// <summary>
    /// Gets or sets the id of the topic that the link opens (the moved topic for the link of a moved topic).
    /// </summary>
    public int LinkTopicID { get; set; }

    /// <summary>
    /// Gets or sets the id of the moved topic, if the topic is the link of a moved topic.
    /// </summary>
    public int? TopicMovedID { get; set; }

    /// <summary>
    /// Gets or sets the subject.
    /// </summary>
    public string Subject { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the status of the topic.
    /// </summary>
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the CSS styles of the subject.
    /// </summary>
    public string Styles { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who started the topic.
    /// </summary>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the name of the user who started the topic.
    /// </summary>
    public string Starter { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user who started the topic.
    /// </summary>
    public string StarterDisplay { get; set; }

    /// <summary>
    /// Gets or sets the style of the user who started the topic.
    /// </summary>
    public string StarterStyle { get; set; }

    /// <summary>
    /// Gets or sets the number of replies.
    /// </summary>
    public int Replies { get; set; }

    /// <summary>
    /// Gets or sets the number of views.
    /// </summary>
    public int Views { get; set; }

    /// <summary>
    /// Gets or sets the date of the last post.
    /// </summary>
    public DateTime? LastPosted { get; set; }

    /// <summary>
    /// Gets or sets the name of the author of the last post.
    /// </summary>
    public string LastUserName { get; set; }

    /// <summary>
    /// Gets or sets the display name of the author of the last post.
    /// </summary>
    public string LastUserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the id of the author of the last post.
    /// </summary>
    public int? LastUserID { get; set; }

    /// <summary>
    /// Gets or sets the date until the author of the last post is suspended.
    /// </summary>
    public DateTime? LastUserSuspended { get; set; }

    /// <summary>
    /// Gets or sets the style of the author of the last post.
    /// </summary>
    public string LastUserStyle { get; set; }

    /// <summary>
    /// Gets or sets the last message id.
    /// </summary>
    public int? LastMessageID { get; set; }

    /// <summary>
    /// Gets or sets the last message flags.
    /// </summary>
    public int? LastMessageFlags { get; set; }

    /// <summary>
    /// Gets or sets the time until which the link of a moved topic is kept.
    /// </summary>
    public DateTime? LinkDate { get; set; }

    /// <summary>
    /// Gets or sets the flags of the topic (see <see cref="YAF.Types.Flags.TopicFlags"/>).
    /// </summary>
    public int TopicFlags { get; set; }

    /// <summary>
    /// Gets or sets the priority of the topic (normal, sticky, announcement).
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Gets or sets the poll id.
    /// </summary>
    public int? PollID { get; set; }

    /// <summary>
    /// Gets or sets the flags of the forum (see <see cref="YAF.Types.Flags.ForumFlags"/>).
    /// </summary>
    public int ForumFlags { get; set; }

    /// <summary>
    /// Gets or sets the date until the user who started the topic is suspended.
    /// </summary>
    public DateTime? StarterSuspended { get; set; }

    /// <summary>
    /// Gets or sets the topic image.
    /// </summary>
    public string TopicImage { get; set; }

    /// <summary>
    /// Gets or sets the version of the product the topic applies to (null: any version).
    /// </summary>
    public string Version { get; set; }

    /// <summary>
    /// Gets or sets the id of the status of the topic (null: no status).
    /// </summary>
    public int? StatusID { get; set; }

    /// <summary>
    /// Gets or sets the versions of the product of the forum (the last one is the current version).
    /// </summary>
    public string ForumVersions { get; set; }

    /// <summary>
    /// Gets or sets the total number of topics of the list (for the paging).
    /// </summary>
    public int TotalRows { get; set; }

    /// <summary>
    /// Gets or sets the time the user last read the topic.
    /// </summary>
    public DateTime? LastTopicAccess { get; set; }

    /// <summary>
    /// Gets or sets the time the user last read the forum.
    /// </summary>
    public DateTime? LastForumAccess { get; set; }

    /// <summary>
    /// Gets or sets the number of deleted posts.
    /// </summary>
    public int NumPostsDeleted { get; set; }

    /// <summary>
    /// Gets or sets the number of posts.
    /// </summary>
    public int NumPosts { get; set; }

    /// <summary>
    /// Gets or sets the text of the last post.
    /// </summary>
    public string LastMessage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the topic is selected (e.g. in the moderate topics list).
    /// </summary>
    /// <value><c>true</c> if selected; otherwise, <c>false</c>.</value>
    [Ignore]
    public bool Selected { get; set; }
}