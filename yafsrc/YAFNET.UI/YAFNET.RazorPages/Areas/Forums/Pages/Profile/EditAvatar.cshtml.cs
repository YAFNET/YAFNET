/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Logging;

using SkiaSharp;

namespace YAF.Pages.Profile;

using System.Collections.Generic;
using System.IO;
using System.Linq;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.EventProxies;
using YAF.Types.Extensions;
using YAF.Types.Interfaces.Events;
using YAF.Types.Models;

/// <summary>
/// The User Modify Avatar page
/// </summary>
public class EditAvatarModel : ProfilePage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "EditAvatarModel" /> class.
    /// </summary>
    public EditAvatarModel()
        : base("EDIT_AVATAR", ForumPages.Profile_EditAvatar)
    {
    }

    /// <summary>a
    /// Gets or sets the gallery.
    /// </summary>
    /// <value>The gallery.</value>
    public List<SelectListItem> Gallery { get; set; }

    /// <summary>
    /// Gets or sets the upload.
    /// </summary>
    /// <value>The upload.</value>
    [BindProperty]
    public IFormFile Upload { get; set; }

    /// <summary>
    /// Gets or sets the avatar gallery.
    /// </summary>
    /// <value>The avatar gallery.</value>
    [BindProperty]
    public string AvatarGallery { get; set; }

    /// <summary>
    /// Gets or sets the avatar URL.
    /// </summary>
    /// <value>The avatar URL.</value>
    [BindProperty]
    public string AvatarUrl { get; set; } = string.Empty;

    /// <summary>
    /// Gets or sets a value indicating whether the user has an avatar (not the generated avatar with the initials).
    /// </summary>
    public bool HasAvatar { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("EDIT_AVATAR", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <returns>IActionResult.</returns>
    public IActionResult OnGet()
    {
        return this.LoadPage();
    }

    /// <summary>
    /// Delete Current Avatar
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostDeleteAvatarAsync()
    {
        await this.GetRepository<User>().DeleteAvatarAsync(this.PageBoardContext.PageUserID);

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.PageBoardContext.PageUserID));

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditAvatar);
    }

    /// <summary>
    /// Save selected Avatar from Gallery
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostGalleryAsync()
    {
        // only images of the avatar gallery can be selected
        if (this.AvatarGallery.IsNotSet()
            || !this.LoadAvatarGallery().Exists(item => item.Value.IsSet() && item.Value == this.AvatarGallery))
        {
            return this.LoadPage();
        }

        // save the avatar right now...
        await this.GetRepository<User>()
            .SaveAvatarAsync(this.PageBoardContext.PageUserID, this.AvatarGallery, null, null);

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.PageBoardContext.PageUserID));

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditAvatar);
    }

    /// <summary>
    /// Upload selected avatar
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostUploadUpdateAsync()
    {
        // the upload form is only shown with the avatar upload enabled
        if (!this.PageBoardContext.BoardSettings.AvatarUpload)
        {
            return this.LoadPage();
        }

        // without a file or with another file the page was shown again without a message
        if (this.Upload is null || this.Upload.FileName.Trim().Length <= 0)
        {
            this.PageBoardContext.Notify(this.GetText("EDIT_AVATAR", "NO_FILE"), MessageTypes.warning);
            return this.LoadPage();
        }

        if (!this.Upload.FileName.Trim().IsImageName())
        {
            this.PageBoardContext.Notify(this.GetText("EDIT_AVATAR", "INVALID_FILE"), MessageTypes.warning);
            return this.LoadPage();
        }

        long x = this.PageBoardContext.BoardSettings.AvatarWidth;
        long y = this.PageBoardContext.BoardSettings.AvatarHeight;
        var avatarSize = this.PageBoardContext.BoardSettings.AvatarSize;

        MemoryStream resizedImage = null;

        try
        {
            using var image = SKBitmap.Decode(this.Upload.OpenReadStream());

            if (image is null)
            {
                throw new InvalidOperationException("Invalid image file.");
            }

            if (image.Width > x || image.Height > y)
            {
                // shown after the redirect
                this.PageBoardContext.SessionNotify(
                    $"{this.GetTextFormatted("WARN_TOOBIG", x, y)} {this.GetTextFormatted("WARN_SIZE", image.Width, image.Height)} {this.GetText("EDIT_AVATAR", "WARN_RESIZED")}",
                    MessageTypes.warning);

                resizedImage = ImageHelper.GetResizedImage(image, x, y);
            }
            else if (avatarSize > 0 && this.Upload.Length > avatarSize)
            {
                // the file is too big (and not resized), the avatar is not saved
                this.PageBoardContext.Notify(
                    $"{this.GetTextFormatted("WARN_BIGFILE", avatarSize)} {this.GetTextFormatted("WARN_FILESIZE", this.Upload.Length)}",
                    MessageTypes.warning);

                return this.LoadPage();
            }

            // Delete old first...
            await this.GetRepository<User>().DeleteAvatarAsync(this.PageBoardContext.PageUserID);

            if (this.PageBoardContext.BoardSettings.UseFileTable)
            {
                await this.SaveAvatarToTableAsync(resizedImage);
            }
            else
            {
                await this.SaveAvatarToFolderAsync(resizedImage);
            }

            // clear the cache for this user...
            this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.PageBoardContext.PageUserID));

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Profile_EditAvatar);
        }
        catch (Exception exception)
        {
            this.Get<ILogger<EditAvatarModel>>().Error(exception, exception.Message);

            // image is probably invalid...
            this.PageBoardContext.Notify(this.GetText("EDIT_AVATAR", "INVALID_FILE"), MessageTypes.danger);

            return this.LoadPage();
        }
    }

    private PageResult LoadPage()
    {
        this.BindData();

        return this.Page();
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private void BindData()
    {
        var currentUser = this.PageBoardContext.PageUser;

        var avatars = this.LoadAvatarGallery();

        if (avatars.Count != 0)
        {
            this.Gallery = avatars;
        }

        var showNoAvatar = false;

        if (!currentUser.AvatarImage.IsNullOrEmptyField())
        {
            this.AvatarUrl = this.Get<IUrlHelper>().Action(
                "GetResponseLocalAvatar",
                "Avatar",
                new { userId = this.PageBoardContext.PageUserID, v = DateTime.Now.Ticks.ToString() });
        }
        else if (currentUser.Avatar.IsSet() && currentUser.Avatar.StartsWith('/'))
        {
            if (currentUser.Avatar.Contains(this.Get<BoardFolders>().Avatars))
            {
                var item = avatars.Find(x => x.Value == currentUser.Avatar);

                if (item != null)
                {
                    item.Selected = true;

                    this.AvatarUrl = currentUser.Avatar;
                }
                else
                {
                    showNoAvatar = true;
                }
            }
            else
            {
                this.AvatarUrl = currentUser.Avatar;
            }
        }
        else
        {
            showNoAvatar = true;
        }

        this.HasAvatar = !showNoAvatar;

        if (showNoAvatar)
        {
            this.AvatarUrl = this.Get<IUrlHelper>().Action(
                "GetTextAvatar",
                "Avatar",
                new { userId = this.PageBoardContext.PageUserID, v = DateTime.Now.Ticks.ToString() });
        }
    }

    /// <summary>
    /// Loads the avatar gallery.
    /// </summary>
    /// <returns>The avatar gallery list.</returns>
    private List<SelectListItem> LoadAvatarGallery()
    {
        var avatars = new List<SelectListItem>();

        if (!this.PageBoardContext.BoardSettings.AvatarGallery)
        {
            return avatars;
        }

        avatars.Add(new SelectListItem(this.GetText("OURAVATAR"), ""));

        var dir = new DirectoryInfo(
            Path.Combine(this.Get<BoardInfo>().WebRootPath, this.Get<BoardFolders>().Avatars));

        var files = dir.GetFiles("*.*").ToList();

        avatars.AddImageFiles(files, this.Get<BoardFolders>().Avatars);

        return avatars;
    }

    /// <summary>
    /// Saves the avatar to DB table.
    /// </summary>
    /// <param name="resized">The resized.</param>
    private async Task SaveAvatarToTableAsync(Stream resized)
    {
        if (resized is null)
        {
            using var image = SKBitmap.Decode(this.Upload.OpenReadStream());

            var memoryStream = new MemoryStream();

            ImageHelper.SaveAsWebp(image, memoryStream);

            await this.GetRepository<User>().SaveAvatarAsync(
                this.PageBoardContext.PageUserID,
                null,
                memoryStream,
                "image/webp");
        }
        else
        {
            await this.GetRepository<User>().SaveAvatarAsync(
                this.PageBoardContext.PageUserID,
                null,
                resized,
                "image/webp");
        }
    }

    /// <summary>
    /// Saves the avatar to folder.
    /// </summary>
    /// <param name="resized">The resized.</param>
    private async Task SaveAvatarToFolderAsync(MemoryStream resized)
    {
        var uploadFolderPath = Path.Combine(
            this.Get<IWebHostEnvironment>().WebRootPath,
            this.Get<BoardFolders>().Uploads);

        var extensionOld = Path.GetExtension(this.Upload.FileName);

        var fileName = Path.Combine(uploadFolderPath, this.Upload.FileName.Replace(extensionOld, ".webp"));

        var pos = fileName.LastIndexOfAny(['/', '\\']);

        if (pos >= 0)
        {
            fileName = fileName[(pos + 1)..];
        }

        // filename can be only 255 characters long (due to table column)
        if (fileName.Length > 255)
        {
            fileName = fileName[^255..];
        }

        var newFileName = $"{this.PageBoardContext.PageUserID}{Path.GetExtension(fileName)}";

        var filePath = Path.Combine(uploadFolderPath, newFileName);

        // Validate that the requested file stays inside the base directory (both full paths: the folder of a board
        // has a "/", the file was compared with its own full path and the upload failed on Windows)
        var folderFullPath = Path.GetFullPath(uploadFolderPath).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;

        if (!Path.GetFullPath(filePath).StartsWith(folderFullPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Access denied.");
        }

        // Delete old avatar
        if (System.IO.File.Exists(filePath))
        {
            System.IO.File.Delete(filePath);
        }

        if (resized is null)
        {
            using var avatarImage = SKBitmap.Decode(this.Upload.OpenReadStream());

            using var memory = new MemoryStream();

            await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.ReadWrite);
            ImageHelper.SaveAsWebp(avatarImage, memory);

            var bytes = memory.ToArray();
            await fs.WriteAsync(bytes);

            await this.GetRepository<User>().SaveAvatarAsync(
                this.PageBoardContext.PageUserID,
                this.Url.Content($"~/{this.Get<BoardFolders>().Uploads}/{newFileName}"),
                null,
                null);
        }
        else
        {
            await using var fs = new FileStream(filePath, FileMode.Create, FileAccess.ReadWrite);

            var bytes = resized.ToArray();
            await fs.WriteAsync(bytes);

            await this.GetRepository<User>().SaveAvatarAsync(
                this.PageBoardContext.PageUserID,
                this.Url.Content($"~/{this.Get<BoardFolders>().Uploads}/{newFileName}"),
                null,
                null);
        }
    }
}