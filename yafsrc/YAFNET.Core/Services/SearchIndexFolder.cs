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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Core.Services;

using System;
using System.Collections.Concurrent;
using System.IO;

/// <summary>
/// The folder of the search index. The index was in the web root (wwwroot/Search_Data) up to 4.2.1, it is moved to the
/// configured folder.
/// </summary>
internal static class SearchIndexFolder
{
    /// <summary>
    /// The folders that are in use, the old index is only looked for once.
    /// </summary>
    private readonly static ConcurrentDictionary<string, Lazy<string>> Folders = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the folder of the search index, moves the index of older versions into it.
    /// </summary>
    /// <param name="contentRoot">The folder of the application.</param>
    /// <param name="webRoot">The web root.</param>
    /// <param name="configured">The configured folder (relative to the folder of the application or absolute).</param>
    /// <returns>The full path.</returns>
    public static string Get(string contentRoot, string webRoot, string configured)
    {
        var folder = Path.GetFullPath(
            Path.Combine(contentRoot ?? string.Empty, string.IsNullOrWhiteSpace(configured) ? "App_Data/Search_Data" : configured));

        return Folders.GetOrAdd(
            folder,
            path => new Lazy<string>(() => Resolve(path, Path.GetFullPath(Path.Combine(webRoot ?? string.Empty, "Search_Data"))))).Value;
    }

    /// <summary>
    /// Moves the old index into the folder. If that is not possible the old folder is only used further when the new
    /// one can't be written, otherwise a new index is created (all posts are indexed again after the update).
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="oldFolder">The folder of older versions.</param>
    /// <returns>The folder to use.</returns>
    private static string Resolve(string folder, string oldFolder)
    {
        if (string.Equals(folder, oldFolder, StringComparison.OrdinalIgnoreCase) || !HasIndex(oldFolder))
        {
            return folder;
        }

        if (HasIndex(folder))
        {
            DeleteFolder(oldFolder);

            return folder;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(folder)!);

            if (Directory.Exists(folder))
            {
                // only deletes an empty folder
                Directory.Delete(folder);
            }

            Directory.Move(oldFolder, folder);

            return folder;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // e.g. no write access, the old index is still open in another process or the folder is on another volume
            return IsWritable(folder) ? folder : oldFolder;
        }
    }

    /// <summary>
    /// Checks if a folder has a search index.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns><see langword="true"/> if it has one.</returns>
    private static bool HasIndex(string folder)
    {
        try
        {
            return Directory.Exists(folder) && Directory.GetFiles(folder, "segments*").Length > 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// Checks if files can be created in a folder (it is created if needed).
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <returns><see langword="true"/> if it is writable.</returns>
    private static bool IsWritable(string folder)
    {
        try
        {
            Search.EnsureSearchIndexFolderIsWritable(folder);

            return true;
        }
        catch (Types.Exceptions.SearchIndexNotWritableException)
        {
            return false;
        }
    }

    /// <summary>
    /// Deletes the old index, it is not used anymore. Files that are still open are deleted with the next start.
    /// </summary>
    /// <param name="folder">The folder.</param>
    private static void DeleteFolder(string folder)
    {
        try
        {
            Directory.Delete(folder, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // tried again with the next start
        }
    }
}
