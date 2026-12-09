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

namespace YAF.Core.Controllers;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Logging;

using Types.Models;

using YAF.Core.BasePages;
using YAF.Types.Attributes;

/// <summary>
/// The custom BB codes of the board for the editor (the editor adds them to its toolbar and commands).
/// </summary>
[Route("api/[controller]")]
public class CustomBBCodes : ForumBaseController
{
    /// <summary>
    /// Gets the custom BB codes of the board (without the internal <c>ALBUMIMG</c> and <c>ATTACH</c> codes).
    /// </summary>
    /// <returns>
    /// The name of each custom BB code and whether it is shown in the toolbar of the editor,
    /// or not found when there is no board context or the codes could not be loaded.
    /// </returns>
    [CamelCaseOutput]
    [Produces(MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(BBCode))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetList")]
    [OutputCache]
    public async Task<ActionResult<List<BBCode>>> GetList()
    {
        try
        {
            // Check if user has access
            if (BoardContext.Current == null)
            {
                return this.NotFound();
            }

            var customBbCodes =  await this.Get<IBBCodeService>().GetCustomBBCodesAsync();

            var list = customBbCodes.Where(e => e.Name != "ALBUMIMG" && e.Name != "ATTACH").Select(x=> new {x.Name, x.UseToolbar}).ToList();

            return this.Ok(list);
        }
        catch (Exception x)
        {
            this.Get<ILogger<CustomBBCodes>>().Log(BoardContext.Current?.PageUserID, this, x, EventLogTypes.Information);

            return this.NotFound();
        }
    }
}