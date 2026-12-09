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
///     A class which represents the Active table: the sessions of the users and guests that are online.
/// </summary>
[Serializable]
[CompositePrimaryKey(nameof(SessionID), nameof(BoardID))]
public class Active : IEntity, IHaveBoardID
{
    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the name of the browser.
    /// </summary>
    [StringLength(50)]
    public string Browser { get; set; }

    /// <summary>
    /// Gets or sets the kind of the session as bit flags (see <see cref="YAF.Types.Flags.ActiveFlags"/>).
    /// </summary>
    public int? Flags { get; set; }

    /// <summary>
    /// Gets or sets the kind of the session of the <see cref="Flags"/> column.
    /// </summary>
    [Ignore]
    public ActiveFlags ActiveFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the id of the forum the user is in.
    /// </summary>
    [References(typeof(Forum))]
    public int? ForumID { get; set; }

    /// <summary>
    /// Gets or sets the name of the forum page the user is on.
    /// </summary>
    [StringLength(1024)]
    public string ForumPage { get; set; }

    /// <summary>
    /// Gets or sets the IP address.
    /// </summary>
    [Required]
    [StringLength(39)]
    public string IP { get; set; }

    /// <summary>
    /// Gets or sets the time of the last request.
    /// </summary>
    [Required]
    public DateTime LastActive { get; set; }

    /// <summary>
    /// Gets or sets the referrer of the request.
    /// </summary>
    /// <value>The referrer.</value>
    [StringLength(500)]
    public string Referer { get; set; }

    /// <summary>
    /// Gets or sets the portion of the request path that identifies
    /// the requested resource.
    /// </summary>
    /// <value>The path.</value>
    [StringLength(500)]
    public string Path { get; set; }

    /// <summary>
    /// Gets or sets the country of the IP address.
    /// </summary>
    /// <value>The country.</value>
    [StringLength(100)]
    public string Country { get; set; }

    /// <summary>
    /// Gets or sets the time the session started.
    /// </summary>
    [Required]
    public DateTime Login { get; set; }

    /// <summary>
    /// Gets or sets the name of the operating system.
    /// </summary>
    [StringLength(50)]
    public string Platform { get; set; }

    /// <summary>
    /// Gets or sets the user agent.
    /// </summary>
    /// <value>The user agent.</value>
    [StringLength(300)]
    public string UserAgent { get; set; }

    /// <summary>
    /// Gets or sets the id of the session.
    /// </summary>
    [Required]
    [StringLength(50)]
    public string SessionID { get; set; }

    /// <summary>
    /// Gets or sets the id of the topic the user is in.
    /// </summary>
    [References(typeof(Topic))]
    public int? TopicID { get; set; }

    /// <summary>
    /// Gets or sets the id of the user (the guest user for guests).
    /// </summary>
    [References(typeof(User))]
    [Required]
    public int UserID { get; set; }
}