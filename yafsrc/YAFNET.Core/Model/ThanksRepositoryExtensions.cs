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

namespace YAF.Core.Model;

using System;
using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
///     The Thanks repository extensions: the thanks (reactions) of users to posts.
/// </summary>
public static class ThanksRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Thanks> repository)
    {
        /// <summary>
        /// Gets the number of thanks the user has given.
        /// </summary>
        /// <param name="thanksFromUserId">
        /// The id of the user who gave the thanks.
        /// </param>
        /// <returns>
        /// The number of thanks given by the user.
        /// </returns>
        public long ThanksFromUser(int thanksFromUserId)
        {
            return repository.Count(thanks => thanks.ThanksFromUserID == thanksFromUserId);
        }

        /// <summary>
        /// Gets the number of posts of the user that were thanked and the number of thanks the user has received.
        /// </summary>
        /// <param name="thanksToUserId">
        /// The id of the user who received the thanks.
        /// </param>
        /// <returns>
        /// The number of thanked posts and the number of thanks received (as text).
        /// </returns>
        public (int Posts, string ThanksReceived) ThanksToUser(int thanksToUserId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Thanks>();

            expression.Where<Thanks>(t => t.ThanksToUserID == thanksToUserId).Select(
                u => new { ThankesPosts = Sql.CountDistinct(u.MessageID), ThankesReceived = Sql.Count("*") });

            return repository.DbAccess
                .Execute(db => db.Connection.Single<(int Posts, string ThanksReceived)>(expression));
        }

        /// <summary>
        /// Adds a thanks (reaction) of a user to a post.
        /// </summary>
        /// <param name="fromUserId">
        /// The id of the user who thanks.
        /// </param>
        /// <param name="toUserId">
        /// The id of the author of the post.
        /// </param>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        /// <param name="reaction">
        /// The reaction (default <see cref="ReactionType.Love"/>).
        /// </param>
        public void AddMessageThanks(int fromUserId,
            int toUserId,
            int messageId,
            ReactionType reaction = ReactionType.Love)
        {
            repository.Insert(
                new Thanks
                {
                    ThanksFromUserID = fromUserId,
                    ThanksToUserID = toUserId,
                    MessageID = messageId,
                    ThanksDate = DateTime.UtcNow,
                    Reaction = (int)reaction
                });
        }

        /// <summary>
        /// Changes the reaction of the user to the message.
        /// </summary>
        /// <param name="fromUserId">
        /// The id of the user who thanked the post.
        /// </param>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        /// <param name="reaction">
        /// The new reaction.
        /// </param>
        public void UpdateMessageReaction(int fromUserId,
            int messageId,
            ReactionType reaction)
        {
            repository.UpdateOnly(
                () => new Thanks { Reaction = (int)reaction },
                t => t.ThanksFromUserID == fromUserId && t.MessageID == messageId);
        }

        /// <summary>
        /// Gets the thanks of the posts with the users who gave them.
        /// </summary>
        /// <param name="messageIds">
        /// The message ids.
        /// </param>
        /// <returns>
        /// The thanks of each post (posts without thanks are left out), each with the user who gave it.
        /// </returns>
        public ILookup<int, Tuple<Thanks, User>> MessagesGetThanksList(List<int> messageIds)
        {
            if (messageIds.Count == 0)
            {
                return Enumerable.Empty<Tuple<Thanks, User>>().ToLookup(t => t.Item1.MessageID);
            }

            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Thanks>();

            expression.Join<User>((a, b) => a.ThanksFromUserID == b.ID)
                .Where<Thanks>(b => Sql.In(b.MessageID, messageIds));

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Thanks, User>(expression))
                .ToLookup(t => t.Item1.MessageID);
        }

        /// <summary>
        /// Gets the thanks of a post with the users who gave them.
        /// </summary>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        /// <returns>
        /// The thanks of the post, each with the user who gave it.
        /// </returns>
        public List<Tuple<Thanks, User>> MessageGetThanksList(int messageId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Thanks>();

            expression.Join<User>((a, b) => a.ThanksFromUserID == b.ID).Where<Thanks>(b => b.MessageID == messageId);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Thanks, User>(expression));
        }

        /// <summary>
        /// Removes the thanks of the user from the post.
        /// </summary>
        /// <param name="fromUserId">
        /// The id of the user who thanked the post.
        /// </param>
        /// <param name="messageId">
        /// The message id.
        /// </param>
        public void RemoveMessageThanks(int fromUserId,
            int messageId)
        {
            repository.Delete(t => t.ThanksFromUserID == fromUserId && t.MessageID == messageId);
        }

        /// <summary>
        /// Gets a value indicating whether the user has thanked the post.
        /// </summary>
        /// <param name="messageId">
        /// The message Id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// <c>true</c> if the user has thanked the post.
        /// </returns>
        public bool ThankedMessage(int messageId,
            int userId)
        {
            var thankCount = repository.Count(t => t.MessageID == messageId && t.ThanksFromUserID == userId);

            return thankCount > 0;
        }
    }
}