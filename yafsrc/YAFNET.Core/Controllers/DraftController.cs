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
using System.Globalization;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Authorization;

using YAF.Core.BasePages;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The drafts of the post pages: the text of a new topic (forum "f") or of a reply (topic "t") is saved while the
/// user writes, and deleted when it is posted or discarded.
/// </summary>
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class DraftController : ForumBaseController
{
    /// <summary>
    /// The longest message of a draft when the board has no maximum post size.
    /// </summary>
    private const int MaxDraftLength = 1_000_000;

    /// <summary>
    /// Saves the draft of a new topic (forum "f") or of a reply (topic "t").
    /// </summary>
    /// <param name="draft">The text of the draft.</param>
    /// <returns>The "draft saved" text with the time.</returns>
    [ValidateAntiForgeryToken]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("Save")]
    public async Task<ActionResult<string>> Save([FromBody] DraftData draft)
    {
        if (draft is null || !this.CanWrite(out var forumId, out var topicId))
        {
            return this.NotFound();
        }

        var maxLength = this.PageBoardContext.BoardSettings.MaxPostSize > 0
                            ? this.PageBoardContext.BoardSettings.MaxPostSize
                            : MaxDraftLength;

        await this.GetRepository<Draft>().SaveDraftAsync(
            this.PageBoardContext.PageUserID,
            forumId,
            topicId,
            topicId.HasValue ? null : Truncate(draft.Subject, 100),
            topicId.HasValue ? null : Truncate(draft.Description, 255),
            Truncate(draft.Message, maxLength));

        return this.Ok(
            string.Format(
                CultureInfo.CurrentCulture,
                this.Get<ILocalization>().GetText("POSTMESSAGE", "DRAFT_SAVED"),
                this.Get<IDateTimeService>().FormatTime(DateTime.UtcNow)));
    }

    /// <summary>
    /// Deletes the draft of a new topic (forum "f") or of a reply (topic "t").
    /// </summary>
    /// <returns>The "draft discarded" text.</returns>
    [ValidateAntiForgeryToken]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("Delete")]
    public async Task<ActionResult<string>> Delete()
    {
        if (this.PageBoardContext.IsGuest)
        {
            return this.NotFound();
        }

        // the own draft can be deleted without the access to the forum (e.g. after the access was removed)
        if (this.PageBoardContext.PageTopicID > 0)
        {
            await this.GetRepository<Draft>().DeleteReplyDraftAsync(
                this.PageBoardContext.PageUserID,
                this.PageBoardContext.PageTopicID);
        }
        else if (this.PageBoardContext.PageForumID > 0)
        {
            await this.GetRepository<Draft>().DeleteTopicDraftAsync(
                this.PageBoardContext.PageUserID,
                this.PageBoardContext.PageForumID);
        }
        else
        {
            return this.NotFound();
        }

        return this.Ok(this.Get<ILocalization>().GetText("POSTMESSAGE", "DRAFT_DISCARDED"));
    }

    /// <summary>
    /// Cuts a text to its longest length.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="length">The longest length.</param>
    /// <returns>The text.</returns>
    private static string Truncate(string text, int length)
    {
        return text is not null && text.Length > length ? text[..length] : text;
    }

    /// <summary>
    /// Checks that the user can post the draft: a reply needs the reply access to the topic, a new topic the post
    /// access to the forum (locked topics and forums only for moderators).
    /// </summary>
    /// <param name="forumId">The forum of a new topic.</param>
    /// <param name="topicId">The topic of a reply.</param>
    /// <returns><see langword="true"/> if the user can write the draft.</returns>
    private bool CanWrite(out int? forumId, out int? topicId)
    {
        forumId = null;
        topicId = null;

        if (this.PageBoardContext.IsGuest)
        {
            return false;
        }

        var forum = this.PageBoardContext.PageForum;

        if (forum is null || forum.ID == 0)
        {
            return false;
        }

        var forumLocked = forum.ForumFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess;

        if (this.PageBoardContext.PageTopicID > 0)
        {
            var topic = this.PageBoardContext.PageTopic;

            if (topic is null || topic.ForumID != forum.ID || topic.TopicFlags.IsDeleted
                || !this.PageBoardContext.ForumReplyAccess || forumLocked
                || topic.TopicFlags.IsLocked && !this.PageBoardContext.ForumModeratorAccess)
            {
                return false;
            }

            topicId = topic.ID;
            return true;
        }

        if (!this.PageBoardContext.ForumPostAccess || forumLocked)
        {
            return false;
        }

        forumId = forum.ID;
        return true;
    }
}
