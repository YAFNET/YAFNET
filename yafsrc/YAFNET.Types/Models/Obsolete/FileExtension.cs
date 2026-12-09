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
/// A class which represents the former Extension table (the allowed file extensions). Only used by the migrations.
/// </summary>
[Serializable]
[Alias("Extension")]
public class FileExtension : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    /// <value>The identifier.</value>
    [AutoIncrement]
    [Alias("ExtensionID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the board identifier.
    /// </summary>
    /// <value>The board identifier.</value>
    [References(typeof(Board))]
    [Required]
    [Default(1)]
    public int BoardId { get; set; }

    /// <summary>
    /// Gets or sets the file extension.
    /// </summary>
    /// <value>The file extension.</value>
    [Required]
    [StringLength(10)]
    public string Extension { get; set; }
}