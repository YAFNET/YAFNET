/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the Admin > Edit Topic Status page.
/// </summary>
public class EditTopicStatusInputModel
{
    /// <summary>
    /// Gets or sets the id (0 for a new status).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the background color of the badge (<c>#rrggbb</c>).
    /// </summary>
    public string Color { get; set; } = "#198754";

    /// <summary>
    /// Gets or sets the Font Awesome icon name.
    /// </summary>
    public string Icon { get; set; } = "circle-check";

    /// <summary>
    /// Gets or sets the position in the list, lower first.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether only moderators can set the status.
    /// </summary>
    public bool ModeratorsOnly { get; set; }
}
