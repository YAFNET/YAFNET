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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Core.Helpers;

using System;
using System.Collections.Generic;
using System.Linq;

using YAF.Types.Models;

/// <summary>
/// The versions of the product a forum is about (<see cref="Forum.Versions"/>: separated by commas, the oldest first,
/// the last one is the current version) and the version a topic applies to (<see cref="Topic.Version"/>): a topic
/// about another version than the current one is outdated.
/// </summary>
public static class ProductVersions
{
    /// <summary>
    /// The maximum length of a version.
    /// </summary>
    public const int MaxVersionLength = 50;

    /// <summary>
    /// The maximum length of the versions of a forum.
    /// </summary>
    public const int MaxLength = 255;

    /// <summary>
    /// Gets the versions of a forum, the oldest first (without empty, too long and repeated versions).
    /// </summary>
    /// <param name="versions">The versions, separated by commas, semicolons or line breaks.</param>
    /// <returns>The versions.</returns>
    public static List<string> Parse(string versions)
    {
        var list = new List<string>();

        if (versions.IsNotSet())
        {
            return list;
        }

        foreach (var item in versions.Split([',', ';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            if (item.Length <= MaxVersionLength && !list.Contains(item, StringComparer.OrdinalIgnoreCase))
            {
                list.Add(item);
            }
        }

        return list;
    }

    /// <summary>
    /// Gets the versions of a forum as they are saved (the oldest versions are left out when they are too long).
    /// </summary>
    /// <param name="versions">The versions the admin entered.</param>
    /// <returns>The versions separated by ", ", or null without a version.</returns>
    public static string Normalize(string versions)
    {
        var list = Parse(versions);

        var text = string.Join(", ", list);

        while (text.Length > MaxLength)
        {
            list.RemoveAt(0);
            text = string.Join(", ", list);
        }

        return list.Count > 0 ? text : null;
    }

    /// <summary>
    /// Gets the current version of a forum (the last one).
    /// </summary>
    /// <param name="versions">The versions of the forum.</param>
    /// <returns>The current version, or null when the forum has no versions.</returns>
    public static string Current(string versions)
    {
        var list = Parse(versions);

        return list.Count > 0 ? list[^1] : null;
    }

    /// <summary>
    /// Gets the version of the forum a member chose (as the forum writes it), or null when the forum does not have it.
    /// </summary>
    /// <param name="version">The version chosen.</param>
    /// <param name="versions">The versions of the forum.</param>
    /// <returns>The version, or null.</returns>
    public static string Find(string version, string versions)
    {
        return version.IsNotSet()
                   ? null
                   : Parse(versions).Find(v => string.Equals(v, version.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets a value indicating whether a topic is about another version than the current version of its forum.
    /// </summary>
    /// <param name="version">The version of the topic (none: the topic is about any version).</param>
    /// <param name="versions">The versions of the forum.</param>
    /// <returns>true when the topic is outdated.</returns>
    public static bool IsOutdated(string version, string versions)
    {
        var current = Current(versions);

        return version.IsSet() && current is not null && !string.Equals(version, current, StringComparison.OrdinalIgnoreCase);
    }
}
