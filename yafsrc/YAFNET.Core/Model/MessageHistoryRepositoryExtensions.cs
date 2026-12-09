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

using System.Collections.Generic;

using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
///     The MessageHistory repository extensions.
/// </summary>
public static class MessageHistoryRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<MessageHistory> repository)
    {
        /// <summary>
        /// Gets the edit history of the message: the old versions ordered by edit time and the current version as
        /// the last entry (with the user who edited the message last, or its author); the old versions of all
        /// messages older than <paramref name="daysToClean"/> days are deleted first.
        /// </summary>
        /// <param name="messageId">
        /// The Message ID.
        /// </param>
        /// <param name="daysToClean">
        /// The number of days the old versions are kept.
        /// </param>
        /// <returns>
        /// The versions of the message with their editors and topic, empty if the message does not exist.
        /// </returns>
        public List<MessageHistoryTopic> List(int messageId,
            int daysToClean)
        {
            repository.DeleteOlderThen(daysToClean);

            var list = repository.DbAccess.Execute(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<MessageHistory>();

                    expression.LeftJoin<Message>((mh, m) => mh.MessageID == m.ID)
                        .LeftJoin<Message, Topic>((m, t) => t.ID == m.TopicID)
                        .LeftJoin<MessageHistory, User>((mh, u) => u.ID == mh.EditedBy)
                        .Where<MessageHistory>(mh => mh.MessageID == messageId).OrderBy(mh => mh.Edited)
                        .ThenBy(mh => mh.MessageID).Select<MessageHistory, Message, Topic, User>(
                            (mh, m, t, u) => new
                            {
                                mh.EditReason,
                                mh.Edited,
                                mh.EditedBy,
                                mh.Flags,
                                mh.IP,
                                mh.IsModeratorChanged,
                                mh.MessageID,
                                mh.Message,
                                u.Name,
                                u.DisplayName,
                                u.UserStyle,
                                u.Suspended,
                                t.ForumID,
                                TopicID = t.ID,
                                Topic = t.TopicName,
                                m.Posted,
                                MessageIP = m.IP
                            });

                    return db.Connection
                        .Select<MessageHistoryTopic>(expression);
                });

            // Load Current Message
            var currentMessage = BoardContext.Current.GetRepository<Message>().GetMessageAsTuple(messageId);

            if (currentMessage is null)
            {
                return [];
            }

            // the current version was written by the user who edited the message last (e.g. a moderator), or by the
            // author if it was never edited
            var editor = currentMessage.Item3;

            if (currentMessage.Item2.EditedBy is { } editedBy && editedBy != editor.ID)
            {
                editor = BoardContext.Current.GetRepository<User>().GetById(editedBy) ?? editor;
            }

            var current = new MessageHistoryTopic
            {
                EditReason = currentMessage.Item2.EditReason,
                Edited = currentMessage.Item2.Edited ?? currentMessage.Item2.Posted,
                EditedBy = editor.ID,
                Flags = currentMessage.Item2.Flags,
                IP = currentMessage.Item2.IP,
                IsModeratorChanged = currentMessage.Item2.IsModeratorChanged,
                MessageID = currentMessage.Item2.ID,
                Message = currentMessage.Item2.MessageText,
                Name = editor.Name,
                DisplayName = editor.DisplayName,
                UserStyle = editor.UserStyle,
                Suspended = editor.Suspended,
                ForumID = currentMessage.Item1.ForumID,
                TopicID = currentMessage.Item1.ID,
                Topic = currentMessage.Item1.TopicName,
                Posted = currentMessage.Item2.Posted,
                MessageIP = currentMessage.Item2.IP
            };

            list.Add(current);

            return list;
        }

        /// <summary>
        /// Deletes the old versions of all messages that were edited more than <paramref name="daysToClean"/> days ago.
        /// </summary>
        /// <param name="daysToClean">
        /// The number of days the old versions are kept.
        /// </param>
        private void DeleteOlderThen(int daysToClean)
        {
            repository.DbAccess.Execute(
                db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<MessageHistory>();

                    expression.Where(
                        $"{OrmLiteConfig.DialectProvider.DateDiffFunction("day", expression.Column<MessageHistory>(x => x.Edited, true), OrmLiteConfig.DialectProvider.GetUtcDateFunction())} > {daysToClean}");

                    return db.Connection.Delete(expression);
                });
        }
    }
}