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

using Microsoft.AspNetCore.Http;

namespace YAF.Web.BBCodes;

using OEmbed.Core.Interfaces;

/// <summary>
/// Renders the <c>[media]</c> BB code: embeds the content of a URL (video, post, ...) through oEmbed.
/// </summary>
public partial class MediaBBCodeModule : BBCodeControl
{
    /// <summary>
    /// An iframe tag without a title attribute.
    /// </summary>
    [GeneratedRegex(@"<iframe(?![^>]*\stitle=)", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex IframeWithoutTitle();

    /// <summary>
    /// Renders the oEmbed HTML of the URL in a 16:9 <c>div</c> and adds a <c>title</c> to the frames without one.
    /// Renders nothing if the URL is not valid or the provider returns no usable result.
    /// </summary>
    /// <param name="stringBuilder">
    ///     The string builder the HTML is appended to.
    /// </param>
    public async override Task RenderAsync(StringBuilder stringBuilder)
    {
        var url = this.Parameters["inner"];

        if (!ValidationHelper.IsValidUrl(url))
        {
            return;
        }

        var result = await this.Get<IOEmbed>().EmbedAsync(url, this.Get<IHttpContextAccessor>().HttpContext.Request.Host.Host);

        if (result is null)
        {
            return;
        }

        string html;

        try
        {
            html = result.Render();
        }
        catch (InvalidOperationException)
        {
            // the provider sent a response without a known type and without html (the topic page failed)
            return;
        }

        stringBuilder.Append($"""
                              <div data-oembed-url="{ReplaceTemplate.EncodeAttribute(url)}" class="ratio ratio-16x9">
                              """);
        // the embedded frames (e.g. twitch) have no title, screen readers need it to announce the frame
        var title = ReplaceTemplate.EncodeAttribute(System.Net.WebUtility.HtmlEncode(result.Title ?? result.ProviderName ?? url));

        stringBuilder.Append(IframeWithoutTitle().Replace(html, $"<iframe title=\"{title}\""));

        stringBuilder.Append("</div>");
    }
}