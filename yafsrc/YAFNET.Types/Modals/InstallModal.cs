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

namespace YAF.Types.Modals;

/// <summary>
/// The input and the results of the steps of the installation wizard.
/// </summary>
public class InstallModal
{
    /// <summary>
    /// Gets or sets the message shown on the current step.
    /// </summary>
    /// <value>The message.</value>
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets the result text of the database connection test.
    /// </summary>
    /// <value>The connection information.</value>
    public string ConnectionInfo { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the database connection test succeeded.
    /// </summary>
    /// <value><c>true</c> if the connection test succeeded; otherwise, <c>false</c>.</value>
    public bool ConnectionSuccess { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the test mail was sent.
    /// </summary>
    /// <value><c>true</c> if the test mail was sent; otherwise, <c>false</c>.</value>
    public bool TestEmailSuccess { get; set; }

    /// <summary>
    /// Gets or sets the result text of the mail test.
    /// </summary>
    /// <value>The test email information.</value>
    public string TestEmailInfo { get; set; }

    /// <summary>
    /// Gets or sets the entered from address of the mail test (kept after the test).
    /// </summary>
    public string FromEmail { get; set; }

    /// <summary>
    /// Gets or sets the entered to address of the mail test (kept after the test).
    /// </summary>
    public string ToEmail { get; set; }

    /// <summary>
    /// Gets or sets the entered name of the new board (kept when the board can't be created).
    /// </summary>
    public string ForumName { get; set; }

    /// <summary>
    /// Gets or sets the selected culture of the new board.
    /// </summary>
    public string Culture { get; set; }

    /// <summary>
    /// Gets or sets the entered email address of the new board.
    /// </summary>
    public string ForumEmail { get; set; }

    /// <summary>
    /// Gets or sets the entered base url of the new board.
    /// </summary>
    public string ForumBaseUrl { get; set; }

    /// <summary>
    /// Gets or sets the entered name of the host admin.
    /// </summary>
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the entered email address of the host admin.
    /// </summary>
    public string AdminEmail { get; set; }
}