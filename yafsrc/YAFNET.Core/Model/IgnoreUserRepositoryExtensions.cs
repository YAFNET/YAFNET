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

using System.Threading.Tasks;

namespace YAF.Core.Model;

using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
/// The IgnoreUser Repository Extensions
/// </summary>
public static class IgnoreUserRepositoryExtensions
{
    /// <param name="repository">The repository.</param>
    extension(IRepository<IgnoreUser> repository)
    {
        /// <summary>
        /// Removes a user from the ignore list of the user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="ignoreUserId">The id of the ignored user.</param>
        /// <returns><see langword="true"/> if the ignored user was removed from the list.</returns>
        public async Task<bool> DeleteAsync(int userId,
            int ignoreUserId)
        {
            var success = await repository.DbAccess.ExecuteAsync(
                              db => db.DeleteAsync<IgnoreUser>(
                                  x => x.UserID == userId && x.IgnoredUserID == ignoreUserId)) ==
                          1;

            repository.FireDeleted();

            return success;
        }

        /// <summary>
        /// Adds a user to the ignore list of the user, if the user is not on the list yet.
        /// </summary>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="ignoredUserId">
        /// The ignored user id.
        /// </param>
        /// <returns>
        /// A <see cref="Task"/> representing the asynchronous operation.
        /// </returns>
        public async Task AddIgnoredUserAsync(int userId,
            int ignoredUserId)
        {
            var ignoreUser = await repository.GetSingleAsync(i => i.UserID == userId && i.IgnoredUserID == ignoredUserId);

            if (ignoreUser == null)
            {
                await repository.InsertAsync(new IgnoreUser { UserID = userId, IgnoredUserID = ignoredUserId });
            }
        }

        /// <summary>
        /// Gets the users the user ignores.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <returns>
        /// The ignored users.
        /// </returns>
        public Task<List<User>> IgnoredUsersAsync(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<IgnoreUser>();

            expression.Join<User>((i, u) => u.ID == i.IgnoredUserID).Where<IgnoreUser>(u => u.UserID == userId);

            return repository.DbAccess.ExecuteAsync(db => db.SelectAsync<User>(expression));
        }
    }
}