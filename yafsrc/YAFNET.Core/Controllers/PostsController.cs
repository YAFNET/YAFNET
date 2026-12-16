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

using Microsoft.AspNetCore.Authorization;

namespace YAF.Core.Controllers;

using System;
using System.Collections.Generic;

using YAF.Core.BasePages;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Constants;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// The actions of the post buttons: mark as answer, mark as unread and wiki post.
/// </summary>
[EnableRateLimiting("fixed")]
[Authorize]
[Route("[controller]")]
public class PostsController : ForumBaseController
{
    /// <summary>
    /// Marks a post as the answer of its topic (a previous answer is unmarked), or unmarks it when it is the answer.
    /// Only the starter of the topic can call it, and not for an own post. The post must be one of the posts of the
    /// page the user is on (the page data of the session).
    /// </summary>
    /// <param name="m">The message id.</param>
    /// <returns>A redirect to the post.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("MarkAsAnswer/{m:int}")]
    public async Task<IActionResult> MarkAsAnswer(int m)
    {
        try
        {
            var messages = this.Get<ISessionService>().GetPageData<List<PagedMessage>>();

            var source = messages.Find(message => message.MessageID == m);

            if (source == null)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
            }

            // the flags of the page data can be outdated (e.g. the post was deleted by a moderator in the meantime),
            // writing them back would undo such changes
            var current = await this.GetRepository<Message>().GetByIdAsync(source.MessageID);

            if (current is null || current.MessageFlags.IsDeleted || this.PageBoardContext.IsGuest
                || this.PageBoardContext.MembershipUser == null
                || !this.PageBoardContext.PageUserID.Equals(source.TopicOwnerID)
                || source.UserID.Equals(this.PageBoardContext.PageUserID))
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Post,
                    new { m, name = source.Topic });
            }

            var messageFlags = new MessageFlags(current.Flags);

            if (messageFlags.IsAnswer)
            {
                // Remove Current Message
                messageFlags.IsAnswer = false;

                await this.GetRepository<Message>().UpdateFlagsAsync(source.MessageID, messageFlags.BitValue);

                await this.GetRepository<Topic>().RemoveAnswerMessageAsync(source.TopicID);
            }
            else
            {
                // Check for duplicates
                var answerMessageId = this.GetRepository<Topic>().GetAnswerMessage(source.TopicID);

                // the previous answer can be erased (then the topic got no new answer)
                var message = answerMessageId is null
                                  ? null
                                  : await this.GetRepository<Message>().GetByIdAsync(answerMessageId.Value);

                if (message != null)
                {
                    var oldMessageFlags = new MessageFlags(message.Flags) { IsAnswer = false };

                    await this.GetRepository<Message>().UpdateFlagsAsync(message.ID, oldMessageFlags.BitValue);
                }

                messageFlags.IsAnswer = true;

                await this.GetRepository<Topic>().SetAnswerMessageAsync(source.TopicID, source.MessageID);

                await this.GetRepository<Message>().UpdateFlagsAsync(source.MessageID, messageFlags.BitValue);
            }

            // the accepted answers make the experts of the forum
            this.Get<ForumExperts>().Reset(source.ForumID);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post,
                new { m, name = source.Topic });
        }
        catch (Exception)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
        }
    }

    /// <summary>
    /// Marks the topic as unread for the current user, like the reverse of reading it: from a post on (m), or the
    /// whole topic. The member gets back to the topics of the forum, opening the topic again jumps to the first unread
    /// post.
    /// </summary>
    /// <param name="t">The topic.</param>
    /// <param name="m">The first unread post, without it all posts of the topic are unread.</param>
    /// <returns>The redirect to the forum.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("MarkUnread/{t:int}")]
    public async Task<IActionResult> MarkUnread(int t, int? m = null)
    {
        var topic = this.PageBoardContext.PageTopic;

        // the page data of the topic (t) carries the access of its forum
        if (this.PageBoardContext.IsGuest || topic is null || topic.ID != t || !this.PageBoardContext.ForumReadAccess)
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        if (!await this.Get<IReadTrackCurrentUser>().MarkTopicUnreadAsync(topic.ForumID, t, m))
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Posts, new { t, name = topic.TopicName });
        }

        this.PageBoardContext.SessionNotify(this.GetText("POSTS", "MARKED_UNREAD"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Topics,
            new { f = topic.ForumID, name = this.PageBoardContext.PageForum.Name });
    }

    /// <summary>
    /// Makes a post a wiki post (the members who can reply in the forum can edit it) or a normal post again: the
    /// author or a moderator of the forum.
    /// </summary>
    /// <param name="m">The message id.</param>
    /// <returns>The redirect to the post.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("ToggleWiki/{m:int}")]
    public async Task<IActionResult> ToggleWiki(int m)
    {
        var message = await this.GetRepository<Message>().GetByIdAsync(m);

        // the access of the page is the access of the topic of the post (t of the form)
        if (message is null || message.TopicID != this.PageBoardContext.PageTopicID
                            || !WikiPostHelper.CanChangeWiki(this.PageBoardContext, message.UserID, message.MessageFlags))
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Post, new { m, name = "Topic" });
        }

        var flags = message.MessageFlags;

        flags.IsWiki = !flags.IsWiki;

        await this.GetRepository<Message>().UpdateFlagsAsync(message.ID, flags.BitValue);

        this.PageBoardContext.SessionNotify(
            this.GetText("POSTS", flags.IsWiki ? "WIKI_MADE" : "WIKI_REMOVED"),
            MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Post,
            new { m, name = this.PageBoardContext.PageTopic.TopicName });
    }
}