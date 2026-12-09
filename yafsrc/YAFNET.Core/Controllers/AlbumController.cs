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

namespace YAF.Core.Controllers;

using System.Net;
using System.Collections.Generic;
using System.Web;

using YAF.Core.BasePages;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The albums of the current user: changes the album title and the image captions in place, and lists the album
/// images for the album image list of the editor.
/// </summary>
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class AlbumController : ForumBaseController
{
    /// <summary>
    /// Changes the title of an album of the current user (other albums are not changed). The title is saved HTML encoded;
    /// the placeholder text of an empty title is not saved.
    /// </summary>
    /// <param name="id">The album id.</param>
    /// <param name="value">The new title.</param>
    /// <returns>OK.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("ChangeAlbumTitle")]
    public IActionResult ChangeAlbumTitle([FromForm] int id, [FromForm] string value)
    {
        // stored html encoded, it has to fit into the column
        var newCaption = (value ?? string.Empty).Trim().EncodeToLength(HttpUtility.HtmlEncode, 255);

        if (newCaption.Equals(this.Get<ILocalization>().GetText("ALBUM_CHANGE_TITLE")))
        {
            return this.Ok();
        }

        this.Get<IAlbum>().ChangeAlbumTitle(id, newCaption);
        return this.Ok();
    }

    /// <summary>
    /// Changes the caption of an image in an album of the current user (other images are not changed). The caption is
    /// saved HTML encoded; the placeholder texts of an empty caption are not saved.
    /// </summary>
    /// <param name="id">The image id.</param>
    /// <param name="value">The new caption.</param>
    /// <returns>OK.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("ChangeImageCaption")]
    public IActionResult ChangeImageCaption([FromForm] int id, [FromForm] string value)
    {
        // stored html encoded, it has to fit into the column
        var newCaption = (value ?? string.Empty).Trim().EncodeToLength(HttpUtility.HtmlEncode, 255);

        if (newCaption.Equals(this.Get<ILocalization>().GetText("ALBUM_IMAGE_CHANGE_CAPTION"))
            || newCaption.Equals(this.Get<ILocalization>().GetText("ALBUM_IMAGE_CHANGE_CAPTION2")))
        {
            return this.Ok();
        }

        this.Get<IAlbum>().ChangeImageCaption(id, newCaption);

        return this.Ok();
    }

    /// <summary>
    /// Gets a page of the album images of the current user for the album image list of the editor
    /// (a click on an image inserts it as <c>[albumimg]</c> BB code).
    /// </summary>
    /// <param name="pagedResults">
    /// The page number and the page size (1 to 100).
    /// </param>
    /// <returns>
    /// The images as <see cref="GridDataSet"/> with a preview image for each.
    /// </returns>
    [ValidateAntiForgeryToken]
    [HttpPost("GetAlbumImages")]
    public IActionResult GetAlbumImages([FromBody] PagedResults pagedResults)
    {
        var userId = this.PageBoardContext.PageUserID;
        // the values come from the client
        var pageSize = System.Math.Clamp(pagedResults.PageSize, 1, 100);
        var pageNumber = System.Math.Max(pagedResults.PageNumber, 0);

        var albumImages = this.GetRepository<UserAlbumImage>().GetUserAlbumImagesPaged(
            userId,
            pageNumber,
            pageSize);

        var images = new List<AttachmentItem>();

        albumImages.ForEach(
            image =>
            {
                var url = this.Get<IUrlHelper>()
                    .Action("GetImagePreview", "Albums", new {imageId = image.ID});

                    // the caption is stored html encoded, encode it only once for the output
                    var caption = this.HtmlEncode(image.Caption.IsSet() ? WebUtility.HtmlDecode(image.Caption) : image.FileName);

                    var attachment = new AttachmentItem
                                         {
                                             FileName = image.FileName,
                                             OnClick = $"setStyle('albumimg', '{image.ID}')",
                                             IconImage =
                                                 $"""<img src="{url}" alt="{caption}" title="{caption}" class="img-fluid img-thumbnail me-1 attachments-preview" />""",
                                             DataURL = url
                                         };

                    images.Add(attachment);
                });

        return this.Ok(
            new GridDataSet
                {
                    PageNumber = pageNumber,
                    TotalRecords =
                        albumImages.HasItems()
                            ? this.GetRepository<UserAlbumImage>().GetUserAlbumImageCount(userId)
                            : 0,
                    PageSize = pageSize,
                    AttachmentList = images
                });
    }
}