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

namespace YAF.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// Sends the notification mails (and the notifications of the activity stream) of the forum.
/// </summary>
public interface ISendNotification
{
    /// <summary>
    /// Sends a mail to the moderators of the forum that a message needs approval.
    /// </summary>
    /// <param name="forumId">The forum id.</param>
    /// <param name="newMessageId">The new message id.</param>
    /// <param name="isSpamMessage">If set to <c>true</c> the message was held back as spam (another mail template).</param>
    Task ToModeratorsThatMessageNeedsApprovalAsync(int forumId, int newMessageId, bool isSpamMessage);

    /// <summary>
    /// Sends a mail to the moderators of the forum that a message was reported.
    /// </summary>
    /// <param name="pageForumId">
    ///     The page Forum ID.
    /// </param>
    /// <param name="reportedMessageId">
    ///     The reported message id.
    /// </param>
    /// <param name="reporter">
    ///     The id of the user who reported the message.
    /// </param>
    /// <param name="reportText">
    ///     The report Text.
    /// </param>
    Task ToModeratorsThatMessageWasReportedAsync(int pageForumId, int reportedMessageId, int reporter, string reportText);

    /// <summary>
    /// Notifies the users who watch the topic or forum of the message (mail and activity stream).
    /// </summary>
    /// <param name="messageId">
    ///     The message Id.
    /// </param>
    Task ToWatchingUsersAsync(int messageId);

    /// <summary>
    /// Notifies the users who watch the topic or forum of the message and can read the forum (mail and activity stream).
    /// </summary>
    /// <param name="message">
    ///     The new message.
    /// </param>
    /// <param name="newTopic">
    ///     Indicates if Post is New Topic or reply
    /// </param>
    Task ToWatchingUsersAsync(Message message, bool newTopic = false);

    /// <summary>
    /// Sends a mail to a new user (e.g. an imported user) with the account info (user name, email and password).
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="pass">
    ///     The password.
    /// </param>
    /// <param name="templateName">
    ///     The name of the mail template.
    /// </param>
    Task SendRegistrationNotificationToUserAsync(AspNetUsers user, string pass, string templateName);

    /// <summary>
    /// Sends a mail to the user that the user was awarded a medal.
    /// </summary>
    /// <param name="toUserId">To user id.</param>
    /// <param name="medalName">Name of the medal.</param>
    Task ToUserWithNewMedalAsync(int toUserId, string medalName);

    /// <summary>
    /// Sends a mail to the user that the user was added to roles.
    /// </summary>
    /// <param name="user">The user (the mail is in the language of the user).</param>
    /// <param name="addedRoles">The added roles.</param>
    Task SendRoleAssignmentNotificationAsync(User user, List<string> addedRoles);

    /// <summary>
    /// Sends a mail to the user that the user was removed from roles.
    /// </summary>
    /// <param name="user">The user (the mail is in the language of the user).</param>
    /// <param name="removedRoles">The removed roles.</param>
    Task SendRoleUnAssignmentNotificationAsync(User user, List<string> removedRoles);

    /// <summary>
    /// Sends a mail about a new user to the addresses of the board setting <c>NotificationOnUserRegisterEmailList</c>.
    /// </summary>
    /// <param name="user">The new user.</param>
    /// <param name="userId">The forum user id of the new user.</param>
    Task SendRegistrationNotificationEmailAsync(AspNetUsers user, int userId);

    /// <summary>
    /// Sends a mail to the members of the admin groups that a new user was detected as a spam bot.
    /// </summary>
    /// <param name="user">The new user.</param>
    /// <param name="userId">The forum user id of the new user.</param>
    Task SendSpamBotNotificationToAdminsAsync(AspNetUsers user, int userId);

    /// <summary>
    /// Sends the welcome mail to a new user.
    /// </summary>
    /// <param name="user">The user.</param>
    Task SendUserWelcomeNotificationAsync(User user);

    /// <summary>
    /// Saves a new email confirmation token and sends the mail with the verification link.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="email">The address the mail is sent to.</param>
    /// <param name="userId">The forum user id.</param>
    /// <param name="newUsername">The name in the address of the mail, or <c>null</c> for the user name.</param>
    Task SendVerificationEmailAsync(
        AspNetUsers user,
        string email,
        int userId,
        string newUsername = null);

    /// <summary>
    /// Sends a mail to the user that the user was suspended.
    /// </summary>
    /// <param name="suspendedUntil">The end of the suspension.</param>
    /// <param name="suspendReason">The suspend reason.</param>
    /// <param name="user">The user (the mail is in the language of the user).</param>
    Task SendUserSuspensionNotificationAsync(
        DateTime suspendedUntil,
        string suspendReason,
        User user);

    /// <summary>
    /// Sends a mail to the user that the suspension has ended.
    /// </summary>
    /// <param name="user">The user (the mail is in the language of the user).</param>
    Task SendUserSuspensionEndedNotificationAsync(User user);

    /// <summary>
    /// Sends the mail with the password reset link.
    /// </summary>
    /// <param name="user">
    ///     The user.
    /// </param>
    /// <param name="token">
    ///     The password reset token.
    /// </param>
    Task SendPasswordResetAsync(AspNetUsers user, string token);
}