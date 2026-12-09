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

using System.Collections.Generic;

using YAF.Core.BasePages;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The attachments of the current user for the editor: the attachment list and the previews of <c>[attach]</c> BB codes.
/// </summary>
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class AttachmentController : ForumBaseController
{
    /// <summary>
    /// The most previews of one request.
    /// </summary>
    private const int MaxEditorPreviews = 50;

    /// <summary>
    /// Gets a page of the attachments of the current user for the attachment list of the editor (a click on an
    /// attachment inserts it). Guests get an empty list.
    /// </summary>
    /// <param name="pagedResults">
    /// The page number and the page size (1 to 100).
    /// </param>
    /// <returns>
    /// The attachments as <see cref="GridDataSet"/> with a preview image or a file icon for each.
    /// </returns>
    [ValidateAntiForgeryToken]
    [HttpPost("GetAttachments")]
    public IActionResult GetAttachments([FromBody] PagedResults pagedResults)
    {
        var userId = this.PageBoardContext.PageUserID;

        // all guests are the same user: the list would show the uploads of the other guests
        if (this.PageBoardContext.IsGuest)
        {
            return this.Ok(new GridDataSet { AttachmentList = [] });
        }

        // the values come from the client
        var pageSize = System.Math.Clamp(pagedResults.PageSize, 1, 100);
        var pageNumber = System.Math.Max(pagedResults.PageNumber, 0);

        var attachments = this.GetRepository<Attachment>().GetByUserPaged(userId, pageNumber, pageSize);

        var attachmentItems = new List<AttachmentItem>();

        attachments.ForEach(
            attach =>
                {
                    var url =
                        AttachmentLinkHelper.GetUrl(attach.ID, true);

                    var description = this.HtmlEncode($"{attach.FileName} ({attach.Bytes / 1024} kb)");

                    var iconImage = attach.FileName.IsImageName()
                                        ? $"""<img src="{url}" alt="{description}" title="{description}" class="img-fluid img-thumbnail me-1 attachments-preview" />"""
                                        : "<i class=\"far fa-file-alt attachment-icon\"></i>";

                    var attachment = new AttachmentItem
                                         {
                                             FileName = attach.FileName,
                                             OnClick = $"insertAttachment('{attach.ID}', '{url}')",
                                             IconImage = $"{iconImage}<span>{description}</span>"
                                         };

                    if (attach.FileName.IsImageName())
                    {
                        attachment.DataURL = url;
                    }

                    attachmentItems.Add(attachment);
                });

        return this.Ok(
            new GridDataSet
                {
                    PageNumber = pageNumber,
                    TotalRecords =
                        attachments.Count != 0
                            ? this.GetRepository<Attachment>().Count(a => a.UserID == userId)
                                .ToType<int>()
                            : 0,
                    PageSize = pageSize,
                    AttachmentList = attachmentItems
                });
    }

    /// <summary>
    /// Gets the previews of the attachments (<c>[attach]</c> BB codes) in the editor: only the user's own attachments,
    /// a post only shows the attachments of its author (the other ids stay BBCode in the editor).
    /// </summary>
    /// <param name="ids">
    /// The attachment ids, separated by commas.
    /// </param>
    /// <returns>
    /// The previews of the attachments of the user.
    /// </returns>
    [HttpGet("GetEditorPreviews")]
    public IActionResult GetEditorPreviews(string ids)
    {
        // all guests are the same user: they would see the uploads of the other guests
        if (this.PageBoardContext.IsGuest || ids.IsNotSet())
        {
            return this.Ok(new List<AttachmentPreview>());
        }

        // the values come from the client: whole numbers only, not too many
        var attachmentIds = ids.Split(',')
            .Select(id => int.TryParse(id.Trim(), out var value) ? value : 0)
            .Where(id => id > 0)
            .Distinct()
            .Take(MaxEditorPreviews)
            .ToList();

        if (attachmentIds.Count == 0)
        {
            return this.Ok(new List<AttachmentPreview>());
        }

        var userId = this.PageBoardContext.PageUserID;
        var imageLimit = this.PageBoardContext.BoardSettings.PictureAttachmentDisplayTreshold;

        var previews = this.GetRepository<Attachment>()
            .Get(a => attachmentIds.Contains(a.ID) && a.UserID == userId)
            .Select(
                a => new AttachmentPreview
                         {
                             Id = a.ID,
                             FileName = a.FileName,

                             // like the post: an image up to the size of the board setting
                             IsImage = a.FileName.IsImageName() && a.Bytes <= imageLimit,

                             // a preview is no download (the editor flag counts the download)
                             Url = AttachmentLinkHelper.GetUrl(a.ID, false)
                         })
            .ToList();

        return this.Ok(previews);
    }
}
