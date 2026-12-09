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

using YAF.Types.Constants;

/// <summary>
/// A forum page with the flags the access checks of the forum use.
/// </summary>
public interface ILocatablePage
{
    /// <summary>
    /// Gets a value indicating whether the page is an account page (login, register...), the access checks of the forum are skipped for it.
    /// </summary>
    bool IsAccountPage { get; }

    /// <summary>
    ///   Gets a value indicating whether the page is an admin page, only admins can open it.
    /// </summary>
    bool IsAdminPage { get; }

    /// <summary>
    ///   Gets a value indicating whether the page is only for host admins.
    /// </summary>
    bool IsHostAdminOnly { get; }

    /// <summary>
    /// Gets a value indicating whether the page is only for registered users, guests are sent to the login.
    /// </summary>
    bool IsRegisteredPage { get; }

    /// <summary>
    ///   Gets the forum page this page is.
    /// </summary>
    ForumPages PageName { get; }
}