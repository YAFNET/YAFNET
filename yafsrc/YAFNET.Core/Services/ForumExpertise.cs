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

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.Linq;

using ServiceStack.OrmLite;

using YAF.Types.Models;

/// <summary>
/// The expertise of a member in a forum in the last year: the replies of the member that were accepted as the answer
/// of a topic of another member and the reactions of other members to the posts of the member.
/// </summary>
/// <param name="UserID">The member.</param>
/// <param name="ForumID">The forum.</param>
/// <param name="Answers">The accepted answers.</param>
/// <param name="Reactions">The reactions of other members.</param>
public record ForumExpertise(int UserID, int ForumID, int Answers, int Reactions)
{
    /// <summary>
    /// Gets the score: an accepted answer counts <see cref="ForumExperts.AnswerWeight"/> reactions.
    /// </summary>
    public int Score => this.Answers * ForumExperts.AnswerWeight + this.Reactions;
}

/// <summary>
/// The experts of the forums: the members with the most accepted answers and reactions in a forum in the last year.
/// </summary>
public class ForumExperts(IServiceLocator serviceLocator) : IHaveServiceLocator
{
    /// <summary>
    /// The reactions an accepted answer counts.
    /// </summary>
    public const int AnswerWeight = 5;

    /// <summary>
    /// The score a member needs to be an expert of a forum.
    /// </summary>
    public const int MinScore = 10;

    /// <summary>
    /// The most experts of a forum.
    /// </summary>
    public const int MaxExperts = 5;

    /// <summary>
    /// The days that count.
    /// </summary>
    public const int Days = 365;

    /// <summary>
    /// The cache key of the experts of a forum.
    /// </summary>
    private const string CacheKey = "ForumExperts{0}";

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; } = serviceLocator;

    /// <summary>
    /// The experts of a forum, the best first (cached for an hour).
    /// </summary>
    /// <param name="forumId">The forum.</param>
    /// <returns>The experts.</returns>
    public List<ForumExpertise> GetExperts(int forumId)
    {
        return this.Get<IDataCache>().GetOrSet(
            string.Format(CacheKey, forumId),
            () => this.Compute(forumId, null, DateTime.UtcNow)
                .Where(e => e.Score >= MinScore)
                .OrderByDescending(e => e.Score).ThenByDescending(e => e.Answers).ThenBy(e => e.UserID)
                .Take(MaxExperts)
                .ToList(),
            TimeSpan.FromHours(1));
    }

    /// <summary>
    /// Removes the cached experts of a forum (after an answer was accepted or removed).
    /// </summary>
    /// <param name="forumId">The forum.</param>
    public void Reset(int forumId)
    {
        this.Get<IDataCache>().Remove(string.Format(CacheKey, forumId));
    }

    /// <summary>
    /// The expertise of a member in a forum, if the member is one of its experts.
    /// </summary>
    /// <param name="forumId">The forum.</param>
    /// <param name="userId">The member.</param>
    /// <returns>The expertise, or <see langword="null"/>.</returns>
    public ForumExpertise GetExpert(int forumId, int userId)
    {
        return this.GetExperts(forumId).Find(e => e.UserID == userId);
    }

    /// <summary>
    /// The forums a member is known for: the forums where the score of the member is high enough, the best first,
    /// only the forums the reader can read.
    /// </summary>
    /// <param name="userId">The member.</param>
    /// <param name="readerId">The reader.</param>
    /// <returns>The expertise by forum.</returns>
    public List<ForumExpertise> GetKnownFor(int userId, int readerId)
    {
        var readable = this.GetRepository<ActiveAccess>().Get(a => a.UserID == readerId && a.ReadAccess)
            .Select(a => a.ForumID).ToHashSet();

        return [.. this.Compute(null, userId, DateTime.UtcNow)
            .Where(e => e.Score >= MinScore && readable.Contains(e.ForumID))
            .OrderByDescending(e => e.Score).ThenBy(e => e.ForumID)
            .Take(MaxExperts)];
    }

    /// <summary>
    /// Computes the expertise of the members in the forums.
    /// </summary>
    /// <param name="forumId">Only this forum.</param>
    /// <param name="userId">Only this member.</param>
    /// <param name="now">The time (UTC).</param>
    /// <returns>The expertise of each member in each forum (with a score above zero).</returns>
    public List<ForumExpertise> Compute(int? forumId, int? userId, DateTime now)
    {
        var since = now.AddDays(-Days);

        // the accepted answers: a reply of another member than the starter
        var answers = this.GetRepository<Topic>().DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

                    expression.Join<Message>((t, m) => m.ID == t.AnswerMessageId).Join<Message, User>((m, u) => u.ID == m.UserID)
                        .Where<Topic, Message>(
                            (t, m) => t.TopicMovedID == null && (t.Flags & 8) != 8 && (m.Flags & 8) != 8
                                      && (m.Flags & 16) == 16 && m.UserID != t.UserID && m.Posted >= since)
                        .And<User>(u => (u.Flags & 4) != 4 && (u.Flags & 32) != 32);

                    if (forumId.HasValue)
                    {
                        expression.And(t => t.ForumID == forumId.Value);
                    }

                    if (userId.HasValue)
                    {
                        expression.And<Message>(m => m.UserID == userId.Value);
                    }

                    expression.Select<Topic, Message>((t, m) => new { t.ForumID, m.UserID });

                    return db.Connection.Select<(int ForumID, int UserID)>(expression);
                });

        // the reactions of other members
        var reactions = this.GetRepository<Thanks>().DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Thanks>();

                    expression.Join<Message>((r, m) => m.ID == r.MessageID).Join<Message, Topic>((m, t) => t.ID == m.TopicID)
                        .Join<Message, User>((m, u) => u.ID == m.UserID)
                        .Where<Thanks, Message, Topic>(
                            (r, m, t) => r.ThanksFromUserID != r.ThanksToUserID && r.ThanksToUserID == m.UserID
                                         && r.ThanksDate >= since && (m.Flags & 8) != 8 && (t.Flags & 8) != 8
                                         && t.TopicMovedID == null)
                        .And<User>(u => (u.Flags & 4) != 4 && (u.Flags & 32) != 32);

                    if (forumId.HasValue)
                    {
                        expression.And<Topic>(t => t.ForumID == forumId.Value);
                    }

                    if (userId.HasValue)
                    {
                        expression.And<Message>(m => m.UserID == userId.Value);
                    }

                    expression.Select<Topic, Message>((t, m) => new { t.ForumID, m.UserID });

                    return db.Connection.Select<(int ForumID, int UserID)>(expression);
                });

        var answerCounts = answers.GroupBy(a => a).ToDictionary(g => g.Key, g => g.Count());
        var reactionCounts = reactions.GroupBy(r => r).ToDictionary(g => g.Key, g => g.Count());

        return [.. answerCounts.Keys.Union(reactionCounts.Keys)
            .Select(k => new ForumExpertise(k.UserID, k.ForumID, answerCounts.GetValueOrDefault(k), reactionCounts.GetValueOrDefault(k)))];
    }
}
