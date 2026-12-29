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

namespace YAF.Web.TagHelpers;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

/// <summary>
/// Finds the mirrored style sheets for right-to-left languages, created by the css build.
/// </summary>
internal static class MirroredStyleSheet
{
    /// <summary>
    /// The end of the name of a style sheet.
    /// </summary>
    private const string Extension = ".min.css";

    /// <summary>
    /// The end of the name of a mirrored style sheet.
    /// </summary>
    private const string MirroredExtension = ".rtl.min.css";

    /// <summary>
    /// Gets the files of the website.
    /// </summary>
    /// <param name="environment">The web host environment.</param>
    /// <param name="staticFiles">The options of the static files (a package can add its embedded files).</param>
    /// <returns>The files.</returns>
    public static IFileProvider Files(IWebHostEnvironment environment, IOptions<StaticFileOptions> staticFiles)
    {
        return staticFiles.Value.FileProvider ?? environment.WebRootFileProvider;
    }

    /// <summary>
    /// Finds the mirrored style sheet: <c>/css/forum.rtl.min.css</c> for <c>/css/forum.min.css</c>.
    /// </summary>
    /// <param name="address">The address of the style sheet (without a query string).</param>
    /// <param name="pathBase">The path of the application, the address can start with it.</param>
    /// <param name="files">The files of the website.</param>
    /// <returns>The address of the mirrored style sheet, or null if there is none (e.g. of an older theme).</returns>
    public static string Find(string address, PathString pathBase, IFileProvider files)
    {
        if (!address.StartsWith('/') || address.StartsWith("//")
                                     || !address.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)
                                     || address.EndsWith(MirroredExtension, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var mirrored = $"{address[..^Extension.Length]}{MirroredExtension}";

        // the address on the page has the path of the application (e.g. /forum/css/forum.min.css)
        var path = new PathString(mirrored).StartsWithSegments(pathBase, out var remaining) ? remaining.Value : mirrored;

        return files.GetFileInfo(path!).Exists ? mirrored : null;
    }
}
