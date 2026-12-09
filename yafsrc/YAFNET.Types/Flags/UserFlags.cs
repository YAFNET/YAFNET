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
/// The flags of a user.
/// </summary>
[Serializable]
public class UserFlags : FlagsBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UserFlags"/> class.
    /// </summary>
    public UserFlags()
        : this(0)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UserFlags"/> class.
    /// </summary>
    /// <param name="flags">
    /// The flags to set.
    /// </param>
    public UserFlags(Flags flags)
        : this((int)flags)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UserFlags"/> class.
    /// </summary>
    /// <param name="bitValue">
    /// The bit value of the flags, a boxed <see cref="int"/>.
    /// </param>
    public UserFlags(object bitValue)
        : this((int)bitValue)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UserFlags"/> class.
    /// </summary>
    /// <param name="bitValue">
    /// The bit value of the flags.
    /// </param>
    public UserFlags(int bitValue)
        : base(bitValue)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="UserFlags"/> class.
    /// </summary>
    /// <param name="bits">
    /// The values of the bits, starting with the lowest bit; only the first 31 values are used.
    /// </param>
    public UserFlags(params bool[] bits)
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
        /// The user is a host administrator.
        /// </summary>
        IsHostAdmin = 1,

        /// <summary>
        /// The user is approved.
        /// </summary>
        IsApproved = 2,

        /// <summary>
        /// The user is the guest user.
        /// </summary>
        IsGuest = 4,

        /// <summary>
        /// The user is excluded from the captcha. Not in use.
        /// </summary>
        IsCaptchaExcluded = 8,

        /// <summary>
        /// The user is not shown in the list of active users.
        /// </summary>
        IsActiveExcluded = 16,

        /// <summary>
        /// The user is (soft) deleted.
        /// </summary>
        IsDeleted = 32,

        /// <summary>
        /// The profile or personal data of the user was changed.
        /// </summary>
        IsDirty = 64,

        /// <summary>
        /// The posts of the user must be approved by a moderator.
        /// </summary>
        Moderated = 128,

        /// <summary>
        /// The user turned off the "achievement unlocked" dialog (a setting of the user).
        /// </summary>
        AchievementPopupDisabled = 256

        /*  for future use
             xxxxx = 512
              */
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user is host administrator.
    /// </summary>
    public bool IsHostAdmin
    {
        // int value 1
        get => this[0];

        set => this[0] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user is approved.
    /// </summary>
    public bool IsApproved
    {
        // int value 2
        get => this[1];

        set => this[1] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether user is guest, i.e. not registered and logged in.
    /// </summary>
    public bool IsGuest
    {
        // int value 4
        get => this[2];

        set => this[2] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether user is excluded from the "Active Users" list on the forum pages.
    /// </summary>
    public bool IsActiveExcluded
    {
        // int value 16
        get => this[4];

        set => this[4] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether User is (soft) deleted.
    /// </summary>
    public bool IsDeleted
    {
        // int value 32
        get => this[5];

        set => this[5] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether a user profile/personal data was changed.
    /// The flag is set every time when a user profile changes.
    /// Used for portal integration.
    /// </summary>
    public bool IsDirty
    {
        // int value 64
        get => this[6];

        set => this[6] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the posts of the user must be approved by a moderator before they
    /// are published.
    /// </summary>
    public bool Moderated
    {
        // int value 128
        get => this[7];

        set => this[7] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the user turned off the "achievement unlocked" dialog,
    /// the unlocked achievements are only shown on the achievements page then.
    /// </summary>
    public bool IsAchievementPopupDisabled
    {
        // int value 256
        get => this[8];

        set => this[8] = value;
    }

    /// <summary>
    /// Converts a bit value to <see cref="UserFlags"/>.
    /// </summary>
    /// <param name="newBitValue">
    /// The bit value of the flags.
    /// </param>
    /// <returns>
    /// The flags with the bit value <paramref name="newBitValue"/>.
    /// </returns>
    public static implicit operator UserFlags(int newBitValue)
    {
        return new UserFlags(newBitValue);
    }

    /// <summary>
    /// Converts <see cref="Flags"/> values to <see cref="UserFlags"/>.
    /// </summary>
    /// <param name="flags">
    /// The flags to set.
    /// </param>
    /// <returns>
    /// The flags with the bits of <paramref name="flags"/> set.
    /// </returns>
    public static implicit operator UserFlags(Flags flags)
    {
        return new UserFlags(flags);
    }
}