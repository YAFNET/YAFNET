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

namespace YAF.Tests.Plugins;

using System.IO;
using System.Reflection;
using System.Reflection.Emit;

using YAF.Core.Plugins;
using YAF.Types.Constants;

/// <summary>
/// The plugins folder: only the class libraries that reference the forum are loaded as plugins, the assemblies
/// of the application are not loaded a second time.
/// </summary>
[TestFixture]
public class ForumPluginsTests
{
    private string folder;

    [SetUp]
    public void SetUp()
    {
        this.folder = Path.Combine(Path.GetTempPath(), $"yaf-plugins-{Guid.NewGuid():N}");
        Directory.CreateDirectory(this.folder);
    }

    [TearDown]
    public void TearDown()
    {
        // the loaded plugin assembly stays locked until the test run ends
        try
        {
            Directory.Delete(this.folder, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // left in the temp folder
        }
    }

    [Test]
    [Description("A relative plugins folder is relative to the content root, an empty one is the folder Plugins")]
    public void Folder_Is_Relative_To_The_Content_Root_Test()
    {
        var root = Path.Combine(Path.GetTempPath(), "site");

        ForumPlugins.GetFolder(root, "Plugins").Should().Be(Path.Combine(root, "Plugins"));
        ForumPlugins.GetFolder(root, null).Should().Be(Path.Combine(root, ForumPlugins.DefaultFolder));
        ForumPlugins.GetFolder(root, "App_Data/Plugins").Should().Be(Path.GetFullPath(Path.Combine(root, "App_Data", "Plugins")));
        ForumPlugins.GetFolder(root, this.folder).Should().Be(this.folder);
    }

    [Test]
    [Description("A missing plugins folder is no error")]
    public void Missing_Folder_Test()
    {
        var load = () => ForumPlugins.Load(Path.Combine(this.folder, "missing"));

        load.Should().NotThrow();
    }

    [Test]
    [Description("A plugin in a sub folder is loaded, a copy of YAF.Core.dll, a library without a reference to the forum and a native file are not")]
    public void Only_Plugins_Are_Loaded_Test()
    {
        var pluginName = $"YafTestPlugin{Guid.NewGuid():N}";
        var dependencyName = $"YafTestDependency{Guid.NewGuid():N}";

        var pluginFolder = Path.Combine(this.folder, "MyPlugin");
        Directory.CreateDirectory(pluginFolder);

        SaveAssembly(Path.Combine(pluginFolder, $"{pluginName}.dll"), pluginName, referenceForum: true);
        SaveAssembly(Path.Combine(pluginFolder, $"{dependencyName}.dll"), dependencyName, referenceForum: false);

        // the plugin was built with copy local: the forum assemblies are in its folder
        File.Copy(typeof(ForumPlugins).Assembly.Location, Path.Combine(pluginFolder, "YAF.Core.dll"));

        // e.g. a native library of a dependency
        File.WriteAllText(Path.Combine(pluginFolder, "native.dll"), "no assembly");

        var plugins = ForumPlugins.Load(this.folder);

        plugins.Should().ContainSingle(p => p.Name == pluginName).Which.Folder.Should().Be(pluginFolder);
        plugins.Should().NotContain(p => p.Name == dependencyName || p.Name == "YAF.Core" || p.Name == "native");

        AppDomain.CurrentDomain.GetAssemblies().Count(a => a.GetName().Name == "YAF.Core").Should().Be(1);
        AppDomain.CurrentDomain.GetAssemblies().Should().NotContain(a => a.GetName().Name == dependencyName);

        ForumPlugins.Assemblies.Should().Contain(a => a.GetName().Name == pluginName);

        // loaded once, also when the folder is loaded again
        ForumPlugins.Load(this.folder).Count(p => p.Name == pluginName).Should().Be(1);
    }

    /// <summary>
    /// Saves an assembly with one type, that references the forum (a field of a forum type) or not.
    /// </summary>
    private static void SaveAssembly(string path, string name, bool referenceForum)
    {
        var assemblyBuilder = new PersistedAssemblyBuilder(new AssemblyName(name), typeof(object).Assembly);
        var moduleBuilder = assemblyBuilder.DefineDynamicModule(name);
        var typeBuilder = moduleBuilder.DefineType($"{name}.Marker", TypeAttributes.Public);

        typeBuilder.DefineField("page", referenceForum ? typeof(ForumPages) : typeof(int), FieldAttributes.Public);
        typeBuilder.CreateType();

        assemblyBuilder.Save(path);
    }
}
