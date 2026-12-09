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

namespace YAF.Types.Attributes;

/// <summary>
/// Describes a forum module (a class that is started with the forum); the module name is used as
/// the description and the id of the module.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class ModuleAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ModuleAttribute"/> class.
    /// </summary>
    /// <param name="moduleName">
    /// The module name.
    /// </param>
    /// <param name="moduleAuthor">
    /// The module author.
    /// </param>
    /// <param name="moduleVersion">
    /// The module version.
    /// </param>
    public ModuleAttribute(string moduleName, string moduleAuthor, int moduleVersion)
    {
        this.ModuleName = moduleName;
        this.ModuleAuthor = moduleAuthor;
        this.ModuleVersion = moduleVersion;
    }

    /// <summary>
    /// Gets or sets the name of the module.
    /// </summary>
    public string ModuleName { get; set; }

    /// <summary>
    /// Gets or sets the author of the module.
    /// </summary>
    public string ModuleAuthor { get; set; }

    /// <summary>
    /// Gets or sets the version number of the module.
    /// </summary>
    public int ModuleVersion { get; set; }
}