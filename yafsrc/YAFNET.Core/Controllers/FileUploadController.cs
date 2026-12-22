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

using SkiaSharp;

namespace YAF.Core.Controllers;

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

using Model;

using YAF.Core.Logger;
using YAF.Types.Models;
using YAF.Core.BasePages;
using YAF.Types.Objects;

/// <summary>
/// The upload of the attachments from the editor.
/// </summary>
[Route("api/[controller]")]
[EnableRateLimiting("fixed")]
public class FileUpload : ForumBaseController
{
    /// <summary>
    /// Uploads a file as attachment of the current user. Needs the upload access of the forum; the file extension must
    /// be allowed and match the content, and the file must not be larger than the board setting. Larger images are resized
    /// and saved as WebP. The file is saved in the database or in the uploads folder (board setting).
    /// </summary>
    /// <param name="file">The uploaded file.</param>
    /// <returns>The status of the upload: the name, size and id of the new attachment, or the error.</returns>
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<FilesUploadStatus>))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("Upload")]
    [ValidateAntiForgeryToken]
    public async Task<ActionResult<List<FilesUploadStatus>>> Upload([FromForm] IFormFile file)
    {
        var statuses = new List<FilesUploadStatus>();

        if (file == null)
        {
            statuses.Add(
                new FilesUploadStatus
                {
                    error = "No File"
                });

            return await Task.FromResult<ActionResult<List<FilesUploadStatus>>>(statuses);
        }

        var yafUserId = this.PageBoardContext.PageUserID;
        var uploadFolder = Path.Combine(
            this.Get<IWebHostEnvironment>().WebRootPath,
            this.Get<BoardFolders>().Uploads);

        if (!this.PageBoardContext.UploadAccess)
        {
            statuses.Add(
                new FilesUploadStatus
                    {
                        error = "Invalid File"
                    });

            return await Task.FromResult<ActionResult<List<FilesUploadStatus>>>(statuses);
        }

        try
        {
            // the setting can contain spaces and dots ("jpg, .png")
            var allowedExtensions = this.Get<BoardSettings>().AllowedFileExtensions.ToLower()
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(e => e.TrimStart('.')).ToList();

            var fileName = Path.GetFileName(file.FileName);

            var extension = Path.GetExtension(fileName).Replace(".", string.Empty).ToLower();

            if (!allowedExtensions.Contains(extension) || !MimeTypes.FileMatchContentType(file))
            {
                statuses.Add(
                    new FilesUploadStatus
                    {
                        error = "Invalid File"
                    });

                return await Task.FromResult<ActionResult<List<FilesUploadStatus>>>(statuses);
            }

            if (fileName.IsSet())
            {
                // Check for Illegal Chars
                if (!FileHelper.ValidateFileName(fileName))
                {
                    fileName = FileHelper.CleanFileName(fileName);
                }
            }
            else
            {
                statuses.Add(
                    new FilesUploadStatus
                    {
                        error = "File does not have a name"
                    });

                return await Task.FromResult<ActionResult<List<FilesUploadStatus>>>(statuses);
            }

            if (fileName.Length > 220)
            {
                fileName = fileName[^220..];
            }

            // verify the size of the attachment
            if (this.PageBoardContext.BoardSettings.MaxFileSize > 0
                && file.Length > this.PageBoardContext.BoardSettings.MaxFileSize)
            {
                statuses.Add(new FilesUploadStatus
                {
                    error = this.Get<ILocalization>().GetTextFormatted(
                                         "UPLOAD_TOOBIG",
                                         file.Length / 1024,
                                         this.Get<BoardSettings>().MaxFileSize / 1024)
                });

                return await Task.FromResult<ActionResult<List<FilesUploadStatus>>>(statuses);
            }

            MemoryStream resized = null;

            try
            {
                // resize image ?!
                using var img = SKBitmap.Decode(file.OpenReadStream());

                if (img != null && (img.Width > this.Get<BoardSettings>().ImageAttachmentResizeWidth
                    || img.Height > this.Get<BoardSettings>().ImageAttachmentResizeHeight))
                {
                    resized = ImageHelper.GetResizedImage(
                        img,
                        this.Get<BoardSettings>().ImageAttachmentResizeWidth,
                        this.Get<BoardSettings>().ImageAttachmentResizeHeight);
                }
            }
            catch (Exception)
            {
                resized = null;
            }

            int newAttachmentId;

            // resized images are stored as webp: name and content type must match, otherwise
            // the download check (MimeTypes.FileMatchContentType) rejects the attachment
            var contentType = file.ContentType;
            var fileLength = file.Length.ToType<int>();

            if (resized is not null)
            {
                fileName = Path.ChangeExtension(fileName, ".webp");
                contentType = "image/webp";
                fileLength = resized.Length.ToType<int>();
            }

            if (this.PageBoardContext.BoardSettings.UseFileTable)
            {
                if (resized is null)
                {
                    using var memoryStream = new MemoryStream();
                    await file.OpenReadStream().CopyToAsync(memoryStream);

                    newAttachmentId = this.GetRepository<Attachment>().Save(
                        yafUserId,
                        fileName,
                        fileLength,
                        contentType,
                        memoryStream.ToArray());
                }
                else
                {
                    newAttachmentId = this.GetRepository<Attachment>().Save(
                        yafUserId,
                        fileName,
                        fileLength,
                        contentType,
                        resized.ToArray());
                }
            }
            else
            {
                // check if Uploads folder exists
                if (!Directory.Exists(uploadFolder))
                {
                    Directory.CreateDirectory(uploadFolder);
                }

                if (resized is null)
                {
                    newAttachmentId = this.GetRepository<Attachment>().Save(
                        yafUserId,
                        fileName,
                        fileLength,
                        contentType);

                    await using var fileStream = new FileStream(
                        $"{uploadFolder}/u{yafUserId}-{newAttachmentId}.{fileName}.yafupload",
                        FileMode.Create);
                    await file.CopyToAsync(fileStream);
                }
                else
                {
                    newAttachmentId = this.GetRepository<Attachment>().Save(
                        yafUserId,
                        fileName,
                        fileLength,
                        contentType);

                    await using var fs = new FileStream($"{uploadFolder}/u{yafUserId}-{newAttachmentId}.{fileName}.yafupload", FileMode.Create, FileAccess.ReadWrite);
                    var bytes = resized.ToArray();
                    await fs.WriteAsync(bytes);
                }
            }

            var fullName = Path.GetFileName(fileName);
            statuses.Add(new FilesUploadStatus(fullName, fileLength, newAttachmentId));
        }
        catch (Exception ex)
        {
            statuses.Add(new FilesUploadStatus
                             {
                                 // the upload script shows the error as html
                                 error = System.Net.WebUtility.HtmlEncode(ex.Message)
                             });

            this.Get<ILogger<FileUpload>>().AttachmentUploadFailed(ex);
        }

        return await Task.FromResult<ActionResult<List<FilesUploadStatus>>>(this.Ok(statuses));
    }
}