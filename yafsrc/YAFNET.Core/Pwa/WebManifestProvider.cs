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

namespace YAF.Core.Pwa;

using System.IO;
using System.Text.Json.Nodes;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Primitives;

/// <summary>
/// Reads the web manifest (<c>wwwroot/manifest.json</c>) and keeps it until the file changes. An application
/// without the file gets the manifest of the forum.
/// </summary>
public class WebManifestProvider
{
    private const string FileName = "manifest.json";

    private readonly IFileProvider files;

    private volatile JsonObject manifest;

    /// <summary>
    /// Initializes a new instance of the <see cref="WebManifestProvider"/> class.
    /// </summary>
    /// <param name="environment">The environment.</param>
    public WebManifestProvider(IWebHostEnvironment environment)
    {
        this.files = environment.WebRootFileProvider;

        ChangeToken.OnChange(() => this.files.Watch(FileName), () => this.manifest = null);
    }

    /// <summary>
    /// Gets the color of the title bar of the app, or null.
    /// </summary>
    public string ThemeColor => (string)this.Load()["theme_color"];

    /// <summary>
    /// Gets a copy of the web manifest with all of its members.
    /// </summary>
    /// <returns>The web manifest.</returns>
    public JsonObject GetManifest()
    {
        return this.Load().DeepClone().AsObject();
    }

    private JsonObject Load()
    {
        var current = this.manifest;

        if (current is not null)
        {
            return current;
        }

        var file = this.files.GetFileInfo(FileName);

        using var stream = file.Exists
            ? file.CreateReadStream()
            : typeof(WebManifestProvider).Assembly.GetManifestResourceStream("YAF.Core.Pwa.manifest.json");
        using var reader = new StreamReader(stream);

        current = JsonNode.Parse(reader.ReadToEnd()).AsObject();
        this.manifest = current;

        return current;
    }
}
