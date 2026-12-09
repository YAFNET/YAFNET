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

namespace YAF.Types.Interfaces.Auth;

using Microsoft.AspNetCore.Http;

/// <summary>
/// Defines the login with an external OAuth provider.
/// </summary>
public interface IAuthBase
{
    /// <summary>
    /// Generates the login URL.
    /// </summary>
    /// <param name="generatePopUpUrl"><c>true</c> to generate the URL for a pop-up window.</param>
    /// <param name="connectCurrentUser"><c>true</c> to connect the external account with the current user instead of logging in.</param>
    /// <returns>The login URL of the provider.</returns>
    string GenerateLoginUrl(bool generatePopUpUrl, bool connectCurrentUser = false);

    /// <summary>
    /// Logs in the user of the external account, creates the user if it does not exist yet.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="parameters">The parameters.</param>
    /// <param name="message">Returns the message for the user (e.g. why the login failed).</param>
    /// <returns><c>true</c> if the login was successful.</returns>
    bool LoginOrCreateUser(HttpRequest request, string parameters, out string message);

    /// <summary>
    /// Connects the external account with the current user.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <param name="parameters">The parameters.</param>
    /// <param name="message">Returns the message for the user (e.g. why the connect failed).</param>
    /// <returns><c>true</c> if the connect was successful.</returns>
    bool ConnectUser(HttpRequest request, string parameters, out string message);
}