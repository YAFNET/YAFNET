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

namespace YAF.Types.EventProxies;

using YAF.Types.Interfaces.Events;

/// <summary>
/// A new activity (notification) was added for a user; the open pages of the user are told about it.
/// </summary>
public class ActivityNotificationEvent : IAmEvent
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ActivityNotificationEvent"/> class.
    /// </summary>
    /// <param name="userName">
    /// The name of the user who gets the activity.
    /// </param>
    public ActivityNotificationEvent(string userName)
    {
        this.UserName = userName;
    }

    /// <summary>
    /// Gets or sets the name of the user who gets the activity.
    /// </summary>
    public string UserName { get; set; }
}