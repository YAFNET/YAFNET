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

namespace YAF.Core.Modules;

using System.Reflection;

using Autofac.Core;

/// <summary>
/// The first Autofac module of the forum: it registers the other modules of YAF.Core and of the extension assemblies.
/// </summary>
public class BootstrapModule : BaseModule
{
    /// <summary>
    /// Gets the sort order: the bootstrap module is always loaded first.
    /// </summary>
    public override int SortOrder => 1;

    /// <summary>
    /// Registers the modules of YAF.Core (without this module), then the modules of the extension assemblies.
    /// </summary>
    /// <param name="builder">
    /// The container builder.
    /// </param>
    protected override void Load(ContainerBuilder builder)
    {
        // register all the modules in this assembly first -- excluding this module
        this.RegisterBaseModules<IModule>(
            builder,
            [Assembly.GetExecutingAssembly()],
            [typeof(BootstrapModule)]);

        // register all the modules in scanned assemblies
        this.RegisterBaseModules<IModule>(builder, ExtensionAssemblies);
    }
}