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
/// A class which represents the Topic table.
/// </summary>
[Serializable]
public class Topic : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("TopicID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the forum of the topic (loaded with the reference).
    /// </summary>
    /// <value>The forum of the topic.</value>
    [Reference]
    public Forum Forum { get; set; }

    /// <summary>
    /// Gets or sets the forum id.
    /// </summary>
    [References(typeof(Forum))]
    [Required]
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who started the topic.
    /// </summary>
    [References(typeof(User))]
    [Required]
    [Index]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the user name of the user who started the topic.
    /// </summary>
    [StringLength(255)]
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the time the topic was started.
    /// </summary>
    [Required]
    public DateTime Posted { get; set; }

    /// <summary>
    /// Gets or sets the subject of the topic.
    /// </summary>
    [Required]
    [Alias("Topic")]
    [StringLength(100)]
    public string TopicName { get; set; }

    /// <summary>
    /// Gets or sets how often the topic was viewed.
    /// </summary>
    [Required]
    public int Views { get; set; }

    /// <summary>
    /// Gets or sets the priority (<c>0</c> normal, <c>1</c> sticky, <c>2</c> announcement).
    /// </summary>
    [Required]
    public short Priority { get; set; }

    /// <summary>
    /// Gets or sets the id of the poll of the topic.
    /// </summary>
    public int? PollID { get; set; }

    /// <summary>
    /// Gets or sets the id of the moved topic when this topic is only a link to it.
    /// </summary>
    [References(typeof(Topic))]
    public int? TopicMovedID { get; set; }

    /// <summary>
    /// Gets or sets the time of the last post.
    /// </summary>
    [Index]
    public DateTime? LastPosted { get; set; }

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
    /// Gets or sets the number of posts of the topic.
    /// </summary>
    [Required]
    public int NumPosts { get; set; }

    /// <summary>
    /// Gets or sets the options of the <see cref="Flags"/> column.
    /// </summary>
    [Ignore]
    public TopicFlags TopicFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the state of the topic as bit flags (see <see cref="YAF.Types.Flags.TopicFlags"/>).
    /// </summary>
    [Required]
    [Index]
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the id of the post marked as the answer (the topic is solved).
    /// </summary>
    public int? AnswerMessageId { get; set; }

    /// <summary>
    /// Gets or sets the flags of the last post (see <see cref="YAF.Types.Flags.MessageFlags"/>).
    /// </summary>
    public int? LastMessageFlags { get; set; }

    /// <summary>
    /// Gets or sets the topic image.
    /// </summary>
    [StringLength(255)]
    public string TopicImage { get; set; }

    /// <summary>
    /// Gets or sets the description of the topic.
    /// </summary>
    [StringLength(255)]
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the status name of old versions (1.9.6 - 2.x, not used, see <see cref="StatusID"/>).
    /// </summary>
    [StringLength(255)]
    public string Status { get; set; }

    /// <summary>
    /// Gets or sets the id of the status (see <see cref="TopicStatus"/>, null: no status).
    /// </summary>
    public int? StatusID { get; set; }

    /// <summary>
    /// Gets or sets the CSS styles of the subject.
    /// </summary>
    [StringLength(255)]
    public string Styles { get; set; }

    /// <summary>
    /// Gets or sets the time until which the link of a moved topic is kept.
    /// </summary>
    public DateTime? LinkDate { get; set; }

    /// <summary>
    /// Gets or sets the end of the priority (sticky or announcement): then the topic is a normal topic again
    /// (null: the priority stays).
    /// </summary>
    public DateTime? PriorityEnd { get; set; }

    /// <summary>
    /// Gets or sets the version of the product (one of the versions of the forum) the topic applies to (null: any
    /// version).
    /// </summary>
    [StringLength(50)]
    public string Version { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user who started the topic.
    /// </summary>
    [StringLength(255)]
    public string UserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the display name of the user who wrote the last post.
    /// </summary>
    [StringLength(255)]
    public string LastUserDisplayName { get; set; }
}