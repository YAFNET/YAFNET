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

namespace YAF.Configuration;

/// <summary>
/// Holds the static configuration of the forum. The values are copied at startup from the
/// <c>BoardConfiguration</c> section of the <c>appsettings.json</c>.
/// </summary>
public static class Config
{
    /// <summary>
    /// Gets or sets the timeout of the database commands, in seconds (<c>0</c> means no limit).
    /// </summary>
    public static int SqlCommandTimeout { get; set; }

    /// <summary>
    /// Gets or sets the database schema the PostgreSQL provider uses for the forum tables.
    /// </summary>
    public static string DatabaseSchema { get; set; }

    /// <summary>
    ///     Gets or sets the prefix of the forum's database tables (e.g. <c>yaf_</c>).
    /// </summary>
    public static string DatabaseObjectQualifier { get; set; }

    /// <summary>
    ///     Gets or sets the owner of the forum's database objects (e.g. <c>dbo</c>).
    /// </summary>
    public static string DatabaseOwner { get; set; }

    /// <summary>
    ///     Gets or sets the id of the board the application shows (default <c>1</c>).
    /// </summary>
    public static int BoardID { get; set; }

    /// <summary>
    ///     Gets or sets the id of the only category the forum index shows; <c>0</c> shows all categories.
    /// </summary>
    public static int CategoryID { get; set; }

    /// <summary>
    /// Gets or sets how the texts in the URLs (slugs) are built: <c>Unicode</c> keeps unicode characters,
    /// <c>Translit</c> transliterates them to ASCII characters, any other value replaces non-ASCII characters with dashes.
    /// </summary>
    /// <value>The URL rewriting mode.</value>
    public static string UrlRewritingMode { get; set; }

    /// <summary>
    /// Gets or sets the hash algorithm of the passwords of users migrated from the old ASP.NET membership (YAF.NET 2.x).
    /// </summary>
    public static HashAlgorithmType LegacyMembershipHashAlgorithmType { get; set; } = HashAlgorithmType.SHA1;

    /// <summary>
    /// Gets or sets the letter case of the hex password hashes of users migrated from the old ASP.NET membership.
    /// </summary>
    public static HashCaseType LegacyMembershipHashCase { get; set; } = HashCaseType.None;

    /// <summary>
    /// Gets or sets a value indicating whether the password hashes of users migrated from the old ASP.NET membership
    /// are hex strings (otherwise Base64).
    /// </summary>
    public static bool LegacyMembershipHashHex { get; set; }

    /// <summary>
    /// Gets or sets the web root path that is used instead of the one of the host environment
    /// (set when the static files come from the NuGet package).
    /// </summary>
    /// <value>The web root path.</value>
    public static string WebRootPath { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the rate limiter middleware is used.
    /// </summary>
    /// <value><c>true</c> if the rate limiter is used; otherwise, <c>false</c>.</value>
    public static bool UseRateLimiter { get; set; }
}