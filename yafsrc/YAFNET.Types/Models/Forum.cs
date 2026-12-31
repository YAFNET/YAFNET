/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Types.Models;

/// <summary>
/// A class which represents the Forum table: a forum of a category, or a sub forum of a forum.
/// </summary>
[Serializable]
[UniqueConstraint(nameof(CategoryID), nameof(Name))]
public class Forum : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("ForumID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the category of the forum (loaded with the reference).
    /// </summary>
    /// <value>The category of the forum.</value>
    [Reference]
    public Category Category { get; set; }

    /// <summary>
    /// Gets or sets the category id.
    /// </summary>
    [References(typeof(Category))]
    [Required]
    [Index]
    public int CategoryID { get; set; }

    /// <summary>
    /// Gets or sets the id of the parent forum of a sub forum, or <c>null</c> for a forum of the category.
    /// </summary>
    [References(typeof(Forum))]
    [Index]
    public int? ParentID { get; set; }

    /// <summary>
    /// Gets or sets the name of the forum.
    /// </summary>
    [Required]
    [StringLength(50)]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the forum.
    /// </summary>
    [StringLength(255)]
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the position of the forum in the category or parent forum.
    /// </summary>
    [Required]
    public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets the time of the last post in the forum.
    /// </summary>
    public DateTime? LastPosted { get; set; }

    /// <summary>
    /// Gets or sets the id of the topic of the last post.
    /// </summary>
    public int? LastTopicID { get; set; }

    /// <summary>
    /// Gets or sets the id of the last post.
    /// </summary>
    public int? LastMessageID { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who wrote the last post.
    /// </summary>
    [References(typeof(User))]
    public int? LastUserID { get; set; }

    /// <summary>
    /// Gets or sets the name of the user who wrote the last post.
    /// </summary>
    [StringLength(255)]
    public string LastUserName { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user who wrote the last post.
    /// </summary>
    [StringLength(255)]
    public string LastUserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the number of topics.
    /// </summary>
    [Required]
    public int NumTopics { get; set; }

    /// <summary>
    /// Gets or sets the number of posts.
    /// </summary>
    [Required]
    public int NumPosts { get; set; }

    /// <summary>
    /// Gets or sets the URL of a link forum (the forum only links to this URL).
    /// </summary>
    [StringLength(100)]
    public string RemoteURL { get; set; }

    /// <summary>
    /// Gets or sets the options of the forum as bit flags (see <see cref="YAF.Types.Flags.ForumFlags"/>).
    /// </summary>
    [Required]
    [Index]
    [Default(0)]
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the options of the <see cref="Flags"/> column.
    /// </summary>
    [Ignore]
    public ForumFlags ForumFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the theme of the forum (overrides the theme of the board, a theme the user has chosen wins).
    /// </summary>
    [StringLength(50)]
    public string ThemeURL { get; set; }

    /// <summary>
    /// Gets or sets the image of the forum.
    /// </summary>
    [StringLength(128)]
    public string ImageURL { get; set; }

    /// <summary>
    /// Gets or sets the CSS styles of the forum name.
    /// </summary>
    [StringLength(255)]
    public string Styles { get; set; }

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    public int? UserID { get; set; }

    /// <summary>
    /// Gets or sets the number of posts a user needs before the posts are no longer moderated (<c>null</c>: all posts are moderated).
    /// </summary>
    public int? ModeratedPostCount { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only new topics are moderated in a moderated forum (not the replies).
    /// </summary>
    [Default(typeof(bool), "0")]
    public bool IsModeratedNewTopicOnly { get; set; }

    /// <summary>
    /// Gets or sets the days without a new post after which a topic of the forum is locked (null: never; not
    /// sticky topics and announcements).
    /// </summary>
    public int? AutoLockDays { get; set; }

    /// <summary>
    /// Gets or sets the days after the last post after which a solved topic of the forum is locked (null: never).
    /// </summary>
    public int? AutoLockSolvedDays { get; set; }

    /// <summary>
    /// Gets or sets the versions of the product the forum is about, separated by commas, the oldest first: the last
    /// one is the current version (null: the topics of the forum have no version).
    /// </summary>
    [StringLength(255)]
    public string Versions { get; set; }

    /// <summary>
    /// Gets or sets the rules of the forum (BB code), shown above the topics and when a topic or reply is written
    /// (null: the forum has no rules).
    /// </summary>
    [MaxText]
    public string Rules { get; set; }
}