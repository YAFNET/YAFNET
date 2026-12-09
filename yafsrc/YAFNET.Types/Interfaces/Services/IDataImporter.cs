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

using System.Collections.Generic;

using YAF.Types.Objects;

namespace YAF.Types.Interfaces.Services;

using System.IO;
using System.Threading.Tasks;

/// <summary>
/// Imports lists (banned emails, IPs, names and user agents, spam words, BB code extensions) and users.
/// </summary>
public interface IDataImporter
{
    /// <summary>
    /// Imports a list of banned email addresses (one regular expression per line, lines without <c>@</c>, invalid and
    /// existing ones are skipped).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>
    /// The number of imported items.
    /// </returns>
    Task<int> BannedEmailAddressesImportAsync(int boardId, Stream inputStream);

    /// <summary>
    /// Imports a list of banned IP addresses (one IP address or mask like <c>192.168.1.*</c> per line, invalid and
    /// existing ones are skipped).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="userId">The id of the user who imports the list.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>
    /// The number of imported items.
    /// </returns>
    Task<int> BannedIpAddressesImportAsync(int boardId, int userId, Stream inputStream);

    /// <summary>
    /// Imports the IP addresses of the AbuseIPDB.com blacklist as banned IP addresses (existing ones are skipped).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="userId">The id of the user who imports the list.</param>
    /// <param name="blackListData">The blacklist entries.</param>
    /// <returns>The number of imported addresses.</returns>
    Task<int> BannedIpAddressesImportAsync(int boardId, int userId, List<BlackListEntry> blackListData);

    /// <summary>
    /// Imports a list of banned user names (one regular expression per line, invalid and existing ones are skipped).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>
    /// The number of imported items.
    /// </returns>
    Task<int> BannedNamesImportAsync(int boardId, Stream inputStream);

    /// <summary>
    /// Imports a list of banned user agents (one regular expression per line, invalid and existing ones are skipped).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>
    /// The number of imported items.
    /// </returns>
    Task<int> BannedUserAgentsImportAsync(int boardId, Stream inputStream);

    /// <summary>
    /// Imports the BB code extensions of an XML file.
    /// </summary>
    /// <param name="boardId">
    ///     The board id.
    /// </param>
    /// <param name="inputStream">
    ///     The input stream.
    /// </param>
    /// <returns>
    /// The number of imported extensions.
    /// </returns>
    /// <param name="isDefaultFile">
    ///     The file is the BBCodeExtensions.xml of the forum (install, new board, upgrade): an extension the admin
    ///     changed is kept. An import of the admin replaces the extensions.
    /// </param>
    /// <exception cref="FormatException">The import stream is not in the expected format.
    /// </exception>
    Task<int> BBCodeExtensionImportAsync(int boardId, Stream inputStream, bool isDefaultFile = false);

    /// <summary>
    /// Restores a BBCode extension to the version of the forum (BBCodeExtensions.xml), also when an admin
    /// changed or deleted it.
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="name">The name of the extension.</param>
    /// <returns><c>false</c> if the forum has no extension of that name.</returns>
    Task<bool> BBCodeExtensionRestoreAsync(int boardId, string name);

    /// <summary>
    /// Gets the names of the BBCode extensions of the forum (BBCodeExtensions.xml).
    /// </summary>
    /// <returns>The names (empty without the file).</returns>
    List<string> DefaultBBCodeExtensionNames();

    /// <summary>
    /// Imports users from an XML or CSV file (the CSV file needs the columns <c>Name</c> and <c>Email</c>); existing
    /// users are skipped.
    /// </summary>
    /// <param name="inputStream">
    ///     The input stream.
    /// </param>
    /// <param name="isXml">
    ///     Indicates if input Stream is Xml file
    /// </param>
    /// <returns>
    /// The number of imported users.
    /// </returns>
    /// <exception cref="FormatException">
    /// The import stream is not in the expected format.
    /// </exception>
    Task<int> ImportingUsersAsync(Stream inputStream, bool isXml);

    /// <summary>
    /// Imports the spam words of an XML file (table <c>YafSpamWords</c>, existing words are skipped).
    /// </summary>
    /// <param name="boardId">The board identifier.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>The number of imported items (0 when the file has no spam words table).</returns>
    int SpamWordsImport(int boardId, Stream inputStream);
}