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

using YAF.Types.Models;

/// <summary>
/// The Choice Repository Extensions
/// </summary>
public static class ChoiceRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Choice> repository)
    {
        /// <summary>
        /// Adds a new choice (without votes) to the poll.
        /// </summary>
        /// <param name="pollId">
        /// The poll id.
        /// </param>
        /// <param name="choice">
        /// The text of the choice.
        /// </param>
        /// <param name="objectPath">
        /// The URL of the image of the choice.
        /// </param>
        /// <returns>
        /// The id of the new choice.
        /// </returns>
        public int AddChoice(int pollId,
            string choice,
            string objectPath)
        {
            var entity = new Choice { PollID = pollId, ChoiceName = choice, Votes = 0, ObjectPath = objectPath };

            var newId = repository.Insert(entity);

            return newId;
        }

        /// <summary>
        /// Updates the text and the image of a choice.
        /// </summary>
        /// <param name="choiceId">
        /// The choice id.
        /// </param>
        /// <param name="choice">
        /// The text of the choice.
        /// </param>
        /// <param name="objectPath">
        /// The URL of the image of the choice.
        /// </param>
        public void UpdateChoice(int choiceId,
            string choice,
            string objectPath)
        {
            repository.UpdateOnly(
                () => new Choice { ChoiceName = choice, ObjectPath = objectPath },
                c => c.ID == choiceId);
        }

        /// <summary>
        /// Adds a vote to the choice (increments its vote count).
        /// </summary>
        /// <param name="choiceId">
        /// The choice id.
        /// </param>
        /// <returns>
        /// A <see cref="Task"/> representing the asynchronous operation.
        /// </returns>
        public Task VoteAsync(int choiceId)
        {
            return repository.UpdateAddAsync(() => new Choice { Votes = 1 }, a => a.ID == choiceId);
        }
    }
}