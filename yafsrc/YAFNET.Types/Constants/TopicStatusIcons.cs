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

namespace YAF.Types.Constants;

/// <summary>
/// The Font Awesome icons a topic status can have. The css files only have the icons that are named in the
/// sources (see fontawesome-icons.js), so the administrator picks one of these and not any icon name.
/// </summary>
public static class TopicStatusIcons
{
    /// <summary>
    /// The icon of a new status.
    /// </summary>
    public const string Default = "circle-check";

    /// <summary>
    /// All icons a topic status can have.
    /// </summary>
    public readonly static string[] All =
    [
        "circle-check", "check", "check-double", "list-check", "clipboard-check", "calendar-check", "user-check",
        "circle-question", "circle-info", "circle-exclamation", "triangle-exclamation", "circle-xmark", "ban",
        "clock", "hourglass-half", "spinner", "rotate", "pause", "play", "forward", "gears", "wrench",
        "screwdriver-wrench", "hammer", "bug", "code", "code-branch", "rocket", "lightbulb", "flag",
        "flag-checkered", "star", "heart", "bolt", "fire", "thumbs-up", "thumbs-down", "handshake",
        "magnifying-glass", "eye", "lock", "shield-halved", "box-archive", "copy", "comments", "comment-dots",
        "tag", "bookmark", "bell", "trash"
    ];

    /// <summary>
    /// Checks if the icon is one of the topic status icons.
    /// </summary>
    /// <param name="icon">The icon name.</param>
    /// <returns><c>true</c> if a topic status can have the icon.</returns>
    public static bool IsValid(string icon)
    {
        return icon != null && Array.IndexOf(All, icon) >= 0;
    }
}
