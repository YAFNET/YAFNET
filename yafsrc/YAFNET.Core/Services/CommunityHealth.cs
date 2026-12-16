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

using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// Computes the health of the community of a board: the topics waiting for a reply, the time to the first reply, the
/// activity compared with the period before and the regular posters who stopped posting.
/// </summary>
public class CommunityHealth(IServiceLocator serviceLocator) : IHaveServiceLocator
{
    /// <summary>
    /// The upper limits (in days) of the age buckets of the unanswered topics, the last bucket is older.
    /// </summary>
    public readonly static IReadOnlyList<int> AgeBuckets = [1, 3, 7, 30];

    /// <summary>
    /// The posts in the period before that make a member a regular.
    /// </summary>
    public const int RegularPosts = 5;

    /// <summary>
    /// The topics in the list of the waiting topics.
    /// </summary>
    private const int WaitingTopics = 10;

    /// <summary>
    /// The members in the list of the lapsing regulars.
    /// </summary>
    private const int LapsingMembers = 20;

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; } = serviceLocator;

    /// <summary>
    /// Computes the report.
    /// </summary>
    /// <param name="boardId">The board.</param>
    /// <param name="days">The days of the period (ending now).</param>
    /// <param name="now">The end of the period (UTC).</param>
    /// <returns>The report.</returns>
    public CommunityHealthReport GetReport(int boardId, int days, DateTime now)
    {
        var start = now.AddDays(-days);
        var previousStart = start.AddDays(-days);

        var forums = this.GetRepository<Forum>().DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Forum>();

                    expression.Join<Category>((f, c) => c.ID == f.CategoryID).Where<Category>(c => c.BoardID == boardId);

                    return db.Connection.Select(expression);
                }).ToDictionary(f => f.ID);

        var guests = this.GetRepository<User>()
            .Get(u => u.BoardID == boardId && (u.Flags & 4) == 4).Select(u => u.ID).ToHashSet();

        // the visible topics of the board, the new topics of both periods
        var topics = this.GetRepository<Topic>().DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Topic>();

                    expression.Join<Forum>((t, f) => f.ID == t.ForumID).Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                        .Where<Topic, Category>(
                            (t, c) => c.BoardID == boardId && t.TopicMovedID == null && (t.Flags & 8) != 8
                                      && (t.Posted >= previousStart || t.NumPosts == 1));

                    return db.Connection.Select(expression);
                });

        // the visible posts of both periods (as messages: the dates of a tuple would miss the date converter)
        var posts = this.GetRepository<Message>().DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

                    expression.Join<Topic>((m, t) => t.ID == m.TopicID).Join<Topic, Forum>((t, f) => f.ID == t.ForumID)
                        .Join<Forum, Category>((f, c) => c.ID == f.CategoryID)
                        .Where<Message, Category>(
                            (m, c) => c.BoardID == boardId && m.Posted >= previousStart && (m.Flags & 16) == 16
                                      && (m.Flags & 8) != 8)
                        .Select<Message>(m => new { m.TopicID, m.UserID, m.Posted, m.Position });

                    return db.Connection.Select<Message>(expression);
                });

        // the first reply of another member to each topic
        var starters = topics.ToDictionary(t => t.ID, t => t.UserID);

        var firstReplies = posts.Where(p => p.Position > 0 && starters.TryGetValue(p.TopicID, out var starter) && starter != p.UserID)
            .GroupBy(p => p.TopicID)
            .ToDictionary(g => g.Key, g => g.Min(p => p.Posted));

        var newMembers = this.GetRepository<User>()
            .Get(u => u.BoardID == boardId && u.Joined >= previousStart && (u.Flags & 4) != 4 && (u.Flags & 32) != 32);

        PeriodHealth Period(DateTime from, DateTime to)
        {
            var periodTopics = topics.Where(t => t.Posted >= from && t.Posted < to).ToList();
            var periodPosts = posts.Where(p => p.Posted >= from && p.Posted < to).ToList();
            var replyTimes = ReplyTimes(periodTopics, firstReplies);

            return new PeriodHealth(
                periodTopics.Count,
                periodPosts.Count(p => p.Position > 0),
                periodPosts.Where(p => !guests.Contains(p.UserID)).Select(p => p.UserID).Distinct().Count(),
                newMembers.Count(u => u.Joined >= from && u.Joined < to),
                replyTimes.Count,
                replyTimes.Count(time => time <= TimeSpan.FromDays(1)),
                Median(replyTimes));
        }

        var current = Period(start, now.AddSeconds(1));
        var previous = Period(previousStart, start);

        // the open topics without a reply, by age
        var unansweredTopics = topics
            .Where(t => t.NumPosts == 1 && !t.TopicFlags.IsLocked && forums.ContainsKey(t.ForumID) && t.Posted <= now)
            .ToList();

        var unanswered = new int[AgeBuckets.Count + 1];

        unansweredTopics.ForEach(t => unanswered[Bucket((now - t.Posted).TotalDays)]++);

        var waiting = unansweredTopics.Where(t => t.Posted >= start).OrderBy(t => t.Posted).Take(WaitingTopics).ToList();

        // the forums
        var forumHealth = topics.Where(t => t.Posted >= start && forums.ContainsKey(t.ForumID))
            .GroupBy(t => t.ForumID)
            .Select(
                g =>
                    {
                        var replyTimes = ReplyTimes(g, firstReplies);

                        return new ForumHealth(forums[g.Key], g.Count(), replyTimes.Count, Median(replyTimes));
                    })
            .OrderByDescending(f => f.Topics).ThenBy(f => f.Forum.Name)
            .ToList();

        // the regulars of the period before who did not post in the period
        var postedNow = posts.Where(p => p.Posted >= start).Select(p => p.UserID).ToHashSet();

        var regulars = posts.Where(p => p.Posted < start && !guests.Contains(p.UserID) && !postedNow.Contains(p.UserID))
            .GroupBy(p => p.UserID)
            .Where(g => g.Count() >= RegularPosts)
            .Select(g => (UserID: g.Key, Posts: g.Count(), LastPost: g.Max(p => p.Posted)))
            .OrderByDescending(r => r.Posts).ThenByDescending(r => r.LastPost)
            .Take(LapsingMembers)
            .ToList();

        var users = regulars.Count == 0
                        ? []
                        : this.GetRepository<User>().GetByIds(regulars.Select(r => r.UserID)).Where(u => !u.UserFlags.IsDeleted)
                            .ToDictionary(u => u.ID);

        var lapsing = regulars.Where(r => users.ContainsKey(r.UserID))
            .Select(r => new LapsingMember(users[r.UserID], r.Posts, r.LastPost))
            .ToList();

        return new CommunityHealthReport(days, current, previous, unanswered, waiting, forumHealth, lapsing);
    }

    /// <summary>
    /// The bucket of an age.
    /// </summary>
    /// <param name="days">The age in days.</param>
    /// <returns>The index of the bucket.</returns>
    public static int Bucket(double days)
    {
        for (var i = 0; i < AgeBuckets.Count; i++)
        {
            if (days < AgeBuckets[i])
            {
                return i;
            }
        }

        return AgeBuckets.Count;
    }

    /// <summary>
    /// The median of times.
    /// </summary>
    /// <param name="times">The times.</param>
    /// <returns>The median, or <see langword="null"/> without times.</returns>
    public static TimeSpan? Median(IReadOnlyList<TimeSpan> times)
    {
        if (times.Count == 0)
        {
            return null;
        }

        var sorted = times.OrderBy(t => t).ToList();
        var middle = sorted.Count / 2;

        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    /// <summary>
    /// The times from the start of the topics to their first reply of another member (topics without such a reply have
    /// no time).
    /// </summary>
    /// <param name="topics">The topics.</param>
    /// <param name="firstReplies">The first replies by topic.</param>
    /// <returns>The times.</returns>
    private static List<TimeSpan> ReplyTimes(IEnumerable<Topic> topics, Dictionary<int, DateTime> firstReplies)
    {
        return [.. topics.Where(t => firstReplies.ContainsKey(t.ID)).Select(t => firstReplies[t.ID] - t.Posted)];
    }
}
