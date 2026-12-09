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
///     A class which represents the Registry table: the settings of the forum as name/value pairs.
/// </summary>
[Serializable]
public class Registry : IEntity, IHaveID
{
    /// <summary>
    ///     Gets or sets the Registry ID.
    /// </summary>
    [AutoIncrement]
    [Alias("RegistryID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the name of the setting.
    /// </summary>
    [Required]
    [Index]
    [StringLength(100)]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the value of the setting.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string Value { get; set; }

    /// <summary>
    /// Gets or sets the board id of a board setting, or <c>null</c> for a setting of all boards.
    /// </summary>
    [References(typeof(Board))]
    [Index]
    public int? BoardID { get; set; }
}