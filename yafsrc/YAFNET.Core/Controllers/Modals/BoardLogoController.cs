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

namespace YAF.Core.Controllers.Modals;

using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using SkiaSharp;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Core.Helpers;
using YAF.Core.Services;
using YAF.Types.Attributes;
using YAF.Types.Objects;

/// <summary>
/// The dialog "Upload logo" of Admin > Board Settings: the logo is saved in the logos folder and becomes the logo
/// of the board, host admins can create the favicon and the app icons of the site from it.
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_Settings)]
public partial class BoardLogoController : ForumBaseController
{
    /// <summary>
    /// The largest logo file (5 MB).
    /// </summary>
    public const int MaxFileSize = 5 * 1024 * 1024;

    /// <summary>
    /// The largest width and height of a logo.
    /// </summary>
    public const int MaxSide = 5000;

    /// <summary>
    /// The image formats of a logo and their file extensions (no svg, it can carry scripts).
    /// </summary>
    private static readonly Dictionary<SKEncodedImageFormat, string> LogoFormats = new()
    {
        [SKEncodedImageFormat.Png] = ".png",
        [SKEncodedImageFormat.Jpeg] = ".jpg",
        [SKEncodedImageFormat.Gif] = ".gif",
        [SKEncodedImageFormat.Webp] = ".webp"
    };

    /// <summary>
    /// Uploads the logo.
    /// </summary>
    /// <param name="file">The logo file.</param>
    /// <param name="createAppIcons">Create the favicon and the app icons from the logo.</param>
    /// <param name="appIconBackground">The background color of the app icons (#rrggbb).</param>
    /// <returns>The url of the board settings, or a message when the logo is not saved.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Upload")]
    public async Task<IActionResult> Upload(
        [FromForm] IFormFile file,
        [FromForm] bool createAppIcons,
        [FromForm] string appIconBackground)
    {
        if (file is null || file.Length == 0)
        {
            return this.Ok(
                new MessageModalNotification(this.GetText("ATTACHMENTS", "SELECT_FILE"), MessageTypes.warning));
        }

        var tooBig = new MessageModalNotification(
            string.Format(
                this.GetText("ADMIN_BOARDSETTINGS", "MSG_LOGO_TOO_BIG"),
                MaxFileSize / 1024 / 1024,
                MaxSide),
            MessageTypes.danger);

        var invalid = new MessageModalNotification(
            this.GetText("ADMIN_BOARDSETTINGS", "MSG_LOGO_INVALID"),
            MessageTypes.danger);

        if (file.Length > MaxFileSize)
        {
            return this.Ok(tooBig);
        }

        byte[] data;

        await using (var stream = file.OpenReadStream())
        {
            using var memory = new MemoryStream();

            await stream.CopyToAsync(memory);

            data = memory.ToArray();
        }

        // the format is read from the file itself, not from its name or content type
        using var codec = SKCodec.Create(new MemoryStream(data));

        if (codec is null || !LogoFormats.TryGetValue(codec.EncodedFormat, out var extension))
        {
            return this.Ok(invalid);
        }

        if (codec.Info.Width > MaxSide || codec.Info.Height > MaxSide)
        {
            return this.Ok(tooBig);
        }

        using var logo = SKBitmap.Decode(data);

        if (logo is null)
        {
            return this.Ok(invalid);
        }

        var logosFolder = Path.Combine(this.Get<BoardInfo>().WebRootPath, this.Get<BoardFolders>().Logos);

        Directory.CreateDirectory(logosFolder);

        var fileName = GetLogoFileName(logosFolder, file.FileName, extension);

        await System.IO.File.WriteAllBytesAsync(Path.Combine(logosFolder, fileName), data);

        // the logo is saved with the board (like the save of the board settings)
        var boardSettings = this.Get<BoardSettingsService>().LoadBoardSettings(this.PageBoardContext.PageBoardID, null);

        boardSettings.ForumLogo = fileName;

        this.Get<BoardSettingsService>().SaveRegistry(boardSettings);

        var message = this.GetText("ADMIN_BOARDSETTINGS", "MSG_LOGO_UPLOADED");
        var messageType = MessageTypes.success;

        // the icons are the ones of the whole site (all boards)
        if (createAppIcons && this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            if (!SKColor.TryParse(appIconBackground, out var background))
            {
                background = SKColors.White;
            }

            try
            {
                AppIconHelper.CreateAppIcons(
                    logo,
                    background.WithAlpha(255),
                    Path.Combine(this.Get<BoardInfo>().WebRootPath, "assets"));

                message = $"{message} {this.GetText("ADMIN_BOARDSETTINGS", "MSG_ICONS_CREATED")}";
            }
            catch (Exception exception)
            {
                this.Get<ILogger<BoardLogoController>>().Error(exception, "Creating the app icons failed");

                message = $"{message} {this.GetText("ADMIN_BOARDSETTINGS", "MSG_ICONS_FAILED")}";
                messageType = MessageTypes.warning;
            }
        }

        // the page is loaded again with the new logo and shows the message
        this.PageBoardContext.SessionNotify(message, messageType);

        return this.Ok(this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Settings));
    }

    /// <summary>
    /// A file name for the uploaded logo in the logos folder: the name of the upload with only letters, digits,
    /// dashes and underscores, the extension of its image format and a number when the name is taken.
    /// </summary>
    /// <param name="folder">The logos folder.</param>
    /// <param name="uploadName">The name of the uploaded file.</param>
    /// <param name="extension">The extension.</param>
    /// <returns>The file name.</returns>
    public static string GetLogoFileName(string folder, string uploadName, string extension)
    {
        var name = UnsafeFileNameCharacters()
            .Replace(Path.GetFileNameWithoutExtension(uploadName ?? string.Empty), "-")
            .Trim('-');

        if (name.Length == 0)
        {
            name = "logo";
        }

        if (name.Length > 50)
        {
            name = name[..50];
        }

        var fileName = $"{name}{extension}";
        var number = 1;

        while (System.IO.File.Exists(Path.Combine(folder, fileName)))
        {
            fileName = $"{name}-{number++}{extension}";
        }

        return fileName;
    }

    /// <summary>
    /// The characters that are not used in the file name of a logo.
    /// </summary>
    [GeneratedRegex("[^A-Za-z0-9_-]+")]
    private static partial Regex UnsafeFileNameCharacters();
}
