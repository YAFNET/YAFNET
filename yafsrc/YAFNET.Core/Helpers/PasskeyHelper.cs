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
namespace YAF.Core.Helpers;

using System;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;

using YAF.Core.Identity;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

/// <summary>
/// The passkeys of the members: sign-in without a password with the fingerprint, the face or the PIN of a device.
/// </summary>
public static class PasskeyHelper
{
    /// <summary>
    /// The most passkeys of a member.
    /// </summary>
    public const int MaxPasskeys = 20;

    /// <summary>
    /// Gets a value indicating whether the forum offers passkeys: the forum signs in its members itself (not the
    /// host application) and the user store keeps passkeys.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>Whether passkeys can be used.</returns>
    public static bool IsAvailable(BoardContext context)
    {
        var config = context.Get<BoardConfiguration>();

        return config.AllowLoginAndLogoff && !config.HostManagesAccounts
                                         && context.Get<UserManager<AspNetUsers>>().SupportsUserPasskey;
    }

    /// <summary>
    /// Notes the sign-in with a passkey.
    /// </summary>
    /// <param name="credentialId">The credential id of the passkey.</param>
    /// <returns>A task.</returns>
    public static Task MarkUsedAsync(byte[] credentialId)
    {
        var hash = UserStore.HashCredentialId(credentialId);

        return BoardContext.Current.GetRepository<AspNetUserPasskeys>().UpdateOnlyAsync(
            () => new AspNetUserPasskeys { LastUsed = DateTime.UtcNow },
            p => p.CredentialHash == hash);
    }
}
