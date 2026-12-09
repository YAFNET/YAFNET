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

namespace YAF.Core.Hubs;

using System;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

using YAF.Core.Model;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The chat hub of the private messages: loads a conversation and sends the private messages to the open pages
/// of the recipient in real time. Only for signed-in users and only if private messages are allowed.
/// </summary>
/// <seealso cref="Hub" />
[Authorize]
public class ChatHub : Hub, IHaveServiceLocator
{
    /// <summary>
    /// The connected users, keyed by SignalR connection id.
    /// </summary>
    private readonly static ConcurrentDictionary<string, ChatUser> ConnectedUsers = new();

    /// <summary>
    /// The user of the conversation that is open in a connection, keyed by SignalR connection id.
    /// </summary>
    private readonly static ConcurrentDictionary<string, int> OpenConversations = new();

    /// <summary>
    /// Initializes a new instance of the <see cref="ChatHub"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public ChatHub(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Registers the connection of the current user with the conversation that is open in it and sends the messages
    /// of that conversation (formatted) to the caller (<c>onConnected</c>). Nothing is done for guests or if private
    /// messages are not allowed.
    /// </summary>
    /// <param name="avatar">the avatar sent by the client (not used, the avatar of the user is taken)</param>
    /// <param name="toUserId">The id of the other user of the open conversation; <c>0</c> or less if the page has no open conversation (it only gets the new messages).</param>
    /// <returns>A task that represents the connect.</returns>
    public async Task ConnectAsync(
        string avatar,
        int toUserId)
    {
        var id = this.Context.ConnectionId;

        var user = BoardContext.Current.PageUser;
        var userId = BoardContext.Current.PageUserID;

        if (!this.Get<BoardSettings>().AllowPrivateMessages || BoardContext.Current.IsGuest)
        {
            return;
        }

        ConnectedUsers.TryAdd(
            id,
            new ChatUser
                {
                    ConnectionId = id,
                    UserName = user.Name,
                    DisplayName = user.DisplayOrUserName(),
                    UserId = userId,

                    // the recipient shows it in the message html, a value of the client could inject script
                    Avatar = HttpUtility.HtmlEncode(this.Get<IAvatars>().GetAvatarUrlForUser(user))
                });

        OpenConversations[id] = toUserId;

        // the page has no open conversation (it only gets the new messages)
        if (toUserId <= 0)
        {
            return;
        }

        // Load existing conversations form db
        var conversation = await this.GetRepository<PrivateMessage>().GetConversationAsync(userId, toUserId);

        foreach (var message in conversation)
        {
            message.DateTime = this.Get<BoardSettings>().ShowRelativeTime
                                   ? message.Created.ToRelativeTime()
                                   : this.Get<IDateTimeService>().Format(DateTimeFormat.Both, message.Created);

            message.Body = await this.FormatMessageAsync(message.Body, message.FromUserId);
        }

        // send to caller
        await this.Clients.Client(id).SendAsync("onConnected", toUserId, conversation);
    }

    /// <summary>
    /// Removes the connection from the connected users and the open conversations.
    /// </summary>
    /// <param name="exception">The exception that closed the connection, if any.</param>
    /// <returns>
    /// A task that represents the disconnect.
    /// </returns>
    public override Task OnDisconnectedAsync(Exception exception)
    {
        ConnectedUsers.TryRemove(this.Context.ConnectionId, out _);
        OpenConversations.TryRemove(this.Context.ConnectionId, out _);

        return base.OnDisconnectedAsync(exception);
    }

    /// <summary>
    /// Saves a private message of the current user and sends it to the connections of the recipient that show the
    /// conversation (then it is saved as read) and to the caller; the other connections of the recipient get a
    /// <c>newPrivateMessage</c> notification. If the user is suspended or may not send to the recipient, the caller
    /// gets <c>privateMessageNotSent</c>.
    /// </summary>
    /// <param name="toUserId">
    /// The id of the recipient.
    /// </param>
    /// <param name="message">
    /// The message (BB code; html is removed).
    /// </param>
    /// <returns>A task that represents the send.</returns>
    public async Task SendPrivateMessageAsync(int toUserId, string message)
    {
        var fromUserId = this.Context.ConnectionId;

        ConnectedUsers.TryGetValue(fromUserId, out var fromConnectUser);
        var currentDateTime = DateTime.UtcNow;

        var dateTimeFormatted = this.Get<BoardSettings>().ShowRelativeTime
                                    ? currentDateTime.ToRelativeTime()
                                    : this.Get<IDateTimeService>().Format(DateTimeFormat.Both, currentDateTime);

        if (fromConnectUser == null)
        {
            return;
        }

        // a suspended user can't send messages (the forum pages send the user to the info page),
        // the sender is told that the message was not sent (the text was removed without a message)
        if (BoardContext.Current.IsSuspendedNow || !await this.CanSendToAsync(fromConnectUser.UserId, toUserId))
        {
            await this.Clients.Caller.SendAsync("privateMessageNotSent", toUserId);
            return;
        }

        // Save message in db
        var body = HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(message));

        if (body.IsNotSet())
        {
            return;
        }

        // the time in UTC, every page shows it in the time zone of its user (the formatted time is in the one of the sender)
        var createdUtc = currentDateTime.ToString("o", CultureInfo.InvariantCulture);

        var flags = new PrivateMessageFlags();

        var bodyFormatted = await this.FormatMessageAsync(body, fromConnectUser.UserId);

        // the connections (browser tabs) of the other user that show the conversation with the sender,
        // otherwise the message stays unread
        var toConnections = ConnectedUsers.Values.Where(
            x => x.UserId == toUserId && OpenConversations.TryGetValue(x.ConnectionId, out var openUserId)
                                      && openUserId == fromConnectUser.UserId).ToList();

        foreach (var toConnectUser in toConnections)
        {
            flags.IsRead = true;

            // send to YAF user if online
            await this.Clients.Client(toConnectUser.ConnectionId).SendAsync(
                "sendPrivateMessage",
                fromConnectUser.UserId,
                bodyFormatted,
                fromConnectUser.Avatar,
                dateTimeFormatted,
                fromConnectUser.UserId,
                createdUtc);
        }

        await this.GetRepository<PrivateMessage>().InsertAsync(
            new PrivateMessage
                {
                    Body = body,
                    Created = currentDateTime,
                    Flags = flags.BitValue,
                    FromUserId = fromConnectUser.UserId,
                    ToUserId = toUserId
                });

        // the other connections (browser tabs) of the other user show another conversation,
        // they get a notification to mark the conversation with the sender as unread
        var otherConnections = ConnectedUsers.Values.Where(x => x.UserId == toUserId && !toConnections.Contains(x));

        foreach (var otherConnection in otherConnections)
        {
            // the name and avatar: the conversation is added to the list if it is the first message of the user
            await this.Clients.Client(otherConnection.ConnectionId).SendAsync(
                "newPrivateMessage",
                fromConnectUser.UserId,
                fromConnectUser.DisplayName,
                fromConnectUser.Avatar);
        }

        // send to caller user
        await this.Clients.Caller.SendAsync(
            "sendPrivateMessage",
            toUserId,
            bodyFormatted,
            fromConnectUser.Avatar,
            dateTimeFormatted,
            fromConnectUser.UserId,
            createdUtc);
    }

    /// <summary>
    /// Deletes the conversation of the current user with another user.
    /// </summary>
    /// <param name="toUserId">The id of the other user of the conversation.</param>
    /// <returns>A task that represents the delete.</returns>
    public Task DeleteConversationAsync(
        int toUserId)
    {
        // Delete from sender
        return this.GetRepository<PrivateMessage>().DeleteConversationAsync(BoardContext.Current.PageUserID, toUserId);
    }

    /// <summary>
    /// Checks if the user can send a private message to the other user of the board
    /// (the other user does not block private messages or ignores the sender,
    /// admins and users in the friend list of the other user are excluded from the blocking).
    /// </summary>
    /// <param name="fromUserId">The from user identifier.</param>
    /// <param name="toUserId">The to user identifier.</param>
    /// <returns><see langword="true"/> if the message can be sent.</returns>
    private async Task<bool> CanSendToAsync(int fromUserId, int toUserId)
    {
        if (!this.Get<BoardSettings>().AllowPrivateMessages || fromUserId == toUserId)
        {
            return false;
        }

        var toUser = await this.GetRepository<User>().GetByIdAsync(toUserId);

        if (toUser is null || toUser.BoardID != BoardContext.Current.PageBoardID || toUser.UserFlags.IsGuest
            || !toUser.UserFlags.IsApproved || toUser.UserFlags.IsDeleted)
        {
            return false;
        }

        if (BoardContext.Current.IsAdmin)
        {
            return true;
        }

        // a new member can not send private messages (when the forum says so)
        if (NewMemberHelper.PrivateMessagesBlocked(BoardContext.Current))
        {
            return false;
        }

        if (toUser.Block.BlockPMs
            && !await this.GetRepository<Buddy>().ExistsAsync(
                b => b.FromUserID == toUserId && b.ToUserID == fromUserId && b.Approved))
        {
            return false;
        }

        return !await this.GetRepository<IgnoreUser>()
                   .ExistsAsync(i => i.UserID == toUserId && i.IgnoredUserID == fromUserId);
    }

    /// <summary>
    /// Formats the message with all BB codes.
    /// </summary>
    /// <param name="inputMessage">The input message.</param>
    /// <param name="authorId">The user id of the author (its attachments are shown).</param>
    /// <returns>The formatted html of the message.</returns>
    private Task<string> FormatMessageAsync(string inputMessage, int authorId)
    {
        return this.Get<IFormatMessage>().FormatMessageWithAllBBCodesAsync(
            inputMessage, 0, authorId);
    }
}