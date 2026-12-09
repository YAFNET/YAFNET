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

using System;

using YAF.Types.Models;

/// <summary>
///     The Rank repository extensions.
/// </summary>
public static class RankRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Rank> repository)
    {
        /// <summary>
        /// Updates a rank or adds a new rank. A ladder rank without minimum posts gets 0, a rank that is no ladder
        /// rank gets none; a start rank removes the start flag from the other ranks of the board, and a changed
        /// style updates the styles of the users.
        /// </summary>
        /// <param name="rankId">
        /// The rank Id, or <c>null</c> to add a new rank.
        /// </param>
        /// <param name="boardId">
        /// The board Id.
        /// </param>
        /// <param name="name">
        /// The name.
        /// </param>
        /// <param name="flags">
        /// The flags.
        /// </param>
        /// <param name="minPosts">
        /// The minimum number of posts of a ladder rank.
        /// </param>
        /// <param name="style">
        /// The style.
        /// </param>
        /// <param name="sortOrder">
        /// The sort order.
        /// </param>
        /// <param name="description">
        /// The description.
        /// </param>
        /// <param name="signatureChars">
        /// Defines number of allowed characters in user signature.
        /// </param>
        /// <param name="signatureBBCodes">
        /// Defines comma separated BBCodes allowed for a rank, i.e in a user signature
        /// </param>
        /// <param name="userAlbums">
        /// Defines allowed number of albums.
        /// </param>
        /// <param name="userAlbumImages">
        /// Defines number of images allowed for an album.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task SaveAsync(int? rankId,
            int boardId,
            string name,
            RankFlags flags,
            int? minPosts,
            string style,
            short sortOrder,
            string description,
            int signatureChars,
            string signatureBBCodes,
            int userAlbums,
            int userAlbumImages)
        {
            minPosts = flags.IsLadder switch
            {
                false => null,
                true when !minPosts.HasValue => 0,
                _ => minPosts
            };

            // a removed style has to be removed from the users too
            var oldStyle = rankId.HasValue ? (await repository.GetByIdAsync(rankId.Value))?.Style : null;

            if (rankId.HasValue)
            {
                await repository.UpdateOnlyAsync(
                    () => new Rank
                    {
                        Name = name,
                        Flags = flags.BitValue,
                        MinPosts = minPosts,
                        Style = style,
                        SortOrder = sortOrder,
                        Description = description,
                        UsrSigChars = signatureChars,
                        UsrSigBBCodes = signatureBBCodes,
                        UsrAlbums = userAlbums,
                        UsrAlbumImages = userAlbumImages
                    },
                    g => g.ID == rankId.Value && g.BoardID == boardId);
            }
            else
            {
                rankId = await repository.InsertAsync(
                    new Rank
                    {
                        Name = name,
                        BoardID = boardId,
                        Flags = flags.BitValue,
                        MinPosts = minPosts,
                        Style = style,
                        SortOrder = sortOrder,
                        Description = description,
                        UsrSigChars = signatureChars,
                        UsrSigBBCodes = signatureBBCodes,
                        UsrAlbums = userAlbums,
                        UsrAlbumImages = userAlbumImages
                    });
            }

            // the new users get one start rank, the other ranks of the board lose the flag
            if (flags.IsStart)
            {
                var startRanks = await repository.GetAsync(
                    r => r.BoardID == boardId && (r.Flags & 1) == 1 && r.ID != rankId.Value);

                foreach (var startRank in startRanks)
                {
                    var startRankFlags = startRank.Flags & ~1;

                    await repository.UpdateOnlyAsync(() => new Rank { Flags = startRankFlags }, r => r.ID == startRank.ID);
                }
            }

            if (style.IsSet() || oldStyle.IsSet())
            {
                await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateUserStylesEvent(boardId));
            }
        }

        /// <summary>
        /// Gets a user with the rank of the user.
        /// </summary>
        /// <param name="userId">
        /// The user Id.
        /// </param>
        /// <returns>
        /// The user and the rank, or <c>null</c> if the user does not exist.
        /// </returns>
        public async Task<Tuple<User, Rank>> GetUserAndRankAsync(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<User>();

            expression.Join<Rank>((u, r) => r.ID == u.RankID).Where<User>(u => u.ID == userId);

            var results = await repository.DbAccess.ExecuteAsync(db => db.SelectMultiAsync<User, Rank>(expression));

            return results.FirstOrDefault();
        }

        /// <summary>
        /// Gets the style of the rank of a user.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <returns>The style, or <c>null</c> if the rank has no style.</returns>
        public async Task<string> GetRankStyleForUserAsync(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Rank>();

            expression.Join<User>((rank, user) => rank.ID == user.RankID)
                .Where<Rank, User>((rank, user) => rank.Style != null && user.ID == userId);

            var results = await repository.DbAccess.ExecuteAsync(db => db.SingleAsync(expression));

            return results?.Style;
        }
    }
}