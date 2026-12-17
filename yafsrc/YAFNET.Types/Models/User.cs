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

using System.Text.RegularExpressions;

using YAF.Types.Constants;
using YAF.Types.Extensions;

/// <summary>
/// A class which represents the User table: a user of a board (the forum data of the user, the login data is in <see cref="YAF.Types.Models.Identity.AspNetUsers"/>).
/// </summary>
[Serializable]
[UniqueConstraint(nameof(BoardID), nameof(Name))]
public class User : IEntity, IHaveBoardID, IHaveID
{
    /// <summary>
    /// Initializes a new instance of the <see cref="User"/> class.
    /// </summary>
    public User()
    {
        try
        {
            this.Points = 1;
            this.PageSize = 5;
            this.Activity = true;
        }
        catch (Exception)
        {
            this.UserFlags.IsGuest = true;
            this.ProviderUserKey = null;
            this.PageSize = 5;
            this.Activity = true;
        }
    }

    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [Alias("UserID")]
    [AutoIncrement]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    [Index]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the id of the ASP.NET Identity user (<see cref="YAF.Types.Models.Identity.AspNetUsers"/>).
    /// </summary>
    [StringLength(255)]
    [Index]
    public string ProviderUserKey { get; set; }

    /// <summary>
    /// Gets or sets the user name.
    /// </summary>
    [Required]
    [Index]
    [StringLength(255)]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the display name.
    /// </summary>
    [Required]
    [Index]
    [StringLength(255)]
    [Default("")]
    public string DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    [StringLength(255)]
    public string Email { get; set; }

    /// <summary>
    /// Gets or sets the time the user registered.
    /// </summary>
    [Required]
    [Index]
    public DateTime Joined { get; set; }

    /// <summary>
    /// Gets or sets the time of the last visit.
    /// </summary>
    [Required]
    public DateTime LastVisit { get; set; }

    /// <summary>
    /// Gets or sets the IP address of the last visit.
    /// </summary>
    [StringLength(39)]
    public string IP { get; set; }

    /// <summary>
    /// Gets or sets the number of posts.
    /// </summary>
    [Required]
    public int NumPosts { get; set; }

    /// <summary>
    /// Gets or sets the id of the time zone of the user.
    /// </summary>
    public string TimeZone { get; set; }

    /// <summary>
    ///   Gets the time zone of the user (the local time zone of the server when it is not set or not valid).
    /// </summary>
    [Ignore]
    public TimeZoneInfo TimeZoneInfo
    {
        get
        {
            TimeZoneInfo timeZoneInfo;

            try
            {
                var tz = this.TimeZone;

                if (Regex.IsMatch(tz, @"^[\-?\+?\d]*$",
                        RegexOptions.None,
                        Constants.RegexTimeout))
                {
                    return TimeZoneInfo.Local;
                }

                timeZoneInfo = TimeZoneInfo.FindSystemTimeZoneById(tz);
            }
            catch (Exception)
            {
                timeZoneInfo = TimeZoneInfo.Local;
            }

            return timeZoneInfo;
        }
    }

    /// <summary>
    /// Gets or sets the avatar (the URL or the file name of an avatar image).
    /// </summary>
    [StringLength(255)]
    public string Avatar { get; set; }

    /// <summary>
    /// Gets or sets the signature.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string Signature { get; set; }

    /// <summary>
    /// Gets or sets the uploaded avatar image, or <c>null</c>.
    /// </summary>
    public byte[] AvatarImage { get; set; }

    /// <summary>
    /// Gets or sets the MIME content type of the uploaded avatar image.
    /// </summary>
    [StringLength(50)]
    public string AvatarImageType { get; set; }

    /// <summary>
    /// Gets or sets the rank id.
    /// </summary>
    [References(typeof(Rank))]
    [Required]
    public int RankID { get; set; }

    /// <summary>
    /// Gets or sets the time until which the user is suspended, or <c>null</c>.
    /// </summary>
    public DateTime? Suspended { get; set; }

    /// <summary>
    /// Gets or sets the language file the user has chosen.
    /// </summary>
    [StringLength(50)]
    public string LanguageFile { get; set; }

    /// <summary>
    /// Gets or sets the theme the user has chosen.
    /// </summary>
    [StringLength(50)]
    public string ThemeFile { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the option to watch the topic is checked by default when the user posts.
    /// </summary>
    [Required]
    [Default(typeof(bool), "1")]
    public bool AutoWatchTopics { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user gets the daily digest email.
    /// </summary>
    [Required]
    [Default(typeof(bool), "0")]
    public bool DailyDigest { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user gets activity stream entries and notifications (mentions, quotes, replies to watched topics).
    /// </summary>
    [Required]
    [Default(typeof(bool), "1")]
    public bool Activity { get; set; }

    /// <summary>
    /// Gets or sets the email notification setting (a <see cref="UserNotificationSetting"/> value).
    /// </summary>
    [Default(10)]
    public int? NotificationType { get; set; }

    /// <summary>
    /// Gets the email notification setting of the <see cref="NotificationType"/> column.
    /// </summary>
    [Ignore]
    public UserNotificationSetting NotificationSetting
    {
        get
        {
            var value = this.NotificationType ?? 0;

            return value.ToEnum<UserNotificationSetting>();
        }
    }

    /// <summary>
    /// Gets or sets the state of the user as bit flags (see <see cref="YAF.Types.Flags.UserFlags"/>).
    /// </summary>
    [Required]
    [Default(0)]
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets the state of the <see cref="Flags"/> column.
    /// </summary>
    [Ignore]
    public UserFlags UserFlags
    {
        get => new(this.Flags);

        set => this.Flags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets what the user blocks (private messages, friend requests, emails) as bit flags (see <see cref="UserBlockFlags"/>).
    /// </summary>
    [Required]
    [Default(0)]
    public int BlockFlags { get; set; }

    /// <summary>
    /// Gets or sets what the user blocks, from the <see cref="BlockFlags"/> column.
    /// </summary>
    [Ignore]
    public UserBlockFlags Block
    {
        get => new(this.BlockFlags);

        set => this.BlockFlags = value.BitValue;
    }

    /// <summary>
    /// Gets or sets the reputation points.
    /// </summary>
    [Required]
    [Default(1)]
    public int Points { get; set; }

    /// <summary>
    /// Gets or sets the culture of the user (e.g. <c>en-US</c>).
    /// </summary>
    [StringLength(10)]
    public string Culture { get; set; }

    /// <summary>
    /// Gets or sets the CSS style of the user name (from the groups and the rank of the user).
    /// </summary>
    [Index]
    [StringLength(510)]
    public string UserStyle { get; set; }

    /// <summary>
    /// Gets or sets the reason of the suspension.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string SuspendedReason { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who suspended the user.
    /// </summary>
    [Required]
    [Default(0)]
    public int SuspendedBy { get; set; }

    /// <summary>
    /// Gets or sets the number of items per page in the lists of the user.
    /// </summary>
    [Required]
    [Default(5)]
    public int PageSize { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the dark or auto theme mode is selected (from the cookie, not stored).
    /// </summary>
    [Ignore]
    public bool DarkMode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this <see cref="User"/> is selected.
    /// </summary>
    /// <value><c>true</c> if selected; otherwise, <c>false</c>.</value>
    [Ignore]
    public bool Selected { get; set; }
}