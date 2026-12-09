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

/// <summary>
/// The theme (a folder below <c>css/themes</c> in the web root).
/// </summary>
public interface ITheme
{
    /// <summary>
    ///   Gets the folder name of the theme.
    /// </summary>
    string ThemeFile { get; }

    /// <summary>
    /// Gets the URL of a file of the theme.
    /// </summary>
    /// <param name="filename">
    /// The file name, relative to the theme folder.
    /// </param>
    /// <returns>
    /// The URL of the file.
    /// </returns>
    string BuildThemePath(string filename);

    /// <summary>
    /// Gets the physical path of a file of the theme.
    /// </summary>
    /// <param name="filename">
    /// The file name, relative to the theme folder.
    /// </param>
    /// <returns>
    /// The physical path of the file.
    /// </returns>
    string BuildMappedThemePath(string filename);
}