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

namespace YAF.Configuration;

/// <summary>
/// The settings of a board (Admin &gt; Board Settings) and of the whole installation (Admin &gt; Host Settings),
/// stored in the registry table of the database.
/// </summary>
public class BoardSettings
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BoardSettings"/> class.
    /// </summary>
    public BoardSettings()
    {
        this.BoardId = 0;
        this.Name = string.Empty;
        this.Description = string.Empty;
        this.Registry = [];
        this.RegistryBoard = [];

        // set the board dictionary as the override...
        this.Registry.OverrideDictionary = this.RegistryBoard;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="T:YAF.Configuration.BoardSettings" /> class.
    /// </summary>
    /// <param name="boardId">The board identifier.</param>
    /// <param name="boardName">Name of the board.</param>
    /// <param name="boardDescription">The description of the board.</param>
    /// <param name="registry">The settings of the whole installation.</param>
    /// <param name="registryBoard">The settings of the board, which override the settings of the installation.</param>
    public BoardSettings(
        int boardId,
        string boardName,
        string boardDescription,
        RegistryDictionaryOverride registry,
        RegistryDictionary registryBoard)
    {
        this.BoardId = boardId;
        this.Name = boardName;
        this.Description = boardDescription;
        this.Registry = registry;
        this.RegistryBoard = registryBoard;

        // set the board dictionary as the override...
        this.Registry.OverrideDictionary = this.RegistryBoard;
    }

    /// <summary>
    /// Gets or sets the number of registrations the spam check denied on this board (shown in the board statistics).
    /// </summary>
    public int DeniedRegistrations
    {
        get => this.RegistryBoard.GetValue("DeniedRegistrations", 0);

        set => this.RegistryBoard.SetValue("DeniedRegistrations", value);
    }

    /// <summary>
    /// Gets or sets the number of users banned as spammers on this board (shown in the board statistics).
    /// </summary>
    public int BannedUsers
    {
        get => this.RegistryBoard.GetValue("BannedUsers", 0);

        set => this.RegistryBoard.SetValue("BannedUsers", value);
    }

    /// <summary>
    /// Gets or sets the number of spammers reported to StopForumSpam.com from this board (shown in the board statistics).
    /// </summary>
    public int ReportedSpammers
    {
        get => this.RegistryBoard.GetValue("ReportedSpammers", 0);

        set => this.RegistryBoard.SetValue("ReportedSpammers", value);
    }

    /// <summary>
    /// Gets or sets the most users (different IP addresses) that were online at the same time on this board.
    /// </summary>
    public int MaxUsers
    {
        get => this.RegistryBoard.GetValue("MaxUsers", 0);

        set => this.RegistryBoard.SetValue("MaxUsers", value);
    }

    /// <summary>
    /// Gets or sets when (UTC) the most users were online at the same time (see <see cref="MaxUsers"/>).
    /// </summary>
    public DateTime MaxUsersWhen
    {
        get => this.RegistryBoard.GetValue("MaxUsersWhen", DateTime.MinValue);

        set => this.RegistryBoard.SetValue("MaxUsersWhen", value);
    }

    /// <summary>
    /// Gets the application id of the old ASP.NET membership, which new user accounts get.
    /// </summary>
    public Guid ApplicationId => new(this.Registry.GetValue("ApplicationId", string.Empty));

    /// <summary>
    /// Gets or sets the base URL mask used to build absolute links when there is no
    /// current HTTP request to derive the host/scheme from (e.g. digest task).
    /// </summary>
    public string BaseUrlMask
    {
        get => this.Registry.GetValue<string>("baseurlmask", null);

        // saved for the board (the value of the install is used until the board has its own value)
        set => this.Registry.SetValue("baseurlmask", value, true);
    }

    /// <summary>
    /// Gets or sets the minimum length of a password (default <c>6</c>).
    /// </summary>
    public int MinRequiredPasswordLength
    {
        get => this.RegistryBoard.GetValue("MinRequiredPasswordLength", 6);

        set => this.RegistryBoard.SetValue("MinRequiredPasswordLength", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the password requires a non-letter or digit character.
    /// </summary>
    public bool PasswordRequireNonLetterOrDigit
    {
        get => this.RegistryBoard.GetValue("PasswordRequireNonLetterOrDigit", true);

        set => this.RegistryBoard.SetValue("PasswordRequireNonLetterOrDigit", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the password requires a numeric digit ('0' - '9').
    /// </summary>
    public bool PasswordRequireDigit
    {
        get => this.RegistryBoard.GetValue("PasswordRequireDigit", true);

        set => this.RegistryBoard.SetValue("PasswordRequireDigit", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the password requires a lower case letter ('a' - 'z').
    /// </summary>
    public bool PasswordRequireLowercase
    {
        get => this.RegistryBoard.GetValue("PasswordRequireLowercase", true);

        set => this.RegistryBoard.SetValue("PasswordRequireLowercase", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the password requires an upper case letter ('A' - 'Z').
    /// </summary>
    public bool PasswordRequireUppercase
    {
        get => this.RegistryBoard.GetValue("PasswordRequireUppercase", true);

        set => this.RegistryBoard.SetValue("PasswordRequireUppercase", value);
    }

    /// <summary>
    /// Gets or sets the list of allowed characters in the username used to validate usernames. Defaults to abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+
    /// </summary>
    /// <value>The allowed username characters.</value>
    public string AllowedUserNameCharacters {
        get => this.RegistryBoard.GetValue("AllowedUserNameCharacters", "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+");

        set => this.RegistryBoard.SetValue("AllowedUserNameCharacters", value);
    }

    /// <summary>
    /// Gets or sets the board name.
    /// </summary>
    /// <value>The board name.</value>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the board description.
    /// </summary>
    /// <value>The board description.</value>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the template of the title of the browser window; <c>{title}</c> is replaced with the title of the page and <c>{boardName}</c> with the name of the board.
    /// </summary>
    public string TitleTemplate
    {
        get => this.RegistryBoard.GetValue("TitleTemplate", "{title} &#183; {boardName}");

        set => this.RegistryBoard.SetValue("TitleTemplate", value);
    }

    /// <summary>
    /// Gets or sets the part that is added to the page title on the second and later pages of a topic or forum; <c>{paging}</c> is replaced with the page number (e.g. "Page 2").
    /// </summary>
    public string PagingTitleTemplate
    {
        get => this.RegistryBoard.GetValue("PagingTitleTemplate", " &#183; {paging}");

        set => this.RegistryBoard.SetValue("PagingTitleTemplate", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users have a display name that is shown instead of the user name.
    /// </summary>
    public bool EnableDisplayName
    {
        get => this.Registry.GetValue("EnableDisplayName", false);

        set => this.Registry.SetValue("EnableDisplayName", value);
    }

    /// <summary>
    /// Gets or sets the theme of the board (default <c>yaf</c>).
    /// </summary>
    public string Theme
    {
        get => this.RegistryBoard.GetValue("Theme", "yaf");

        set => this.RegistryBoard.SetValue("Theme", value);
    }

    /// <summary>
    /// Gets or sets the language file of the board (default <c>english.json</c>), used for users who did not choose a language.
    /// </summary>
    public string Language
    {
        get => this.RegistryBoard.GetValue("Language", "english.json");

        set => this.RegistryBoard.SetValue("Language", value);
    }

    /// <summary>
    /// Gets or sets the default culture of the board (default <c>en-US</c>).
    /// </summary>
    public string Culture
    {
        get => this.RegistryBoard.GetValue("Culture", "en-US");

        set => this.RegistryBoard.SetValue("Culture", value);
    }

    /// <summary>
    /// Gets or sets the notification setting a new user account gets.
    /// </summary>
    public UserNotificationSetting DefaultNotificationSetting
    {
        get => this.RegistryBoard.GetValue("DefaultNotificationSetting", UserNotificationSetting.NoNotification);

        set => this.RegistryBoard.SetValue("DefaultNotificationSetting", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a new user account gets the digest email turned on.
    /// </summary>
    public bool DefaultSendDigestEmail
    {
        get => this.RegistryBoard.GetValue("DefaultSendDigestEmail", false);

        set => this.RegistryBoard.SetValue("DefaultSendDigestEmail", value);
    }

    /// <summary>
    /// Gets or sets the id of the access mask a new forum gets by default.
    /// </summary>
    public int ForumDefaultAccessMask
    {
        get => this.RegistryBoard.GetValue("ForumDefaultAccessMask", 3);

        set => this.RegistryBoard.SetValue("ForumDefaultAccessMask", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can receive a digest email with the new and active topics.
    /// </summary>
    public bool AllowDigestEmail
    {
        get => this.RegistryBoard.GetValue("AllowDigestEmail", false);

        set => this.RegistryBoard.SetValue("AllowDigestEmail", value);
    }

    /// <summary>
    /// Gets or sets the default time filter of the topic list (the index of the "show topics from" list: <c>0</c> all, <c>1</c> last day, ... <c>8</c> last year).
    /// </summary>
    public int ShowTopicsDefault
    {
        get => this.RegistryBoard.GetValue("ShowTopicsDefault", 0);

        set => this.RegistryBoard.SetValue("ShowTopicsDefault", value);
    }

    /// <summary>
    /// Gets or sets the page size of the lists that new users get.
    /// </summary>
    public int PageSizeDefault {
        get => this.RegistryBoard.GetValue("PageSizeDefault", 5);

        set => this.RegistryBoard.SetValue("PageSizeDefault", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether application errors are written to the event log.
    /// </summary>
    public bool LogError
    {
        get => this.Registry.GetValue("LogError", true);

        set => this.Registry.SetValue("LogError", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether application warnings are written to the event log.
    /// </summary>
    public bool LogWarning
    {
        get => this.Registry.GetValue("LogWarning", true);

        set => this.Registry.SetValue("LogWarning", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether banning an IP address and lifting the ban are written to the event log.
    /// </summary>
    public bool LogBannedIP
    {
        get => this.Registry.GetValue("LogBannedIP", false);

        set => this.Registry.SetValue("LogBannedIP", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether information messages are written to the event log.
    /// </summary>
    public bool LogInformation
    {
        get => this.Registry.GetValue("LogInformation", true);

        set => this.Registry.SetValue("LogInformation", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the deletion of a user is written to the event log.
    /// </summary>
    public bool LogUserDeleted
    {
        get => this.Registry.GetValue("LogUserDeleted", false);

        set => this.Registry.SetValue("LogUserDeleted", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether suspending a user and lifting the suspension are written to the event log.
    /// </summary>
    public bool LogUserSuspendedUnsuspended
    {
        get => this.Registry.GetValue("LogUserSuspendedUnsuspended", false);

        set => this.Registry.SetValue("LogUserSuspendedUnsuspended", value);
    }

    /// <summary>
    /// Gets or sets the email addresses (separated by <c>;</c>) that are notified when a new user registers.
    /// </summary>
    public string NotificationOnUserRegisterEmailList
    {
        get => this.RegistryBoard.GetValue<string>("NotificationOnUserRegisterEmailList", null);

        set => this.RegistryBoard.SetValue("NotificationOnUserRegisterEmailList", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the copyright notice and the link to YAF.NET are hidden in the footer.
    /// </summary>
    public bool HideCopyright
    {
        get => this.RegistryBoard.GetValue("HideCopyright", false);

        set => this.RegistryBoard.SetValue("HideCopyright", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the moderators of a forum get an email when a new post needs their approval.
    /// </summary>
    public bool EmailModeratorsOnModeratedPost
    {
        get => this.RegistryBoard.GetValue("EmailModeratorsOnModeratedPost", true);

        set => this.RegistryBoard.SetValue("EmailModeratorsOnModeratedPost", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the moderators of a forum get an email when a post is reported.
    /// </summary>
    public bool EmailModeratorsOnReportedPost
    {
        get => this.RegistryBoard.GetValue("EmailModeratorsOnReportedPost", true);

        set => this.RegistryBoard.SetValue("EmailModeratorsOnReportedPost", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a user gets an email when a medal is awarded to the user.
    /// </summary>
    public bool EmailUserOnMedalAward
    {
        get => this.RegistryBoard.GetValue("EmailUserOnMedalAward", true);

        set => this.RegistryBoard.SetValue("EmailUserOnMedalAward", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the cookie consent message is shown.
    /// </summary>
    public bool ShowCookieConsent
    {
        get => this.RegistryBoard.GetValue("ShowCookieConsent", true);

        set => this.RegistryBoard.SetValue("ShowCookieConsent", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether opening a topic scrolls to the first unread or new post.
    /// </summary>
    public bool ScrollToPost
    {
        get => this.RegistryBoard.GetValue("ScrollToPost", true);

        set => this.RegistryBoard.SetValue("ScrollToPost", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a "back to top" button is shown when the page is scrolled down.
    /// </summary>
    public bool ShowScrollBackToTopButton
    {
        get => this.RegistryBoard.GetValue("ShowScrollBackToTopButton", true);

        set => this.RegistryBoard.SetValue("ShowScrollBackToTopButton", value);
    }

    /// <summary>
    /// Gets or sets how a new user is welcomed after the registration:
    /// <c>0</c> no welcome message, <c>1</c> an email, <c>2</c> a private message.
    /// </summary>
    public int SendWelcomeNotificationAfterRegister
    {
        get => this.Registry.GetValue("SendWelcomeNotificationAfterRegister", 1);

        set => this.Registry.SetValue("SendWelcomeNotificationAfterRegister", value);
    }

    /// <summary>
    /// Gets the spam check that is used for the posts (<see cref="SpamServiceType"/> as enum).
    /// </summary>
    public SpamService SpamService => this.SpamServiceType.ToEnum<SpamService>();

    /// <summary>
    /// Gets or sets the spam check that is used for the posts (a <see cref="Types.Constants.SpamService"/> value; the old BlogSpam.NET value is read as the internal check).
    /// </summary>
    public int SpamServiceType
    {
        // the former BlogSpam.NET service (1) is gone, every service is the internal check now: shown as
        // "Disabled" (no such option), the next save of the host settings turned the spam check off
        get => this.Registry.GetValue("SpamServiceType", SpamService.Internal.ToInt()) is var type
               && type == SpamService.BlogSpam.ToInt()
                   ? SpamService.Internal.ToInt()
                   : type;

        set => this.Registry.SetValue("SpamServiceType", value);
    }

    /// <summary>
    /// Gets the service that checks new users for bots (<see cref="BotSpamServiceType"/> as enum).
    /// </summary>
    public BotSpamService BotSpamService => this.BotSpamServiceType.ToEnum<BotSpamService>();

    /// <summary>
    /// Gets or sets the service that checks new users for bots (a <see cref="Types.Constants.BotSpamService"/> value: none, StopForumSpam.com, BotScout.com or both).
    /// </summary>
    public int BotSpamServiceType
    {
        get => this.Registry.GetValue("BotSpamServiceType", BotSpamService.NoService.ToInt());

        set => this.Registry.SetValue("BotSpamServiceType", value);
    }

    /// <summary>
    /// Gets what is done with a post that is detected as spam (<see cref="SpamMessageHandling"/> as enum).
    /// </summary>
    public SpamPostHandling SpamPostHandling => this.SpamMessageHandling.ToEnum<SpamPostHandling>();

    /// <summary>
    /// Gets or sets what is done with a post that is detected as spam (a <see cref="Types.Constants.SpamPostHandling"/> value: nothing, flag it as unapproved or reject it).
    /// </summary>
    public int SpamMessageHandling
    {
        get => this.Registry.GetValue("SpamMessageHandling", SpamPostHandling.DoNothing.ToInt());

        set => this.Registry.SetValue("SpamMessageHandling", value);
    }

    /// <summary>
    /// Gets or sets what happens when the spam check finds a possible bot during the registration or a profile change:
    /// <c>0</c> nothing, <c>1</c> log it and send an email to the admins (a new account must be approved), <c>2</c> block the user.
    /// </summary>
    public int BotHandlingOnRegister
    {
        get => this.Registry.GetValue("BotHandlingOnRegister", 0);

        set => this.Registry.SetValue("BotHandlingOnRegister", value);
    }

    /// <summary>
    /// Gets or sets the number of posts from which on the posts of a user are no longer checked for spam (default <c>20</c>).
    /// </summary>
    public int IgnoreSpamWordCheckPostCount
    {
        get => this.Registry.GetValue("IgnoreSpamWordCheckPostCount", 20);

        set => this.Registry.SetValue("IgnoreSpamWordCheckPostCount", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a bot detected during the registration is banned (its IP address, user name and email address).
    /// </summary>
    public bool BanBotIpOnDetection
    {
        get => this.Registry.GetValue("BanBotIpOnDetection", false);

        set => this.Registry.SetValue("BanBotIpOnDetection", value);
    }

    /// <summary>
    /// Gets or sets the BotScout.com API key.
    /// </summary>
    /// <value>
    /// The BotScout.com API key.
    /// </value>
    public string BotScoutApiKey
    {
        get => this.Registry.GetValue("BotScoutApiKey", string.Empty);

        set => this.Registry.SetValue("BotScoutApiKey", value);
    }

    /// <summary>
    /// Gets or sets the StopForumSpam.com API key.
    /// </summary>
    /// <value>
    /// The StopForumSpam.com API key.
    /// </value>
    public string StopForumSpamApiKey
    {
        get => this.Registry.GetValue("StopForumSpamApiKey", string.Empty);

        set => this.Registry.SetValue("StopForumSpamApiKey", value);
    }

    /// <summary>
    /// Gets or sets the allowed number of URLs before the message is flagged as spam.
    /// </summary>
    /// <value>
    /// The allowed number of URLs.
    /// </value>
    public int AllowedNumberOfUrls
    {
        get => this.Registry.GetValue("AllowedNumberOfUrls", 10);

        set => this.Registry.SetValue("AllowedNumberOfUrls", value);
    }

    /// <summary>
    /// Gets or sets who sees the share menu of a topic (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ShowShareTopicTo
    {
        get => this.Registry.GetValue("ShowShareTopicTo", 1);

        set => this.Registry.SetValue("ShowShareTopicTo", value);
    }

    /// <summary>
    ///  Gets or sets who sees the calendar of the events (a ViewPermissions value, default: everyone).
    /// </summary>
    public int ShowCalendarTo
    {
        get => this.Registry.GetValue("ShowCalendarTo", 2);

        set => this.Registry.SetValue("ShowCalendarTo", value);
    }

    /// <summary>
    /// Gets or sets who sees the link to the team page and can open it (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ShowTeamTo
    {
        get => this.Registry.GetValue("ShowTeamTo", 0);

        set => this.Registry.SetValue("ShowTeamTo", value);
    }

    /// <summary>
    /// Gets or sets who sees the link to the help pages (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ShowHelpTo
    {
        get => this.Registry.GetValue("ShowHelpTo", 2);

        set => this.Registry.SetValue("ShowHelpTo", value);
    }

    /// <summary>
    /// Gets or sets the correction of the UTC time of the server, in minutes (-720 to 720).
    /// </summary>
    public int ServerTimeCorrection
    {
        get => this.Registry.GetValue("ServerTimeCorrection", 0);

        set => this.Registry.SetValue("ServerTimeCorrection", value);
    }

    /// <summary>
    /// Gets or sets who can open the feed of the latest posts (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int PostLatestFeedAccess
    {
        get => this.Registry.GetValue("PostLatestFeedAccess", 1);

        set => this.Registry.SetValue("PostLatestFeedAccess", value);
    }

    /// <summary>
    /// Gets or sets who can open the feed of the posts of a topic (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int PostsFeedAccess
    {
        get => this.Registry.GetValue("PostsFeedAccess", 1);

        set => this.Registry.SetValue("PostsFeedAccess", value);
    }

    /// <summary>
    /// Gets or sets the hours between two digest emails (default <c>24</c>).
    /// </summary>
    public int DigestSendEveryXHours
    {
        get => this.Registry.GetValue("DigestSendEveryXHours", 24);

        // saved for the board (the value of the install is used until the board has its own value)
        set => this.Registry.SetValue("DigestSendEveryXHours", value, true);
    }

    /// <summary>
    /// Gets or sets the hours between two updates of the search index (default <c>24</c>).
    /// </summary>
    public int UpdateSearchIndexEveryXHours
    {
        get => this.Registry.GetValue("UpdateSearchIndex", 24);

        set => this.Registry.SetValue("UpdateSearchIndex", value);
    }

    /// <summary>
    /// Gets or sets who can open the feed of the topics (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int TopicsFeedAccess
    {
        get => this.Registry.GetValue("TopicsFeedAccess", 1);

        set => this.Registry.SetValue("TopicsFeedAccess", value);
    }

    /// <summary>
    /// Gets or sets the maximum width of an avatar, in pixels.
    /// </summary>
    public int AvatarWidth
    {
        get => this.Registry.GetValue("AvatarWidth", 200);

        set => this.Registry.SetValue("AvatarWidth", value);
    }

    /// <summary>
    /// Gets or sets the maximum height of an avatar, in pixels.
    /// </summary>
    public int AvatarHeight
    {
        get => this.Registry.GetValue("AvatarHeight", 100);

        set => this.Registry.SetValue("AvatarHeight", value);
    }

    /// <summary>
    /// Gets or sets the generated avatar of users without an own avatar (<see cref="Types.Constants.AvatarStyle"/>,
    /// 0: the initials of the name).
    /// </summary>
    public int AvatarStyle
    {
        get => this.Registry.GetValue("AvatarStyle", 0);

        set => this.Registry.SetValue("AvatarStyle", value);
    }

    /// <summary>
    /// Gets or sets who can create a topic with the subject of an existing topic (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int AllowCreateTopicsSameName
    {
        get => this.Registry.GetValue("AllowCreateTopicsSameName", 0);

        set => this.Registry.SetValue("AllowCreateTopicsSameName", value);
    }

    /// <summary>
    /// Gets or sets the maximum file size of an uploaded avatar, in bytes.
    /// </summary>
    public int AvatarSize
    {
        get => this.Registry.GetValue("AvatarSize", 50000);

        set => this.Registry.SetValue("AvatarSize", value);
    }

    /// <summary>
    /// Gets or sets the maximum size of an uploaded file, in bytes (<c>0</c>: no limit).
    /// </summary>
    public int MaxFileSize
    {
        get => this.Registry.GetValue("MaxFileSize", 0);

        set => this.Registry.SetValue("MaxFileSize", value);
    }

    /// <summary>
    /// Gets or sets the number of days the change history of a post is kept.
    /// </summary>
    public int MessageHistoryDaysToLog
    {
        get => this.Registry.GetValue("MessageHistoryDaysToLog", 30);

        set => this.Registry.SetValue("MessageHistoryDaysToLog", value);
    }

    /// <summary>
    /// Gets or sets the number of days after which posts are locked and can no longer be edited or deleted (<c>0</c>: never).
    /// </summary>
    public int LockPosts
    {
        get => this.Registry.GetValue("LockPosts", 0);

        set => this.Registry.SetValue("LockPosts", value);
    }

    /// <summary>
    /// Gets or sets the number of sub forums that are listed below a forum in the forum list.
    /// </summary>
    public int SubForumsInForumList
    {
        get => this.Registry.GetValue("SubForumsInForumList", 5);

        set => this.Registry.SetValue("SubForumsInForumList", value);
    }

    /// <summary>
    /// Gets or sets the number of posts on a page of a topic.
    /// </summary>
    public int PostsPerPage
    {
        get => this.Registry.GetValue("PostsPerPage", 20);

        set => this.Registry.SetValue("PostsPerPage", value);
    }

    /// <summary>
    /// Gets or sets the seconds a user must wait before the next post (does not apply to admins and moderators).
    /// </summary>
    public int PostFloodDelay
    {
        get => this.Registry.GetValue("PostFloodDelay", 30);

        set => this.Registry.SetValue("PostFloodDelay", value);
    }

    /// <summary>
    /// Gets or sets the maximum number of choices of a poll question.
    /// </summary>
    public int AllowedPollChoiceNumber
    {
        get => this.Registry.GetValue("AllowedPollChoiceNumber", 10);

        set => this.Registry.SetValue("AllowedPollChoiceNumber", value);
    }

    /// <summary>
    /// Gets or sets the seconds after a post during which it can be changed without showing that it was edited.
    /// </summary>
    public int EditTimeOut
    {
        get => this.Registry.GetValue("EditTimeOut", 30);

        set => this.Registry.SetValue("EditTimeOut", value);
    }

    /// <summary>
    /// Gets or sets who can report posts (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ReportPostPermissions
    {
        get => this.Registry.GetValue("ReportPostPermissions", (int)ViewPermissions.RegisteredUsers);

        set => this.Registry.SetValue("ReportPostPermissions", value);
    }

    /// <summary>
    /// Gets or sets who can view the profiles of other users (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ProfileViewPermissions
    {
        get => this.Registry.GetValue("ProfileViewPermission", (int)ViewPermissions.RegisteredUsers);

        set => this.Registry.SetValue("ProfileViewPermission", value);
    }

    /// <summary>
    /// Gets or sets the maximum number of search results (<c>0</c>: no limit).
    /// </summary>
    public int ReturnSearchMax
    {
        get => this.Registry.GetValue("ReturnSearchMax", 1000);

        set => this.Registry.SetValue("ReturnSearchMax", value);
    }

    /// <summary>
    /// Gets or sets who can view the list of the active users (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ActiveUsersViewPermissions
    {
        get => this.Registry.GetValue("ActiveUsersViewPermissions", (int)ViewPermissions.RegisteredUsers);

        set => this.Registry.SetValue("ActiveUsersViewPermissions", value);
    }

    /// <summary>
    /// Gets or sets who can view the members list (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int MembersListViewPermissions
    {
        get => this.Registry.GetValue("MembersListViewPermissions", (int)ViewPermissions.RegisteredUsers);

        set => this.Registry.SetValue("MembersListViewPermissions", value);
    }

    /// <summary>
    /// Gets or sets who can view the print view of a topic (a <see cref="Types.Constants.ViewPermissions"/> value);
    /// it shows all posts of a topic on one page, which bots use to read the content of the forum.
    /// </summary>
    public int PrintTopicViewPermissions
    {
        get => this.Registry.GetValue("PrintTopicViewPermissions", (int)ViewPermissions.RegisteredUsers);

        set => this.Registry.SetValue("PrintTopicViewPermissions", value);
    }

    /// <summary>
    /// Gets or sets the number of topics in the active discussions list of the forum index.
    /// </summary>
    public int ActiveDiscussionsCount
    {
        get => this.Registry.GetValue("ActiveDiscussionsCount", 5);

        set => this.Registry.SetValue("ActiveDiscussionsCount", value);
    }

    /// <summary>
    /// Gets or sets how long the active discussions are cached, in minutes.
    /// </summary>
    public int ActiveDiscussionsCacheTimeout
    {
        get => this.Registry.GetValue("ActiveDiscussionsCacheTimeout", 1);

        set => this.Registry.SetValue("ActiveDiscussionsCacheTimeout", value);
    }

    /// <summary>
    /// Gets or sets the minimum length of a search text.
    /// </summary>
    public int SearchStringMinLength
    {
        get => this.Registry.GetValue("SearchStringMinLength", 4);

        set => this.Registry.SetValue("SearchStringMinLength", value);
    }

    /// <summary>
    /// Gets or sets who can use the search (a <see cref="Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int SearchPermissions
    {
        get => this.Registry.GetValue("SearchPermissions", (int)ViewPermissions.Everyone);

        set => this.Registry.SetValue("SearchPermissions", value);
    }

    /// <summary>
    /// Gets or sets how long the forum statistics are cached, in minutes.
    /// </summary>
    public int ForumStatisticsCacheTimeout
    {
        get => this.Registry.GetValue("ForumStatisticsCacheTimeout", 60);

        set => this.Registry.SetValue("ForumStatisticsCacheTimeout", value);
    }

    /// <summary>
    /// Gets or sets how long the user statistics of the board are cached, in minutes.
    /// </summary>
    public int BoardUserStatsCacheTimeout
    {
        get => this.Registry.GetValue("BoardUserStatsCacheTimeout", 60);

        set => this.Registry.SetValue("BoardUserStatsCacheTimeout", value);
    }

    /// <summary>
    /// Gets or sets the age of a post in days after which its links no longer get the <c>nofollow</c> attribute (<c>0</c>: always <c>nofollow</c>, see <see cref="UseNoFollowLinks"/>).
    /// </summary>
    public int DisableNoFollowLinksAfterDay
    {
        get => this.Registry.GetValue("DisableNoFollowLinksAfterDay", 0);

        set => this.Registry.SetValue("DisableNoFollowLinksAfterDay", value);
    }

    /// <summary>
    /// Gets or sets how long the moderators of the board are cached, in minutes.
    /// </summary>
    public int BoardModeratorsCacheTimeout
    {
        get => this.Registry.GetValue("BoardModeratorsCacheTimeout", 1440);

        set => this.Registry.SetValue("BoardModeratorsCacheTimeout", value);
    }

    /// <summary>
    /// Gets or sets the maximum size of a post, in bytes (<c>0</c>: no limit).
    /// </summary>
    public int MaxPostSize
    {
        get => this.Registry.GetValue<int>("MaxPostSize", short.MaxValue);

        set => this.Registry.SetValue("MaxPostSize", value);
    }

    /// <summary>
    /// Gets or sets the maximum length of the text of a post report.
    /// </summary>
    public int MaxReportPostChars
    {
        get => this.Registry.GetValue("MaxReportPostChars", 128);

        set => this.Registry.SetValue("MaxReportPostChars", value);
    }

    /// <summary>
    /// Gets or sets the maximum file size of an image attachment that is shown as image, in bytes; larger images are shown as links.
    /// </summary>
    public int PictureAttachmentDisplayTreshold
    {
        get => this.Registry.GetValue("PictureAttachmentDisplayTreshold", 262144);

        set => this.Registry.SetValue("PictureAttachmentDisplayTreshold", value);
    }

    /// <summary>
    /// Gets or sets the maximum width of a resized image attachment, in pixels.
    /// </summary>
    public int ImageAttachmentResizeWidth
    {
        get => this.Registry.GetValue("ImageAttachmentResizeWidth", 2000);

        set => this.Registry.SetValue("ImageAttachmentResizeWidth", value);
    }

    /// <summary>
    /// Gets or sets the maximum height of a resized image attachment, in pixels.
    /// </summary>
    public int ImageAttachmentResizeHeight
    {
        get => this.Registry.GetValue("ImageAttachmentResizeHeight", 2000);

        set => this.Registry.SetValue("ImageAttachmentResizeHeight", value);
    }

    /// <summary>
    /// Gets or sets the maximum width of the thumbnail of an attachment or album image, in pixels.
    /// </summary>
    public int ImageThumbnailMaxWidth
    {
        get => this.Registry.GetValue("ImageThumbnailMaxWidth", 200);

        set => this.Registry.SetValue("ImageThumbnailMaxWidth", value);
    }

    /// <summary>
    /// Gets or sets the maximum height of the thumbnail of an attachment or album image, in pixels.
    /// </summary>
    public int ImageThumbnailMaxHeight
    {
        get => this.Registry.GetValue("ImageThumbnailMaxHeight", 200);

        set => this.Registry.SetValue("ImageThumbnailMaxHeight", value);
    }

    /// <summary>
    /// Gets or sets how long a user stays in the active users list after the last request, in minutes.
    /// </summary>
    public int ActiveListTime
    {
        get => this.RegistryBoard.GetValue("ActiveListTime", 5);

        set => this.RegistryBoard.SetValue("ActiveListTime", value);
    }

    /// <summary>
    /// Gets or sets how long the data of the current user is cached, in minutes.
    /// </summary>
    public int ActiveUserLazyDataCacheTimeout
    {
        get => this.Registry.GetValue("ActiveUserLazyDataCacheTimeout", 10);

        set => this.Registry.SetValue("ActiveUserLazyDataCacheTimeout", value);
    }

    /// <summary>
    /// Gets or sets how long the online status of the users is cached, in milliseconds.
    /// </summary>
    public int OnlineStatusCacheTimeout
    {
        get => this.Registry.GetValue("OnlineStatusCacheTimeout", 60000);

        set => this.Registry.SetValue("OnlineStatusCacheTimeout", value);
    }

    /// <summary>
    /// Gets or sets the maximum length of a user name or display name.
    /// </summary>
    public int UserNameMaxLength
    {
        get => this.Registry.GetValue("UserNameMaxLength", 50);

        set => this.Registry.SetValue("UserNameMaxLength", value);
    }

    /// <summary>
    /// Gets or sets the minimum length of a user name or display name.
    /// </summary>
    public int DisplayNameMinLength
    {
        get => this.Registry.GetValue("DisplayNameMinLength", 3);

        set => this.Registry.SetValue("DisplayNameMinLength", value);
    }

    /// <summary>
    /// Gets or sets the maximum number of event log entries; older entries are deleted.
    /// </summary>
    public int EventLogMaxMessages
    {
        get => this.Registry.GetValue("EventLogMaxMessages", 1050);

        set => this.Registry.SetValue("EventLogMaxMessages", value);
    }

    /// <summary>
    /// Gets or sets the number of days the event log entries are kept.
    /// </summary>
    public int EventLogMaxDays
    {
        get => this.Registry.GetValue("EventLogMaxDays", 365);

        set => this.Registry.SetValue("EventLogMaxDays", value);
    }

    /// <summary>
    /// Gets or sets the number of days after which the IP address and the user agent of the visitor are removed from
    /// the event log entries (also the IP addresses in their messages); <c>0</c>: they are kept as long as the entries.
    /// </summary>
    public int EventLogAnonymizeDays
    {
        get => this.Registry.GetValue("EventLogAnonymizeDays", 0);

        set => this.Registry.SetValue("EventLogAnonymizeDays", value);
    }

    /// <summary>
    /// Gets or sets the number of days the entries of the audit log (Admin > Audit Log: what the administrators did,
    /// login failures, bans) are kept; they don't count for the number of event log entries that are kept.
    /// </summary>
    public int AuditLogMaxDays
    {
        get => this.Registry.GetValue("AuditLogMaxDays", 365);

        set => this.Registry.SetValue("AuditLogMaxDays", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the administrators of the board get a mail once a day with the most
    /// frequent errors and warnings of the event log of the last day (no mail on a day without them).
    /// </summary>
    public bool EventLogDigest
    {
        get => this.Registry.GetValue("EventLogDigest", false);

        set => this.Registry.SetValue("EventLogDigest", value);
    }

    /// <summary>
    /// Gets or sets when (UTC, invariant round-trip format) the last mail with the errors and warnings of the event
    /// log was sent.
    /// </summary>
    public string LastEventLogDigestSend
    {
        get => this.RegistryBoard.GetValue<string>("LastEventLogDigestSend", null);

        set => this.RegistryBoard.SetValue("LastEventLogDigestSend", value);
    }

    /// <summary>
    /// Gets or sets how long a notification message is shown, in seconds.
    /// </summary>
    public int MessageNotifcationDuration
    {
        get => this.Registry.GetValue("MessageNotifcationDuration", 30);

        set => this.Registry.SetValue("MessageNotifcationDuration", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether forums can have the name of another forum.
    /// </summary>
    public bool AllowForumsWithSameName
    {
        get => this.Registry.GetValue("AllowForumsWithSameName", false);

        set => this.Registry.SetValue("AllowForumsWithSameName", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the last visit of a user in each forum and topic is stored in the database to find the unread posts.
    /// </summary>
    public bool UseReadTrackingByDatabase
    {
        get => this.Registry.GetValue("UseReadTrackingByDatabase", true);

        set => this.Registry.SetValue("UseReadTrackingByDatabase", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the location of a registering user is looked up with the IP info web service (see <see cref="IPLocatorUrlPath"/>).
    /// </summary>
    public bool EnableIPInfoService
    {
        get => this.Registry.GetValue("EnableIPInfoService", false);

        set => this.Registry.SetValue("EnableIPInfoService", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a moved topic leaves a link to its new place in the old forum.
    /// </summary>
    public bool ShowMoved
    {
        get => this.Registry.GetValue("ShowMoved", true);

        set => this.Registry.SetValue("ShowMoved", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether guests are shown in the detailed list of the active users.
    /// </summary>
    public bool ShowGuestsInDetailedActiveList
    {
        get => this.Registry.GetValue("ShowGuestsInDetailedActiveList", false);

        set => this.Registry.SetValue("ShowGuestsInDetailedActiveList", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether search engines and bots get no session (a crawler without
    /// a session cookie gets a session only for the request, see the CrawlerSession middleware).
    /// </summary>
    public bool AbandonSessionsForDontTrack
    {
        get => this.Registry.GetValue("AbandonSessionsForDontTrack", false);

        set => this.Registry.SetValue("AbandonSessionsForDontTrack", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether crawlers are shown in the active users lists.
    /// </summary>
    public bool ShowCrawlersInActiveList
    {
        get => this.Registry.GetValue("ShowCrawlersInActiveList", false);

        set => this.Registry.SetValue("ShowCrawlersInActiveList", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether links in posts open in a new window.
    /// </summary>
    public bool BlankLinks
    {
        get => this.Registry.GetValue("BlankLinks", true);

        set => this.Registry.SetValue("BlankLinks", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can choose their own theme.
    /// </summary>
    public bool AllowUserTheme
    {
        get => this.Registry.GetValue("AllowUserTheme", false);

        set => this.Registry.SetValue("AllowUserTheme", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can hide themselves from the active users list.
    /// </summary>
    public bool AllowUserHideHimself
    {
        get => this.Registry.GetValue("AllowUserHideHimself", false);

        set => this.Registry.SetValue("AllowUserHideHimself", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can choose their own language.
    /// </summary>
    public bool AllowUserLanguage
    {
        get => this.Registry.GetValue("AllowUserLanguage", false);

        set => this.Registry.SetValue("AllowUserLanguage", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether moderators can see the IP addresses of users.
    /// </summary>
    public bool AllowModeratorsViewIPs
    {
        get => this.Registry.GetValue("AllowModeratorsViewIPs", false);

        set => this.Registry.SetValue("AllowModeratorsViewIPs", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the creator of a poll can change the question and the choices after the first vote.
    /// </summary>
    public bool AllowPollChangesAfterFirstVote
    {
        get => this.Registry.GetValue("AllowPollChangesAfterFirstVote", false);

        set => this.Registry.SetValue("AllowPollChangesAfterFirstVote", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the creator of a poll can hide its results (admins and moderators always can).
    /// </summary>
    public bool AllowUsersHidePollResults
    {
        get => this.Registry.GetValue("AllowUsersHidePollResults", true);

        set => this.Registry.SetValue("AllowUsersHidePollResults", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether all dates are shown in the Persian (Shamsi) calendar.
    /// </summary>
    public bool UseFarsiCalender
    {
        get => this.Registry.GetValue("UseFarsiCalender", false);

        set => this.Registry.SetValue("UseFarsiCalender", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether times are shown as relative times (e.g. "5 minutes ago").
    /// </summary>
    public bool ShowRelativeTime
    {
        get => this.Registry.GetValue("ShowRelativeTime", true);

        set => this.Registry.SetValue("ShowRelativeTime", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can create poll questions that allow voting for more than one choice.
    /// </summary>
    public bool AllowMultipleChoices
    {
        get => this.Registry.GetValue("AllowMultipleChoices", true);

        set => this.Registry.SetValue("AllowMultipleChoices", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can add images to the poll choices.
    /// </summary>
    public bool AllowUsersImagedPoll
    {
        get => this.Registry.GetValue("AllowUsersImagedPoll", false);

        set => this.Registry.SetValue("AllowUsersImagedPoll", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can upload an avatar.
    /// </summary>
    public bool AvatarUpload
    {
        get => this.Registry.GetValue("AvatarUpload", false);

        set => this.Registry.SetValue("AvatarUpload", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can choose an avatar from the avatar gallery.
    /// </summary>
    public bool AvatarGallery
    {
        get => this.Registry.GetValue("AvatarGallery", true);

        set => this.Registry.SetValue("AvatarGallery", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can change their email address.
    /// </summary>
    public bool AllowEmailChange
    {
        get => this.Registry.GetValue("AllowEmailChange", true);

        set => this.Registry.SetValue("AllowEmailChange", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether uploaded files are stored in the database instead of the file system.
    /// </summary>
    public bool UseFileTable
    {
        get => this.Registry.GetValue("UseFileTable", false);

        set => this.Registry.SetValue("UseFileTable", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the links to the Atom feeds are shown.
    /// </summary>
    public bool ShowAtomLink
    {
        get => this.Registry.GetValue("ShowAtomLink", false);

        set => this.Registry.SetValue("ShowAtomLink", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the time it took to create the page is shown at the bottom of the page.
    /// </summary>
    public bool ShowPageGenerationTime
    {
        get => this.Registry.GetValue("ShowPageGenerationTime", true);

        set => this.Registry.SetValue("ShowPageGenerationTime", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the version of YAF.NET is shown at the bottom of the page.
    /// </summary>
    public bool ShowYAFVersion
    {
        get => this.Registry.GetValue("ShowYAFVersion", true);

        set => this.Registry.SetValue("ShowYAFVersion", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the forum jump box is shown.
    /// </summary>
    public bool ShowForumJump
    {
        get => this.Registry.GetValue("ShowForumJump", true);

        set => this.Registry.SetValue("ShowForumJump", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can send private messages to each other.
    /// </summary>
    public bool AllowPrivateMessages
    {
        get => this.Registry.GetValue("AllowPrivateMessages", true);

        set => this.Registry.SetValue("AllowPrivateMessages", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can send emails to each other.
    /// </summary>
    public bool AllowEmailSending
    {
        get => this.Registry.GetValue("AllowEmailSending", true);

        set => this.Registry.SetValue("AllowEmailSending", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can have a signature (the length and BB codes are set for each group and rank).
    /// </summary>
    public bool AllowSignatures
    {
        get => this.Registry.GetValue("AllowSignatures", true);

        set => this.Registry.SetValue("AllowSignatures", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the quick search field is shown in the header.
    /// </summary>
    public bool ShowQuickSearch
    {
        get => this.Registry.GetValue("ShowQuickSearch", false);

        set => this.Registry.SetValue("ShowQuickSearch", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether nested <c>[quote]</c> tags are removed from the quoted text of a reply.
    /// </summary>
    public bool RemoveNestedQuotes
    {
        get => this.Registry.GetValue("RemoveNestedQuotes", false);

        set => this.Registry.SetValue("RemoveNestedQuotes", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether new users can not register.
    /// </summary>
    public bool DisableRegistrations
    {
        get => this.Registry.GetValue("DisableRegistrations", false);

        set => this.Registry.SetValue("DisableRegistrations", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the groups of a user are shown in the profile.
    /// </summary>
    public bool ShowGroupsProfile
    {
        get => this.Registry.GetValue("ShowGroupsProfile", false);

        set => this.Registry.SetValue("ShowGroupsProfile", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether signed in users see the ad (see <see cref="AdPost"/>).
    /// </summary>
    public bool ShowAdsToSignedInUsers
    {
        get => this.Registry.GetValue("ShowAdsToSignedInUsers", true);

        set => this.Registry.SetValue("ShowAdsToSignedInUsers", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the quick reply box is shown below the posts of a topic.
    /// </summary>
    public bool ShowQuickAnswer
    {
        get => this.Registry.GetValue("ShowQuickAnswer", true);

        set => this.Registry.SetValue("ShowQuickAnswer", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a deleted post leaves a note in the topic.
    /// </summary>
    public bool ShowDeletedMessages
    {
        get => this.Registry.GetValue("ShowDeletedMessages", true);

        set => this.Registry.SetValue("ShowDeletedMessages", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the note of a deleted post is shown to all users; otherwise only to admins, moderators and the author (see <see cref="ShowDeletedMessages"/>).
    /// </summary>
    public bool ShowDeletedMessagesToAll
    {
        get => this.Registry.GetValue("ShowDeletedMessagesToAll", false);

        set => this.Registry.SetValue("ShowDeletedMessagesToAll", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether links in posts get the <c>nofollow</c> attribute.
    /// </summary>
    public bool UseNoFollowLinks
    {
        get => this.Registry.GetValue("UseNoFollowLinks", true);

        set => this.Registry.SetValue("UseNoFollowLinks", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether large image attachments are shown as resized thumbnails.
    /// </summary>
    public bool EnableImageAttachmentResize
    {
        get => this.Registry.GetValue("EnableImageAttachmentResize", true);

        set => this.Registry.SetValue("EnableImageAttachmentResize", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether posts of forums that do not count posts are shown in the active discussions.
    /// </summary>
    public bool NoCountForumsInActiveDiscussions
    {
        get => this.Registry.GetValue("NoCountForumsInActiveDiscussions", true);

        set => this.Registry.SetValue("NoCountForumsInActiveDiscussions", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether user names are shown with the style (color, font size, ...) of their group or rank.
    /// </summary>
    public bool UseStyledNicks
    {
        get => this.Registry.GetValue("UseStyledNicks", true);

        set => this.Registry.SetValue("UseStyledNicks", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether admins and moderators can style topic titles (color, font size, ...).
    /// </summary>
    public bool UseStyledTopicTitles
    {
        get => this.Registry.GetValue("UseStyledTopicTitles", false);

        set => this.Registry.SetValue("UseStyledTopicTitles", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether topics with a similar subject are listed while a user types the subject of a new topic.
    /// </summary>
    public bool ShowSimilarTopicsOnPostTopic {
        get => this.Registry.GetValue("ShowSimilarTopicsOnPostTopic", true);

        set => this.Registry.SetValue("ShowSimilarTopicsOnPostTopic", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the online status of users is shown (hidden users are always shown as offline).
    /// </summary>
    public bool ShowUserOnlineStatus
    {
        get => this.Registry.GetValue("ShowUserOnlineStatus", true);

        set => this.Registry.SetValue("ShowUserOnlineStatus", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the date a post was thanked is shown.
    /// </summary>
    public bool ShowThanksDate
    {
        get => this.Registry.GetValue("ShowThanksDate", true);

        set => this.Registry.SetValue("ShowThanksDate", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can add each other as friends.
    /// </summary>
    public bool EnableBuddyList
    {
        get => this.Registry.GetValue("EnableBuddyList", true);

        set => this.Registry.SetValue("EnableBuddyList", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can have albums (the number of albums and images is set for each group and rank).
    /// </summary>
    public bool EnableAlbum
    {
        get => this.Registry.GetValue("EnableAlbum", false);

        set => this.Registry.SetValue("EnableAlbum", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether posts have an own context menu instead of the context menu of the browser.
    /// </summary>
    public bool UseCustomContextMenu
    {
        get => this.Registry.GetValue("UseCustomContextMenu", true);

        set => this.Registry.SetValue("UseCustomContextMenu", value);
    }

    /// <summary>
    /// Gets or sets the maximum file size of an album image, in bytes (<c>0</c>: no limit).
    /// </summary>
    public int AlbumImagesSizeMax
    {
        get => this.RegistryBoard.GetValue("AlbumImagesSizeMax", 1048576);

        set => this.RegistryBoard.SetValue("AlbumImagesSizeMax", value);
    }

    /// <summary>
    /// Gets or sets the number of albums on a page.
    /// </summary>
    public int AlbumsPerPage
    {
        get => this.RegistryBoard.GetValue("AlbumsPerPage", 6);

        set => this.RegistryBoard.SetValue("AlbumsPerPage", value);
    }

    /// <summary>
    /// Gets or sets the number of album images on a page.
    /// </summary>
    public int AlbumImagesPerPage
    {
        get => this.RegistryBoard.GetValue("AlbumImagesPerPage", 10);

        set => this.RegistryBoard.SetValue("AlbumImagesPerPage", value);
    }

    /// <summary>
    /// Gets or sets the number of views from which on a topic is hot (popular).
    /// </summary>
    public int PopularTopicViews
    {
        get => this.RegistryBoard.GetValue("PopularTopicViews", 100);

        set => this.RegistryBoard.SetValue("PopularTopicViews", value);
    }

    /// <summary>
    /// Gets or sets the number of replies from which on a topic is hot (popular).
    /// </summary>
    public int PopularTopicReplys
    {
        get => this.RegistryBoard.GetValue("PopularTopicReplys", 10);

        set => this.RegistryBoard.SetValue("PopularTopicReplys", value);
    }

    /// <summary>
    /// Gets or sets the number of days after its last post during which a topic can stay hot (popular).
    /// </summary>
    public int PopularTopicDays
    {
        get => this.RegistryBoard.GetValue("PopularTopicDays", 7);

        set => this.RegistryBoard.SetValue("PopularTopicDays", value);
    }

    /// <summary>
    /// Gets or sets the maximum number of topics in a feed.
    /// </summary>
    public int TopicsFeedItemsCount
    {
        get => this.RegistryBoard.GetValue("TopicsFeedItemsCount", 20);

        set => this.RegistryBoard.SetValue("TopicsFeedItemsCount", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can change their display name (needs <see cref="EnableDisplayName"/>).
    /// </summary>
    public bool AllowDisplayNameModification
    {
        get => this.Registry.GetValue("AllowDisplayNameModification", true);

        set => this.Registry.SetValue("AllowDisplayNameModification", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether guests see a message with the login and register links after the first post of a topic and in the header.
    /// </summary>
    public bool ShowConnectMessageInTopic
    {
        get => this.Registry.GetValue("ShowConnectMessageInTopic", true);

        set => this.Registry.SetValue("ShowConnectMessageInTopic", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether a card with information about a user is shown when the mouse is over the user name.
    /// </summary>
    public bool EnableUserInfoHoverCards
    {
        get => this.Registry.GetValue("EnableUserInfoHoverCards", true);

        set => this.Registry.SetValue("EnableUserInfoHoverCards", value);
    }

    /// <summary>
    /// Gets or sets the delay before the user info card opens, in milliseconds.
    /// </summary>
    public int HoverCardOpenDelay
    {
        get => this.Registry.GetValue("HoverCardOpenDelay", 2000);

        set => this.Registry.SetValue("HoverCardOpenDelay", value);
    }

    /// <summary>
    /// Gets or sets the URL of the web page that shows information about an IP address; <c>{0}</c> is replaced with the IP address.
    /// </summary>
    public string IPInfoPageURL
    {
        get => this.Registry.GetValue("IPInfoPageURL", "https://www.ip2location.com/{0}");

        set => this.Registry.SetValue("IPInfoPageURL", value);
    }

    /// <summary>
    /// Gets or sets the URL of the web service that returns the location of an IP address; <c>{0}</c> is replaced with the IP address.
    /// </summary>
    public string IPLocatorUrlPath
    {
        get => this.Registry.GetValue("IPLocatorUrlPath", "https://api.ipinfodb.com/v3/ip-city/?key=<your_api_key>&ip={0}");

        set => this.Registry.SetValue("IPLocatorUrlPath", value);
    }

    /// <summary>
    /// Gets or sets the API key of AbuseIPDB, used to get the blacklist of IP addresses.
    /// </summary>
    public string AbuseIpDbApiKey {
        get => this.Registry.GetValue("AbuseIpDbApiKey", string.Empty);

        set => this.Registry.SetValue("AbuseIpDbApiKey", value);
    }

    /// <summary>
    /// Gets or sets the file name of the board logo in the logos folder (default <c>YAFLogo.svg</c>).
    /// </summary>
    public string ForumLogo
    {
        get => this.Registry.GetValue("ForumLogo", "YAFLogo.svg");

        // saved for the board (the value of the install is used until the board has its own value)
        set => this.Registry.SetValue("ForumLogo", value, true);
    }

    /// <summary>
    /// Gets or sets the from address of the emails the forum sends.
    /// </summary>
    public string ForumEmail
    {
        get => this.Registry.GetValue("ForumEmail", string.Empty);

        // saved for the board (the value of the install is used until the board has its own value)
        set => this.Registry.SetValue("ForumEmail", value, true);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can give and remove reputation.
    /// </summary>
    public bool EnableUserReputation
    {
        get => this.Registry.GetValue("EnableUserReputation", true);

        set => this.Registry.SetValue("EnableUserReputation", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the users unlock achievements (trophies) with their posts, topics and reactions.
    /// </summary>
    public bool EnableAchievements
    {
        get => this.Registry.GetValue("EnableAchievements", true);

        set => this.Registry.SetValue("EnableAchievements", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the experts of a forum (the members with the most accepted answers and
    /// reactions in the forum) are shown with their posts, in the forum and in their profile.
    /// </summary>
    public bool ShowForumExperts
    {
        get => this.Registry.GetValue("ShowForumExperts", true);

        set => this.Registry.SetValue("ShowForumExperts", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the reputation of a user can be negative.
    /// </summary>
    public bool ReputationAllowNegative
    {
        get => this.Registry.GetValue("ReputationAllowNegative", true);

        set => this.Registry.SetValue("ReputationAllowNegative", value);
    }

    /// <summary>
    /// Gets or sets the lowest reputation value (the left end of the reputation bar).
    /// </summary>
    public int ReputationMaxNegative
    {
        get => this.Registry.GetValue("ReputationMaxNegative", -100);

        set => this.Registry.SetValue("ReputationMaxNegative", value);
    }

    /// <summary>
    /// Gets or sets the highest reputation value (the right end of the reputation bar).
    /// </summary>
    public int ReputationMaxPositive
    {
        get => this.Registry.GetValue("ReputationMaxPositive", 500);

        set => this.Registry.SetValue("ReputationMaxPositive", value);
    }

    /// <summary>
    /// Gets or sets the reputation a user needs to give reputation.
    /// </summary>
    public int ReputationMinUpVoting
    {
        get => this.Registry.GetValue("ReputationMinUpVoting", 1);

        set => this.Registry.SetValue("ReputationMinUpVoting", value);
    }

    /// <summary>
    /// Gets or sets the reputation a user needs to remove reputation.
    /// </summary>
    public int ReputationMinDownVoting
    {
        get => this.Registry.GetValue("ReputationMinDownVoting", 100);

        set => this.Registry.SetValue("ReputationMinDownVoting", value);
    }

    /// <summary>
    /// Gets or sets the posts a member needs to be no longer new (0: the post count does not make a member new).
    /// </summary>
    public int NewMemberPosts
    {
        get => this.Registry.GetValue("NewMemberPosts", 0);

        set => this.Registry.SetValue("NewMemberPosts", value);
    }

    /// <summary>
    /// Gets or sets the days a member is new after the registration (0: the age of the account does not make a member new).
    /// </summary>
    public int NewMemberDays
    {
        get => this.Registry.GetValue("NewMemberDays", 0);

        set => this.Registry.SetValue("NewMemberDays", value);
    }

    /// <summary>
    /// Gets or sets the most posts (topics and replies) of a new member in 24 hours (0: no limit).
    /// </summary>
    public int NewMemberPostsPerDay
    {
        get => this.Registry.GetValue("NewMemberPostsPerDay", 0);

        set => this.Registry.SetValue("NewMemberPostsPerDay", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether new members can not post links (in posts and the signature).
    /// </summary>
    public bool NewMemberNoLinks
    {
        get => this.Registry.GetValue("NewMemberNoLinks", false);

        set => this.Registry.SetValue("NewMemberNoLinks", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether new members can not send private messages.
    /// </summary>
    public bool NewMemberNoPrivateMessages
    {
        get => this.Registry.GetValue("NewMemberNoPrivateMessages", false);

        set => this.Registry.SetValue("NewMemberNoPrivateMessages", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether new members can not upload attachments.
    /// </summary>
    public bool NewMemberNoUploads
    {
        get => this.Registry.GetValue("NewMemberNoUploads", false);

        set => this.Registry.SetValue("NewMemberNoUploads", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether new members see a notice with their limits at the top of the pages.
    /// </summary>
    public bool NewMemberShowNotice
    {
        get => this.Registry.GetValue("NewMemberShowNotice", true);

        set => this.Registry.SetValue("NewMemberShowNotice", value);
    }

    /// <summary>
    /// Gets or sets the warning points that suspend a user (0: warnings never suspend).
    /// </summary>
    public int WarningSuspendPoints
    {
        get => this.Registry.GetValue("WarningSuspendPoints", 10);

        set => this.Registry.SetValue("WarningSuspendPoints", value);
    }

    /// <summary>
    /// Gets or sets the days a user is suspended who reached the warning points.
    /// </summary>
    public int WarningSuspendDays
    {
        get => this.Registry.GetValue("WarningSuspendDays", 7);

        set => this.Registry.SetValue("WarningSuspendDays", value);
    }

    /// <summary>
    /// Gets or sets the days the points of a warning count (the moderator can change it, 0: always).
    /// </summary>
    public int WarningExpireDays
    {
        get => this.Registry.GetValue("WarningExpireDays", 30);

        set => this.Registry.SetValue("WarningExpireDays", value);
    }

    /// <summary>
    /// Gets or sets who sees the moderation log (a <see cref="Types.Constants.ViewPermissions"/> value; moderators always see it, every member
    /// sees the actions about the member).
    /// </summary>
    public int ShowModerationLogTo
    {
        get => this.Registry.GetValue("ShowModerationLogTo", 1);

        set => this.Registry.SetValue("ShowModerationLogTo", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the moderation log shows the names of the moderators to the members
    /// (moderators always see them).
    /// </summary>
    public bool ShowModeratorNamesInLog
    {
        get => this.Registry.GetValue("ShowModeratorNamesInLog", false);

        set => this.Registry.SetValue("ShowModeratorNamesInLog", value);
    }

    /// <summary>
    /// Gets or sets the days a member can appeal against a moderation action (0: no appeals).
    /// </summary>
    public int AppealDays
    {
        get => this.Registry.GetValue("AppealDays", 14);

        set => this.Registry.SetValue("AppealDays", value);
    }

    /// <summary>
    /// Gets or sets the file extensions (comma separated, stored in lower case) that can be uploaded as attachments.
    /// </summary>
    public string AllowedFileExtensions
    {
        get =>
            this.Registry.GetValue(
                "AllowedFileExtensions",
                "bmp,doc,gif,jpg,jpeg,webp,mov,mp3,mpg,png,rar,tif,txt,xls,xml,zip");

        set => this.Registry.SetValue("AllowedFileExtensions", value.ToLower());
    }

    /// <summary>
    /// Gets or sets the HTML code of the ad that is shown after the first post of a topic (empty: no ad).
    /// </summary>
    public string AdPost
    {
        get => this.Registry.GetValue<string>("AdPost", null);

        set => this.Registry.SetValue("AdPost", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the users who are browsing a forum or topic are shown at the bottom of the page.
    /// </summary>
    public bool ShowBrowsingUsers
    {
        get => this.Registry.GetValue("ShowBrowsingUsers", true);

        set => this.Registry.SetValue("ShowBrowsingUsers", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether similar topics are shown at the bottom of a topic.
    /// </summary>
    public bool ShowSimilarTopics
    {
        get => this.Registry.GetValue("ShowSimilarTopics", true);

        set => this.Registry.SetValue("ShowSimilarTopics", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether new topics and posts are shown on the open pages
    /// (active discussions, forum list, topic list, topic) without reloading them (real-time updates).
    /// </summary>
    public bool EnableLiveUpdates
    {
        get => this.Registry.GetValue("EnableLiveUpdates", true);

        set => this.Registry.SetValue("EnableLiveUpdates", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the medals of a user are shown in the posts.
    /// </summary>
    public bool ShowMedals
    {
        get => this.Registry.GetValue("ShowMedals", true);

        set => this.Registry.SetValue("ShowMedals", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether users can send a topic by email.
    /// </summary>
    public bool AllowEmailTopic
    {
        get => this.Registry.GetValue("AllowEmailTopic", true);

        set => this.Registry.SetValue("AllowEmailTopic", value);
    }

    /* Ederon : 12/9/2007 */

    /// <summary>
    /// Gets or sets a value indicating whether users must log in to see any content; guests are sent to the login page.
    /// </summary>
    public bool RequireLogin
    {
        get => this.Registry.GetValue("RequireLogin", false);

        set => this.Registry.SetValue("RequireLogin", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the active discussions are shown on the forum index.
    /// </summary>
    public bool ShowActiveDiscussions
    {
        get => this.Registry.GetValue("ShowActiveDiscussions", true);

        set => this.Registry.SetValue("ShowActiveDiscussions", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the forum statistics are shown on the forum index.
    /// </summary>
    public bool ShowForumStatistics
    {
        get => this.Registry.GetValue("ShowForumStatistics", true);

        set => this.Registry.SetValue("ShowForumStatistics", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the users of the last 24 hours are shown in the forum statistics.
    /// </summary>
    public bool ShowRecentUsers
    {
        get => this.Registry.GetValue("ShowRecentUsers", false);

        set => this.Registry.SetValue("ShowRecentUsers", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the forum rules are shown and must be accepted before a user can register.
    /// </summary>
    public bool ShowRulesForRegistration
    {
        get => this.Registry.GetValue("ShowRulesForRegistration", true);

        set => this.Registry.SetValue("ShowRulesForRegistration", value);
    }

    /// <summary>
    /// Gets or sets when the last digest was sent (invariant culture date string).
    /// </summary>
    public string LastDigestSend
    {
        get => this.RegistryBoard.GetValue<string>("LastDigestSend", null);

        set => this.RegistryBoard.SetValue("LastDigestSend", value);
    }

    /// <summary>
    /// Gets or sets when (UTC) the search index was last updated (invariant culture date string).
    /// </summary>
    public string LastSearchIndexUpdated
    {
        get => this.RegistryBoard.GetValue<string>("LastSearchIndexUpdated", null);

        set => this.RegistryBoard.SetValue("LastSearchIndexUpdated", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the database backup runs every night (a host setting, for all boards).
    /// </summary>
    public bool DatabaseBackupEnabled
    {
        get => this.Registry.GetValue("DatabaseBackupEnabled", false);

        set => this.Registry.SetValue("DatabaseBackupEnabled", value);
    }

    /// <summary>
    /// Gets or sets the number of database backups to keep, the older ones are deleted (0 = keep all).
    /// </summary>
    public int DatabaseBackupKeep
    {
        get => this.Registry.GetValue("DatabaseBackupKeep", 7);

        set => this.Registry.SetValue("DatabaseBackupKeep", value);
    }

    /// <summary>
    /// Gets or sets the time (UTC, round-trip format) of the last database backup.
    /// </summary>
    public string LastDatabaseBackup
    {
        get => this.Registry.GetValue<string>("LastDatabaseBackup", null);

        set => this.Registry.SetValue("LastDatabaseBackup", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the digest is sent at the next run of the digest task, whatever the time is (reset after sending).
    /// </summary>
    public bool ForceDigestSend
    {
        get => this.RegistryBoard.GetValue("ForceDigestSend", false);

        set => this.RegistryBoard.SetValue("ForceDigestSend", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the search index is updated at the next run of the search index task (reset after the update).
    /// </summary>
    public bool ForceUpdateSearchIndex
    {
        get => this.RegistryBoard.GetValue("ForceUpdateSearchIndex", false);

        set => this.RegistryBoard.SetValue("ForceUpdateSearchIndex", value);
    }

    /// <summary>
    /// Gets or sets the format of the search index the posts of the board were indexed with (the version and the
    /// language), all posts are indexed again if it is not the current one.
    /// </summary>
    public string SearchIndexFormat
    {
        get => this.RegistryBoard.GetValue<string>("SearchIndexFormat", null);

        set => this.RegistryBoard.SetValue("SearchIndexFormat", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the forum index has two columns: the forums on the left, the discussions and statistics on the right.
    /// </summary>
    public bool TwoColumnBoardLayout
    {
        get => this.RegistryBoard.GetValue("TwoColumnBoardLayout", false);

        set => this.RegistryBoard.SetValue("TwoColumnBoardLayout", value);
    }

    /// <summary>
    /// Gets or sets a value indicating whether the WYSIWYG BB code editor is used; otherwise the basic BB code editor.
    /// </summary>
    public bool EnableWysiwygEditor {
        get => this.RegistryBoard.GetValue("EnableWysiwygEditor", true);

        set => this.RegistryBoard.SetValue("EnableWysiwygEditor", value);
    }

    /// <summary>
    /// Gets or sets the text of the board announcement that is shown on every page (empty: no announcement).
    /// </summary>
    public string BoardAnnouncement
    {
        get => this.RegistryBoard.GetValue("BoardAnnouncement", string.Empty);

        set => this.RegistryBoard.SetValue("BoardAnnouncement", value);
    }

    /// <summary>
    /// Gets or sets when (UTC, invariant culture date string) the board announcement ends.
    /// </summary>
    public string BoardAnnouncementUntil
    {
        get =>
            this.RegistryBoard.GetValue(
                "BoardAnnouncementUntil",
                DateTime.MinValue.ToString(CultureInfo.InvariantCulture));

        set => this.RegistryBoard.SetValue("BoardAnnouncementUntil", value);
    }

    /// <summary>
    /// Gets or sets the style of the board announcement (a Bootstrap color name such as <c>info</c> or <c>warning</c>).
    /// </summary>
    public string BoardAnnouncementType
    {
        get => this.RegistryBoard.GetValue("BoardAnnouncementType", "info");

        set => this.RegistryBoard.SetValue("BoardAnnouncementType", value);
    }

    /// <summary>
    /// Gets or sets whether the categories on the forum index are expanded or collapsed by default.
    /// </summary>
    public CollapsiblePanelState DefaultCollapsiblePanelState
    {
        get => this.RegistryBoard.GetValue("DefaultCollapsiblePanelState", CollapsiblePanelState.Expanded);

        set => this.RegistryBoard.SetValue("DefaultCollapsiblePanelState", value);
    }

    /// <summary>
    /// Gets or sets what the Enter key inserts in the editor (a line break or a new paragraph).
    /// </summary>
    public EnterMode EditorEnterMode {
        get => this.RegistryBoard.GetValue("EditorEnterMode", EnterMode.Br);

        set => this.RegistryBoard.SetValue("EditorEnterMode", value);
    }

    /// <summary>
    /// Gets or sets the settings of the whole installation (host settings), overridden by the settings of the board (<see cref="RegistryBoard"/>).
    /// </summary>
    public RegistryDictionaryOverride Registry { get; set; }

    /// <summary>
    /// Gets or sets the settings of this board.
    /// </summary>
    public RegistryDictionary RegistryBoard { get; set; }

    /// <summary>
    ///  Gets or sets the board id.
    /// </summary>
    public int BoardId { get; set; }
}