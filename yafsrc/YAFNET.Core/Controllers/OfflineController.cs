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
using System.Linq;
using System.Web;

using Microsoft.AspNetCore.Authorization;

using YAF.Core.BasePages;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;

/// <summary>
/// The topics the browser keeps for reading offline: the watched topics of the user (the service worker of the
/// forum serves the saved print view of a topic when there is no connection).
/// </summary>
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class OfflineController : ForumBaseController
{
    /// <summary>
    /// The most topics that are kept for reading offline.
    /// </summary>
    public const int MaxTopics = 30;

    /// <summary>
    /// Gets the watched topics of the user that the browser keeps for reading offline (the ones with the newest
    /// posts, of forums the user can read), with the address of the topic and of its print view.
    /// </summary>
    /// <returns>The topics.</returns>
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(List<OfflineTopic>))]
    [HttpGet("Topics")]
    public ActionResult<List<OfflineTopic>> Topics()
    {
        // the saved copy is the print view of the topic
        if (this.PageBoardContext.IsGuest
            || !this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.PrintTopicViewPermissions))
        {
            return this.Ok(new List<OfflineTopic>());
        }

        var topics = this.GetRepository<Topic>().ListWatchedPaged(
            this.PageBoardContext.PageUserID,
            DateTimeHelper.SqlDbMinTime(),
            DateTime.UtcNow.AddDays(1),
            0,
            MaxTopics);

        var linkBuilder = this.Get<ILinkBuilder>();

        return this.Ok(
            topics.Select(
                t => new OfflineTopic(
                    t.TopicID,
                    HttpUtility.HtmlDecode(t.Subject),
                    t.ForumName,
                    t.LastPosted ?? t.Posted,
                    linkBuilder.GetTopicLink(t.TopicID, t.Subject),
                    linkBuilder.GetLink(ForumPages.PrintTopic, new { t = t.TopicID }))).ToList());
    }
}

/// <summary>
/// A topic the browser keeps for reading offline.
/// </summary>
/// <param name="Id">The id of the topic.</param>
/// <param name="Name">The name of the topic.</param>
/// <param name="Forum">The name of the forum.</param>
/// <param name="LastPosted">The time of the last post (a newer one: the saved copy is updated).</param>
/// <param name="Url">The address of the topic.</param>
/// <param name="PrintUrl">The address of the print view of the topic (the saved copy).</param>
public record OfflineTopic(int Id, string Name, string Forum, DateTime LastPosted, string Url, string PrintUrl);
