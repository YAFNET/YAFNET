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

using System;

namespace YAF.Core.Events;

using Microsoft.Extensions.Logging;

using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;

/// <summary>
/// Bans a spam bot that tried to register: adds its IP address, name and email address to the banned lists.
/// </summary>
/// <param name="boardSettings">Gets the current settings of the board (they change when an administrator saves them).</param>
/// <param name="logger">The logger.</param>
/// <param name="dataCache">The data cache.</param>
/// <param name="bannedIPRepository">The banned ip repository.</param>
/// <param name="bannedNameRepository">The banned name repository.</param>
/// <param name="bannedEmailRepository">The banned email repository.</param>
[ExportService(ServiceLifetimeScope.OwnedByContainer)]
public class BanUser(
    Func<BoardSettings> boardSettings,
    ILogger<BanUser> logger,
    IDataCache dataCache,
    IRepository<BannedIP> bannedIPRepository,
    IRepository<BannedName> bannedNameRepository,
    IRepository<BannedEmail> bannedEmailRepository) : IHandleEvent<BanUserEvent>
{
    /// <summary>
    ///     Gets the order in which the handler runs (handlers with lower values run first).
    /// </summary>
    public int Order => 10000;

    /// <summary>
    /// Bans the IP address of the user (logged if <see cref="BoardSettings.LogBannedIP"/> is on), bans the
    /// exact name and email address and clears the cache of the banned IP addresses.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(BanUserEvent @event)
    {
        // the ban is added by the spam system: there is no user who reported it (the user id of the event is the bot
        // or, at the registration, the guest)
        bannedIPRepository.Save(
            null,
            @event.IpAddress,
            $"A spam Bot who was trying to register was banned by IP {@event.IpAddress}",
            null);

        if (boardSettings().LogBannedIP)
        {
            logger.Log(
                @event.UserId,
                "IP BAN of Bot",
                $"A spam Bot who was banned by IP {@event.IpAddress}",
                EventLogTypes.IpBanSet);
        }

        // Ban Name ? (masks are regular expressions, ban only this exact name)
        var nameMask = ValidationHelper.ExactBanMask(@event.Name);

        if (nameMask != null)
        {
            bannedNameRepository.Save(
                null,
                nameMask,
                "Name was reported by the automatic spam system.");
        }

        // Ban User Email?
        var emailMask = ValidationHelper.ExactBanMask(@event.Email);

        if (emailMask != null)
        {
            bannedEmailRepository.Save(
                null,
                emailMask,
                "Email was reported by the automatic spam system.");
        }

        // Clear Spam caches
        dataCache.Remove(Constants.Cache.BannedIP);
    }

}
