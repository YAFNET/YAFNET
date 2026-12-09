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
/// The PollVote repository extensions: the votes of the users in the polls.
/// </summary>
public static class PollVoteRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<PollVote> repository)
    {
        /// <summary>
        /// Gets the votes of a user in a poll.
        /// </summary>
        /// <param name="pollId">
        /// The poll Id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <returns>
        /// The votes of the user (empty if the user did not vote).
        /// </returns>
        public List<PollVote> VoteCheck(int pollId,
            int userId)
        {
            return repository.Get(p => p.UserID == userId && p.PollID == pollId);
        }

        /// <summary>
        /// Gets all votes of a poll with the users who voted.
        /// </summary>
        /// <param name="pollId">
        /// The poll id.
        /// </param>
        /// <returns>
        /// The votes with their users.
        /// </returns>
        public List<Tuple<PollVote, User>> Voters(int pollId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<PollVote>();

            expression.Join<User>((p, u) => u.ID == p.UserID).Where<PollVote>(p => p.PollID == pollId);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<PollVote, User>(expression));
        }

        /// <summary>
        /// Adds the vote of a user for a choice, unless the user already voted in the poll (or for this choice, when
        /// the poll allows multiple choices).
        /// </summary>
        /// <param name="choiceId">
        /// The choice id.
        /// </param>
        /// <param name="userId">
        /// The user id.
        /// </param>
        /// <param name="pollId">
        /// The poll id.
        /// </param>
        /// <param name="allowMultipleChoice">
        /// The poll allows one vote per choice instead of one vote per poll.
        /// </param>
        /// <returns>
        /// <c>true</c> if the vote was recorded, <c>false</c> if the user already voted.
        /// </returns>
        public bool Vote(int choiceId,
            int userId,
            int pollId,
            bool allowMultipleChoice = false)
        {
            // re-check immediately before inserting to narrow the double-vote race window
            if (repository.Exists(
                    p => p.UserID == userId && p.PollID == pollId && (!allowMultipleChoice || p.ChoiceID == choiceId)))
            {
                return false;
            }

            var entity = new PollVote { PollID = pollId, UserID = userId, ChoiceID = choiceId };

            repository.Insert(entity);

            return true;
        }
    }
}