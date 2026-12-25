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

namespace YAF.Core.Model;

using System;
using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
///     The Registry repository extensions.
/// </summary>
public static class RegistryRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Registry> repository)
    {
        /// <summary>
        /// Saves the number of active users (distinct IP addresses) of the board and the time as the new maximum,
        /// when it is higher than the saved maximum.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <param name="maxUsers">
        /// The saved maximum.
        /// </param>
        public void UpdateMaxStats(int boardId, int maxUsers)
        {
            var count = repository.DbAccess.Execute(
                db =>
                {
                    var expression = repository.DbAccess.From<Active>();

                    expression.Where(x => x.BoardID == boardId);

                    return db.Scalar<int>(expression.Select(x => Sql.CountDistinct(x.IP)));
                });

            if (count <= maxUsers)
            {
                return;
            }

            repository.Save("maxusers", count, boardId);
            repository.Save("maxuserswhen", DateTime.UtcNow.ToString("u"), boardId);
        }

        /// <summary>
        /// Increments the number of denied registrations of the current board and saves it.
        /// </summary>
        /// <param name="boardSettings">The settings of the board.</param>
        public void IncrementDeniedRegistrations(BoardSettings boardSettings)
        {
            boardSettings.DeniedRegistrations++;

            repository.Save(
                nameof(BoardSettings.DeniedRegistrations),
                boardSettings.DeniedRegistrations,
                repository.BoardID);
        }

        /// <summary>
        /// Increments the number of banned users of the current board and saves it.
        /// </summary>
        /// <param name="boardSettings">The settings of the board.</param>
        public void IncrementBannedUsers(BoardSettings boardSettings)
        {
            boardSettings.BannedUsers++;

            repository.Save(
                "BannedUsers",
                boardSettings.BannedUsers,
                repository.BoardID);
        }

        /// <summary>
        /// Increments the number of reported spammers of the current board and saves it.
        /// </summary>
        /// <param name="boardSettings">The settings of the board.</param>
        public void IncrementReportedSpammers(BoardSettings boardSettings)
        {
            boardSettings.ReportedSpammers++;

            repository.Save(
                "ReportedSpammers",
                boardSettings.ReportedSpammers,
                repository.BoardID);
        }

        /// <summary>
        /// Gets the settings of a board, or the settings that belong to no board.
        /// </summary>
        /// <param name="boardId">
        /// The board id, or <c>null</c> for the settings that belong to no board.
        /// </param>
        /// <returns>
        /// The settings.
        /// </returns>
        public List<Registry> List(int? boardId = null)
        {
            return repository.Get(r => r.BoardID == boardId);
        }

        /// <summary>
        /// Adds or updates a setting (the name is saved in lower case, <c>null</c> is saved as an empty string).
        /// </summary>
        /// <param name="settingName">Name of the setting.</param>
        /// <param name="settingValue">The setting value.</param>
        /// <param name="boardId">The board identifier, or <c>null</c> for a setting that belongs to no board.</param>
        public void Save(string settingName,
            object settingValue,
            int? boardId = null)
        {
            settingValue ??= string.Empty;

            if (boardId.HasValue)
            {
                repository.Upsert(
                    new Registry {
                        BoardID = boardId.Value, Name = settingName.ToLower(), Value = settingValue.ToString()
                    },
                    r => r.Name.ToLower() == settingName.ToLower() && r.BoardID == boardId.Value);
            }
            else
            {
                repository.Upsert(
                    new Registry
                    {
                        BoardID = null, Name = settingName.ToLower(), Value = settingValue.ToString()
                    },
                    r => r.Name.ToLower() == settingName.ToLower() && r.BoardID == null);
            }
        }

        /// <summary>
        /// Gets the version of the database (not cached).
        /// </summary>
        /// <returns>
        /// The version, or -1 if there is no version or the registry table can't be read.
        /// </returns>
        public int GetDbVersion()
        {
            int version;

            try
            {
                var registry = repository.GetSingle(r => r.Name == "version");

                if (registry == null)
                {
                    version = -1;
                }
                else
                {
                    version = registry.Value.ToType<int>();
                }
            }
            catch (Exception)
            {
                version = -1;
            }

            return version;
        }

        /// <summary>
        /// Compares the version of the database with the version of the application.
        /// </summary>
        /// <param name="dataCache">
        /// The data cache.
        /// </param>
        /// <param name="appVersion">
        ///     The app version.
        /// </param>
        /// <returns>
        /// <see cref="DbVersionType.Upgrade"/> for an older database, <see cref="DbVersionType.Newer"/> for a newer
        /// database, <see cref="DbVersionType.NewInstall"/> if the version can't be read and
        /// <see cref="DbVersionType.Current"/> otherwise.
        /// </returns>
        public DbVersionType ValidateVersion(IDataCache dataCache, int appVersion)
        {
            try
            {
                var registryVersion = repository.GetCurrentVersion(dataCache);

                if (registryVersion < appVersion)
                {
                    // needs upgrading...
                    return DbVersionType.Upgrade;
                }

                if (registryVersion > appVersion)
                {
                    // a database of a newer version: its tables don't fit this version
                    return DbVersionType.Newer;
                }
            }
            catch (Exception)
            {
                // needs to be setup...
                return DbVersionType.NewInstall;
            }

            return DbVersionType.Current;
        }

        /// <summary>
        /// Gets the version of the database (cached).
        /// </summary>
        /// <param name="dataCache">The data cache.</param>
        /// <returns>The version; throws if there is no version.</returns>
        public int GetCurrentVersion(IDataCache dataCache)
        {
            return dataCache.GetOrSet(
                Constants.Cache.Version,
                () => repository.GetSingle(r => r.Name == "version").Value.ToType<int>());
        }

        /// <summary>
        /// Deletes settings that are no longer used.
        /// </summary>
        public void DeleteLegacy()
        {
            repository.Delete(x => x.Name == "smtpserver");
            repository.Delete(x => x.Name == "avatarremote");
            repository.Delete(x => x.Name == "enablethanksmod");
            repository.Delete(x => x.Name == "topicsperpage");
            repository.Delete(x => x.Name == "memberlistpagesize");
            repository.Delete(x => x.Name == "mytopicslistpagesize");
            repository.Delete(x => x.Name == "enabletopicdescription");
            repository.Delete(x => x.Name == "maxwordlength");
        }
    }
}