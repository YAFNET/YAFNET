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
using System.Linq;
using System.Threading.Tasks;

using YAF.Types.Models;

/// <summary>
/// The Draft repository extensions: a user has one draft per forum (a new topic) and one per topic (a reply).
/// </summary>
public static class DraftRepositoryExtensions
{
    /// <param name="repository">The repository.</param>
    extension(IRepository<Draft> repository)
    {
        /// <summary>
        /// Gets the draft of a new topic in a forum.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <param name="forumId">The forum id.</param>
        /// <returns>The draft or null.</returns>
        public Draft GetTopicDraft(int userId, int forumId)
        {
            return repository.Get(d => d.UserID == userId && d.ForumID == forumId && d.TopicID == null)
                .OrderByDescending(d => d.Updated).FirstOrDefault();
        }

        /// <summary>
        /// Gets the draft of a reply to a topic.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <param name="topicId">The topic id.</param>
        /// <returns>The draft or null.</returns>
        public Draft GetReplyDraft(int userId, int topicId)
        {
            return repository.Get(d => d.UserID == userId && d.TopicID == topicId)
                .OrderByDescending(d => d.Updated).FirstOrDefault();
        }

        /// <summary>
        /// Saves the draft of a new topic (with a forum) or of a reply (with a topic): the existing draft is replaced.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <param name="forumId">The forum id (a new topic).</param>
        /// <param name="topicId">The topic id (a reply).</param>
        /// <param name="subject">The subject (a new topic).</param>
        /// <param name="description">The description (a new topic).</param>
        /// <param name="message">The message.</param>
        /// <returns>The saved draft.</returns>
        public async Task<Draft> SaveDraftAsync(
            int userId,
            int? forumId,
            int? topicId,
            string subject,
            string description,
            string message)
        {
            var draft = topicId.HasValue
                            ? repository.GetReplyDraft(userId, topicId.Value)
                            : repository.GetTopicDraft(userId, forumId ?? 0);

            if (draft is null)
            {
                draft = new Draft
                {
                    UserID = userId,
                    ForumID = topicId.HasValue ? null : forumId,
                    TopicID = topicId,
                    Subject = subject,
                    Description = description,
                    MessageText = message,
                    Updated = DateTime.UtcNow
                };

                draft.ID = await repository.InsertAsync(draft);

                return draft;
            }

            draft.Subject = subject;
            draft.Description = description;
            draft.MessageText = message;
            draft.Updated = DateTime.UtcNow;

            await repository.UpdateAsync(draft);

            return draft;
        }

        /// <summary>
        /// Deletes the draft of a new topic in a forum.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <param name="forumId">The forum id.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task DeleteTopicDraftAsync(int userId, int forumId)
        {
            return repository.DeleteAsync(d => d.UserID == userId && d.ForumID == forumId && d.TopicID == null);
        }

        /// <summary>
        /// Deletes the draft of a reply to a topic.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <param name="topicId">The topic id.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task DeleteReplyDraftAsync(int userId, int topicId)
        {
            return repository.DeleteAsync(d => d.UserID == userId && d.TopicID == topicId);
        }

        /// <summary>
        /// Lists the drafts of a user, the last saved first.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <returns>The drafts.</returns>
        public List<Draft> ListByUser(int userId)
        {
            return [.. repository.Get(d => d.UserID == userId).OrderByDescending(d => d.Updated)];
        }
    }
}
