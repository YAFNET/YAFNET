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

namespace YAF.Types.Interfaces.Services;

using System.Collections.Generic;

using YAF.Types.Objects;

/// <summary>
/// Replaces the bad words of the board (Admin &gt; Replace Words) in texts.
/// </summary>
public interface IBadWordReplace
{
    /// <summary>
    ///   Gets the replace words of the board (cached), as regular expressions.
    /// </summary>
    IEnumerable<BadWordReplaceItem> ReplaceItems { get; }

    /// <summary>
    /// Searches through SearchText and replaces "bad words" with "good words"
    ///   as defined in the database.
    /// </summary>
    /// <param name="searchText">
    /// The string to search through.
    /// </param>
    /// <returns>
    /// The text with the replaced words.
    /// </returns>
    /// <exception cref="FormatException">
    /// In a debug build, when the regular expression of a bad word fails (in a release build the word is disabled).
    /// </exception>
    string Replace(string searchText);

    /// <summary>
    /// Replaces the "bad words" in html (e.g. an encoded topic subject or a formatted message),
    ///   the "good words" are html encoded.
    /// </summary>
    /// <param name="html">
    /// The html to search through.
    /// </param>
    /// <returns>
    /// The html with the replaced words.
    /// </returns>
    string ReplaceHtml(string html);
}