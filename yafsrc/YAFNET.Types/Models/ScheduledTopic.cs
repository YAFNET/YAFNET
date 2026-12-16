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
/// A class which represents the ScheduledTopic table: a new topic that is published at a later time (by the
/// scheduled topics task, in the name of its user).
/// </summary>
[Serializable]
public class ScheduledTopic : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("ScheduledTopicID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the user who writes the topic.
    /// </summary>
    [References(typeof(User))]
    [Required]
    [Index]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the forum of the topic.
    /// </summary>
    [References(typeof(Forum))]
    [Required]
    public int ForumID { get; set; }

    /// <summary>
    /// Gets or sets the subject.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Subject { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    [StringLength(255)]
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the styles of the title.
    /// </summary>
    [StringLength(255)]
    public string Styles { get; set; }

    /// <summary>
    /// Gets or sets the text of the first post.
    /// </summary>
    [Alias("Message")]
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string MessageText { get; set; }

    /// <summary>
    /// Gets or sets the priority (0 normal, 1 sticky, 2 announcement).
    /// </summary>
    [Required]
    [Default(0)]
    public short Priority { get; set; }

    /// <summary>
    /// Gets or sets the end of the priority (null: it stays).
    /// </summary>
    public DateTime? PriorityEnd { get; set; }

    /// <summary>
    /// Gets or sets the tags (comma separated).
    /// </summary>
    [StringLength(255)]
    public string Tags { get; set; }

    /// <summary>
    /// Gets or sets the version of the product the topic applies to (null: any version).
    /// </summary>
    [StringLength(50)]
    public string Version { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the topic is persistent (not removed by the automatic cleanup).
    /// </summary>
    [Required]
    [Default(0)]
    public bool Persistent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user watches the topic.
    /// </summary>
    [Required]
    [Default(0)]
    public bool Watch { get; set; }

    /// <summary>
    /// Gets or sets the IP address the topic was scheduled from (the post gets it).
    /// </summary>
    [StringLength(39)]
    public string IP { get; set; }

    /// <summary>
    /// Gets or sets the time the topic is published (UTC).
    /// </summary>
    [Required]
    [Index]
    public DateTime PublishAt { get; set; }

    /// <summary>
    /// Gets or sets the time the topic was scheduled.
    /// </summary>
    [Required]
    public DateTime Created { get; set; }
}
