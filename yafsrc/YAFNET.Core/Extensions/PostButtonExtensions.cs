/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Core.Extensions;

using System;

using YAF.Core.BasePages;
using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The post of a button (e.g. add friend, ignore, vote, mark as answer).
/// </summary>
public static class PostButtonExtensions
{
    /// <summary>
    /// Gets the post of a button. It was taken from the session of the page: the button did nothing when the session was
    /// expired or another topic was opened in a second tab.
    /// </summary>
    /// <param name="controller">The controller.</param>
    /// <param name="messageId">The post (sent by the client).</param>
    /// <returns>The post, <see langword="null"/> if there is none or the user can't read it.</returns>
    public static PagedMessage GetPostOfButton(this ForumBaseController controller, int messageId)
    {
        var post = controller.GetRepository<Message>().GetMessageWithAccess(messageId, controller.PageBoardContext.PageUserID);

        if (post is null)
        {
            return null;
        }

        var (topic, message, author, _) = post;

        return new PagedMessage
               {
                   MessageID = message.ID,
                   TopicID = topic.ID,
                   ForumID = topic.ForumID,
                   Topic = topic.TopicName,
                   TopicOwnerID = topic.UserID,
                   UserID = author.ID,
                   UserName = author.Name,
                   DisplayName = author.DisplayName,
                   IsGuest = author.UserFlags.IsGuest,
                   Flags = message.Flags
               };
    }
}
