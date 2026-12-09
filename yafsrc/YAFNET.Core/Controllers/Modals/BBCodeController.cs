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
using YAF.Types.Attributes;
using YAF.Types.Objects;

/// <summary>
/// The import dialog of the admin page of the BB code extensions.
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_BBCodes)]
public class BBCodeController : ForumBaseController
{
    /// <summary>
    /// Imports BB code extensions from an uploaded XML file into the current board. Only admins with access to
    /// the BB codes page can call it.
    /// </summary>
    /// <param name="file">The uploaded XML file.</param>
    /// <returns>A message for the dialog: the number of imported BB codes, or a warning or error when no file was chosen or the import failed.</returns>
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

        // an xml file can also be sent as application/xml (it was rejected)
        if (!file.ContentType.StartsWith("text") && !file.ContentType.Contains("xml", StringComparison.OrdinalIgnoreCase))
        {
            return this.Ok(
                new MessageModalNotification(
               this.GetTextFormatted("IMPORT_FAILED", file.ContentType),
                MessageTypes.danger));
        }

        try
        {
            var importedCount = await this.Get<IDataImporter>().BBCodeExtensionImportAsync(
                this.PageBoardContext.PageBoardID,
                file.OpenReadStream());

            return this.Ok(
                new MessageModalNotification(
                importedCount > 0
                    ? string.Format(this.GetText("ADMIN_BBCODE_IMPORT", "IMPORT_SUCESS"), importedCount)
                    : this.GetText("ADMIN_BBCODE_IMPORT", "IMPORT_NOTHING"),
                MessageTypes.success));
        }
        catch (Exception x)
        {
            this.Get<ILogger<BBCodeController>>().Error(
                x,
                string.Format(this.GetText("ADMIN_BBCODE_IMPORT", "IMPORT_FAILED"), x.Message));

            return this.Ok(
                new MessageModalNotification(
                string.Format(this.GetText("ADMIN_BBCODE_IMPORT", "IMPORT_FAILED"), x.Message),
                MessageTypes.danger));
        }
    }
}