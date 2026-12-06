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
/// The dialog "Create app icons" of Admin > Board Settings: the favicon and the app icons from the current logo.
/// </summary>
public class BoardLogoIconsModal
{
    /// <summary>
    /// Gets or sets the background color of the app icons (#rrggbb).
    /// </summary>
    public string AppIconBackground { get; set; } = "#ffffff";

    /// <summary>
    /// Gets or sets the url of the current logo (the preview of the app icon).
    /// </summary>
    public string CurrentLogo { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the icons can be created from the current logo (a PNG, JPG, GIF or
    /// WebP image, not e.g. the svg logo of YAF.NET).
    /// </summary>
    public bool LogoIsImage { get; set; }
}
