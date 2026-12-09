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

namespace YAF.Core.BaseModules;

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

/// <summary>
/// Loads the assemblies of files that match a pattern.
/// </summary>
public static class ModuleScanner
{
    /// <summary>
    /// Loads the assemblies of the files that match a pattern, files that are no .NET assemblies are skipped.
    /// </summary>
    /// <param name="pattern">
    /// The path and file pattern, e.g. <c>YAF*.dll</c> (a relative path is relative to the application folder).
    /// </param>
    /// <returns>
    /// The loaded assemblies.
    /// </returns>
    public static IEnumerable<Assembly> GetModules(string pattern)
    {
        var files = GetMatchingFiles(pattern).ToList();

        return [.. GetValidateAssemblies(files)];
    }

    /// <summary>
    /// Gets the full path of a path, a relative path is relative to the application folder.
    /// </summary>
    /// <param name="path">
    /// The path (empty for the application folder).
    /// </param>
    /// <returns>
    /// The full path.
    /// </returns>
    private static string CleanPath(string path)
    {
        if (!Path.IsPathRooted(path))
        {
            path = path.IsSet() ? Path.Combine(GetAppBaseDirectory(), path!) : GetAppBaseDirectory();
        }

        return Path.GetFullPath(path);
    }

    /// <summary>
    /// Gets the application folder (the base directory with the relative search path).
    /// </summary>
    /// <returns>
    /// The application folder.
    /// </returns>
    private static string GetAppBaseDirectory()
    {
        var baseDirectory = AppDomain.CurrentDomain.BaseDirectory;
        var searchPath = AppDomain.CurrentDomain.RelativeSearchPath;

        return searchPath.IsNotSet() ? baseDirectory : Path.Combine(baseDirectory, searchPath!);
    }

    /// <summary>
    /// Gets the files that match a pattern.
    /// </summary>
    /// <param name="pattern">
    /// The path and file pattern.
    /// </param>
    /// <returns>
    /// The full paths of the matching files.
    /// </returns>
    private static string[] GetMatchingFiles(string pattern)
    {
        var path = CleanPath(Path.GetDirectoryName(pattern));
        var glob = Path.GetFileName(pattern);

        return Directory.GetFiles(path, glob);
    }

    /// <summary>
    /// Loads the assemblies of the files, files that don't exist or are no .NET assemblies are skipped.
    /// </summary>
    /// <param name="fileNames">
    /// The file names.
    /// </param>
    /// <returns>
    /// The loaded assemblies (loaded when enumerated).
    /// </returns>
    private static IEnumerable<Assembly> GetValidateAssemblies(IEnumerable<string> fileNames)
    {
        ArgumentNullException.ThrowIfNull(fileNames);
        return GetValidateAssembliesIterator(fileNames);
    }

    private static IEnumerable<Assembly> GetValidateAssembliesIterator(IEnumerable<string> fileNames)
    {
        foreach (var assemblyFile in fileNames.Where(File.Exists))
        {
            Assembly assembly;

            try
            {
                assembly = Assembly.LoadFrom(assemblyFile);
            }
            catch (BadImageFormatException)
            {
                continue;
            }

            yield return assembly;
        }
    }
}