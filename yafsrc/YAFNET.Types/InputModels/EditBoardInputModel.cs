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

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the Admin &gt; Edit Board page.
/// </summary>
public class EditBoardInputModel
{
    /// <summary>
    /// Gets or sets the id of the board (<c>0</c> for a new board).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the board.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the board (used in the meta description tag).
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the culture of the board (e.g. <c>en-US</c>), which also sets its language file.
    /// </summary>
    public string Culture { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a new user is created as the admin of a new board; otherwise the current user is its admin.
    /// </summary>
    public bool CreateAdminUser { get; set; }

    /// <summary>
    /// Gets or sets the user name of the new admin.
    /// </summary>
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the email address of the new admin.
    /// </summary>
    public string UserEmail { get; set; }

    /// <summary>
    /// Gets or sets the password of the new admin.
    /// </summary>
    public string UserPass1 { get; set; }

    /// <summary>
    /// Gets or sets the password of the new admin again, to confirm it.
    /// </summary>
    public string UserPass2 { get; set; }
}