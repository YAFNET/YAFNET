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

using ServiceStack.DataAnnotations;

namespace YAF.Types.Models;

/// <summary>
/// A class which represents the Activity table: an entry in the activity stream and the notifications of a user.
/// </summary>
[Serializable]
public class Activity : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the id of the user the activity belongs to (whose stream or notifications show it).
    /// </summary>
    [Index]
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the time of the activity.
    /// </summary>
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets or sets the kind of the activity as bit flags (see <see cref="YAF.Types.Flags.ActivityFlags"/>).
    /// </summary>
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the kind of the activity of the <see cref="Flags"/> column.
    /// </summary>
    [Ignore]
    public ActivityFlags ActivityFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the topic id.
    /// </summary>
    [Index]
    public int? TopicID { get; set; }

    /// <summary>
    /// Gets or sets the message id.
    /// </summary>
    [Index]
    public int? MessageID { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who caused the activity (e.g. who replied, quoted or reacted).
    /// </summary>
    public int? FromUserID { get; set; }

    /// <summary>
    /// Gets or sets the achievement the user has unlocked (activity <see cref="ActivityFlags.UnlockedAchievement"/>).
    /// </summary>
    public int? AchievementID { get; set; }

    /// <summary>
    /// Gets or sets the moderation action the notification is about (activities
    /// <see cref="ActivityFlags.ModerationAction"/> and <see cref="ActivityFlags.AppealDecided"/>).
    /// </summary>
    public int? ModerationActionID { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the activity is an unread notification.
    /// </summary>
    [Default(typeof(bool), "0")]
    public bool Notification { get; set; }
}