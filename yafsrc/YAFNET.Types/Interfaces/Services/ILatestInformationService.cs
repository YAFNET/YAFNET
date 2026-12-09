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

using System.Threading.Tasks;

namespace YAF.Types.Interfaces.Services;

/// <summary>
/// Gets the information about the latest YAF.NET release.
/// </summary>
public interface ILatestInformationService
{
    /// <summary>
    /// Gets the latest 4.x release of YAF.NET from the GitHub releases.
    /// </summary>
    /// <returns>An object with the properties <c>Version</c>, <c>VersionDate</c> and <c>UpgradeUrl</c> (the download of the
    /// release for the database provider in use); the object has no properties when the releases could not be read.</returns>
    Task<dynamic> GetLatestVersionAsync();
}