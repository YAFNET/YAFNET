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

namespace YAF.Types.Flags;

/// <summary>
/// The flags of an activity (an entry of the activity stream and the notifications of a user): what happened.
/// </summary>
[Serializable]
public class ActivityFlags : FlagsBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ActivityFlags"/> class.
    /// </summary>
    public ActivityFlags()
        : this(0)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ActivityFlags"/> class.
    /// </summary>
    /// <param name="flags">
    /// The flags to set.
    /// </param>
    public ActivityFlags(Flags flags)
        : this((int)flags)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ActivityFlags"/> class.
    /// </summary>
    /// <param name="bitValue">
    /// The bit value of the flags, a boxed <see cref="int"/>.
    /// </param>
    public ActivityFlags(object bitValue)
        : base((int)bitValue)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ActivityFlags"/> class.
    /// </summary>
    /// <param name="bitValue">
    /// The bit value of the flags.
    /// </param>
    public ActivityFlags(int bitValue)
        : base(bitValue)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ActivityFlags"/> class.
    /// </summary>
    /// <param name="bits">
    /// The values of the bits, starting with the lowest bit; only the first 31 values are used.
    /// </param>
    public ActivityFlags(params bool[] bits)
        : base(bits)
    {
    }

    /// <summary>
    /// The single flags with their bit values, used for bit comparisons (e.g. in database queries).
    /// </summary>
    [Flags]
    public enum Flags
    {
        /// <summary>
        /// No flag is set.
        /// </summary>
        None = 0,

        /// <summary>
        /// The user created a topic.
        /// </summary>
        CreatedTopic = 1,

        /// <summary>
        /// The user posted a reply.
        /// </summary>
        CreatedReply = 8,

        /// <summary>
        /// The user was mentioned in a post.
        /// </summary>
        WasMentioned = 512,

        /// <summary>
        /// The user received thanks for a post.
        /// </summary>
        ReceivedThanks = 1024,

        /// <summary>
        /// The user thanked another user for a post.
        /// </summary>
        GivenThanks = 2048,

        /// <summary>
        /// A post of the user was quoted.
        /// </summary>
        WasQuoted = 4096,

        /// <summary>
        /// A reply was posted in a forum that the user watches.
        /// </summary>
        WatchForumReply = 8192,

        /// <summary>
        /// A reply was posted in a topic that the user watches.
        /// </summary>
        WatchTopicReply = 16384,

        /// <summary>
        /// The user became friends with another user.
        /// </summary>
        BecomeFriends = 32768,

        /// <summary>
        /// The user has unlocked an achievement (AchievementID).
        /// </summary>
        UnlockedAchievement = 65536,

        /// <summary>
        /// A moderator did something with a post, a topic or the account of the user (ModerationActionID).
        /// </summary>
        ModerationAction = 131072,

        /// <summary>
        /// The appeal of the user against a moderation action was decided (ModerationActionID).
        /// </summary>
        AppealDecided = 262144

        /* for future use
          xxxxxxxx = 524288
               */
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user created a topic.
    /// </summary>
    public virtual bool CreatedTopic
    {
        // int value 1
        get => this[0];

        set => this[0] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user posted a reply.
    /// </summary>
    public virtual bool CreatedReply
    {
        // int value 8
        get => this[3];

        set => this[3] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user was mentioned in a post.
    /// </summary>
    public virtual bool WasMentioned
    {
        // int value 512
        get => this[9];

        set => this[9] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user received thanks for a post.
    /// </summary>
    public virtual bool ReceivedThanks
    {
        // int value 1024
        get => this[10];

        set => this[10] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user thanked another user for a post.
    /// </summary>
    public virtual bool GivenThanks
    {
        // 2048
        get => this[11];

        set => this[11] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether a post of the user was quoted.
    /// </summary>
    public virtual bool WasQuoted
    {
        // int value 4096
        get => this[12];

        set => this[12] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether a reply was posted in a forum that the user watches.
    /// </summary>
    public virtual bool WatchForumReply
    {
        // int value 8192
        get => this[13];

        set => this[13] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether a reply was posted in a topic that the user watches.
    /// </summary>
    public virtual bool WatchTopicReply
    {
        // int value 16384
        get => this[14];

        set => this[14] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user became friends with another user.
    /// </summary>
    /// <value><c>true</c> if the user became friends with another user; otherwise, <c>false</c>.</value>
    public virtual bool BecomeFriends
    {
        // int value 32768
        get => this[15];

        set => this[15] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user has unlocked an achievement.
    /// </summary>
    public virtual bool UnlockedAchievement
    {
        // int value 65536
        get => this[16];

        set => this[16] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether a moderator did something with a post, a topic or the account of the user.
    /// </summary>
    public virtual bool ModerationAction
    {
        // int value 131072
        get => this[17];

        set => this[17] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the appeal of the user against a moderation action was decided.
    /// </summary>
    public virtual bool AppealDecided
    {
        // int value 262144
        get => this[18];

        set => this[18] = value;
    }
}