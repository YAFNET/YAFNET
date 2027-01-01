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

namespace YAF.Core.Controllers.Modals;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Modals;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The dialog of the admin page of the banned countries.
/// Implements the <see cref="ForumBaseController" />
/// </summary>
/// <seealso cref="ForumBaseController" />
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
[AdminAuthorization(ForumPages.Admin_BannedCountries)]
public class BannedCountryController : ForumBaseController
{
    /// <summary>
    /// Adds a banned country or changes an existing one. Only admins with access to the banned countries page can call it.
    /// </summary>
    /// <param name="model">The banned country (id 0 adds a new one).</param>
    /// <returns>OK, or a warning message for the dialog when the country is already banned.</returns>
    [ValidateAntiForgeryToken]
    [HttpPost("Edit")]
    public IActionResult Edit([FromBody] BannedCountryModal model)
    {
        if (model.Id is 0)
        {
            model.Id = null;
        }

        if (model.Country.IsNotSet())
        {
            return this.Ok(
                new MessageModalNotification(
                    this.GetText("ADMIN_BANNED_COUNTRIES_EDIT", "NEED_MASK"),
                    MessageTypes.warning));
        }

        if (!this.GetRepository<BannedCountry>().Save(
                model.Id,
                model.Country.Trim()))
        {
            return this.Ok(
                new MessageModalNotification(
                 this.GetText("ADMIN_BANNED_COUNTRIES", "MSG_EXIST"),
                MessageTypes.warning));
        }

        return this.Ok();
    }
}