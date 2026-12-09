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

using System.Threading.Tasks;

namespace YAF.Core.Controllers.Modals;

using Microsoft.Extensions.Logging;

using System;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Modals;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The dialogs of the admin page of the banned IP addresses: import and add or edit.
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_BannedIps)]
public class BannedIpController : ForumBaseController
{
    /// <summary>
    /// Imports banned IP addresses from a text file into the current board. Only admins with access to the banned IP addresses page can call it.
    /// </summary>
    /// <param name="file">The uploaded file.</param>
    /// <returns>A message for the dialog: the number of imported entries, or a warning or error when no file was chosen,
    /// the file type is wrong or the import failed.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Import")]
    public async Task<IActionResult> Import([FromForm]IFormFile file)
    {
        // the dialog sends no file when none is chosen (it failed with a server error and reloaded the page)
        if (file is null || file.Length == 0)
        {
            return this.Ok(
                new MessageModalNotification(this.GetText("ATTACHMENTS", "SELECT_FILE"), MessageTypes.warning));
        }

        if (!file.ContentType.StartsWith("text"))
        {
            return this.Ok(
                new MessageModalNotification(
                 this.GetTextFormatted("IMPORT_FAILED", file.ContentType),
                MessageTypes.danger));
        }

        try
        {
            var importedCount = await this.Get<IDataImporter>().BannedIpAddressesImportAsync(
                this.PageBoardContext.PageBoardID,
                this.PageBoardContext.PageUserID,
                file.OpenReadStream());

            return this.Ok(
                new MessageModalNotification(
                importedCount > 0
                    ? string.Format(this.GetText("ADMIN_BANNEDIP_IMPORT", "IMPORT_SUCESS"), importedCount)
                    : this.GetText("ADMIN_BANNEDIP_IMPORT", "IMPORT_NOTHING"),
                MessageTypes.success));
        }
        catch (Exception x)
        {
            this.Get<ILogger<BannedIpController>>().Error(
                x,
                string.Format(this.GetText("ADMIN_BANNEDIP_IMPORT", "IMPORT_FAILED"), x.Message));

            return this.Ok(
                new MessageModalNotification(
               string.Format(this.GetText("ADMIN_BANNEDIP_IMPORT", "IMPORT_FAILED"), x.Message),
                MessageTypes.danger));
        }
    }

    /// <summary>
    /// Adds a banned IP address or mask or changes an existing one. Only admins with access to the banned IP addresses page can call it.
    /// </summary>
    /// <param name="model">The IP address or mask (e.g. <c>192.168.1.*</c>; id 0 adds a new one) and the ban reason.</param>
    /// <returns>OK, or a warning message for the dialog when the address is invalid or already exists.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Edit")]
    public IActionResult Edit([FromBody] BannedEmailEditModal model)
    {
        if (model.Id is 0)
        {
            model.Id = null;
        }

        model.Mask = model.Mask?.Trim();

        // ip addresses (v4 or v6) and masks like 192.168.1.*
        if (!IPHelper.IsValidBanMask(model.Mask))
        {
            return this.Ok(
                new MessageModalNotification(
                    this.GetText("ADMIN_BANNEDIP_EDIT", "INVALID_ADRESS"),
                    MessageTypes.warning));
        }

        if (!this.GetRepository<BannedIP>().Save(
                model.Id,
                model.Mask,
                model.BanReason.IsSet() ? model.BanReason.Trim() : model.BanReason,
                this.PageBoardContext.PageUserID))
        {
            return this.Ok(
                new MessageModalNotification(
               this.GetText("ADMIN_BANNEDIP", "MSG_EXIST"),
                MessageTypes.warning));
        }

        if (this.PageBoardContext.BoardSettings.LogBannedIP)
        {
            this.Get<ILogger<BannedIpController>>().Log(
                $"IP or mask {model.Mask} was saved by {this.PageBoardContext.PageUser.DisplayOrUserName()}.",
                EventLogTypes.IpBanSet);
        }

        return this.Ok();
    }
}