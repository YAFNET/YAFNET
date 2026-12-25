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

using System;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.Options;

using YAF.Types.Objects;

/// <summary>
/// Adds the web manifest, the icons and the start screens of the app to the head of every page, and the
/// registration of the service worker to the end of the body.
/// </summary>
/// <param name="boardConfiguration">The board configuration.</param>
/// <param name="manifest">The web manifest.</param>
/// <param name="fileVersionProvider">Adds the version to the links of the images.</param>
public class PwaTagHelperComponent(
    IOptions<BoardConfiguration> boardConfiguration,
    WebManifestProvider manifest,
    IFileVersionProvider fileVersionProvider) : TagHelperComponent
{
    /// <summary>
    /// Gets the order, the tags are added after the ones of other components.
    /// </summary>
    public override int Order => 100;

    /// <summary>
    /// Adds the tags to the head and the body of the page.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <param name="output">The output.</param>
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        // inside of a host application that manages the accounts the forum is no app of its own: the scope of the
        // service worker would be the whole site. The push notifications register the service worker themselves.
        if (boardConfiguration.Value.HostManagesAccounts)
        {
            return;
        }

        if (string.Equals(context.TagName, "head", StringComparison.OrdinalIgnoreCase))
        {
            var themeColor = manifest.ThemeColor;

            if (themeColor.IsSet())
            {
                output.PostContent.AppendHtml(
                    $"<meta name=\"theme-color\" content=\"{HtmlEncoder.Default.Encode(themeColor)}\" />");
            }

            output.PostContent.AppendHtml(this.CreateHeadLinks());
        }
        else if (string.Equals(context.TagName, "body", StringComparison.OrdinalIgnoreCase))
        {
            // browsers have no service workers on pages without https (except on localhost)
            output.PostContent.AppendHtml(
                $"<script>'serviceWorker' in navigator && navigator.serviceWorker.register('/{PwaOptions.ServiceWorkerRoute}');</script>");
        }
    }

    private string CreateHeadLinks()
    {
        var links = new StringBuilder();

        links.Append($"<link rel=\"manifest\" href=\"/{PwaOptions.WebManifestRoute}\" />");
        links.Append("<meta name=\"mobile-web-app-capable\" content=\"yes\" />");

        foreach (var (width, height, pixelRatio) in AppIconHelper.SplashScreens)
        {
            // iOS always compares the size of the device in portrait orientation
            var device =
                $"(device-width: {width / pixelRatio}px) and (device-height: {height / pixelRatio}px) and (-webkit-device-pixel-ratio: {pixelRatio})";

            this.AppendSplashScreen(links, (width, height), $"{device} and (orientation: portrait)");
            this.AppendSplashScreen(links, (height, width), $"{device} and (orientation: landscape)");
        }

        links.Append($"<link rel=\"apple-touch-icon\" href=\"{this.AssetUrl(AppIconHelper.AppleIconFileName)}\" />");
        links.Append($"<link rel=\"shortcut icon\" href=\"{this.AssetUrl(AppIconHelper.FaviconFileName)}\" />");

        return links.ToString();
    }

    private void AppendSplashScreen(StringBuilder links, (int Width, int Height) size, string media)
    {
        links.Append(
            $"<link rel=\"apple-touch-startup-image\" href=\"{this.AssetUrl(AppIconHelper.SplashFileName(size.Width, size.Height))}\" media=\"{media}\" />");
    }

    /// <summary>
    /// Gets the url of an image with the version of the file: the images are created again from a new board logo,
    /// the browsers must not keep the old ones.
    /// </summary>
    private string AssetUrl(string fileName)
    {
        return fileVersionProvider.AddFileVersionToPath(PathString.Empty, $"/assets/{fileName}");
    }
}
