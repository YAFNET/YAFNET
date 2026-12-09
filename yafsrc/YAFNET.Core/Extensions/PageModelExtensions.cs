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

namespace YAF.Core.Extensions;

using System;
using System.Linq;

using Microsoft.AspNetCore.Mvc.RazorPages;

/// <summary>
/// Extensions for the <see cref="PageModel"/>.
/// </summary>
public static class PageModelExtensions
{
    /// <param name="pageModel">The page model.</param>
    extension(PageModel pageModel)
    {
        /// <summary>
        /// Registers a JavaScript block (in the temp data) that the next rendered page runs on startup.
        /// </summary>
        /// <param name="scriptBlock">The script block.</param>
        /// <returns>The page model.</returns>
        public PageModel RegisterJsBlock(string scriptBlock)
        {
            var tempData = pageModel.TempData;

            tempData["_jsBlock"] = scriptBlock;

            return pageModel;
        }

        /// <summary>
        /// Sets a toast message (in the temp data) that the next rendered page shows.
        /// </summary>
        /// <param name="type">
        /// The message type (e.g. <c>success</c> or <c>warning</c>).
        /// </param>
        /// <param name="body">
        /// The message text.
        /// </param>
        /// <returns>
        /// The page model.
        /// </returns>
        public PageModel ToastMessage(string type, string body)
        {
            var tempData = pageModel.TempData;

            tempData["_alert.type"] = type;
            tempData["_alert.body"] = body;

            return pageModel;
        }

        /// <summary>
        /// Sets a BootBox confirm dialog (in the temp data) that the next rendered page shows.
        /// </summary>
        /// <param name="title">
        /// The title.
        /// </param>
        /// <param name="text">
        /// The text.
        /// </param>
        /// <param name="yes">
        /// The text of the yes button.
        /// </param>
        /// <param name="no">
        /// The text of the no button.
        /// </param>
        /// <param name="link">
        /// The link that is opened when the user confirms.
        /// </param>
        /// <returns>
        /// The page model.
        /// </returns>
        public PageModel ConfirmModal(string title,
            string text,
            string yes,
            string no,
            string link)
        {
            var tempData = pageModel.TempData;

            tempData["_confirm.title"] = title;
            tempData["_confirm.text"] = text;
            tempData["_confirm.yes"] = yes;
            tempData["_confirm.no"] = no;
            tempData["_confirm.link"] = link;

            return pageModel;
        }

        /// <summary>
        /// Removes the posted values of a list from the model state, the inputs show the loaded list.
        /// The pagers send the form: without it the next page showed the posted ids and selection
        /// of the page before (and the selected items of the page before were deleted, exported...).
        /// </summary>
        /// <param name="listName">
        /// The name of the list property (e.g. "List" or "Input.Topics").
        /// </param>
        public void ClearPostedList(string listName)
        {
            foreach (var key in pageModel.ModelState.Keys
                         .Where(k => k.StartsWith($"{listName}[", StringComparison.Ordinal)).ToList())
            {
                pageModel.ModelState.Remove(key);
            }
        }
    }
}