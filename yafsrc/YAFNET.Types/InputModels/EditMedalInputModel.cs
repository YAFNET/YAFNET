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
/// The input of the Admin &gt; Edit Medal page.
/// </summary>
public class EditMedalInputModel
{
    /// <summary>
    /// Gets or sets the id of the medal (<c>0</c> for a new medal).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the medal.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the medal.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the default message that says why a user got the medal.
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets the category of the medal.
    /// </summary>
    public string Category { get; set; }

    /// <summary>
    /// Gets or sets the image of the medal.
    /// </summary>
    public string MedalImage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the message of the medal is shown.
    /// </summary>
    public bool ShowMessage { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the medal can be hidden for single users or groups.
    /// </summary>
    public bool AllowHiding { get; set; } = true;
}