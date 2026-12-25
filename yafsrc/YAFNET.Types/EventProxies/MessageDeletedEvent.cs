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

namespace YAF.Types.EventProxies;

using YAF.Types.Interfaces.Events;

/// <summary>
/// A post was deleted: the handlers remove it from the search index and log an erased post.
/// </summary>
/// <param name="messageId">The message id.</param>
/// <param name="isErased">If the post was erased from the database instead of flagged as deleted.</param>
public class MessageDeletedEvent(int messageId, bool isErased) : IAmEvent
{
    /// <summary>
    /// Gets the message id.
    /// </summary>
    public int MessageId { get; } = messageId;

    /// <summary>
    /// Gets if the post was erased from the database instead of flagged as deleted.
    /// </summary>
    public bool IsErased { get; } = isErased;
}
