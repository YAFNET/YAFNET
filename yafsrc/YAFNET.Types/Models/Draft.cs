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

/// <summary>
/// A class which represents the Draft table: the saved text of a new topic or a reply that a user has not posted yet.
/// A draft of a new topic has the forum (and no topic), a draft of a reply has the topic (and no forum).
/// </summary>
[Serializable]
public class Draft : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("DraftID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    [References(typeof(User))]
    [Required]
    [Index]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the forum id (the draft of a new topic).
    /// </summary>
    [References(typeof(Forum))]
    public int? ForumID { get; set; }

    /// <summary>
    /// Gets or sets the topic id (the draft of a reply).
    /// </summary>
    [References(typeof(Topic))]
    public int? TopicID { get; set; }

    /// <summary>
    /// Gets or sets the subject (of a new topic).
    /// </summary>
    [StringLength(100)]
    public string Subject { get; set; }

    /// <summary>
    /// Gets or sets the description (of a new topic).
    /// </summary>
    [StringLength(255)]
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the message text.
    /// </summary>
    [Alias("Message")]
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string MessageText { get; set; }

    /// <summary>
    /// Gets or sets the date the draft was saved last.
    /// </summary>
    [Required]
    public DateTime Updated { get; set; }
}
