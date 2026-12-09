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

using System;

using Microsoft.Extensions.Logging;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Modals;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The dialogs of the admin page of the banned email addresses: import and add or edit.
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_BannedEmails)]
public class BannedEmailController : ForumBaseController
{
    /// <summary>
    /// Imports banned email addresses from a text file into the current board. Only admins with access to the banned email addresses page can call it.
    /// </summary>
    /// <param name="file">The uploaded file.</param>
    /// <returns>A message for the dialog: the number of imported entries, or a warning or error when no file was chosen,
    /// the file type is wrong or the import failed.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Import")]
    public async Task<IActionResult> Import([FromForm] IFormFile file)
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
             var importedCount = await this.Get<IDataImporter>().BannedEmailAddressesImportAsync(
                 this.PageBoardContext.PageBoardID,
                 file.OpenReadStream());

             return this.Ok(
                 new MessageModalNotification(
                importedCount > 0
                     ? string.Format(this.GetText("ADMIN_BANNEDEMAIL_IMPORT", "IMPORT_SUCESS"), importedCount)
                     : this.GetText("ADMIN_BANNEDEMAIL_IMPORT", "IMPORT_NOTHING"),
                 MessageTypes.success));
         }
         catch (Exception x)
         {
             this.Get<ILogger<BannedEmailController>>().Error(
                 x,
                 string.Format(this.GetText("ADMIN_BANNEDEMAIL_IMPORT", "IMPORT_FAILED"), x.Message));

             return this.Ok(
                 new MessageModalNotification(
                 string.Format(this.GetText("ADMIN_BANNEDEMAIL_IMPORT", "IMPORT_FAILED"), x.Message),
                 MessageTypes.danger));
         }
    }

    /// <summary>
    /// Adds a banned email address or changes an existing one. Only admins with access to the banned email addresses page can call it.
    /// </summary>
    /// <param name="model">The email mask (a regular expression; id 0 adds a new one) and the ban reason.</param>
    /// <returns>OK, or a warning message for the dialog when the mask is no valid regular expression or already exists.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Edit")]
    public IActionResult Edit([FromBody] BannedEmailEditModal model)
    {
        if (model.Id is 0)
        {
            model.Id = null;
        }

        // the masks are regular expressions
        if (!ValidationHelper.IsValidRegex(model.Mask?.Trim()))
        {
            return this.Ok(
                new MessageModalNotification(
                    this.GetText("ADMIN_REPLACEWORDS_EDIT", "MSG_REGEX_BAD"),
                    MessageTypes.warning));
        }

        if (!this.GetRepository<BannedEmail>().Save(
                model.Id,
                model.Mask.Trim(),
                model.BanReason.IsSet() ? model.BanReason.Trim() : model.BanReason))
        {
            return this.Ok(
                new MessageModalNotification(
                this.GetText("ADMIN_BANNEDEMAIL", "MSG_EXIST"),
                MessageTypes.warning));
        }

        return this.Ok();
    }
}