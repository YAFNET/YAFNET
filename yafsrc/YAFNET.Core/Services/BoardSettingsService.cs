/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

using Microsoft.Extensions.Logging;

using YAF.Configuration.Pattern;
using YAF.Core.Model;
using YAF.Types.Exceptions;
using YAF.Types.Models;

/// <summary>
/// Loads the board settings from the registry table and saves them.
/// </summary>
/// <param name="boardContext">Gets the current board context.</param>
/// <param name="logger">The logger.</param>
/// <param name="settingsHistory">Gets the settings history.</param>
/// <param name="currentBoardSettings">The current board settings.</param>
/// <param name="boardRepository">The board repository.</param>
/// <param name="registryRepository">The registry repository.</param>
/// <param name="objectStore">The cache with the rules of the BB codes.</param>
public class BoardSettingsService(
    Func<BoardContext> boardContext,
    ILogger<BoardSettingsService> logger,
    Func<SettingsHistory> settingsHistory,
    CurrentBoardSettings currentBoardSettings,
    IRepository<Board> boardRepository,
    IRepository<Registry> registryRepository,
    IObjectStore objectStore)
{
    /// <summary>
    /// Gets or sets the logger.
    /// </summary>
    public ILogger Logger { get; set; } = logger;

    /// <summary>Loads the board settings: the global registry values and the values of the board.</summary>
    /// <param name="boardId">The board identifier.</param>
    /// <param name="board">The board, if <see langword="null"/> it is loaded.</param>
    /// <returns>The board settings.</returns>
    /// <exception cref="YAF.Types.Exceptions.EmptyBoardSettingException">No data for board ID: {boardId}</exception>
    public BoardSettings LoadBoardSettings(int boardId, Board board)
    {
        if (board == null)
        {
            board = boardRepository.GetById(boardId);

            if (board == null)
            {
                throw new EmptyBoardSettingException($"No data for board ID: {boardId}");
            }
        }

        var registry = new RegistryDictionaryOverride();
        var registryBoard = new RegistryDictionary();

        // get all the registry values for the forum
        var registryList = registryRepository.List();

        // get all the registry settings into our hash table
        registryList.ForEach(
            row =>
                {
                    if (!registry.ContainsKey(row.Name.ToLower()))
                    {
                        registry.Add(row.Name.ToLower(), row.Value.IsNotSet() ? null : row.Value);
                    }
                });

        var registryBoardList = registryRepository.List(boardId);

        // get all the registry settings into our hash table
        registryBoardList.ForEach(
            row =>
                {
                    if (!registryBoard.ContainsKey(row.Name.ToLower()))
                    {
                        registryBoard.Add(row.Name.ToLower(), row.Value.IsNotSet() ? null : row.Value);
                    }
                });

        return new BoardSettings(boardId, board.Name, board.Description, registry, registryBoard);
    }

    /// <summary>
    /// Saves only some settings of the board and resets the cached board settings, for the values the forum changes
    /// itself (e.g. a background task): the other settings are not written, so a setting an admin saves at the same time
    /// does not get its old value back.
    /// </summary>
    /// <param name="boardSettings">The board settings.</param>
    /// <param name="names">The names of the settings (settings of the board, not of the installation).</param>
    public void SaveValues(BoardSettings boardSettings, params string[] names)
    {
        foreach (var name in names)
        {
            registryRepository.Save(name, boardSettings.RegistryBoard.GetValueOrDefault(name), boardSettings.BoardId);
        }

        currentBoardSettings.Reset();
    }

    /// <summary>
    ///     Saves the whole setting registry to the database and resets the cached board settings. The version of the
    ///     database is not saved: settings that were loaded before an upgrade would set the old version again.
    /// </summary>
    /// <param name="boardSettings">The board settings.</param>
    /// <param name="source">
    /// The settings page the settings are saved on (the name of the forum page): the changed values are kept in the
    /// <see cref="SettingsHistory"/>. <see langword="null"/> for the settings the forum changes itself.
    /// </param>
    public void SaveRegistry(BoardSettings boardSettings, string source = null)
    {
        if (source is not null)
        {
            settingsHistory().Record(boardSettings, source, boardContext()?.PageUser?.ID);
        }

        // loop through all values and commit them to the DB
        boardSettings.Registry.Keys.Where(key => !key.Equals("version", StringComparison.OrdinalIgnoreCase)).ForEach(
            key => registryRepository.Save(key, boardSettings.Registry[key]));

        boardSettings.RegistryBoard.Keys.ForEach(
            key => registryRepository.Save(key, boardSettings.RegistryBoard[key], boardSettings.BoardId));

        // Reset Board Settings
        currentBoardSettings.Reset();

        if (source is not null)
        {
            this.ClearReplaceRules();
        }
    }

    /// <summary>
    /// Removes the cached rules of the BB codes after a change of the settings: they contain settings (e.g. the height
    /// of the images, or if the links open in a new window).
    /// </summary>
    public void ClearReplaceRules()
    {
        objectStore.RemoveOf<object>(
            k => k.Key.StartsWith(string.Format(Constants.Cache.ReplaceRules, string.Empty)));
    }
}