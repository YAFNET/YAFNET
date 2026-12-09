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
/// Checks texts for the spam words of the board.
/// </summary>
public interface ISpamWordCheck
{
    /// <summary>
    /// Gets the spam words of the board (cached), as regular expressions.
    /// </summary>
    /// <value>
    /// The spam word items.
    /// </value>
    IEnumerable<SpamWordCheckItem> SpamWordItems { get; }

    /// <summary>
    /// Checks if the text contains a spam word.
    /// </summary>
    /// <param name="searchText">The text to check.</param>
    /// <param name="spamWord">The text that matched the first spam word found, or an empty string.</param>
    /// <returns>
    /// <c>true</c> if the text contains a spam word.
    /// </returns>
    bool CheckForSpamWord(string searchText, out string spamWord);
}