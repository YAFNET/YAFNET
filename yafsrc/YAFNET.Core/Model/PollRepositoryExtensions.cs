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
///     The Poll repository extensions: create, change and remove the polls of topics.
/// </summary>
public static class PollRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Poll> repository)
    {
        /// <summary>
        /// Gets the poll with all its choices.
        /// </summary>
        /// <param name="pollId">
        /// The poll id.
        /// </param>
        /// <returns>
        /// The poll and one of its choices per item (empty when the poll has no choices).
        /// </returns>
        public List<Tuple<Poll, Choice>> GetPollAndChoices(int pollId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Poll>();

            expression.Join<Choice>((p, c) => c.PollID == p.ID).Where<Poll>(p => p.ID == pollId);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<Poll, Choice>(expression));
        }

        /// <summary>
        /// Removes the poll with its votes and choices, and removes it from the topics.
        /// </summary>
        /// <param name="pollId">
        /// The poll Id.
        /// </param>
        public void Remove(int pollId)
        {
            // delete vote records first
            BoardContext.Current.GetRepository<PollVote>().Delete(p => p.PollID == pollId);

            // delete choices
            BoardContext.Current.GetRepository<Choice>().Delete(p => p.PollID == pollId);

            // update topics
            BoardContext.Current.GetRepository<Topic>().UpdateOnly(
                () => new Topic
                {
                    PollID = null
                },
                t => t.PollID == pollId);

            repository.DeleteById(pollId);
        }

        /// <summary>
        /// Updates an existing poll.
        /// </summary>
        /// <param name="pollId">
        /// The poll id.
        /// </param>
        /// <param name="question">
        /// The question.
        /// </param>
        /// <param name="closes">
        /// The date when the poll closes, <c>null</c> for a poll without end.
        /// </param>
        /// <param name="isClosedBounded">
        /// If set to <c>true</c> the results are shown only after the poll has closed.
        /// </param>
        /// <param name="allowMultipleChoices">
        /// If set to <c>true</c> the voters can choose more than one choice.
        /// </param>
        /// <param name="showVoters">
        /// If set to <c>true</c> the names of the voters are shown with the results.
        /// </param>
        /// <param name="questionPath">
        /// The address of the image of the question.
        /// </param>
        public void Update(int pollId,
            string question,
            DateTime? closes,
            bool isClosedBounded,
            bool allowMultipleChoices,
            bool showVoters,
            string questionPath)
        {
            var flags = new PollFlags
            {
                IsClosedBound = isClosedBounded,
                AllowMultipleChoice = allowMultipleChoices,
                ShowVoters = showVoters,
                AllowSkipVote = false
            };

            repository.UpdateOnly(
                () => new Poll
                {
                    Question = question,
                    Closes = closes,
                    ObjectPath = questionPath,
                    Flags = flags.BitValue
                },
                p => p.ID == pollId);
        }

        /// <summary>
        /// Creates a new poll.
        /// </summary>
        /// <param name="userId">
        /// The id of the user who creates the poll.
        /// </param>
        /// <param name="question">
        /// The question.
        /// </param>
        /// <param name="closes">
        /// The date when the poll closes, <c>null</c> for a poll without end.
        /// </param>
        /// <param name="isClosedBounded">
        /// If set to <c>true</c> the results are shown only after the poll has closed.
        /// </param>
        /// <param name="allowMultipleChoices">
        /// If set to <c>true</c> the voters can choose more than one choice.
        /// </param>
        /// <param name="showVoters">
        /// If set to <c>true</c> the names of the voters are shown with the results.
        /// </param>
        /// <param name="questionPath">
        /// The address of the image of the question.
        /// </param>
        /// <returns>
        /// The id of the new poll.
        /// </returns>
        public int Create(int userId,
            string question,
            DateTime? closes,
            bool isClosedBounded,
            bool allowMultipleChoices,
            bool showVoters,
            string questionPath)
        {
            var flags = new PollFlags
            {
                IsClosedBound = isClosedBounded,
                AllowMultipleChoice = allowMultipleChoices,
                ShowVoters = showVoters,
                AllowSkipVote = false
            };

            return repository.Insert(
                new Poll
                {
                    UserID = userId,
                    Question = question,
                    Closes = closes,
                    ObjectPath = questionPath,
                    Flags = flags.BitValue
                });
        }
    }
}