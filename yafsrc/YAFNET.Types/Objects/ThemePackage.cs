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

namespace YAF.Types.Objects;

/// <summary>
/// An installed theme: a folder in <c>css/themes</c>, described by its <c>package.json</c>.
/// </summary>
public class ThemePackage
{
    /// <summary>
    /// Gets or sets the name of the theme (the name of its folder).
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the version.
    /// </summary>
    public string Version { get; set; }

    /// <summary>
    /// Gets or sets the name of the author.
    /// </summary>
    public string Author { get; set; }

    /// <summary>
    /// Gets or sets the website (only http and https links, else null).
    /// </summary>
    public string Homepage { get; set; }

    /// <summary>
    /// Gets or sets the license.
    /// </summary>
    public string License { get; set; }

    /// <summary>
    /// Gets or sets the file name of the preview image in the light mode (null without an image).
    /// </summary>
    public string PreviewLight { get; set; }

    /// <summary>
    /// Gets or sets the file name of the preview image in the dark mode (null without an image).
    /// </summary>
    public string PreviewDark { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the theme is included in YAF.NET (it can't be replaced or deleted).
    /// </summary>
    public bool IsIncluded { get; set; }
}
