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


using System.Collections.Generic;

namespace YAF.Core.Controllers;

using System;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using YAF.Core.BasePages;
using YAF.Core.Filters;
using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The statistics of the charts on the admin dashboard.
/// </summary>
[Route("api/[controller]")]
[AdminAuthorization(ForumPages.Admin_Admin)]
public class Stats : ForumBaseController
{
    /// <summary>
    /// Gets the statistics of the board: the browsers, platforms and countries of the active users, the registrations
    /// by month, the posts and new topics of the last 30 days and the forums with the most posts in that time.
    /// Only admins with access to the admin dashboard can call it.
    /// </summary>
    /// <returns>The statistics, or not found when they could not be created.</returns>
    [CamelCaseOutput]
    [Produces(MediaTypeNames.Application.Json)]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(UserStats))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetUserStats")]
    public async Task<ActionResult<UserStats>> GetUserStats()
    {
        try
        {
           var activeUsers = await this.GetRepository<Active>().GetAsync(a => a.BoardID == this.Get<BoardSettings>().BoardId);

            var browsers = activeUsers
                .GroupBy(u => new { u.Browser })
                .Select(g => new StatsData { Label = g.Key.Browser, Data = g.Count() });

            var platforms = activeUsers
                .GroupBy(u => new { u.Platform })
                .Select(g => new StatsData { Label = g.Key.Platform, Data = g.Count() });

            IEnumerable<StatsData> countries = [];

            if(this.Get<IGeoIpCountryService>().DatabaseExists())
            {
                countries = activeUsers
                    .GroupBy(u => new { u.Country }).Where(g => g.Key.Country.IsSet())
                    .Select(g => new StatsData
                    {
                        Label = g.Key.Country.Equals("--") ? g.Key.Country : this.GetText(g.Key.Country),
                        Data = g.Count()
                    });
            }

            var users = await this.Get<IDataCache>().GetOrSetAsync(
                Constants.Cache.RegisteredUsersByMonth,
                () => this.GetRepository<User>().GetRegisteredUsersByMonthAsync(this.Get<BoardSettings>().BoardId));

            var registrations = users
                .GroupBy(u => new { u.Joined.Date.Year, u.Joined.Date.Month })
                .Select(g => new StatsData { Label = $"{ShortMonth(this.GetText("CALENDER", g.Key.Month.ToString()))} {g.Key.Year}", Data = g.Count() });

            // the posts and new topics of the last 30 days (cached for some minutes, a busy board has many posts)
            var boardId = this.Get<BoardSettings>().BoardId;
            var firstDay = DateTime.UtcNow.Date.AddDays(-(ActivityDays - 1));

            var posts = await this.Get<IDataCache>().GetOrSetAsync(
                $"{Constants.Cache.PostActivity}{boardId}",
                async () =>
                {
                    var messages = this.GetRepository<Message>();

                    return (await messages.GetPostTimesAsync(boardId, firstDay, false),
                        await messages.GetPostTimesAsync(boardId, firstDay, true),
                        await this.TopForumsAsync(await messages.GetPostForumsAsync(boardId, firstDay)));
                },
                TimeSpan.FromMinutes(10));

            var results = new UserStats
            {
                Browsers = browsers,
                Platforms = platforms,
                Countries = countries,
                Registrations = registrations,
                Posts = this.ByDay(posts.Item1, firstDay),
                Topics = this.ByDay(posts.Item2, firstDay),
                TopForums = posts.Item3
            };

            return this.Ok(results);
        }
        catch (Exception x)
        {
            this.Get<ILogger<Stats>>().Log(BoardContext.Current?.PageUserID, this, x, EventLogTypes.Information);

            return this.NotFound();
        }
    }

    /// <summary>
    /// The days of the activity chart.
    /// </summary>
    private const int ActivityDays = 30;

    /// <summary>
    /// Gets the forums with the most posts (the ten first), by the forum ids of the posts.
    /// </summary>
    /// <param name="forumIds">The forum id of every post.</param>
    /// <returns>The names of the forums and their posts.</returns>
    private async Task<List<StatsData>> TopForumsAsync(List<int> forumIds)
    {
        var top = forumIds.GroupBy(id => id)
            .Select(g => (ForumId: g.Key, Posts: g.Count()))
            .OrderByDescending(f => f.Posts)
            .Take(10)
            .ToList();

        var ids = top.Select(f => f.ForumId).ToList();

        var names = ids.Count == 0
            ? []
            : (await this.GetRepository<Forum>().GetAsync(f => ids.Contains(f.ID))).ToDictionary(f => f.ID, f => f.Name);

        return [.. top.Where(f => names.ContainsKey(f.ForumId))
            .Select(f => new StatsData { Label = names[f.ForumId], Data = f.Posts })];
    }

    /// <summary>
    /// Counts the times by day (UTC), every day of the chart has a value (also 0).
    /// </summary>
    /// <param name="times">The times.</param>
    /// <param name="firstDay">The first day.</param>
    /// <returns>The values of the days.</returns>
    private IEnumerable<StatsData> ByDay(List<DateTime> times, DateTime firstDay)
    {
        var counts = times.GroupBy(t => t.Date).ToDictionary(g => g.Key, g => g.Count());

        return Enumerable.Range(0, ActivityDays).Select(
            i =>
            {
                var day = firstDay.AddDays(i);

                return new StatsData
                {
                    Label = $"{day.Day} {ShortMonth(this.GetText("CALENDER", day.Month.ToString()))}",
                    Data = counts.GetValueOrDefault(day)
                };
            }).ToList();
    }

    /// <summary>
    /// Gets the first three characters of a month name (some languages have shorter names).
    /// </summary>
    /// <param name="monthName">The month name.</param>
    /// <returns>The short month name.</returns>
    private static string ShortMonth(string monthName)
    {
        return monthName.Length > 3 ? monthName[..3] : monthName;
    }
}
