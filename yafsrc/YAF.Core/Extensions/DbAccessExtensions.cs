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
namespace YAF.Core.Extensions;

using System;
using System.Data.Common;

/// <summary>
/// The db access extensions.
/// </summary>
public static class DbAccessV2Extensions
{
    /// <summary>
    /// The replace command text.
    /// </summary>
    /// <param name="db">
    /// The db command.
    /// </param>
    public static DbCommand ReplaceCommandText(this DbCommand db)
    {
        var commandText = db.CommandText;

        commandText = commandText.Replace("{databaseOwner}", Config.DatabaseOwner);
        commandText = commandText.Replace("{objectQualifier}", Config.DatabaseObjectQualifier);

        db.CommandText = commandText;

        return db;
    }

    /// <summary>
    /// Test the DB Connection.
    /// </summary>
    /// <param name="dbAccess">
    /// The db Access.
    /// </param>
    /// <param name="exceptionMessage">
    /// outbound ExceptionMessage
    /// </param>
    /// <returns>
    /// true if successfully connected
    /// </returns>
    public static bool TestConnection(this IDbAccess dbAccess, out string exceptionMessage)
    {
        exceptionMessage = string.Empty;
        var success = false;

        try
        {
            using (dbAccess.CreateConnectionOpen())
            {
                // we're connected!
            }

            // success
            success = true;
        }
        catch (Exception x) when (x is DbException or ArgumentException or InvalidOperationException)
        {
            // unable to connect, or a wrong or missing connection string...
            exceptionMessage = x.Message;
        }

        return success;
    }
}