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

namespace YAF.Web.Helpers;

/// <summary>
/// A link of the profile menu and the user menu.
/// </summary>
/// <param name="Page">The page.</param>
/// <param name="Text">The text.</param>
/// <param name="Icon">The name of the icon without the <c>fa-</c> prefix.</param>
internal sealed record ProfileMenuItem(ForumPages Page, string Text, string Icon)
{
    /// <summary>
    /// Gets the route values of the link, or <c>null</c>.
    /// </summary>
    public object Parameter { get; init; }

    /// <summary>
    /// Gets the number of the new items (shown as badge).
    /// </summary>
    public int Count { get; init; }

    /// <summary>
    /// Gets the description of the number, with the placeholder <c>{0}</c>.
    /// </summary>
    public string CountText { get; init; }

    /// <summary>
    /// Gets a value indicating whether the link is a dangerous action (delete account).
    /// </summary>
    public bool IsDanger { get; init; }
}
