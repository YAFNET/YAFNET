/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Types.Constants;

/// <summary>
/// Constants that are used in several places (cache keys, timeouts).
/// </summary>
public static class Constants
{
    /// <summary>
    ///   The default regex match timeout. The first match on a new compiled regex
    ///   includes JIT time, which alone can exceed a very short timeout on a slow or busy host.
    /// </summary>
    public readonly static TimeSpan RegexTimeout = TimeSpan.FromSeconds(1);

    /// <summary>
    ///   The session key of the "remember me" choice of the login while the two factor code is asked.
    /// </summary>
    public const string TwoFactorRememberMeSessionKey = "TwoFactorRememberMe";

    /// <summary>
    /// The keys of the data cache. A <c>{0}</c> in a key is replaced (e.g. with the user or board id).
    /// </summary>
    public struct Cache
    {
        /// <summary>
        ///   The cache key of the active discussions.
        /// </summary>
        public const string ActiveDiscussions = "ActiveDiscussions";

        /// <summary>
        ///   The user data which is not refreshed too often.
        /// </summary>
        public const string ActiveUserLazyData = "ActiveUserLazyData{0}";

        /// <summary>
        ///   The cache key of the banned IP addresses.
        /// </summary>
        public const string BannedIP = "BannedIP";

        /// <summary>
        ///   The cache key of the banned user agents.
        /// </summary>
        public const string BannedUserAgent = "BannedUserAgent";

        /// <summary>
        ///   The cache key of the banned countries.
        /// </summary>
        public const string BannedCountry = "BannedCountry";

        /// <summary>
        ///   The cache key of the board admins.
        /// </summary>
        public const string BoardAdmins = "BoardAdmins";

        /// <summary>
        ///   The cache key of the board settings.
        /// </summary>
        public const string BoardSettings = "BoardSettings";

        /// <summary>
        ///   The cache key of the board statistics.
        /// </summary>
        public const string BoardStats = "BoardStats";

        /// <summary>
        ///   The cache key of the user statistics of the board.
        /// </summary>
        public const string BoardUserStats = "BoardUserStats";

        /// <summary>
        ///   The cache key of the member statistics of the board.
        /// </summary>
        public const string BoardMembers = "BoardMembers";

        /// <summary>
        ///   The cache key of the first characters of the member names (the enabled letters of the members page).
        /// </summary>
        public const string MemberInitials = "MemberInitials";

        /// <summary>
        ///   The cache key of the custom BBCodes.
        /// </summary>
        public const string CustomBBCode = "CustomBBCode";

        /// <summary>
        ///   The cache key of the data of the user an admin edits (followed by the user id and the admin id).
        /// </summary>
        public const string EditUser = "EditUser{0}";

        /// <summary>
        ///   The cache key of the custom profile data of a user.
        /// </summary>
        public const string UserCustomProfileData = "UserCustomProfileData{0}";

        /// <summary>
        ///   The cache key of the forum jump list of a user.
        /// </summary>
        public const string ForumJump = "ForumJump{0}";

        /// <summary>
        ///   The cache key of the forum moderators.
        /// </summary>
        public const string ForumModerators = "ForumModerators";

        /// <summary>
        ///   The cache key of the guest user.
        /// </summary>
        public const string GuestUser = "GuestUser";

        /// <summary>
        ///   The cache key of the most active users.
        /// </summary>
        public const string MostActiveUsers = "MostActiveUsers";

        /// <summary>
        ///   The cache key of the BBCode replace rules (followed by the flags of the rules).
        /// </summary>
        public const string ReplaceRules = "ReplaceRules{0}";

        /// <summary>
        ///   The cache key of the replace words.
        /// </summary>
        public const string ReplaceWords = "ReplaceWords";

        /// <summary>
        ///   The cache key of the spam words.
        /// </summary>
        public const string SpamWords = "SpamWords";

        /// <summary>
        /// The cache key of the task module (not used).
        /// </summary>
        public const string TaskModule = "TaskModule";

        /// <summary>
        ///   The cache key of the ignore list of a user.
        /// </summary>
        public const string UserIgnoreList = "UserIgnoreList{0}";

        /// <summary>
        ///   The achievements of a board.
        /// </summary>
        public const string Achievements = "Achievements{0}";

        /// <summary>
        ///   The topic statuses of a board.
        /// </summary>
        public const string TopicStatuses = "TopicStatuses{0}";

        /// <summary>
        ///   The number of the users that have unlocked the achievements of a board.
        /// </summary>
        public const string AchievementCounts = "AchievementCounts{0}";

        /// <summary>
        ///   The achievements a user has unlocked.
        /// </summary>
        public const string UserAchievements = "UserAchievements{0}";

        /// <summary>
        ///   The time the achievements of a user were checked on a page load.
        /// </summary>
        public const string UserAchievementsChecked = "UserAchievementsChecked{0}";

        /// <summary>
        ///   The cache key of the medals of a user.
        /// </summary>
        public const string UserMedals = "UserMedals{0}";

        /// <summary>
        ///   The cache key of the online status of the users.
        /// </summary>
        public const string UsersOnlineStatus = "UsersOnlineStatus";

        /// <summary>
        /// The cache key of the visitors in the last 30 days.
        /// </summary>
        public const string VisitorsInTheLast30Days = "VisitorsInTheLast30Days";

        /// <summary>
        /// The prefix of all keys the forum stores in the cache.
        /// </summary>
        public const string YafCacheKey = "YAFCACHE";

        /// <summary>
        /// The cache key of the database version.
        /// </summary>
        public const string Version = "DBVersion";

        /// <summary>
        ///   The cache key of the admin pages a user can access.
        /// </summary>
        public const string AdminPageAccess = "AdminPageAccess{0}";

        /// <summary>
        /// The cache key of the geo IP data.
        /// </summary>
        public const string GeoIpData = "GeoIPData";

        /// <summary>
        /// The cache key of the result of the check whether the geo IP database file exists.
        /// </summary>
        public const string GeoIpDataCheck = "GeoIPDataCheck";

        /// <summary>
        /// The cache key of the registered users by month.
        /// </summary>
        public const string RegisteredUsersByMonth = "RegisteredUsersByMonth";

        /// <summary>
        /// The posts of the last days (the activity chart of the dashboard), followed by the board id.
        /// </summary>
        public const string PostActivity = "PostActivity";

        /// <summary>
        /// The cache key of the latest released version.
        /// </summary>
        public const string LatestVersion = "LatestVersion";

        /// <summary>
        /// The cache key of the statistics of the admin dashboard.
        /// </summary>
        public const string AdminStats = "AdminStats";

        /// <summary>
        /// The cache key of the regular expressions of the custom BBCodes.
        /// </summary>
        public const string CustomBBCodeRegExDictionary = "CustomBBCodeRegExDictionary";
    }

    /// <summary>
    /// Constants of the tasks that delete forums.
    /// </summary>
    public readonly struct ForumRebuild
    {
        /// <summary>
        /// The names of the tasks that must not run while a forum is deleted.
        /// </summary>
        public readonly static string[] BlockingTaskNames =
            [
                "ForumDeleteTask"
            ];
    }
}