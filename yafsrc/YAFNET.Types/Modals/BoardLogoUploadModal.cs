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

using Microsoft.AspNetCore.Http;

/// <summary>
/// The dialog "Upload logo" of Admin > Board Settings.
/// </summary>
public class BoardLogoUploadModal
{
    /// <summary>
    /// Gets or sets the logo file (the dialog sends it as "file").
    /// </summary>
    public IFormFile Import { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the favicon and the app icons are created from the logo.
    /// </summary>
    public bool CreateAppIcons { get; set; } = true;

    /// <summary>
    /// Gets or sets the background color of the app icons (#rrggbb).
    /// </summary>
    public string AppIconBackground { get; set; } = "#ffffff";

    /// <summary>
    /// Gets or sets a value indicating whether the user can create the app icons (host admins, the icons are
    /// the ones of the whole site).
    /// </summary>
    public bool CanCreateAppIcons { get; set; }

    /// <summary>
    /// Gets or sets the url of the current logo (the preview of the app icon).
    /// </summary>
    public string CurrentLogo { get; set; }

    /// <summary>
    /// Gets or sets the largest logo file in MB.
    /// </summary>
    public int MaxFileSizeMb { get; set; }

    /// <summary>
    /// Gets or sets the largest width and height of a logo.
    /// </summary>
    public int MaxSide { get; set; }
}
