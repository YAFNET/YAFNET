/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

namespace YAF.Core.Data;

/// <summary>
/// The names of the tables and views of the forum: the object qualifier (e.g. <c>yaf_</c>) and the name of the model.
/// </summary>
public class ForumNamingStrategy : NamingStrategy
{
    /// <summary>
    /// Gets the name of the table or view in the database.
    /// </summary>
    /// <param name="name">The name of the model.</param>
    /// <returns>The name with the object qualifier.</returns>
    public override string GetTableName(string name)
    {
        return $"{Config.DatabaseObjectQualifier}{name}";
    }
}
