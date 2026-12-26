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
using System.Globalization;
using System.Linq;
using System.Reflection;

using YAF.Configuration.Pattern;
using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// The history of the settings: every save on a settings page that changes a value is kept as a version with the
/// old and the new values, a version or a single value can be rolled back.
/// </summary>
/// <param name="boardSettingsService">The board settings service.</param>
/// <param name="registryRepository">The registry repository.</param>
/// <param name="settingsVersionRepository">The settings version repository.</param>
/// <param name="settingsChangeRepository">The settings change repository.</param>
public class SettingsHistory(
    BoardSettingsService boardSettingsService,
    IRepository<Registry> registryRepository,
    IRepository<SettingsVersion> settingsVersionRepository,
    IRepository<SettingsChange> settingsChangeRepository)
{
    /// <summary>
    /// The settings that the forum changes itself (statistics, the state of the tasks): they are not in the history.
    /// </summary>
    private readonly static HashSet<string> InternalSettings = new(StringComparer.OrdinalIgnoreCase)
    {
        "deniedregistrations", "bannedusers", "reportedspammers", "maxusers", "maxuserswhen", "lastdigestsend",
        "forcedigestsend", "lastsearchindexupdated", "forceupdatesearchindex"
    };

    /// <summary>
    /// The parts of a setting name that mark a secret (a password or a key of a service): its values are hidden.
    /// </summary>
    private readonly static string[] SecretParts = ["key", "secret", "password", "token"];

    /// <summary>
    /// The default values of the settings (as they are saved), by name.
    /// </summary>
    private readonly static Lazy<Dictionary<string, string>> Defaults = new(LoadDefaults);

    /// <summary>
    /// The types of the settings, by name.
    /// </summary>
    private readonly static Lazy<Dictionary<string, PropertyInfo>> Properties = new(
        () => typeof(BoardSettings).GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.CanRead && p.CanWrite && p.GetIndexParameters().Length == 0)
            .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase));

    /// <summary>
    /// Checks if the value of a setting is a secret (a password or a key of a service), it is not shown.
    /// </summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns><see langword="true"/> if the value is hidden.</returns>
    public static bool IsSecret(string name)
    {
        return SecretParts.Any(part => name.Contains(part, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Gets the property of the board settings of a setting.
    /// </summary>
    /// <param name="name">The name of the setting.</param>
    /// <returns>The property, or <see langword="null"/> if the setting has no property.</returns>
    public static PropertyInfo GetProperty(string name)
    {
        return Properties.Value.GetValueOrDefault(name);
    }

    /// <summary>
    /// Writes a version with the settings whose values differ from the saved values (call it before the settings are
    /// saved). The settings that were never saved have their default value.
    /// </summary>
    /// <param name="boardSettings">The settings that will be saved.</param>
    /// <param name="source">The page the settings are saved on (the name of the forum page).</param>
    /// <param name="userId">The user who saves the settings.</param>
    /// <param name="revertOf">The version that is rolled back, or <see langword="null"/>.</param>
    /// <returns>The new version, or <see langword="null"/> if no value changed.</returns>
    public SettingsVersion Record(BoardSettings boardSettings, string source, int? userId, int? revertOf = null)
    {
        var repository = registryRepository;

        var changes = Compare(boardSettings.Registry, Saved(repository.List()), false)
            .Concat(Compare(boardSettings.RegistryBoard, Saved(repository.List(boardSettings.BoardId)), true))
            .ToList();

        if (changes.Count == 0)
        {
            return null;
        }

        var version = new SettingsVersion
                          {
                              BoardID = boardSettings.BoardId,
                              UserID = userId,
                              Created = DateTime.UtcNow,
                              Source = source.Truncate(50),
                              RevertOf = revertOf
                          };

        version.ID = settingsVersionRepository.Insert(version);

        changes.ForEach(change => change.SettingsVersionID = version.ID);

        var changeRepository = settingsChangeRepository;

        changes.ForEach(change => changeRepository.Insert(change));

        return version;
    }

    /// <summary>
    /// Gets a page of the versions, the newest first.
    /// </summary>
    /// <param name="boardId">The board, or <see langword="null"/> for the versions of all boards.</param>
    /// <param name="boardOnly">Only the changes of the settings of the board (not the settings of the installation).</param>
    /// <param name="search">Only the versions that changed a setting whose name contains this text.</param>
    /// <param name="pageIndex">The page index.</param>
    /// <param name="pageSize">The page size.</param>
    /// <returns>The versions with their changes, and the number of all versions.</returns>
    public (List<(SettingsVersion Version, List<SettingsChange> Changes)> Versions, int Total) GetVersions(
        int? boardId,
        bool boardOnly,
        string search,
        int pageIndex,
        int pageSize)
    {
        search = search?.Trim().Replace(" ", string.Empty);

        var versions = settingsVersionRepository
            .Get(v => boardId == null || v.BoardID == boardId)
            .OrderByDescending(v => v.Created).ThenByDescending(v => v.ID)
            .ToList();

        var ids = versions.Select(v => v.ID).ToList();

        var changes = (ids.Count == 0 ? [] : settingsChangeRepository.Get(c => ids.Contains(c.SettingsVersionID)))
                              .Where(c => (!boardOnly || c.IsBoard) && (search.IsNotSet() || c.Name.Contains(search, StringComparison.OrdinalIgnoreCase)))
                              .ToLookup(c => c.SettingsVersionID);

        var list = versions.Where(v => changes[v.ID].Any())
            .Select(v => (v, changes[v.ID].OrderBy(c => c.Name).ToList()))
            .ToList();

        return ([.. list.Skip(pageIndex * pageSize).Take(pageSize)], list.Count);
    }

    /// <summary>
    /// Rolls back the changes of a version: the settings get their old values again. A setting that was changed again
    /// after the version keeps its value. The rollback is a new version.
    /// </summary>
    /// <param name="versionId">The version.</param>
    /// <param name="name">Only this setting, or <see langword="null"/> for all settings of the version.</param>
    /// <param name="boardOnly">Only the settings of the board.</param>
    /// <param name="userId">The user who rolls back.</param>
    /// <returns>The settings that were rolled back and the settings that were changed again later.</returns>
    public (List<string> Restored, List<string> Skipped) Revert(int versionId, string name, bool boardOnly, int? userId)
    {
        var version = settingsVersionRepository.GetById(versionId);

        if (version is null)
        {
            return ([], []);
        }

        var changes = settingsChangeRepository.Get(c => c.SettingsVersionID == versionId)
            .Where(c => (name.IsNotSet() || c.Name.Equals(name, StringComparison.OrdinalIgnoreCase)) && (!boardOnly || c.IsBoard))
            .ToList();

        var boardSettings = boardSettingsService.LoadBoardSettings(version.BoardID, null);

        var restored = new List<string>();
        var skipped = new List<string>();

        foreach (var change in changes)
        {
            var dictionary = change.IsBoard ? boardSettings.RegistryBoard : boardSettings.Registry;

            var current = dictionary.TryGetValue(change.Name, out var value)
                              ? Normalize(value)
                              : Defaults.Value.GetValueOrDefault(change.Name, string.Empty);

            if (current != Normalize(change.NewValue))
            {
                skipped.Add(change.Name);
                continue;
            }

            dictionary[change.Name] = change.OldValue;
            restored.Add(change.Name);
        }

        if (restored.Count > 0)
        {
            this.Record(boardSettings, ForumPages.Admin_SettingsHistory.ToString(), userId, version.ID);
            boardSettingsService.SaveRegistry(boardSettings);
            boardSettingsService.ClearReplaceRules();
        }

        return (restored, skipped);
    }

    /// <summary>
    /// The value of a setting as it is compared (<see langword="null"/> is saved as an empty string).
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>The value as a string.</returns>
    private static string Normalize(object value)
    {
        return value switch
            {
                null => string.Empty,
                string text => text,
                _ => Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
            };
    }

    /// <summary>
    /// The saved values by name.
    /// </summary>
    /// <param name="rows">The registry rows.</param>
    /// <returns>The values.</returns>
    private static Dictionary<string, string> Saved(List<Registry> rows)
    {
        return rows.GroupBy(r => r.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => Normalize(g.First().Value), StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// The settings whose values differ from the saved values.
    /// </summary>
    /// <param name="values">The values that will be saved.</param>
    /// <param name="saved">The saved values.</param>
    /// <param name="isBoard">The settings belong to the board.</param>
    /// <returns>The changes (without version).</returns>
    private static IEnumerable<SettingsChange> Compare(Dictionary<string, object> values, Dictionary<string, string> saved, bool isBoard)
    {
        foreach (var (key, value) in values)
        {
            if (InternalSettings.Contains(key))
            {
                continue;
            }

            var newValue = Normalize(value);

            var oldValue = saved.TryGetValue(key, out var savedValue)
                               ? savedValue
                               : Defaults.Value.GetValueOrDefault(key, string.Empty);

            if (newValue != oldValue)
            {
                yield return new SettingsChange
                                 {
                                     Name = key.ToLowerInvariant(), IsBoard = isBoard, OldValue = oldValue, NewValue = newValue
                                 };
            }
        }
    }

    /// <summary>
    /// The default values of the settings as they are saved: each property of new board settings is set to its own
    /// value.
    /// </summary>
    /// <returns>The default values by name.</returns>
    private static Dictionary<string, string> LoadDefaults()
    {
        var settings = new BoardSettings();

        foreach (var property in Properties.Value.Values)
        {
            try
            {
                property.SetValue(settings, property.GetValue(settings));
            }
            catch (Exception)
            {
                // a property that is not a setting
            }
        }

        return settings.Registry.Concat(settings.RegistryBoard)
            .GroupBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => Normalize(g.Last().Value), StringComparer.OrdinalIgnoreCase);
    }
}
