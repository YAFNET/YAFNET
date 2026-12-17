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
/// A class which represents the Attachment table: a file a user has uploaded.
/// </summary>
[Serializable]
public class Attachment : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("AttachmentID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the id of the post, or <c>0</c> while the attachment belongs to no post.
    /// </summary>
    [Index]
    public int MessageID { get; set; }

    /// <summary>
    /// Gets or sets the name of the file.
    /// </summary>
    [Required]
    [StringLength(255)]
    public string FileName { get; set; }

    /// <summary>
    /// Gets or sets the file size in bytes.
    /// </summary>
    [Required]
    public int Bytes { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who uploaded the file.
    /// </summary>
    [References(typeof(User))]
    [Index]
    [Required]
    [Default(0)]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the MIME content type of the file.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string ContentType { get; set; }

    /// <summary>
    /// Gets or sets how often the file was downloaded.
    /// </summary>
    [Required]
    public int Downloads { get; set; }

    /// <summary>
    /// Gets or sets the content of the file, or <c>null</c> when the file is stored in the file system.
    /// </summary>
    public byte[] FileData { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the attachment is
    /// selected for editing.
    /// </summary>
    [Ignore]
    public bool Selected { get; set; }
}