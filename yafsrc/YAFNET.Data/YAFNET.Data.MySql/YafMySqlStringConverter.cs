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

namespace YAF.Data.MySql;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite.MySql.Converters;

/// <summary>
/// The string columns of MySQL get the character set utf8mb4: NVARCHAR is always utf8mb3 in MySQL and MariaDB, a
/// text with an emoji or another character outside of the Basic Multilingual Plane could not be saved
/// ("Incorrect string value"). The collation is the one of the topics (utf8mb4_unicode_ci).
/// </summary>
public class YafMySqlStringConverter : MySqlStringConverter
{
    /// <summary>
    /// The character set and the collation of the string columns.
    /// </summary>
    public const string CharacterSet = "CHARACTER SET utf8mb4 COLLATE utf8mb4_unicode_ci";

    /// <summary>
    /// Gets the column definition of a string with the given length.
    /// </summary>
    /// <param name="stringLength">The length of the string.</param>
    /// <returns>The column definition.</returns>
    public override string GetColumnDefinition(int? stringLength)
    {
        return stringLength.GetValueOrDefault() == StringLengthAttribute.MaxText
                   ? $"{this.MaxColumnDefinition} {CharacterSet}"
                   : $"VARCHAR({stringLength.GetValueOrDefault(this.StringLength)}) {CharacterSet}";
    }
}
