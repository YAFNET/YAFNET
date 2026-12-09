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

using ServiceStack.DataAnnotations;

namespace YAF.Types.Models;

using YAF.Types.Objects.Model;

/// <summary>
/// A class which represents the Message table: a post of a topic.
/// </summary>
[Serializable]
public class Message : IEntity, IHaveID
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Message"/> class.
    /// </summary>
    public Message()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="Message"/> class.
    /// </summary>
    /// <param name="row">
    /// The row of a paged post list to copy the values from.
    /// </param>
    public Message(PagedMessage row)
    {
        this.ID = row.MessageID;
        this.UserID = row.UserID;
        this.UserName = row.UserName;
        this.MessageText = row.Message;
        this.TopicID = row.TopicID;

        this.Posted = row.Posted;

        this.TopicName = row.Topic;

        this.Flags = row.Flags;

        this.Edited = row.Edited;
        this.EditReason = row.EditReason;
        this.EditedBy = row.EditedBy;

        try
        {
            this.Position = row.Position;
        }
        catch (Exception)
        {
            this.Position = 0;
        }

        try
        {
            this.IsModeratorChanged = row.IsModeratorChanged;
        }
        catch (Exception)
        {
            this.IsModeratorChanged = false;
        }

        try
        {
            this.DeleteReason = row.DeleteReason;
        }
        catch (Exception)
        {
            this.DeleteReason = string.Empty;
        }

        try
        {
            this.IP = row.IP;
        }
        catch (Exception)
        {
            this.IP = string.Empty;
        }

        try
        {
            this.ExternalMessageId = row.ExternalMessageId;
        }
        catch (Exception)
        {
            this.ExternalMessageId = string.Empty;
        }

        try
        {
            this.AnswerMessageId = row.AnswerMessageId;
        }
        catch (Exception)
        {
            this.AnswerMessageId = null;
        }

        try
        {
            this.Signature = row.Signature;
        }
        catch (Exception)
        {
            this.Signature = string.Empty;
        }
    }

    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("MessageID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the subject of the topic (not stored in this table).
    /// </summary>
    [Ignore]
    public string TopicName { get; set; }

    /// <summary>
    /// Gets or sets the topic of the post (loaded with the reference).
    /// </summary>
    /// <value>The topic of the post.</value>
    [Reference]
    public Topic Topic { get; set; }

    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>
    [References(typeof(Topic))]
    [Required]
    [Index]

    public int TopicID { get; set; }

    /// <summary>
    /// Gets or sets the id of the post this post replies to.
    /// </summary>
    public int? ReplyTo { get; set; }

    /// <summary>
    /// Gets or sets the position of the post in the topic (<c>0</c>: the first post).
    /// </summary>
    [Required]
    public int Position { get; set; }

    /// <summary>
    /// Gets or sets the indent of the post (always <c>0</c> for new posts).
    /// </summary>
    [Required]
    public int Indent { get; set; }

    /// <summary>
    /// Gets or sets the author of the post (loaded with the reference).
    /// </summary>
    /// <value>The author of the post.</value>
    [Reference]
    public User User { get; set; }

    /// <summary>
    /// Gets or sets the id of the author.
    /// </summary>
    [References(typeof(User))]
    [Required]
    [Index]

    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the name a guest entered (<c>null</c> for members).
    /// </summary>
    [StringLength(255)]
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the time the post was written.
    /// </summary>
    [Required]
    public DateTime Posted { get; set; }

    /// <summary>
    /// Gets or sets the text of the post.
    /// </summary>
    [Alias("Message")]
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string MessageText { get; set; }

    /// <summary>
    /// Gets or sets the IP address of the author.
    /// </summary>
    [Required]
    [StringLength(39)]
    public string IP { get; set; }

    /// <summary>
    /// Gets or sets the time of the last edit.
    /// </summary>
    public DateTime? Edited { get; set; }

    /// <summary>
    /// Gets or sets the state of the post as bit flags (see <see cref="YAF.Types.Flags.MessageFlags"/>).
    /// </summary>
    [Required]
    [Default(23)]
    [Index]
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the state of the <see cref="Flags"/> column.
    /// </summary>
    [Ignore]
    public MessageFlags MessageFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the reason of the last edit.
    /// </summary>
    [StringLength(100)]
    public string EditReason { get; set; }

    /// <summary>
    /// Gets or sets the signature of the author (not stored in this table).
    /// </summary>
    [Ignore]
    public string Signature { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the post was last changed by a moderator.
    /// </summary>
    [Required]
    [Default(typeof(bool), "0")]
    public bool? IsModeratorChanged { get; set; }

    /// <summary>
    /// Gets or sets the reason of the deletion.
    /// </summary>
    [StringLength(100)]
    public string DeleteReason { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who edited the post last.
    /// </summary>
    public int? EditedBy { get; set; }

    /// <summary>
    /// Gets or sets the external message id.
    /// </summary>
    [StringLength(255)]
    public string ExternalMessageId { get; set; }

    /// <summary>
    /// Gets or sets the display name of the author when the post was written (the entered name of a guest).
    /// </summary>
    [StringLength(255)]
    public string UserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the id of the answer of the topic (not stored in this table).
    /// </summary>
    [Ignore]
    public int? AnswerMessageId { get; set; }
}