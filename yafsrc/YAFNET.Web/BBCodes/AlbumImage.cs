/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Web.BBCodes;

using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Renders the <c>[albumimg]</c> BB code: a thumbnail of an album image that opens the full image in the lightbox.
/// </summary>
public class AlbumImage : BBCodeControl
{
    /// <summary>
    /// Renders the album image (the id between the tags) as a card with the thumbnail linked to the full image.
    /// Renders nothing if the id is no whole number, the image does not exist or the albums are disabled.
    /// </summary>
    /// <param name="stringBuilder">
    ///     The string builder the HTML is appended to.
    /// </param>
    public override Task RenderAsync(StringBuilder stringBuilder)
    {
        var imageId = HtmlTagHelper.StripHtml(this.Parameters["inner"]);

        // only whole numbers ("1.5" or a too big number counted as numeric and failed the post)
        if (!int.TryParse(imageId, out var id))
        {
            return Task.CompletedTask;
        }

        var albumImage = this.GetRepository<UserAlbumImage>().GetById(id);

        if (albumImage is null || !PageContext.BoardSettings.EnableAlbum)
        {
            return Task.CompletedTask;
        }

        // the caption is stored encoded, it is the caption of the image in the lightbox too
        var title = ReplaceTemplate.EncodeAttribute(
            HtmlEncode(
                albumImage.Caption.IsSet() ? HttpUtility.HtmlDecode(albumImage.Caption) : albumImage.FileName));

        stringBuilder.Append(
            $"""<div class="card post-image" style="max-width:{PageContext.BoardSettings.ImageThumbnailMaxWidth}px">""");

        stringBuilder.AppendFormat(
            """<a href="{0}" data-gallery="gallery-{2}" data-toggle="lightbox" title="{1}">""",
            this.Get<IUrlHelper>().Action("GetImage", "Albums", new { imageId }),
            title,
            this.MessageID.Value);

        stringBuilder.AppendFormat(
            """<img src="{0}" class="img-user-posted card-img-top" style="max-height:{2}px;max-width:{3}px;object-fit:contain" alt="{1}">""",
            this.Get<IUrlHelper>().Action("GetImagePreview", "Albums", new { imageId }),
            title,
            PageContext.BoardSettings.ImageThumbnailMaxHeight,
            PageContext.BoardSettings.ImageThumbnailMaxWidth);

        stringBuilder.Append(
            $"""<span class="post-image-footer"><span><i class="fa fa-magnifying-glass-plus"></i>&nbsp;{this.GetText("IMAGE_RESIZE_ENLARGE")}</span></span>""");

        stringBuilder.Append("</a></div>");

        return Task.CompletedTask;
    }
}