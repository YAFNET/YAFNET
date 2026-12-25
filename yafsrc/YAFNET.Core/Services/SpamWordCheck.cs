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

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

using Microsoft.Extensions.Logging;

using YAF.Core.Logger;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// Checks texts for the spam words of the board (regular expressions defined by the admin).
/// </summary>
/// <param name="objectStore">The object store.</param>
/// <param name="logger">The logger.</param>
/// <param name="spamWordsRepository">Gets the spam words repository.</param>
public class SpamWordCheck(
    IObjectStore objectStore,
    ILogger<SpamWordCheck> logger,
    Func<IRepository<SpamWords>> spamWordsRepository) : ISpamWordCheck
{
    /// <summary>
    ///   The options of the regular expressions of the spam words.
    /// </summary>
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.Compiled;

    /// <summary>
    /// Gets or sets the logger.
    /// </summary>
    public ILogger Logger { get; set; } = logger;

    /// <summary>
    /// Gets or sets the object store the spam word items are cached in.
    /// </summary>
    public IObjectStore ObjectStore { get; set; } = objectStore;

    /// <summary>
    /// Gets the spam word items of the board (cached).
    /// </summary>
    /// <value>
    /// The spam word items.
    /// </value>
    public IEnumerable<SpamWordCheckItem> SpamWordItems
    {
        get
        {
            var spamItems = this.ObjectStore.GetOrSet(
                Constants.Cache.SpamWords,
                () =>
                    {
                        var repository = spamWordsRepository();
                        var boardId = repository.BoardID;

                        var spamWords = repository.Get(x => x.BoardID == boardId);

                        // move to collection...
                        return
                            spamWords.Select(
                                item => new SpamWordCheckItem(item.SpamWord, Options)).ToList();
                    });

            return spamItems;
        }
    }

    /// <summary>
    /// Checks if a text contains a spam word.
    /// </summary>
    /// <param name="searchText">The search text.</param>
    /// <param name="spamWord">The spam word found, empty if there is none.</param>
    /// <returns>
    /// <see langword="true"/> if the text contains a spam word.
    /// </returns>
    public bool CheckForSpamWord(string searchText, out string spamWord)
    {
        spamWord = string.Empty;

        if (searchText.IsNotSet())
        {
            return false;
        }

        foreach (var item in this.SpamWordItems)
        {
            try
            {
                if (item.SpamWordRegEx == null || !item.Active)
                {
                    continue;
                }

                var match = item.SpamWordRegEx.Match(searchText);

                if (!match.Success)
                {
                    continue;
                }

                spamWord = match.Value;
                return true;
            }

#if DEBUG
            catch (Exception e)
            {
                throw new FormatException($"Spam Word Regular Expression Failed: {e.Message}", e);
            }

#else
            catch (Exception)
            {
                // disable this regular expression henceforth...
                item.Active = false;
                this.Logger.SpamWordRegexFailed(item.SpamWordRegEx.ToString());
            }

#endif
        }

        spamWord = string.Empty;
        return false;
    }
}