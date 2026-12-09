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

namespace YAF.Types.Interfaces.Data;

using System.Threading.Tasks;

using YAF.Types.Objects;

/// <summary>
/// Creates the native backup of a database type (registered named with the provider name of the <see cref="IDbAccess"/>).
/// </summary>
public interface IDbBackupProvider
{
    /// <summary>
    /// Gets the file extension of the backup file in the zip (e.g. ".bak").
    /// </summary>
    string FileExtension { get; }

    /// <summary>
    /// Checks if a backup can be made with the current database, configuration and environment.
    /// </summary>
    /// <param name="dbAccess">The database access.</param>
    /// <param name="backupFolder">The backup folder of the application (full path, exists and is writable).</param>
    /// <returns>The result of the check: whether a backup is possible, and why not.</returns>
    Task<DbBackupSupport> CheckSupportAsync(IDbAccess dbAccess, string backupFolder);

    /// <summary>
    /// Creates the backup file.
    /// </summary>
    /// <param name="dbAccess">The database access.</param>
    /// <param name="filePath">The full path of the backup file (in the backup folder of the application).</param>
    /// <returns>A task that completes when the backup file is written.</returns>
    Task CreateBackupAsync(IDbAccess dbAccess, string filePath);
}
