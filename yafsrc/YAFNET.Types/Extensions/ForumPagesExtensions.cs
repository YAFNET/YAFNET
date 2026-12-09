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

namespace YAF.Types.Extensions;

using YAF.Types.Constants;

/// <summary>
/// Extension methods for <see cref="ForumPages"/>.
/// </summary>
public static class ForumPagesExtensions
{
    /// <summary>
    /// The pages only the host admin can use (they can't be granted to the admins of a board):
    /// the boards, the host settings, the page access, and the pages that work on the whole database or application
    /// (the mail queue has the mails of all boards).
    /// </summary>
    public readonly static string[] HostAdminPages =
    [
        nameof(ForumPages.Admin_Boards), nameof(ForumPages.Admin_EditBoard), nameof(ForumPages.Admin_HostSettings),
        nameof(ForumPages.Admin_PageAccessList), nameof(ForumPages.Admin_PageAccessEdit), nameof(ForumPages.Admin_RunSql),
        nameof(ForumPages.Admin_ReIndex), nameof(ForumPages.Admin_Backup), nameof(ForumPages.Admin_Languages), nameof(ForumPages.Admin_EditLanguage),
        nameof(ForumPages.Admin_RestartApp), nameof(ForumPages.Admin_TestData), nameof(ForumPages.Admin_MailQueue)
    ];

    /// <param name="page">The page.</param>
    extension(ForumPages page)
    {
        /// <summary>
        /// Checks if only the host admin can use the page.
        /// </summary>
        /// <returns><see langword="true"/> if the page is one of the <see cref="HostAdminPages"/>.</returns>
        public bool IsHostAdminPage()
        {
            return Array.IndexOf(HostAdminPages, page.ToString()) >= 0;
        }

        /// <summary>
        /// Gets the path of the page, the underscores of the enum name become slashes.
        /// </summary>
        /// <returns>
        /// The page path, e.g. <c>/Admin/Users</c> for <see cref="ForumPages.Admin_Users"/>.
        /// </returns>
        public string GetPageName()
        {
            return $"/{page.ToString().Replace("_", "/")}";
        }
    }

    /// <summary>
    /// Gets the forum page of a page name, the reverse of <c>GetPageName</c> (e.g. <c>/Admin/Users</c> is <see cref="ForumPages.Admin_Users"/>).
    /// </summary>
    /// <param name="pageName">The page name, with or without the leading slash.</param>
    /// <returns>The forum page.</returns>
    public static ForumPages ToPageName(this string pageName)
    {
        if (pageName.StartsWith('/'))
        {
            pageName = pageName[1..];
        }

        return pageName.Replace("/", "_").ToEnum<ForumPages>();
    }
}