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

namespace YAF.Data.SqlServer;

/// <summary>
/// The names of the tables and views on SQL Server: they are in the schema of the forum (BoardConfiguration:DatabaseOwner,
/// e.g. <c>dbo</c>). The login of the forum can have another default schema, the tables would not be found there.
/// </summary>
public class SqlServerNamingStrategy : ForumNamingStrategy
{
    /// <summary>
    /// Gets the schema of the table or view.
    /// </summary>
    /// <param name="tableName">The name of the model.</param>
    /// <returns>The schema of the forum.</returns>
    public override string GetSchema(string tableName)
    {
        return Config.DatabaseOwner;
    }
}
