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

namespace YAF.Types.Objects;

/// <summary>
/// The data of the user info card (shown on hover over a user name), returned by the api.
/// </summary>
[Serializable]
public class ForumUserInfo
{
    /// <summary>
    /// Gets or sets the user name.
    /// </summary>
    /// <value>
    /// The user name.
    /// </value>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the real name.
    /// </summary>
    /// <value>
    /// The real name.
    /// </value>
    public string RealName { get; set; }

    /// <summary>
    /// Gets or sets the URL of the avatar.
    /// </summary>
    /// <value>
    /// The URL of the avatar.
    /// </value>
    public string Avatar { get; set; }

    /// <summary>
    /// Gets or sets the interests.
    /// </summary>
    /// <value>
    /// The interests.
    /// </value>
    public string Interests { get; set; }

    /// <summary>
    /// Gets or sets the home page (only a web address, otherwise <see langword="null"/>).
    /// </summary>
    /// <value>
    /// The home page.
    /// </value>
    public string HomePage { get; set; }

    /// <summary>
    /// Gets or sets the formatted number of posts.
    /// </summary>
    /// <value>
    /// The number of posts.
    /// </value>
    public string Posts { get; set; }

    /// <summary>
    /// Gets or sets the reputation points with sign (only set if the user reputation is enabled).
    /// </summary>
    /// <value>
    /// The reputation points.
    /// </value>
    public string Points { get; set; }

    /// <summary>
    /// Gets or sets the name of the rank.
    /// </summary>
    /// <value>
    /// The name of the rank.
    /// </value>
    public string Rank { get; set; }

    /// <summary>
    /// Gets or sets the location.
    /// </summary>
    /// <value>
    /// The location.
    /// </value>
    public string Location { get; set; }

    /// <summary>
    /// Gets or sets the text with the join date (e.g. "Joined: ...").
    /// </summary>
    /// <value>
    /// The join date text.
    /// </value>
    public string Joined { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is online.
    /// </summary>
    /// <value>
    ///   <c>true</c> if online; otherwise, <c>false</c>.
    /// </value>
    public bool Online { get; set; }

    /// <summary>
    /// Gets or sets the HTML of the medals of the user.
    /// </summary>
    /// <value>
    /// The medals.
    /// </value>
    public string Medals { get; set; }

    /// <summary>
    /// Gets or sets the label of the posts ("Posts").
    /// </summary>
    /// <value>
    /// The label of the posts.
    /// </value>
    public string PostsText { get; set; }

    /// <summary>
    /// Gets or sets the label of the points ("Reputation"), not set when the reputation is off.
    /// </summary>
    /// <value>
    /// The label of the points.
    /// </value>
    public string PointsText { get; set; }

    /// <summary>
    /// Gets or sets the online status text ("User is Online", "User is Offline"), not set when the board doesn't
    /// show the online status.
    /// </summary>
    /// <value>
    /// The online status text.
    /// </value>
    public string StatusText { get; set; }

    /// <summary>
    /// Gets or sets the HTML of the achievements the user shows (the trophies), not set without featured achievements
    /// or when the achievements are off.
    /// </summary>
    /// <value>
    /// The trophies.
    /// </value>
    public string Achievements { get; set; }

    /// <summary>
    /// Gets or sets the text with the achievement points of the user (e.g. "120 points"), not set when the
    /// achievements are off.
    /// </summary>
    /// <value>
    /// The achievement points text.
    /// </value>
    public string AchievementPoints { get; set; }
}