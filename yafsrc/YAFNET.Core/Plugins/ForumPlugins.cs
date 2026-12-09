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

namespace YAF.Core.Plugins;

using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;

/// <summary>
/// The plugins of the forum: class libraries (dll) in the plugins folder (<c>BoardConfiguration:PluginsFolder</c>,
/// default <c>Plugins</c> in the application folder). A plugin can contain Razor pages (e.g. a page that inherits
/// from <see cref="BasePages.ForumPage"/>), controllers, Autofac modules, event handlers and
/// <see cref="IForumMenuItemProvider"/> classes that add links to the menus of the forum.
/// </summary>
public static class ForumPlugins
{
    /// <summary>
    /// The default plugins folder.
    /// </summary>
    public const string DefaultFolder = "Plugins";

    /// <summary>
    /// The loaded plugins.
    /// </summary>
    private static List<Plugin> plugins = [];

    /// <summary>
    /// Gets the loaded plugins.
    /// </summary>
    public static IReadOnlyList<Plugin> Plugins => plugins;

    /// <summary>
    /// Gets the loaded plugin assemblies.
    /// </summary>
    public static IEnumerable<Assembly> Assemblies => plugins.Select(p => p.Assembly);

    /// <summary>
    /// Gets the full path of the plugins folder.
    /// </summary>
    /// <param name="contentRoot">The content root of the application.</param>
    /// <param name="folder">The configured folder (relative to the content root or absolute).</param>
    /// <returns>The full path.</returns>
    public static string GetFolder(string contentRoot, string folder)
    {
        if (folder.IsNotSet())
        {
            folder = DefaultFolder;
        }

        if (contentRoot.IsNotSet())
        {
            contentRoot = AppContext.BaseDirectory;
        }

        return Path.GetFullPath(Path.IsPathRooted(folder) ? folder : Path.Combine(contentRoot, folder));
    }

    /// <summary>
    /// Loads the plugins from the folder: every dll in the folder and its sub folders (one folder per plugin
    /// keeps the dependencies of the plugins apart). An assembly the application has already (e.g. YAF.Core.dll
    /// that was copied with the plugin) is not loaded a second time, and only the assemblies that reference the
    /// forum are plugins, the others are dependencies that are loaded from the folder of the plugin when it needs them.
    /// </summary>
    /// <param name="folder">The full path of the plugins folder.</param>
    /// <returns>The loaded plugins.</returns>
    public static IReadOnlyList<Plugin> Load(string folder)
    {
        if (!Directory.Exists(folder))
        {
            return plugins;
        }

        var appAssemblies = GetApplicationAssemblyNames();

        var loaded = new List<Plugin>(plugins);

        foreach (var file in Directory.GetFiles(folder, "*.dll", SearchOption.AllDirectories).Order(StringComparer.OrdinalIgnoreCase))
        {
            string assemblyName;

            try
            {
                assemblyName = GetForumPluginName(file);
            }
            catch (BadImageFormatException)
            {
                // no .NET assembly (e.g. a native library of a dependency)
                continue;
            }

            // no plugin (a dependency of a plugin, it is loaded from its folder when the plugin needs it), or an
            // assembly of the application
            if (assemblyName is null || appAssemblies.Contains(assemblyName)
                                     || loaded.Exists(p => p.Name.Equals(assemblyName, StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var assembly = Assembly.LoadFrom(file);

            loaded.Add(new Plugin(assembly, Path.GetDirectoryName(file)));
        }

        plugins = loaded;

        return plugins;
    }

    /// <summary>
    /// Gets the name of the assembly if it is a plugin: it references the forum (YAF.Core, YAF.Types, YAF.Web...).
    /// The file is only read, not loaded.
    /// </summary>
    /// <param name="file">The assembly file.</param>
    /// <returns>The assembly name, or <see langword="null"/> if it is no plugin.</returns>
    /// <exception cref="BadImageFormatException">The file is no .NET assembly.</exception>
    private static string GetForumPluginName(string file)
    {
        using var stream = File.OpenRead(file);
        using var peReader = new PEReader(stream);

        if (!peReader.HasMetadata)
        {
            throw new BadImageFormatException();
        }

        var reader = peReader.GetMetadataReader();

        if (!reader.IsAssembly)
        {
            throw new BadImageFormatException();
        }

        var referencesForum = reader.AssemblyReferences.Select(r => reader.GetString(reader.GetAssemblyReference(r).Name))
            .Any(name => name.StartsWith("YAF.", StringComparison.OrdinalIgnoreCase));

        return referencesForum ? reader.GetString(reader.GetAssemblyDefinition().Name) : null;
    }

    /// <summary>
    /// The names of the assemblies of the application (its own and the framework assemblies), a plugin must not
    /// load another copy of them.
    /// </summary>
    /// <returns>The assembly names.</returns>
    private static HashSet<string> GetApplicationAssemblyNames()
    {
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") is string trusted)
        {
            foreach (var path in trusted.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
            {
                names.Add(Path.GetFileNameWithoutExtension(path));
            }
        }

        foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
        {
            var name = assembly.GetName().Name;

            if (name is not null)
            {
                names.Add(name);
            }
        }

        return names;
    }
}

/// <summary>
/// A loaded plugin.
/// </summary>
/// <param name="Assembly">The plugin assembly.</param>
/// <param name="Folder">The folder of the plugin assembly.</param>
public record Plugin(Assembly Assembly, string Folder)
{
    /// <summary>
    /// Gets the name of the plugin (the assembly name).
    /// </summary>
    public string Name => this.Assembly.GetName().Name ?? string.Empty;

    /// <summary>
    /// Gets the folder of the static files of the plugin (<c>wwwroot</c> next to the plugin assembly), they are
    /// served at <c>/plugins/{Name}/</c>.
    /// </summary>
    public string WebRootFolder => Path.Combine(this.Folder, "wwwroot");
}
