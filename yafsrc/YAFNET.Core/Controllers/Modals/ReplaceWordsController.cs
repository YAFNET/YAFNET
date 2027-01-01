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

using System.Threading.Tasks;

namespace YAF.Core.Controllers.Modals;

using System;
using System.Data;

using Microsoft.Extensions.Logging;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Core.Helpers;
using YAF.Core.Logger;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Modals;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The dialogs of the admin page of the replace words: import and add or edit.
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_ReplaceWords)]
public class ReplaceWordsController : ForumBaseController
{
    /// <summary>
    /// Imports replace words from an uploaded XML file (a <c>YafReplaceWords</c> table with <c>badword</c> and
    /// <c>goodword</c> columns) into the current board; words that exist already are skipped. Only admins with access
    /// to the replace words page can call it.
    /// </summary>
    /// <param name="file">The uploaded XML file.</param>
    /// <returns>A message for the dialog: the number of imported words, or a warning or error when no file was chosen,
    /// the file has the wrong format or the import failed.</returns>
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
                    this.GetTextFormatted("MSG_IMPORTED_FAILEDX", file.ContentType),
                    MessageTypes.danger));
        }

        try
        {
            // import replace words...
            var replaceWords = new DataSet();
            replaceWords.ReadXml(file.OpenReadStream());

            if (replaceWords.Tables["YafReplaceWords"]?.Columns["badword"] == null
                || replaceWords.Tables["YafReplaceWords"].Columns["goodword"] == null)
            {
                return this.Ok(
                    new MessageModalNotification(
                        this.GetText("ADMIN_REPLACEWORDS_IMPORT", "MSG_IMPORTED_FAILED"),
                        MessageTypes.warning));
            }

            var importedCount = 0;

            var replaceWordsList = await this.GetRepository<ReplaceWords>().GetByBoardIdAsync();

            // import any extensions that don't exist (the good words are text, without html)...
            foreach (var row in replaceWords.Tables["YafReplaceWords"].Rows.Cast<DataRow>().Where(row => !replaceWordsList.Any(
                         w => w.BadWord == row["badword"].ToString()
                              && w.GoodWord == HtmlTagHelper.StripHtml(row["goodword"].ToString()))))
            {
                // add this (a bad word that is already a replace word is skipped)...
                // or is no valid regular expression (like in the editor)
                if (ValidationHelper.IsValidRegex(row["badword"].ToString().Trim()) && await this.GetRepository<ReplaceWords>().SaveAsync(
                        null,
                        row["badword"].ToString().Trim(),
                        HtmlTagHelper.StripHtml(row["goodword"].ToString())))
                {
                    importedCount++;
                }
            }

            return this.Ok(
                new MessageModalNotification(
                    importedCount > 0
                        ? string.Format(this.GetText("ADMIN_REPLACEWORDS_IMPORT", "MSG_IMPORTED"), importedCount)
                        : this.GetText("ADMIN_REPLACEWORDS_IMPORT", "MSG_NOTHING"),
                    MessageTypes.success));
        }
        catch (Exception x)
        {
            this.Get<ILogger<ReplaceWordsController>>().Failure(x, string.Format(this.GetText("ADMIN_REPLACEWORDS_IMPORT", "MSG_IMPORTED_FAILEDX"), x.Message));

            return this.Ok(
                new MessageModalNotification(
               string.Format(this.GetText("ADMIN_REPLACEWORDS_IMPORT", "MSG_IMPORTED_FAILEDX"), x.Message),
                MessageTypes.danger));
        }
    }

    /// <summary>
    /// Adds a replace word or changes an existing one. The bad word is a regular expression, HTML is removed from the
    /// good word. Only admins with access to the replace words page can call it.
    /// </summary>
    /// <param name="model">The bad word and the good word (id 0 adds a new one).</param>
    /// <returns>OK, or a warning message for the dialog when the bad word is no valid regular expression or already exists.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Edit")]
    public async Task<IActionResult> Edit([FromBody] ReplaceWordsEditModal model)
    {
        if (model.Id is 0)
        {
            model.Id = null;
        }

        // saved as it is checked (spaces around the word were saved too)
        model.BadWord = model.BadWord?.Trim();

        if (!ValidationHelper.IsValidRegex(model.BadWord))
        {
            return this.Ok(
                new MessageModalNotification(
                 this.GetText("ADMIN_REPLACEWORDS_EDIT", "MSG_REGEX_BAD"),
                MessageTypes.warning));
        }

        // the good word is text (it is encoded in the pages), html is removed
        if (!await this.GetRepository<ReplaceWords>()
                .SaveAsync(
                    model.Id,
                    model.BadWord,
                    HtmlTagHelper.StripHtml(model.GoodWord)))
        {
            return this.Ok(
                new MessageModalNotification(
                    this.GetText("ADMIN_REPLACEWORDS_EDIT", "MSG_EXIST"),
                    MessageTypes.warning));
        }

        return this.Ok();
    }
}