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

using YAF.Core.BasePages;
using YAF.Core.Model;
using YAF.Types.Constants;
using YAF.Types.Models;

/// <summary>
/// The polls of the topics: votes and removes polls.
/// </summary>
[EnableRateLimiting("fixed")]
[Authorize]
[Route("[controller]")]
public class PollController : ForumBaseController
{
    /// <summary>
    /// Removes a poll from its topic. Admins, the moderators of the forum of the topic and the creator of the poll can call it.
    /// </summary>
    /// <param name="pollId">The poll identifier.</param>
    /// <returns>A redirect to the topic, or to the info page when the poll or its topic does not exist or the user may not remove it.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("RemovePoll/{pollId:int}")]
    public IActionResult RemovePoll(int pollId)
    {
        var poll = this.GetRepository<Poll>().GetById(pollId);

        if (poll is null)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Info,
                new { info = InfoMessage.Invalid.ToType<int>() });
        }

        var topic = this.GetRepository<Topic>().GetSingle(t => t.PollID == pollId);

        if (topic is null)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Info,
                new { info = InfoMessage.Invalid.ToType<int>() });
        }

        // moderator access of the forum the poll is in, not of the forum the request names
        var isTopicModerator = this.GetRepository<ActiveAccess>().Exists(
            x => x.UserID == this.PageBoardContext.PageUserID && x.ForumID == topic.ForumID && x.ModeratorAccess);

        if (!this.PageBoardContext.IsAdmin && !isTopicModerator && this.PageBoardContext.PageUserID != poll.UserID)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Info,
                new { info = InfoMessage.Invalid.ToType<int>() });
        }

        this.GetRepository<Poll>().Remove(poll.ID);

        this.PageBoardContext.SessionNotify(this.GetText("REMOVEPOLL_MSG"), MessageTypes.success);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new { t = topic.ID, name = topic.TopicName });
    }

    /// <summary>
    /// Votes for a choice of a poll. Needs the vote access to the forum of the topic; a user votes once per poll, or once
    /// per choice when the poll allows multiple choices. Locked topics and closed polls take no votes.
    /// </summary>
    /// <param name="choiceId">The choice identifier.</param>
    /// <param name="topicId">The topic identifier.</param>
    /// <param name="pollId">The poll identifier.</param>
    /// <param name="forumId">The forum identifier (must be the forum of the topic).</param>
    /// <returns>A redirect to the topic (with a message), or not found when the ids don't belong together or the user has no access to the forum.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Route("Vote/{choiceId:int}/{topicId:int}/{pollId:int}/{forumId:int}")]
    public async Task<IActionResult> Vote(int choiceId, int topicId, int pollId, int forumId)
    {
        if (!this.ModelState.IsValid)
        {
            return this.NotFound();
        }

        var poll = await this.GetRepository<Poll>().GetByIdAsync(pollId);
        var topic = await this.GetRepository<Topic>().GetByIdAsync(topicId);
        var choice = await this.GetRepository<Choice>().GetByIdAsync(choiceId);

        // the ids come from the client: the choice must belong to the poll, the poll to the topic
        // and the vote access is checked for the forum of the topic
        if (poll is null || topic is null || choice is null || choice.PollID != poll.ID || topic.PollID != poll.ID
            || topic.ForumID != forumId)
        {
            return this.NotFound();
        }

        var forumAccess = await this.GetRepository<ActiveAccess>()
            .GetSingleAsync(x => x.UserID == this.PageBoardContext.PageUserID && x.ForumID == topic.ForumID);

        if (forumAccess is null)
        {
            return this.NotFound();
        }

        var userPollVotes = this.GetRepository<PollVote>().VoteCheck(poll.ID, this.PageBoardContext.PageUserID);

        var isClosed = this.Get<PollService>().IsPollClosed(poll);

        // one vote per poll, or one vote per choice if the poll allows multiple choices
        var canVote = forumAccess.VoteAccess
                      && (userPollVotes.NullOrEmpty() || poll.PollFlags.AllowMultipleChoice
                          && userPollVotes.TrueForAll(v => choiceId != v.ChoiceID));

        var redirect = this.Get<ILinkBuilder>().Redirect(
            ForumPages.Posts,
            new {t = topic.ID, name = topic.TopicName});

        if (!canVote)
        {
            this.PageBoardContext.SessionNotify(
                this.GetText("WARN_ALREADY_VOTED"),
                MessageTypes.warning);
            return redirect;
        }

        if (topic.TopicFlags.IsLocked)
        {
            this.PageBoardContext.SessionNotify(
                this.GetText("WARN_TOPIC_LOCKED"),
                MessageTypes.warning);
            return redirect;
        }

        if (isClosed)
        {
            this.PageBoardContext.SessionNotify(
                this.GetText("WARN_POLL_CLOSED"),
                MessageTypes.warning);

            return redirect;
        }

        // only count the vote if it was recorded (the vote check is repeated right before the insert)
        if (this.GetRepository<PollVote>().Vote(
                choiceId,
                this.PageBoardContext.PageUserID,
                pollId,
                poll.PollFlags.AllowMultipleChoice))
        {
            await this.GetRepository<Choice>().VoteAsync(choiceId);
        }

        this.PageBoardContext.SessionNotify(this.GetText("INFO_VOTED"), MessageTypes.success);

        return redirect;
    }
}