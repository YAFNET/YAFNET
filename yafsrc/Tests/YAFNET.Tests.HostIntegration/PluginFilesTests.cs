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

namespace YAF.Tests.HostIntegration;

using System.IO;
using System.Reflection;
using System.Reflection.Emit;

using YAF.Core.Plugins;
using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The static files of a plugin: the folder wwwroot next to the plugin assembly is served at /plugins/{name}/.
/// </summary>
[TestFixture]
[NonParallelizable]
public class PluginFilesTests
{
    private readonly string name = $"YafHostPlugin{Guid.NewGuid():N}";

    private string folder;

    private HostApplication host;

    [OneTimeSetUp]
    public async Task StartHostWithPlugin()
    {
        this.folder = Directory.CreateTempSubdirectory("yaf-plugins-").FullName;

        var pluginFolder = Directory.CreateDirectory(Path.Combine(this.folder, "MyPlugin")).FullName;
        var webRoot = Directory.CreateDirectory(Path.Combine(pluginFolder, "wwwroot")).FullName;

        SavePlugin(Path.Combine(pluginFolder, $"{this.name}.dll"), this.name);

        await File.WriteAllTextAsync(Path.Combine(webRoot, "plugin.css"), "a { color: red }");

        this.host = await HostApplication.StartAsync(
            HostIdentityMode.Forum,
            configuration: new Dictionary<string, string> { ["BoardConfiguration:PluginsFolder"] = this.folder });

        using var browser = this.host.CreateBrowser();
        using var install = await browser.PostAsync("/host/Install", null);

        install.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [OneTimeTearDown]
    public async Task StopHost()
    {
        if (this.host != null)
        {
            await this.host.DisposeAsync();
        }

        // the loaded plugin assembly stays locked until the test run ends (Windows)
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
    public async Task Files_Of_The_Plugin_Are_Served()
    {
        using var browser = this.host.CreateBrowser();

        // a file with a version gets a new url when it changes
        using var file = await browser.GetAsync($"/plugins/{this.name}/plugin.css");
        using var versioned = await browser.GetAsync($"/plugins/{this.name}/plugin.css?v=1");

        (await file.Content.ReadAsStringAsync()).Should().Be("a { color: red }");
        file.Content.Headers.ContentType!.MediaType.Should().Be("text/css");
        file.Headers.CacheControl!.MaxAge.Should().Be(TimeSpan.FromDays(7));
        versioned.Headers.CacheControl!.MaxAge.Should().Be(TimeSpan.FromDays(365));
    }

    [Test]
    public async Task Assembly_Of_The_Plugin_Is_Not_Served()
    {
        using var browser = this.host.CreateBrowser();

        foreach (var url in new[] { $"{this.name}.dll", $"..%2F{this.name}.dll", $"%2e%2e/{this.name}.dll" })
        {
            using var response = await browser.GetAsync($"/plugins/{this.name}/{url}");

            response.StatusCode.Should().Be(HttpStatusCode.NotFound, url);
        }
    }

    /// <summary>
    /// Saves an assembly with one type that references the forum (a field of a forum type).
    /// </summary>
    private static void SavePlugin(string path, string name)
    {
        var assembly = new PersistedAssemblyBuilder(new AssemblyName(name), typeof(object).Assembly);

        var type = assembly.DefineDynamicModule(name).DefineType($"{name}.PluginClass", TypeAttributes.Public);

        type.DefineField("plugin", typeof(Plugin), FieldAttributes.Public);
        type.CreateType();

        assembly.Save(path);
    }
}
