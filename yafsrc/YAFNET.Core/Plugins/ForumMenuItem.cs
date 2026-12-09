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

namespace YAF.Core.Plugins;

/// <summary>
/// A link in a menu of the forum, added by a plugin (see <see cref="IForumMenuItemProvider"/>).
/// </summary>
public class ForumMenuItem
{
    /// <summary>
    /// Gets or sets the menu the link is added to (default <see cref="ForumMenu.Main"/>).
    /// </summary>
    public ForumMenu Menu { get; set; } = ForumMenu.Main;

    /// <summary>
    /// Gets or sets the text of the link (plain text, it is encoded).
    /// </summary>
    public string Text { get; set; }

    /// <summary>
    /// Gets or sets the tooltip of the link (plain text, optional).
    /// </summary>
    public string Title { get; set; }

    /// <summary>
    /// Gets or sets the Razor page of the link, e.g. <c>/MyPage</c>. The area of the forum is used (if the
    /// forum runs in an area), unless <see cref="Area"/> is set.
    /// </summary>
    public string Page { get; set; }

    /// <summary>
    /// Gets or sets the area of <see cref="Page"/>. Empty: the area of the forum (if any).
    /// </summary>
    public string Area { get; set; }

    /// <summary>
    /// Gets or sets the route values of <see cref="Page"/> (optional).
    /// </summary>
    public object RouteValues { get; set; }

    /// <summary>
    /// Gets or sets the url of the link, instead of <see cref="Page"/> (e.g. an external site).
    /// </summary>
    public string Url { get; set; }

    /// <summary>
    /// Gets or sets the Font Awesome icon name, without the <c>fa-</c> prefix (optional). The forum ships a subset
    /// of the Font Awesome icons.
    /// </summary>
    public string Icon { get; set; }

    /// <summary>
    /// Gets or sets the sort order of the plugin links in the menu (lower first).
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the link opens in a new tab.
    /// </summary>
    public bool NewWindow { get; set; }
}
