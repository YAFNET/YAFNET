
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

namespace YAF.Types.Constants;

using System.Linq;

/// <summary>
/// The groups of the event log types: the audit log (what the administrators did and the security events of the
/// accounts, Admin > Audit Log, kept longer than the diagnostic entries) and the spam log (Admin > Spam Log). The
/// other types are the diagnostic entries of the event log (errors, warnings, information).
/// </summary>
public static class EventLogCategories
{
    /// <summary>
    /// The types of the audit log.
    /// </summary>
    public static readonly int[] AuditTypes =
        [
            (int)EventLogTypes.LoginFailure, (int)EventLogTypes.UserSuspended, (int)EventLogTypes.UserUnsuspended,
            (int)EventLogTypes.UserDeleted, (int)EventLogTypes.IpBanSet, (int)EventLogTypes.IpBanLifted,
            (int)EventLogTypes.RoleAssigned, (int)EventLogTypes.RoleRemoved, (int)EventLogTypes.UserApproved,
            (int)EventLogTypes.PasswordChangedByAdmin, (int)EventLogTypes.EmailChangedByAdmin
        ];

    /// <summary>
    /// The types of the spam log (the IP bans are listed there too).
    /// </summary>
    public static readonly int[] SpamTypes =
        [
            (int)EventLogTypes.IpBanSet, (int)EventLogTypes.IpBanLifted, (int)EventLogTypes.IpBanDetected,
            (int)EventLogTypes.SpamBotReported, (int)EventLogTypes.SpamBotDetected,
            (int)EventLogTypes.SpamMessageReported, (int)EventLogTypes.SpamMessageDetected
        ];

    /// <summary>
    /// Determines whether entries of a type belong to the audit log.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns><see langword="true"/> for an audit type.</returns>
    public static bool IsAudit(int type)
    {
        return AuditTypes.Contains(type);
    }
}
