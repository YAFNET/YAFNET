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
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Logging;

using YAF.Core.Logger;
using YAF.Types.Models;

/// <summary>
///     The attachment repository extensions.
/// </summary>
public static class AttachmentRepositoryExtensions
{
    /// <summary>
    /// The attachment of a post: [attach]id[/attach] (like the bb code, any case).
    /// </summary>
    private static readonly Regex AttachTag = new(
        @"\[attach\]\s*(?<id>\d{1,9})\s*\[/attach\]",
        RegexOptions.IgnoreCase,
        Constants.RegexTimeout);

    /// <summary>
    /// Gets a page of the attachments of the users of the board (the newest first) with their users, without the
    /// file data.
    /// </summary>
    /// <typeparam name="T">
    /// The entity type of the repository (only its database access is used).
    /// </typeparam>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="count">
    /// Returns the number of all attachments of the board.
    /// </param>
    /// <param name="boardId">
    /// The board Id.
    /// </param>
    /// <param name="pageIndex">
    /// The zero based index of the page.
    /// </param>
    /// <param name="pageSize">
    /// Size of the page.
    /// </param>
    /// <returns>
    /// The users and their attachments.
    /// </returns>
    public static List<Tuple<User, Attachment>> GetByBoardPaged<T>(
        this IRepository<T> repository,
        out int count,
        int boardId,
        int? pageIndex = 0,
        int? pageSize = 10000000)
    {
        var expression = OrmLiteConfig.DialectProvider.SqlExpression<Attachment>();

        expression.Join<User>((attach, user) => attach.UserID == user.ID);

        expression.Where<User>(u => u.BoardID == boardId);

        count = repository.DbAccess.Execute(db => db.Connection.Count(expression)).ToType<int>();

        // without the file data (attachments stored in the database: the files of the whole page were loaded)
        expression.OrderByDescending(item => item.ID).Page(pageIndex + 1, pageSize);
        SelectWithoutFileData(expression);

        var attachments = repository.DbAccess.Execute(db => db.Connection.Select(expression));

        if (attachments.Count == 0)
        {
            return [];
        }

        var userIds = attachments.Select(a => a.UserID).Distinct().ToList();

        var users = repository.DbAccess.Execute(db => db.Connection.Select<User>(u => userIds.Contains(u.ID)))
            .ToDictionary(u => u.ID);

        return [.. attachments.Select(a => Tuple.Create(users[a.UserID], a))];
    }

    /// <summary>
    /// Selects all columns of the attachments without the file data.
    /// </summary>
    /// <param name="expression">The expression.</param>
    private static void SelectWithoutFileData(SqlExpression<Attachment> expression)
    {
        expression.Select(
            a => new
            {
                a.ID,
                a.MessageID,
                a.FileName,
                a.Bytes,
                a.UserID,
                a.ContentType,
                a.Downloads
            });
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<Attachment> repository)
    {
        /// <summary>
        /// Gets the messages that have attachments (a message is returned once for each of its attachments).
        /// </summary>
        /// <returns>
        /// The messages.
        /// </returns>
        public List<Message> GetMessageAttachments()
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<Attachment>((m, a) => a.MessageID == m.ID);

            return repository.DbAccess.Execute(db => db.Connection.Select(expression));
        }

        /// <summary>
        /// Gets the attachments of a user as paged result (the newest first), without the file data.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="pageIndex">Index of the page.</param>
        /// <param name="pageSize">Size of the page.</param>
        /// <returns>The attachments.</returns>
        public List<Attachment> GetByUserPaged(int userId, int pageIndex, int pageSize)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Attachment>();

            expression.Where(a => a.UserID == userId).OrderByDescending(a => a.ID).Page(pageIndex + 1, pageSize);
            SelectWithoutFileData(expression);

            return repository.DbAccess.Execute(db => db.Connection.Select(expression));
        }

        /// <summary>
        /// Gets the posts that show the attachments: their text contains "[attach]id[/attach]" (not deleted posts of
        /// not deleted topics). The usages were the hits of the search index for "]id[", the index finds the number
        /// in any post and only after it was updated.
        /// </summary>
        /// <param name="attachmentIds">The attachment ids.</param>
        /// <returns>The posts (message id, topic id and topic name) by the attachment id.</returns>
        public Dictionary<int, List<(int MessageId, int TopicId, string TopicName)>> GetUsages(IList<int> attachmentIds)
        {
            var usages = attachmentIds.Distinct().ToDictionary(id => id, _ => new List<(int, int, string)>());

            if (usages.Count == 0)
            {
                return usages;
            }

            var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

            expression.Join<Topic>((m, t) => t.ID == m.TopicID)
                .Where<Message, Topic>((m, t) => (m.Flags & 8) != 8 && (t.Flags & 8) != 8);

            // the posts with an attach tag: one pattern, the posts are read once (one pattern for each attachment read
            // all posts again for each attachment, about a second for each attachment of the page with 38000 posts).
            // Without "[", it is a wildcard of a like on SQL Server, in lower case: the tag can be upper case.
            // The ids are checked below.
            expression.And(
                $"LOWER({expression.Column<Message>(m => m.MessageText, true)}) LIKE {{0}}",
                "%attach]%");

            var messages = repository.DbAccess.Execute(db => db.Connection.SelectMulti<Message, Topic>(expression));

            foreach (var (message, topic) in messages)
            {
                var ids = AttachTag.Matches(message.MessageText)
                    .Select(match => int.Parse(match.Groups["id"].Value))
                    .Distinct();

                foreach (var id in ids)
                {
                    if (usages.TryGetValue(id, out var list))
                    {
                        list.Add((message.ID, topic.ID, topic.TopicName));
                    }
                }
            }

            return usages;
        }

        /// <summary>
        /// Deletes the attachment and its file (when stored in the file system); an error deleting the file is
        /// logged.
        /// </summary>
        /// <param name="attachmentId">
        /// The attachment id.
        /// </param>
        public void Delete(int attachmentId)
        {
            var attachment = repository.GetById(attachmentId);

            if (attachment != null)
            {
                try
                {
                    attachment.DeleteFile();
                }
                catch (Exception e)
                {
                    // error deleting that file...
                    BoardContext.Current.Get<ILogger<IRepository<Attachment>>>().AttachmentDeleteFailed(e);
                }
            }

            repository.DeleteById(attachmentId);
        }

        /// <summary>
        /// Deletes the attachments with their files (attachments stored in the file system, deleting the rows only
        /// left the files on the server).
        /// </summary>
        /// <param name="where">
        /// The attachments to delete.
        /// </param>
        /// <returns>
        /// A <see cref="Task"/> representing the asynchronous operation.
        /// </returns>
        public async Task DeleteWithFilesAsync(System.Linq.Expressions.Expression<Func<Attachment, bool>> where)
        {
            foreach (var attachment in await repository.GetAsync(where))
            {
                repository.Delete(attachment.ID);
            }
        }

        /// <summary>
        /// Increments the download counter.
        /// </summary>
        /// <param name="attachmentId">The attachment identifier.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public Task IncrementDownloadCounterAsync(int attachmentId)
        {
            return repository.UpdateAddAsync(() => new Attachment { Downloads = 1 }, a => a.ID == attachmentId);
        }

        /// <summary>
        /// Adds a new attachment of the user that belongs to no message yet.
        /// </summary>
        /// <param name="userId">The user identifier.</param>
        /// <param name="fileName">The file name.</param>
        /// <param name="bytes">The file size in bytes.</param>
        /// <param name="contentType">The content type.</param>
        /// <param name="fileData">The file data (<see langword="null"/> when the file is stored in the file system).</param>
        /// <returns>Returns the new attachment identifier</returns>
        public int Save(int userId,
            string fileName,
            int bytes,
            string contentType,
            byte[] fileData = null)
        {
            var entity = new Attachment
            {
                MessageID = 0,
                Downloads = 0,
                UserID = userId,
                FileName = fileName,
                Bytes = bytes,
                ContentType = contentType,
                FileData = fileData
            };

            var newAttachmentId = repository.Insert(entity);

            return newAttachmentId;
        }
    }
}