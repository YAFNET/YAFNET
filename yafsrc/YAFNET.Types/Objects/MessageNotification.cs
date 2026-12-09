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

namespace YAF.Types.Objects;

using YAF.Types.Constants;

/// <summary>
/// A notification message shown to the user (the text and its type).
/// </summary>
[Serializable]
public class MessageNotification
{
    /// <summary>
    /// Initializes a new instance of the <see cref="MessageNotification"/> class.
    /// </summary>
    public MessageNotification()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="MessageNotification"/> class.
    /// </summary>
    /// <param name="message">The text of the notification.</param>
    /// <param name="messageType">The type of the message (success, warning, ...).</param>
    public MessageNotification(string message, MessageTypes messageType)
    {
        this.Message = message;
        this.MessageType = messageType;
    }

    /// <summary>
    /// Gets or sets the text of the notification.
    /// </summary>
    /// <value>
    /// The text of the notification.
    /// </value>
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets the type of the message.
    /// </summary>
    /// <value>
    /// The type of the message.
    /// </value>
    public MessageTypes MessageType { get; set; }
}