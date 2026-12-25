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

namespace YAF.Core.Controllers;

using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;

using YAF.Core.Pwa;

/// <summary>
/// Serves the files of the progressive web app: the web manifest (with the name and description of the board),
/// the service worker script and the offline page.
/// </summary>
/// <param name="options">The options of the progressive web app.</param>
/// <param name="manifestProvider">Reads the web manifest.</param>
/// <param name="environment">The environment.</param>
[Route("/")]
public class PwaController(PwaOptions options, WebManifestProvider manifestProvider, IWebHostEnvironment environment)
    : Controller
{
    /// <summary>
    /// The script of the service worker (wwwroot/lib/serviceWorker.ts).
    /// </summary>
    private const string ServiceWorkerFile = "js/serviceWorker.min.js";

    /// <summary>
    /// The browsers keep the service worker and the web manifest for 30 days.
    /// </summary>
    private const string CacheControl = "max-age=2592000";

    /// <summary>
    /// Serves the service worker script; the version, the routes to pre-cache and the offline route are inserted
    /// into the script.
    /// </summary>
    /// <returns>The JavaScript of the service worker, or not found when the script is missing.</returns>
    [Route(PwaOptions.ServiceWorkerRoute)]
    [HttpGet]
    public async Task<IActionResult> ServiceWorkerAsync()
    {
        var file = environment.WebRootFileProvider.GetFileInfo(ServiceWorkerFile);

        if (!file.Exists)
        {
            return this.NotFound();
        }

        using var reader = new StreamReader(file.CreateReadStream());

        var script = await reader.ReadToEndAsync();

        var routes = options.RoutesToPreCache
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(route => JsonSerializer.Serialize(route));

        this.Response.Headers.CacheControl = CacheControl;

        return this.Content(
            script.Replace("{version}", options.CacheId)
                .Replace("{routes}", string.Join(",", routes))
                .Replace("{offlineRoute}", $"/{PwaOptions.OfflineRoute}"),
            "application/javascript; charset=utf-8");
    }

    /// <summary>
    /// Serves the offline page (<c>offline.html</c>) that the service worker shows when there is no connection.
    /// </summary>
    /// <returns>The HTML of the offline page.</returns>
    [Route(PwaOptions.OfflineRoute)]
    [HttpGet]
    public async Task<IActionResult> OfflineAsync()
    {
        await using var stream = typeof(PwaController).Assembly.GetManifestResourceStream("YAF.Core.Pwa.offline.html");
        using var reader = new StreamReader(stream);

        return this.Content(await reader.ReadToEndAsync(), "text/html; charset=utf-8");
    }

    /// <summary>
    /// Serves the web manifest with the name and the description of the current board.
    /// </summary>
    /// <returns>The web manifest as JSON.</returns>
    [Route(PwaOptions.WebManifestRoute)]
    [HttpGet]
    public IActionResult WebManifest()
    {
        var manifest = manifestProvider.GetManifest();

        manifest["name"] = BoardContext.Current.BoardSettings.Name;
        manifest["description"] = BoardContext.Current.BoardSettings.Description ?? string.Empty;

        this.Response.Headers.CacheControl = CacheControl;

        return this.Content(manifest.ToJsonString(), "application/manifest+json; charset=utf-8");
    }
}
