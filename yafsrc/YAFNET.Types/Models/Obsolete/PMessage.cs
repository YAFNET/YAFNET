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
/// A class which represents the former PMessage table (the private messages before <see cref="PrivateMessage"/>). Only used to migrate and delete the old messages.
/// </summary>
[Serializable]
public class PMessage : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [Alias("PMessageID")]
    [AutoIncrement]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the id of the sender.
    /// </summary>
    [References(typeof(User))]
    [Required]
    public int FromUserID { get; set; }

    /// <summary>
    /// Gets or sets the time the message was sent.
    /// </summary>
    [Required]
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets or sets the subject of the message.
    /// </summary>
    [Required]
    [StringLength(100)]
    public string Subject { get; set; }

    /// <summary>
    /// Gets or sets the text of the message.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string Body { get; set; }

    /// <summary>
    /// Gets or sets the flags.
    /// </summary>
    [Required]
    [Default(23)]
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the id of the message this message replies to.
    /// </summary>
    [Default(null)]
    public int? ReplyTo { get; set; }
}