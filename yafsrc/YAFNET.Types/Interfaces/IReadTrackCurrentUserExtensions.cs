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

namespace YAF.Types.Interfaces;

using System.Collections.Generic;

using YAF.Types.Extensions;
using YAF.Types.Interfaces.Services;

/// <summary>
/// The extension methods of <see cref="IReadTrackCurrentUser"/>.
/// </summary>
public static class IReadTrackCurrentUserExtensions
{
    /// <param name="readTrackCurrentUser">
    /// The read track current user.
    /// </param>
    extension(IReadTrackCurrentUser readTrackCurrentUser)
    {
        /// <summary>
        /// Gets the time the current user last read the topic: the later of the read time of the topic and of the forum.
        /// </summary>
        /// <param name="forumId">
        /// The forum id.
        /// </param>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        /// <param name="forumReadOverride">
        /// The read time of the forum to use instead of the stored one, or <c>null</c>.
        /// </param>
        /// <param name="topicReadOverride">
        /// The read time of the topic to use instead of the stored one, or <c>null</c>.
        /// </param>
        /// <returns>
        /// The last read time.
        /// </returns>
        public DateTime GetForumTopicRead(int forumId,
            int topicId,
            DateTime? forumReadOverride,
            DateTime? topicReadOverride)
        {
            var lastRead = readTrackCurrentUser.GetTopicRead(topicId, topicReadOverride);
            var lastReadForum = readTrackCurrentUser.GetForumRead(forumId, forumReadOverride);

            if (lastReadForum > lastRead)
            {
                lastRead = lastReadForum;
            }

            return lastRead;
        }

        /// <summary>
        /// Marks the forums as read now for the current user.
        /// </summary>
        /// <param name="forumIds">
        /// The forum ids.
        /// </param>
        public void SetForumRead(IEnumerable<int> forumIds)
        {
            forumIds.ForEach(readTrackCurrentUser.SetForumRead);
        }

        /// <summary>
        /// Marks the topics as read now for the current user.
        /// </summary>
        /// <param name="topicIds">
        /// The topic ids.
        /// </param>
        public void SetTopicRead(IEnumerable<int> topicIds)
        {
            topicIds.ForEach(readTrackCurrentUser.SetTopicRead);
        }
    }
}