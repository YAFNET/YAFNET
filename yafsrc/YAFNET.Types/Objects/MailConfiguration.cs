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

/// <summary>
/// The smtp mail configuration.
/// </summary>
public class MailConfiguration
{
    /// <summary>
    /// Gets or sets the user name of the login at the mail server.
    /// </summary>
    /// <value>
    /// The user name.
    /// </value>
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the password of the login at the mail server.
    /// </summary>
    /// <value>The password.</value>
    public string Password { get; set; }

    /// <summary>
    /// Gets or sets the host name of the mail server.
    /// </summary>
    /// <value>The host.</value>
    public string Host { get; set; }

    /// <summary>
    /// Gets or sets the port of the mail server.
    /// </summary>
    /// <value>The port.</value>
    public int Port { get; set; }

    /// <summary>
    /// Gets or sets the encryption of the connection: Auto (the default: SSL on port 465, otherwise STARTTLS when the
    /// server offers it), SslOnConnect, StartTls, StartTlsWhenAvailable or None.
    /// </summary>
    /// <value>The encryption.</value>
    public string Security { get; set; }

    /// <summary>
    /// Gets or sets the most mails the forum sends in an hour (0, the default: no limit). Hosters often limit the
    /// mails per hour; with the limit of the hoster here the mail queue sends the other mails in the next hour,
    /// instead of running into the limit of the mail server.
    /// </summary>
    /// <value>The most mails per hour.</value>
    public int MaxMailsPerHour { get; set; }
}