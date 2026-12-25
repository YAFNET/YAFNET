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
using YAF.Types.Models;

/// <summary>
/// Checks the achievements of the author of a published post (the posts and topics are counted).
/// </summary>
/// <param name="boardSettings">Gets the current settings of the board (they change when an administrator saves them).</param>
/// <param name="achievementService">Gets the achievement service.</param>
/// <param name="logger">The logger.</param>
/// <param name="messageRepository">The message repository.</param>
[ExportService(ServiceLifetimeScope.OwnedByContainer)]
public class PostPublishedAchievements(
    Func<BoardSettings> boardSettings,
    Func<IAchievementService> achievementService,
    ILogger<PostPublishedAchievements> logger,
    IRepository<Message> messageRepository) : IHandleEvent<PostPublishedEvent>
{
    /// <summary>
    /// Gets the order (after the post is saved and counted).
    /// </summary>
    public int Order => 10000;

    /// <summary>
    /// Checks the achievements of the author of the post if achievements are enabled. A failure is only logged.
    /// </summary>
    /// <param name="event">The event.</param>
    public void Handle(PostPublishedEvent @event)
    {
        if (!boardSettings().EnableAchievements)
        {
            return;
        }

        try
        {
            var message = messageRepository.GetById(@event.MessageId);

            if (message is null)
            {
                return;
            }

            achievementService().CheckUserAsync(message.UserID).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            // the post is saved, the achievements are checked again on a later page load
            logger.AchievementsCheckFailed(ex);
        }
    }
}
