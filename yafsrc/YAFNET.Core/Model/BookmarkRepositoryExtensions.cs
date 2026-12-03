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
/// The Bookmark repository extensions: the posts a user saved for later.
/// </summary>
public static class BookmarkRepositoryExtensions
{
    /// <param name="repository">The repository.</param>
    extension(IRepository<Bookmark> repository)
    {
        /// <summary>
        /// Gets the posts of a topic that the user has bookmarked.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <param name="topicId">The topic id.</param>
        /// <returns>The message ids.</returns>
        public HashSet<int> GetTopicBookmarks(int userId, int topicId)
        {
            return repository.DbAccess.Execute(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Bookmark>();

                    expression.Join<Message>((b, m) => m.ID == b.MessageID)
                        .Where<Bookmark, Message>((b, m) => b.UserID == userId && m.TopicID == topicId)
                        .Select(b => b.MessageID);

                    return db.Connection.Column<int>(expression).ToHashSet();
                });
        }

        /// <summary>
        /// Bookmarks the post, or removes the bookmark when the post is bookmarked.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <param name="messageId">The message id.</param>
        /// <returns>Returns if the post is bookmarked now.</returns>
        public async Task<bool> ToggleAsync(int userId, int messageId)
        {
            if (await repository.DeleteAsync(b => b.UserID == userId && b.MessageID == messageId) > 0)
            {
                return false;
            }

            await repository.InsertAsync(
                new Bookmark { UserID = userId, MessageID = messageId, Created = DateTime.UtcNow });

            return true;
        }

        /// <summary>
        /// Changes the note of a bookmark of the user.
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <param name="bookmarkId">The bookmark id.</param>
        /// <param name="note">The note (an empty note is removed).</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task SetNoteAsync(int userId, int bookmarkId, string note)
        {
            note = string.IsNullOrWhiteSpace(note) ? null : note.Trim();

            if (note is { Length: > 255 })
            {
                note = note[..255];
            }

            return repository.UpdateOnlyAsync(
                () => new Bookmark { Note = note },
                b => b.ID == bookmarkId && b.UserID == userId);
        }

        /// <summary>
        /// Lists the bookmarks of a user with their posts, topics, forums and authors, the newest first; only the
        /// posts of forums the user can read (the access of the user is returned too).
        /// </summary>
        /// <param name="userId">The user id.</param>
        /// <returns>The bookmarks.</returns>
        public List<Tuple<Bookmark, Message, Topic, Forum, User, ActiveAccess>> ListByUser(int userId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Bookmark>();

            expression.Join<Message>((b, m) => m.ID == b.MessageID)
                .Join<Message, Topic>((m, t) => t.ID == m.TopicID)
                .Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                .Join<Message, User>((m, u) => u.ID == m.UserID)
                .Join<Topic, ActiveAccess>((t, x) => x.ForumID == t.ForumID)
                .Where<Bookmark, ActiveAccess>((b, x) => b.UserID == userId && x.UserID == userId && x.ReadAccess)
                .OrderByDescending(b => b.Created);

            return repository.DbAccess.Execute(
                db => db.Connection.SelectMulti<Bookmark, Message, Topic, Forum, User, ActiveAccess>(expression));
        }
    }
}
