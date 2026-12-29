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

using System.IO;
using System.Net;
using System.Text.Encodings.Web;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Options;

/// <summary>
/// Loads the mirrored style sheet for a right-to-left language: <c>forum.rtl.min.css</c> instead of
/// <c>forum.min.css</c>. A style sheet without a mirrored file (e.g. of an older theme) is loaded as it is.
/// </summary>
/// <param name="serviceLocator">The service locator.</param>
/// <param name="environment">The web host environment.</param>
/// <param name="staticFiles">The options of the static files (a package can add its embedded files).</param>
/// <param name="fileVersionProvider">Adds the version to the address of a file.</param>
[HtmlTargetElement("link", Attributes = "[rel=stylesheet],href", TagStructure = TagStructure.WithoutEndTag)]
public class StyleSheetTagHelper(
    IServiceLocator serviceLocator,
    IWebHostEnvironment environment,
    IOptions<StaticFileOptions> staticFiles,
    IFileVersionProvider fileVersionProvider) : TagHelper, IHaveServiceLocator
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
    /// Gets the order: after the link tag helper of ASP.NET Core (-1000), which writes the address of the tag again.
    /// </summary>
    public override int Order => 0;

    /// <summary>
    ///   Gets the ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator => serviceLocator;

    /// <summary>
    /// Gets or sets the text direction of the page (<c>rtl</c> or <c>ltr</c>), if it is not set the direction of the
    /// language is used. The error page sets it, the language can not be read without the database.
    /// </summary>
    [HtmlAttributeName("page-direction")]
    public string PageDirection { get; set; }

    /// <summary>
    /// Gets or sets the view context.
    /// </summary>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; }

    /// <summary>
    /// Changes the address of the style sheet to the mirrored one for a right-to-left language.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <param name="output">
    /// The output.
    /// </param>
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (!output.Attributes.TryGetAttribute("href", out var attribute) || !this.IsRightToLeft())
        {
            return;
        }

        var address = attribute.Value switch
        {
            IHtmlContent content => WebUtility.HtmlDecode(GetText(content)),
            var value => value?.ToString()
        };

        if (address.IsNotSet())
        {
            return;
        }

        var file = address.Split('?')[0];

        if (!file.EndsWith(Extension, StringComparison.OrdinalIgnoreCase)
            || file.EndsWith(MirroredExtension, StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        var mirrored = $"{file[..^Extension.Length]}{MirroredExtension}";
        var pathBase = this.ViewContext.HttpContext.Request.PathBase;

        // the address on the page has the path of the application (e.g. /forum/css/forum.min.css)
        var path = mirrored.StartsWith('/') && new PathString(mirrored).StartsWithSegments(pathBase, out var remaining)
                       ? remaining.Value
                       : mirrored;

        if (!path.StartsWith('/') || path.StartsWith("//") || !this.Exists(path))
        {
            return;
        }

        var query = address[file.Length..];

        // the version (asp-append-version) is the one of the other file
        output.Attributes.SetAttribute(
            "href",
            query.Contains("v=") ? fileVersionProvider.AddFileVersionToPath(pathBase, mirrored) : $"{mirrored}{query}");
    }

    private static string GetText(IHtmlContent content)
    {
        using var writer = new StringWriter();

        content.WriteTo(writer, HtmlEncoder.Default);

        return writer.ToString();
    }

    private bool IsRightToLeft()
    {
        return this.PageDirection.IsSet()
                   ? this.PageDirection == "rtl"
                   : this.Get<ILocalization>().Culture.TextInfo.IsRightToLeft;
    }

    private bool Exists(string path)
    {
        return (staticFiles.Value.FileProvider ?? environment.WebRootFileProvider).GetFileInfo(path).Exists;
    }
}
