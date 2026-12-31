/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Types.Modals;

using Microsoft.AspNetCore.Http;

/// <summary>
/// The dialog "Upload theme" of Admin > Themes.
/// </summary>
public class ThemeUploadModal
{
    /// <summary>
    /// Gets or sets the theme package (the dialog sends it as "file").
    /// </summary>
    public IFormFile Import { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether an uploaded theme with the same name is replaced.
    /// </summary>
    public bool Replace { get; set; }

    /// <summary>
    /// Gets or sets the largest theme package in MB.
    /// </summary>
    public int MaxFileSizeMb { get; set; }
}
