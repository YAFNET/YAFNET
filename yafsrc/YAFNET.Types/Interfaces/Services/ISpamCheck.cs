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

using System.Threading.Tasks;

/// <summary>
/// Checks posts and new users for spam.
/// </summary>
public interface ISpamCheck
{
    /// <summary>
    /// Checks a post of the current user for spam: the spam words of the board (when a spam service is set) and the
    /// number of URLs. Users with at least <c>IgnoreSpamWordCheckPostCount</c> posts are not checked.
    /// </summary>
    /// <param name="userName">Name of the user.</param>
    /// <param name="ipAddress">The IP address.</param>
    /// <param name="postMessage">The post message.</param>
    /// <param name="emailAddress">The email address.</param>
    /// <param name="result">The reason (the spam word found or the URL count), or an empty string.</param>
    /// <returns>
    /// <c>true</c> if the post is spam.
    /// </returns>
    bool CheckPostForSpam(
        string userName,
        string ipAddress,
        string postMessage,
        string emailAddress,
        out string result);

    /// <summary>
    /// Checks if a user is a spam bot: the internal check (banned IPs, emails and names) and then the services of the
    /// board setting <c>BotSpamService</c> (StopForumSpam, BotScout or both).
    /// </summary>
    /// <param name="userName">Name of the user.</param>
    /// <param name="emailAddress">The email address.</param>
    /// <param name="ipAddress">The IP address.</param>
    /// <returns>
    /// The response text of the checks and <c>true</c> in <c>IsBot</c> if the user is a bot.
    /// </returns>
    Task<(string Result, bool IsBot)> CheckUserForSpamBotAsync(
        string userName,
        string emailAddress,
        string ipAddress);

    /// <summary>
    /// Checks if a message of the current user contains more URLs than the board setting <c>AllowedNumberOfUrls</c>.
    /// Admins, moderators and users with more than <c>IgnoreSpamWordCheckPostCount</c> posts are not checked.
    /// </summary>
    /// <param name="message">
    /// The message to check for URLs.
    /// </param>
    /// <param name="result">
    /// The reason when there are too many URLs, otherwise an empty string.
    /// </param>
    /// <returns>
    /// <c>true</c> if the message contains too many URLs.
    /// </returns>
    bool ContainsSpamUrls(string message, out string result);
}