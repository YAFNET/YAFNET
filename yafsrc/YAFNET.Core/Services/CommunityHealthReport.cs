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

using YAF.Types.Models;

/// <summary>
/// The health of the community of a board in a period, compared with the period before it.
/// </summary>
/// <param name="Days">The days of the period.</param>
/// <param name="Current">The numbers of the period.</param>
/// <param name="Previous">The numbers of the period before.</param>
/// <param name="Unanswered">The open topics without a reply, by their age (the buckets of <see cref="CommunityHealth.AgeBuckets"/>).</param>
/// <param name="Waiting">The topics of the period that wait longest for a first reply.</param>
/// <param name="Forums">The forums with the topics of the period.</param>
/// <param name="Lapsing">The regular posters of the period before who did not post in the period.</param>
public record CommunityHealthReport(
    int Days,
    PeriodHealth Current,
    PeriodHealth Previous,
    int[] Unanswered,
    List<Topic> Waiting,
    List<ForumHealth> Forums,
    List<LapsingMember> Lapsing);

/// <summary>
/// The numbers of a period.
/// </summary>
/// <param name="Topics">The new topics.</param>
/// <param name="Replies">The replies.</param>
/// <param name="Posters">The members who wrote a post.</param>
/// <param name="NewMembers">The members who registered.</param>
/// <param name="Answered">The new topics that got a reply of another member.</param>
/// <param name="AnsweredWithinDay">The new topics that got a reply of another member within 24 hours.</param>
/// <param name="MedianFirstReply">The median time to the first reply of another member, <see langword="null"/> without replies.</param>
public record PeriodHealth(
    int Topics,
    int Replies,
    int Posters,
    int NewMembers,
    int Answered,
    int AnsweredWithinDay,
    TimeSpan? MedianFirstReply);

/// <summary>
/// The new topics of a forum in the period.
/// </summary>
/// <param name="Forum">The forum.</param>
/// <param name="Topics">The new topics.</param>
/// <param name="Answered">The topics that got a reply of another member.</param>
/// <param name="MedianFirstReply">The median time to the first reply.</param>
public record ForumHealth(Forum Forum, int Topics, int Answered, TimeSpan? MedianFirstReply);

/// <summary>
/// A regular poster of the period before who did not post in the period.
/// </summary>
/// <param name="User">The member.</param>
/// <param name="Posts">The posts in the period before.</param>
/// <param name="LastPost">The time of the last post.</param>
public record LapsingMember(User User, int Posts, DateTime LastPost);
