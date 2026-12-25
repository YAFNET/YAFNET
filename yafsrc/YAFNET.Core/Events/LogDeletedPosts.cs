/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Core.Events;

using System;
using Microsoft.Extensions.Logging;

using YAF.Core.Logger;
using YAF.Types.Attributes;
using YAF.Types.Constants;

/// <summary>
/// Logs the erased posts and the deleted topics with the current user (not outside of a page, e.g. in a
/// background task).
/// </summary>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="logger">The logger.</param>
/// <param name="localization">Gets the texts in the language of the current user.</param>
[ExportService(ServiceLifetimeScope.OwnedByContainer)]
public class LogDeletedPosts(
    BoardContext boardContext,
    ILogger<LogDeletedPosts> logger,
    Func<ILocalization> localization) : IHandleEvent<MessageDeletedEvent>, IHandleEvent<TopicDeletedEvent>
{
    /// <summary>
    ///     Gets the order in which the handler runs (handlers with lower values run first).
    /// </summary>
    public int Order => 10000;

    /// <summary>
    /// Logs an erased post.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(MessageDeletedEvent @event)
    {
        if (@event.IsErased)
        {
            this.Log("DELETED_MESSAGE", @event.MessageId);
        }
    }

    /// <summary>
    /// Logs a deleted topic.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(TopicDeletedEvent @event)
    {
        this.Log("DELETED_TOPIC", @event.TopicId);
    }

    /// <summary>
    /// Writes the text to the event log.
    /// </summary>
    /// <param name="tag">The tag of the text.</param>
    /// <param name="id">The id of the post or the topic.</param>
    private void Log(string tag, int id)
    {
        if (boardContext.CurrentForumPage is null)
        {
            return;
        }

        logger.Log(
            boardContext.PageUserID,
            "YAF",
            localization().GetTextFormatted(tag, id),
            EventLogTypes.Information);
    }
}
