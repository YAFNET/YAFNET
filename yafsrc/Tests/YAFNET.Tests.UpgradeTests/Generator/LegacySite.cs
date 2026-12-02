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

namespace YAF.Tests.UpgradeTests.Generator;

using System.Diagnostics;
using System.IO.Compression;
using System.Text.RegularExpressions;

using YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// An old release of the forum (.NET Framework, Web Forms) installed into a folder and run by IIS Express.
/// </summary>
public sealed partial class LegacySite : IAsyncDisposable
{
    /// <summary>
    /// The password of the install wizard.
    /// </summary>
    public const string ConfigPassword = "upgrade-config";

    private const string IisExpress = @"C:\Program Files\IIS Express\iisexpress.exe";

    private readonly static HttpClient Http = new() { Timeout = TimeSpan.FromMinutes(10) };

    private Process process;

    private readonly string clr;

    private LegacySite(string folder, int port, string clr)
    {
        this.clr = clr;
        this.Folder = folder;
        this.BaseUrl = $"http://localhost:{port}/";
        this.Port = port;
    }

    /// <summary>
    /// Gets the folder of the site.
    /// </summary>
    public string Folder { get; }

    /// <summary>
    /// Gets the address of the site.
    /// </summary>
    public string BaseUrl { get; }

    private int Port { get; }

    /// <summary>
    /// Downloads the release (once, it is kept in the work folder) and installs it into a new folder,
    /// configured for the database.
    /// </summary>
    /// <param name="release">The release.</param>
    /// <param name="database">The database type.</param>
    /// <param name="connectionString">The connection string of the database for the old release.</param>
    /// <param name="port">The port of IIS Express.</param>
    public static async Task<LegacySite> CreateAsync(
        ForumRelease release,
        DatabaseType database,
        string connectionString,
        int port)
    {
        var package = await DownloadAsync(release, database);

        var folder = Path.Combine(SnapshotStore.WorkFolder, "sites", release.SnapshotName(database));

        if (Directory.Exists(folder))
        {
            Directory.Delete(folder, true);
        }

        await ZipFile.ExtractToDirectoryAsync(package, folder);

        Configure(folder, database, connectionString);

        if (release.MissingAssemblies.TryGetValue(database, out var packages))
        {
            foreach (var nugetPackage in packages)
            {
                AddBindingRedirect(folder, await AddAssemblyAsync(folder, nugetPackage));
            }
        }

        if (release.NetStandardReference.Contains(database))
        {
            AddNetStandardReference(folder);
        }

        return new LegacySite(folder, port, release.Clr);
    }

    /// <summary>
    /// Starts IIS Express and waits until the site answers.
    /// </summary>
    public async Task StartAsync()
    {
        if (!File.Exists(IisExpress))
        {
            Assert.Ignore($"IIS Express is not installed ({IisExpress}), the old releases cannot run.");
        }

        this.process = Process.Start(
            new ProcessStartInfo(IisExpress, $"/path:\"{this.Folder}\" /port:{this.Port} /clr:{this.clr} /systray:false")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            })!;

        this.process.OutputDataReceived += (_, e) => TestContext.Progress.WriteLine($"[iis] {e.Data}");
        this.process.ErrorDataReceived += (_, e) => TestContext.Progress.WriteLine($"[iis] {e.Data}");
        this.process.BeginOutputReadLine();
        this.process.BeginErrorReadLine();

        var timeout = DateTime.UtcNow.AddMinutes(2);

        while (true)
        {
            try
            {
                // the first request compiles the site
                await Http.GetAsync(this.BaseUrl + "install/default.aspx");
                return;
            }
            catch (HttpRequestException) when (DateTime.UtcNow < timeout && !this.process.HasExited)
            {
                await Task.Delay(TimeSpan.FromSeconds(1));
            }
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (this.process is { HasExited: false })
        {
            this.process.Kill(true);
            await this.process.WaitForExitAsync();
        }

        this.process?.Dispose();
    }

    private static async Task<string> DownloadAsync(ForumRelease release, DatabaseType database)
    {
        var asset = release.Assets[database];
        var file = Path.Combine(SnapshotStore.WorkFolder, "releases", asset);

        if (File.Exists(file))
        {
            return file;
        }

        if (release.Tag == null)
        {
            Assert.Ignore($"The package of {release.Version} is not on GitHub, copy it to {file}.");
        }

        Directory.CreateDirectory(Path.GetDirectoryName(file)!);

        var url = $"https://github.com/YAFNET/YAFNET/releases/download/{release.Tag}/{asset}";

        TestContext.Progress.WriteLine($"Downloading {url}");

        var bytes = await Http.GetByteArrayAsync(url);

        await File.WriteAllBytesAsync(file + ".part", bytes);

        File.Move(file + ".part", file);

        return file;
    }

    /// <summary>
    /// Copies the assembly (.NET Framework 4.6.2) of a NuGet package ("id/version") into the bin folder of the site,
    /// the package is downloaded once into the work folder.
    /// </summary>
    /// <returns>The assembly file.</returns>
    private static async Task<string> AddAssemblyAsync(string folder, string nugetPackage)
    {
        var (id, version) = (nugetPackage.Split('/')[0], nugetPackage.Split('/')[1]);
        var lowerId = id.ToLowerInvariant();
        var file = Path.Combine(SnapshotStore.WorkFolder, "releases", "nuget", $"{lowerId}.{version}.nupkg");

        if (!File.Exists(file))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);

            var bytes = await Http.GetByteArrayAsync(
                $"https://api.nuget.org/v3-flatcontainer/{lowerId}/{version}/{lowerId}.{version}.nupkg");

            await File.WriteAllBytesAsync(file, bytes);
        }

        await using var nupkg = await ZipFile.OpenReadAsync(file);

        var entry = nupkg.GetEntry($"lib/net462/{id}.dll")
                    ?? throw new InvalidOperationException($"{nugetPackage} has no assembly for .NET Framework 4.6.2.");

        var assembly = Path.Combine(folder, "Bin", $"{id}.dll");

        await entry.ExtractToFileAsync(assembly, true);

        return assembly;
    }

    /// <summary>
    /// Adds the reference to netstandard to the compilation of the pages.
    /// </summary>
    private static void AddNetStandardReference(string folder)
    {
        var webConfig = Path.Combine(folder, "web.config");
        var config = File.ReadAllText(webConfig);
        var compilation = CompilationRegex().Match(config);

        if (!compilation.Success)
        {
            throw new InvalidOperationException("The web.config has no empty compilation element.");
        }

        File.WriteAllText(
            webConfig,
            config.Replace(
                compilation.Value,
                $"""
                 {compilation.Value[..^2].TrimEnd()}>
                   <assemblies>
                     <add assembly="netstandard, Version=2.0.0.0, Culture=neutral, PublicKeyToken=cc7b13ffcd2ddd51" />
                   </assemblies>
                 </compilation>
                 """));
    }

    /// <summary>
    /// Redirects all versions of an added assembly to its version (the assembly version of a NuGet package is not
    /// always the one the other assemblies reference, e.g. 8.0.0.5 of System.Text.Json 8.0.5).
    /// </summary>
    private static void AddBindingRedirect(string folder, string assembly)
    {
        var name = System.Reflection.AssemblyName.GetAssemblyName(assembly);
        var token = Convert.ToHexStringLower(name.GetPublicKeyToken()!);
        var webConfig = Path.Combine(folder, "web.config");
        var config = File.ReadAllText(webConfig);

        if (config.Contains($"name=\"{name.Name}\""))
        {
            throw new InvalidOperationException($"The web.config already has a binding of {name.Name}.");
        }

        var binding =
            $"""
             <dependentAssembly>
               <assemblyIdentity name="{name.Name}" publicKeyToken="{token}" />
               <bindingRedirect oldVersion="0.0.0.0-{name.Version}" newVersion="{name.Version}" />
             </dependentAssembly>
             """;

        var start = config.IndexOf("<assemblyBinding", StringComparison.Ordinal);

        if (start < 0)
        {
            throw new InvalidOperationException("The web.config has no assembly bindings.");
        }

        var end = config.IndexOf('>', start) + 1;

        File.WriteAllText(webConfig, config.Insert(end, Environment.NewLine + binding));
    }

    /// <summary>
    /// Writes the web.config: the connection string and the password of the install wizard.
    /// </summary>
    private static void Configure(string folder, DatabaseType database, string connectionString)
    {
        var webConfig = Path.Combine(folder, "web.config");
        var yafnetConfig = Path.Combine(folder, "yafnet.config");

        if (File.Exists(yafnetConfig))
        {
            // 1.x: the connection string is in yafnet.config, the web.config of the package is used
            File.WriteAllText(
                yafnetConfig,
                ConnstrRegex().Replace(File.ReadAllText(yafnetConfig), $"<connstr>{connectionString}</connstr>"));

            return;
        }

        File.Copy(Path.Combine(folder, "recommended.web.config"), webConfig, true);

        var providerName = database switch
        {
            DatabaseType.SqlServer => "System.Data.SqlClient",
            DatabaseType.Sqlite => "System.Data.SQLite",
            DatabaseType.MySql => "MySql.Data.MySqlClient",
            DatabaseType.PostgreSQL => "Npgsql Data Provider",
            _ => throw new ArgumentOutOfRangeException(nameof(database))
        };

        var connectionStrings =
            $"""
             <connectionStrings>
               <add name="yafnet" connectionString="{connectionString}" providerName="{providerName}" />
             </connectionStrings>
             """;

        var config = File.ReadAllText(webConfig);

        if (config.Contains("configSource=\"db.config\""))
        {
            // 2.x: the connection strings and the app settings are in their own files
            File.WriteAllText(Path.Combine(folder, "db.config"), connectionStrings);
        }
        else
        {
            config = ConnectionStringsRegex().Replace(config, connectionStrings);
        }

        File.WriteAllText(webConfig, config);

        foreach (var file in new[] { webConfig, Path.Combine(folder, "app.config") }.Where(File.Exists))
        {
            var text = File.ReadAllText(file);

            if (ConfigPasswordRegex().IsMatch(text))
            {
                File.WriteAllText(
                    file,
                    ConfigPasswordRegex().Replace(text, $"<add key=\"YAF.ConfigPassword\" value=\"{ConfigPassword}\" />"));
            }
            else if (file == webConfig && !config.Contains("configSource=\"app.config\""))
            {
                File.WriteAllText(
                    file,
                    text.Replace(
                        "<appSettings>",
                        $"<appSettings>\r\n    <add key=\"YAF.ConfigPassword\" value=\"{ConfigPassword}\" />"));
            }
        }
    }

    [GeneratedRegex("<compilation [^>]*/>")]
    private static partial Regex CompilationRegex();

    [GeneratedRegex("<connstr>.*?</connstr>", RegexOptions.Singleline)]
    private static partial Regex ConnstrRegex();

    [GeneratedRegex("<connectionStrings>.*?</connectionStrings>", RegexOptions.Singleline)]
    private static partial Regex ConnectionStringsRegex();

    [GeneratedRegex("""<add\s+key="YAF\.ConfigPassword"\s+value="[^"]*"\s*/>""")]
    private static partial Regex ConfigPasswordRegex();
}
