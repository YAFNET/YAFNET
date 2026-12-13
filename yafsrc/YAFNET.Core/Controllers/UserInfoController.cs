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

namespace YAF.Core.Controllers;

using System;
using System.Threading.Tasks;
using System.Web;

using Microsoft.AspNetCore.OutputCaching;
using Microsoft.Extensions.Logging;

using Model;

using Types.Models;
using Types.Objects;

using YAF.Core.BasePages;
using YAF.Types.Attributes;

/// <summary>
/// The user info of the hover cards that are shown for the user names.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
public class UserInfo : ForumBaseController
{
    /// <summary>
    /// Gets the forum user info as JSON string for the hover cards
    /// </summary>
    /// <param name="userId">
    /// The user Id.
    /// </param>
    /// <returns>
    /// The user info (name, avatar, rank, location, posts, online state, medals, ...), or not found when the current user
    /// may not view profiles or the user does not exist.
    /// </returns>
    [ValidateAntiForgeryToken]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ForumUserInfo))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetUserInfo")]
    [OutputCache]
    public async Task<ActionResult<ForumUserInfo>> GetUserInfo(int userId)
    {
        try
        {
            // Check if user has access
            if (!this.Get<IPermissions>().Check(this.Get<BoardSettings>().ProfileViewPermissions))
            {
                return this.NotFound();
            }

            var user = await this.Get<IAspNetUsersHelper>().GetBoardUserAsync(userId);

            if (user == null || user.Item1.ID == 0)
            {
                return this.NotFound();
            }

            var avatarUrl = this.Get<IAvatars>().GetAvatarUrlForUser(user.Item1);

            avatarUrl = avatarUrl.IsNotSet()
                            ? this.Get<IUrlHelper>().Action(
                                "GetTextAvatar",
                                "Avatar",
                                new { userId })
                            : avatarUrl;

            var activeUsers = this.Get<IDataCache>().GetOrSet(
                Constants.Cache.UsersOnlineStatus,
                () => this.GetRepository<Active>().List(
                    this.Get<BoardSettings>().ShowCrawlersInActiveList,
                    this.Get<BoardSettings>().ActiveListTime),
                TimeSpan.FromMilliseconds(this.Get<BoardSettings>().OnlineStatusCacheTimeout));

#pragma warning disable S1125
            var userIsOnline = activeUsers.Exists(x => x.UserID == userId && x.IsActiveExcluded == false);

            var userName = user.Item1.DisplayOrUserName();

            userName = HttpUtility.HtmlEncode(userName);

            var location = user.Item2.Profile_Country.IsSet()
                               ? this.GetText(
                                   "COUNTRY", user.Item2.Profile_Country.Trim())
                               : user.Item2.Profile_Location;

            if (user.Item2.Profile_Region.IsSet() && user.Item2.Profile_Country.IsSet())
            {
                var tag = $"RGN_{user.Item2.Profile_Country.Trim()}_{user.Item2.Profile_Region}";

                location += $", {this.GetText("REGION", tag)}";
            }

            // country and region are stored as sent, an unknown value comes back as the missing text tag
            location = HttpUtility.HtmlEncode(location);

            var userInfo = new ForumUserInfo
                               {
                                   Name = userName,
                                   RealName = HttpUtility.HtmlEncode(user.Item2.Profile_RealName),
                                   Avatar = avatarUrl,
                                   Interests = HttpUtility.HtmlEncode(user.Item2.Profile_Interests),
                                   // only web addresses (the card shows it as link)
                                   HomePage = ValidationHelper.IsLinkUrl(user.Item2.Profile_Homepage)
                                                  ? HttpUtility.HtmlEncode(user.Item2.Profile_Homepage)
                                                  : null,
                                   Posts = $"{user.Item1.NumPosts:N0}",
                                   Rank = HttpUtility.HtmlEncode(user.Item3.Name),
                                   Location = location,
                                   Joined =
                                       $"{this.GetText("PROFILE", "JOINED")} {this.Get<IDateTimeService>().FormatDateLong(user.Item1.Joined)}",
                                   Online = userIsOnline,
                                   Medals = this.Get<IUserMedalService>().GetUserMedals(userId),
                                   PostsText = this.GetText("POSTS", "POSTS")
                               };

            if (this.Get<BoardSettings>().EnableUserReputation)
            {
                userInfo.Points = (user.Item1.Points > 0 ? "+" : string.Empty) + user.Item1.Points;
                userInfo.PointsText = this.GetText("POSTS", "REPUTATION");
            }

            // the card shows the status like the dot of the user link
            if (this.Get<BoardSettings>().ShowUserOnlineStatus)
            {
                userInfo.StatusText = this.GetText("POSTS", userIsOnline ? "USERONLINESTATUS" : "USEROFFLINESTATUS");
            }

            if (this.Get<BoardSettings>().EnableAchievements)
            {
                var achievements = this.Get<IAchievementService>();

                userInfo.AchievementPoints = string.Format(
                    this.GetText("ACHIEVEMENTS", "POINTS"),
                    achievements.GetUserPoints(userId).ToString("N0"));

                // the achievements the user shows (in the profile and with the posts), like the trophies of the post
                var featured = achievements.GetFeatured(userId);

                if (featured.Count > 0)
                {
                    var trophies = new StringBuilder();

                    featured.ForEach(
                        achievement =>
                        {
                            var name = HttpUtility.HtmlEncode(achievement.Name);
                            var icon = AchievementIcons.IsValid(achievement.Icon) ? achievement.Icon : AchievementIcons.Default;

                            trophies.Append(
                                $"<li><span class=\"achievement-trophy achievement-trophy-sm {HttpUtility.HtmlAttributeEncode(achievement.RarityClass)}\" aria-hidden=\"true\"><i class=\"fas fa-{icon}\"></i></span><span class=\"user-card-trophy-name\">{name}</span></li>");
                        });

                    userInfo.Achievements = $"<ul class=\"user-card-trophies\">{trophies}</ul>";
                }
            }

            return this.Ok(userInfo);
        }
        catch (Exception x)
        {
            this.Get<ILogger<UserInfo>>().Log(this.PageBoardContext.PageUserID, this, x, EventLogTypes.Information);

            return this.NotFound();
        }
    }
}