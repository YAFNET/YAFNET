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

namespace YAF.Types.Objects.Model;

/// <summary>
/// A friend of a user or a friend request, with the data of the other user.
/// </summary>
public class BuddyUser
{
    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    /// <value>The user identifier.</value>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the board identifier.
    /// </summary>
    /// <value>The board identifier.</value>
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the user name.
    /// </summary>
    /// <value>The user name.</value>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the display name.
    /// </summary>
    /// <value>The display name.</value>
    public string DisplayName { get; set; }

    /// <summary>
    /// Gets or sets the date the user joined the forum.
    /// </summary>
    /// <value>The join date.</value>
    public DateTime Joined { get; set; }

    /// <summary>
    /// Gets or sets the number of posts.
    /// </summary>
    /// <value>The number of posts.</value>
    public int NumPosts { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the friend request is approved.
    /// </summary>
    /// <value><c>true</c> if approved; otherwise, <c>false</c>.</value>
    public bool Approved { get; set; }

    /// <summary>
    /// Gets or sets the date of the friend request.
    /// </summary>
    /// <value>The date of the request.</value>
    public DateTime Requested { get; set; }

    /// <summary>
    /// Gets or sets the user style.
    /// </summary>
    /// <value>The user style.</value>
    public string UserStyle { get; set; }

    /// <summary>
    /// Gets or sets the date until the user is suspended.
    /// </summary>
    /// <value>The end of the suspension, or <see langword="null"/>.</value>
    public DateTime? Suspended { get; set; }

    /// <summary>
    /// Gets or sets the avatar (an url or the path of a gallery image).
    /// </summary>
    /// <value>The avatar.</value>
    public string Avatar { get; set; }

    /// <summary>
    /// Gets or sets the uploaded avatar image.
    /// </summary>
    /// <value>The image data, or <see langword="null"/>.</value>
    public byte[] AvatarImage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user has the activity stream turned on.
    /// </summary>
    /// <value><c>true</c> if the activity stream is on; otherwise, <c>false</c>.</value>
    public bool Activity { get; set; }
}