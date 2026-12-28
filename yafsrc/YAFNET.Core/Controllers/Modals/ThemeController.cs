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

namespace YAF.Core.Controllers.Modals;

using System;
using System.IO;
using System.Web;

using Microsoft.Extensions.Logging;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Core.Helpers;
using YAF.Core.Logger;
using YAF.Types.Attributes;
using YAF.Types.Objects;

/// <summary>
/// The dialog "Upload theme" of Admin > Themes.
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_Themes)]
public class ThemeController : ForumBaseController
{
    /// <summary>
    /// Installs a theme package (host admins only, the themes are the ones of all boards).
    /// </summary>
    /// <param name="file">The zip file with the theme.</param>
    /// <param name="replace">Replace an uploaded theme with the same name.</param>
    /// <returns>The url of the themes page, or a message when the theme is not installed.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Upload")]
    public IActionResult Upload([FromForm] IFormFile file, [FromForm] bool replace)
    {
        if (!this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            return this.Forbid();
        }

        if (file is null || file.Length == 0)
        {
            return this.Ok(
                new MessageModalNotification(this.GetText("ATTACHMENTS", "SELECT_FILE"), MessageTypes.warning));
        }

        if (file.Length > ThemePackageHelper.MaxFileSize)
        {
            return this.Error("MSG_TOO_BIG", (ThemePackageHelper.MaxFileSize / 1024 / 1024).ToString());
        }

        try
        {
            using var stream = new MemoryStream();

            file.CopyTo(stream);

            var (name, error) = ThemePackageHelper.Install(
                ThemePackageHelper.GetThemesFolder(this.PageBoardContext),
                stream.ToArray(),
                file.FileName,
                replace);

            if (error != null)
            {
                return this.Error(error, name);
            }

            this.PageBoardContext.SessionNotify(
                string.Format(this.GetText("ADMIN_THEMES", "MSG_UPLOADED"), name),
                MessageTypes.success);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // e.g. a folder without write access
            this.Get<ILogger<ThemeController>>().ThemeNotSaved(exception);

            return this.Error("MSG_FAILED", null);
        }

        return this.Ok(this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Themes));
    }

    /// <summary>
    /// Gets an error message for the dialog.
    /// </summary>
    /// <param name="tag">The tag of the message.</param>
    /// <param name="value">The value in the message (e.g. a file name of the package).</param>
    /// <returns>The message.</returns>
    private OkObjectResult Error(string tag, string value)
    {
        return this.Ok(
            new MessageModalNotification(
                string.Format(this.GetText("ADMIN_THEMES", tag), HttpUtility.HtmlEncode(value)),
                MessageTypes.danger));
    }
}
