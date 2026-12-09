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

using System;
using System.Threading.Tasks;

namespace YAF.Core.Controllers.Modals;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Types.Attributes;
using YAF.Types.Modals;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The dialog of the admin page of the custom profile fields (profile definitions).
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_ProfileDefinitions)]
public class ProfileDefinitionController : ForumBaseController
{
    /// <summary>
    /// Adds a profile definition or changes an existing one of the current board. Only admins with access to the
    /// profile definitions page can call it.
    /// </summary>
    /// <param name="model">The profile definition (id 0 adds a new one).</param>
    /// <returns>OK, a warning message for the dialog when the name is missing, or not found when the definition belongs to another board.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Edit")]
    public async Task<IActionResult> Edit([FromBody] EditProfileDefinitionModal model)
    {
        if (model.Id is 0)
        {
            model.Id = null;
        }

        // only definitions of the current board can be changed
        if (model.Id.HasValue && !await this.GetRepository<ProfileDefinition>().ExistsAsync(
                p => p.ID == model.Id.Value && p.BoardID == this.PageBoardContext.PageBoardID))
        {
            return this.NotFound();
        }

        if (model.Name.IsNotSet())
        {
            return this.Ok(
                new MessageModalNotification(
                    this.GetText("ADMIN_EDIT_PROFILEDEFINITION", "NEED_NAME"),
                    MessageTypes.warning));
        }

        await this.GetRepository<ProfileDefinition>().UpsertAsync(
            new ProfileDefinition
                {
                    BoardID = this.PageBoardContext.PageBoardID,
                    ID = model.Id ?? 0,
                    Name = model.Name.Trim(),
                    DataType = Enum.TryParse<DataType>(model.DataType, out var type) ? type.ToString() : nameof(DataType.Text),
                    // the form leaves out empty fields, the column is not nullable
                    DefaultValue = model.DefaultValue ?? string.Empty,
                    Length = Math.Max(model.Length, 0),
                    Required = model.Required,
                    ShowInUserInfo = model.ShowInUserInfo,
                    ViewPermission = Enum.IsDefined((ViewPermissions)model.ViewPermission)
                                         ? model.ViewPermission
                                         : (int)ViewPermissions.Everyone,
                    ShowOnRegisterPage = model.ShowOnRegisterPage
                });

        return this.Ok();
    }
}