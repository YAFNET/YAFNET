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

namespace YAF.Types.InputModels;

/// <summary>
/// The form of Admin &gt; Host Settings: the settings of the whole installation (see the board settings).
/// </summary>
public class HostSettingsInputModel
{
    /// <summary>
    /// Gets or sets a value indicating whether banning an IP address and lifting the ban are written to the event log.
    /// </summary>
    public bool LogBannedIP { get; set; }


    /// <summary>
    /// Gets or sets a value indicating whether the location of a registering user is looked up with the IP info web service (see <see cref="IPLocatorUrlPath"/>).
    /// </summary>
    public bool EnableIPInfoService { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the version of YAF.NET is shown at the bottom of the page.
    /// </summary>
    public bool ShowYAFVersion { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the copyright notice and the link to YAF.NET are hidden in the footer.
    /// </summary>
    public bool HideCopyright { get; set; }

    /// <summary>
    /// Gets or sets the version of the database server (shown only).
    /// </summary>
    public string SQLVersion { get; set; }

    /// <summary>
    /// Gets or sets the URL of the web service that returns the location of an IP address; <c>{0}</c> is replaced with the IP address.
    /// </summary>
    public string IPLocatorUrlPath { get; set; }

    /// <summary>
    /// Gets or sets the URL of the web page that shows information about an IP address; <c>{0}</c> is replaced with the IP address.
    /// </summary>
    public string IPInfoPageURL { get; set; }

    /// <summary>
    /// Gets or sets the API key of AbuseIPDB, used to get the blacklist of IP addresses.
    /// </summary>
    public string AbuseIpDbApiKey { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether suspending a user and lifting the suspension are written to the event log.
    /// </summary>
    public bool LogUserSuspendedUnsuspended { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the deletion of a user is written to the event log.
    /// </summary>
    public bool LogUserDeleted { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether information messages are written to the event log.
    /// </summary>
    public bool LogInformation { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether application warnings are written to the event log.
    /// </summary>
    public bool LogWarning { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether application errors are written to the event log.
    /// </summary>
    public bool LogError { get; set; }

    /// <summary>
    /// Gets or sets the minimum length of a password (default <c>6</c>).
    /// </summary>
    public int MinRequiredPasswordLength { get; set; }

    /// <summary>
    /// Gets or sets the characters a user name may contain.
    /// </summary>
    public string AllowedUserNameCharacters { get; set; }

    /// <summary>
    /// Gets or sets the number of URLs in a post from which on the post is flagged as spam (depends also on the post count of the user).
    /// </summary>
    public int AllowedNumberOfUrls { get; set; }

    /// <summary>
    /// Gets or sets the maximum file size of an album image, in bytes (empty: no limit).
    /// </summary>
    public string AlbumImagesSizeMax { get; set; }

    /// <summary>
    /// Gets or sets the number of albums on a page.
    /// </summary>
    public int AlbumsPerPage { get; set; }

    /// <summary>
    /// Gets or sets the number of album images on a page.
    /// </summary>
    public int AlbumImagesPerPage { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of choices of a poll question.
    /// </summary>
    public int AllowedPollChoiceNumber { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether uploaded files are stored in the database instead of the file system.
    /// </summary>
    public bool UseFileTable { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the WYSIWYG BB code editor is used; otherwise the basic BB code editor.
    /// </summary>
    public bool EnableWysiwygEditor { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the cookie consent message is shown.
    /// </summary>
    public bool ShowCookieConsent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether search engines and bots get no session.
    /// </summary>
    public bool AbandonSessionsForDontTrack { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a password must contain a character that is no letter or digit.
    /// </summary>
    public bool PasswordRequireNonLetterOrDigit { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a password must contain a digit (<c>0</c> - <c>9</c>).
    /// </summary>
    public bool PasswordRequireDigit { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a password must contain a lower case letter (<c>a</c> - <c>z</c>).
    /// </summary>
    public bool PasswordRequireLowercase { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a password must contain an upper case letter (<c>A</c> - <c>Z</c>).
    /// </summary>
    public bool PasswordRequireUppercase { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a bot detected during the registration is banned (its IP address, user name and email address).
    /// </summary>
    public bool BanBotIpOnDetection { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new users can not register.
    /// </summary>
    public bool DisableRegistrations { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users must log in to see any content; guests are sent to the login page.
    /// </summary>
    public bool RequireLogin { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether guests see a message with the login and register links after the first post of a topic and in the header.
    /// </summary>
    public bool ShowConnectMessageInTopic { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the forum rules are shown and must be accepted before a user can register.
    /// </summary>
    public bool ShowRulesForRegistration { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can have albums (the number of albums and images is set for each group and rank).
    /// </summary>
    public bool EnableAlbum { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether large image attachments are shown as resized thumbnails.
    /// </summary>
    public bool EnableImageAttachmentResize { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the last visit of a user in each forum and topic is stored in the database to find the unread posts.
    /// </summary>
    public bool UseReadTrackingByDatabase { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether times are shown as relative times (e.g. "5 minutes ago").
    /// </summary>
    public bool ShowRelativeTime { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether all dates are shown in the Persian (Shamsi) calendar.
    /// </summary>
    public bool UseFarsiCalender { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can hide themselves from the active users list.
    /// </summary>
    public bool AllowUserHideHimself { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the online status of users is shown (hidden users are always shown as offline).
    /// </summary>
    public bool ShowUserOnlineStatus { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users have a display name that is shown instead of the user name.
    /// </summary>
    public bool EnableDisplayName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can change their display name (needs <see cref="EnableDisplayName"/>).
    /// </summary>
    public bool AllowDisplayNameModification { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether user names are shown with the style (color, font size, ...) of their group or rank.
    /// </summary>
    public bool UseStyledNicks { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether admins and moderators can style topic titles (color, font size, ...).
    /// </summary>
    public bool UseStyledTopicTitles { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether topics with a similar subject are listed while a user types the subject of a new topic.
    /// </summary>
    public bool ShowSimilarTopicsOnPostTopic { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the date a post was thanked is shown.
    /// </summary>
    public bool ShowThanksDate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can add each other as friends.
    /// </summary>
    public bool EnableBuddyList { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether nested <c>[quote]</c> tags are removed from the quoted text of a reply.
    /// </summary>
    public bool RemoveNestedQuotes { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the quick reply box is shown below the posts of a topic.
    /// </summary>
    public bool ShowQuickAnswer { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can send a topic by email.
    /// </summary>
    public bool AllowEmailTopic { get; set; }

    /// <summary>
    /// Gets or sets the age of a post in days after which its links no longer get the <c>nofollow</c> attribute (<c>0</c>: always <c>nofollow</c>, see <see cref="UseNoFollowLinks"/>).
    /// </summary>
    public int DisableNoFollowLinksAfterDay { get; set; }

    /// <summary>
    /// Gets or sets the number of days after which posts are locked and can no longer be edited or deleted (<c>0</c>: never).
    /// </summary>
    public int LockPosts { get; set; }

    /// <summary>
    /// Gets or sets who sees the share menu of a topic (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ShowShareTopicTo { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a card with information about a user is shown when the mouse is over the user name.
    /// </summary>
    public bool EnableUserInfoHoverCards { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the creator of a poll can change the question and the choices after the first vote.
    /// </summary>
    public bool AllowPollChangesAfterFirstVote { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can create poll questions that allow voting for more than one choice.
    /// </summary>
    public bool AllowMultipleChoices { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the creator of a poll can hide its results (admins and moderators always can).
    /// </summary>
    public bool AllowUsersHidePollResults { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can add images to the poll choices.
    /// </summary>
    public bool AllowUsersImagedPoll { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can send private messages to each other.
    /// </summary>
    public bool AllowPrivateMessages { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the links to the Atom feeds are shown.
    /// </summary>
    public bool ShowAtomLink { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can give and remove reputation.
    /// </summary>
    public bool EnableUserReputation { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the users unlock achievements (trophies) with their posts, topics and reactions.
    /// </summary>
    public bool EnableAchievements { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the experts of a forum are shown.
    /// </summary>
    public bool ShowForumExperts { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the reputation of a user can be negative.
    /// </summary>
    public bool ReputationAllowNegative { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether guests are shown in the detailed list of the active users.
    /// </summary>
    public bool ShowGuestsInDetailedActiveList { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether crawlers are shown in the active users lists.
    /// </summary>
    public bool ShowCrawlersInActiveList { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a deleted post leaves a note in the topic.
    /// </summary>
    public bool ShowDeletedMessages { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the note of a deleted post is shown to all users; otherwise only to admins, moderators and the author (see <see cref="ShowDeletedMessages"/>).
    /// </summary>
    public bool ShowDeletedMessagesToAll { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether links in posts open in a new window.
    /// </summary>
    public bool BlankLinks { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether links in posts get the <c>nofollow</c> attribute.
    /// </summary>
    public bool UseNoFollowLinks { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether posts of forums that do not count posts are shown in the active discussions.
    /// </summary>
    public bool NoCountForumsInActiveDiscussions { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the active discussions are shown on the forum index.
    /// </summary>
    public bool ShowActiveDiscussions { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the users of the last 24 hours are shown in the forum statistics.
    /// </summary>
    public bool ShowRecentUsers { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the forum statistics are shown on the forum index.
    /// </summary>
    public bool ShowForumStatistics { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the time it took to create the page is shown at the bottom of the page.
    /// </summary>
    public bool ShowPageGenerationTime { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the groups of a user are shown in the profile.
    /// </summary>
    public bool ShowGroupsProfile { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the users who are browsing a forum or topic are shown at the bottom of the page.
    /// </summary>
    public bool ShowBrowsingUsers { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether similar topics are shown at the bottom of a topic.
    /// </summary>
    public bool ShowSimilarTopics { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new topics and posts are shown on the open pages without reloading them.
    /// </summary>
    public bool EnableLiveUpdates { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the forum jump box is shown.
    /// </summary>
    public bool ShowForumJump { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the medals of a user are shown in the posts.
    /// </summary>
    public bool ShowMedals { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a moved topic leaves a link to its new place in the old forum.
    /// </summary>
    public bool ShowMoved { get; set; }

    /// <summary>
    /// Gets or sets who sees the link to the help pages (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ShowHelpTo { get; set; }

    /// <summary>
    /// Gets or sets who sees the link to the team page and can open it (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ShowTeamTo { get; set; }

    /// <summary>
    /// Gets or sets who can see the calendar of the events (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ShowCalendarTo { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether opening a topic scrolls to the first unread or new post.
    /// </summary>
    public bool ScrollToPost { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a "back to top" button is shown when the page is scrolled down.
    /// </summary>
    public bool ShowScrollBackToTopButton { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the forum index has two columns: the forums on the left, the discussions and statistics on the right.
    /// </summary>
    public bool TwoColumnBoardLayout { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether posts have an own context menu instead of the context menu of the browser.
    /// </summary>
    public bool UseCustomContextMenu { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether signed in users see the ad (see <see cref="AdPost"/>).
    /// </summary>
    public bool ShowAdsToSignedInUsers { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can choose their own theme.
    /// </summary>
    public bool AllowUserTheme { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can choose their own language.
    /// </summary>
    public bool AllowUserLanguage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can have a signature (the length and BB codes are set for each group and rank).
    /// </summary>
    public bool AllowSignatures { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can send emails to each other.
    /// </summary>
    public bool AllowEmailSending { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can change their email address.
    /// </summary>
    public bool AllowEmailChange { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether moderators can see the IP addresses of users.
    /// </summary>
    public bool AllowModeratorsViewIPs { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether forums can have the name of another forum.
    /// </summary>
    public bool AllowForumsWithSameName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can choose an avatar from the avatar gallery.
    /// </summary>
    public bool AvatarGallery { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can upload an avatar.
    /// </summary>
    public bool AvatarUpload { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the quick search field is shown in the header.
    /// </summary>
    public bool ShowQuickSearch { get; set; }

    /// <summary>
    /// Gets or sets the operating system of the server (shown only).
    /// </summary>
    public string AppOsName { get; set; }

    /// <summary>
    /// Gets or sets the .NET runtime version (shown only).
    /// </summary>
    public string AppRuntime { get; set; }

    /// <summary>
    /// Gets or sets the number of processor cores (shown only).
    /// </summary>
    public string AppCores { get; set; }

    /// <summary>
    /// Gets or sets the memory the application uses (shown only).
    /// </summary>
    public string AppMemory { get; set; }

    /// <summary>
    /// Gets or sets if a database backup can be made (Admin > Database > Backup), and why not.
    /// </summary>
    /// <value>The database backup status.</value>
    public string DatabaseBackup { get; set; }

    /// <summary>
    /// Gets or sets the correction of the UTC time of the server, in minutes (-720 to 720).
    /// </summary>
    public int ServerTimeCorrection { get; set; }

    /// <summary>
    /// Gets or sets the seconds after a post during which it can be changed without showing that it was edited.
    /// </summary>
    public string EditTimeOut { get; set; }

    /// <summary>
    /// Gets or sets the minimum length of a user name or display name.
    /// </summary>
    public int DisplayNameMinLength { get; set; }

    /// <summary>
    /// Gets or sets the maximum length of a user name or display name.
    /// </summary>
    public int UserNameMaxLength { get; set; }

    /// <summary>
    /// Gets or sets the maximum length of the text of a post report.
    /// </summary>
    public int MaxReportPostChars { get; set; }

    /// <summary>
    /// Gets or sets the maximum size of a post, in bytes (<c>0</c>: no limit).
    /// </summary>
    public int MaxPostSize { get; set; }

    /// <summary>
    /// Gets or sets the seconds a user must wait before the next post (does not apply to admins and moderators).
    /// </summary>
    public int PostFloodDelay { get; set; }

    /// <summary>
    /// Gets or sets the number of days the change history of a post is kept.
    /// </summary>
    public int MessageHistoryDaysToLog { get; set; }

    /// <summary>
    /// Gets or sets the number of days the event log entries are kept.
    /// </summary>
    public int EventLogMaxDays { get; set; }

    /// <summary>
    /// Gets or sets the number of days after which the IP addresses and user agents are removed from the event log
    /// entries (<c>0</c>: never).
    /// </summary>
    public int EventLogAnonymizeDays { get; set; }

    /// <summary>
    /// Gets or sets the number of days the entries of the audit log are kept.
    /// </summary>
    public int AuditLogMaxDays { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the administrators get a daily mail with the errors and warnings of
    /// the event log.
    /// </summary>
    public bool EventLogDigest { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of event log entries; older entries are deleted.
    /// </summary>
    public int EventLogMaxMessages { get; set; }

    /// <summary>
    /// Gets or sets the minimum length of a search text.
    /// </summary>
    public int SearchStringMinLength { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of search results (<c>0</c>: no limit).
    /// </summary>
    public int ReturnSearchMax { get; set; }

    /// <summary>
    /// Gets or sets how long the forum statistics are cached, in minutes.
    /// </summary>
    public int ForumStatisticsCacheTimeout { get; set; }

    /// <summary>
    /// Gets or sets how long the user statistics of the board are cached, in minutes.
    /// </summary>
    public int BoardUserStatsCacheTimeout { get; set; }

    /// <summary>
    /// Gets or sets how long the active discussions are cached, in minutes.
    /// </summary>
    public int ActiveDiscussionsCacheTimeout { get; set; }

    /// <summary>
    /// Gets or sets how long the moderators of the board are cached, in minutes.
    /// </summary>
    public int BoardModeratorsCacheTimeout { get; set; }

    /// <summary>
    /// Gets or sets how long the online status of the users is cached, in milliseconds.
    /// </summary>
    public int OnlineStatusCacheTimeout { get; set; }

    /// <summary>
    /// Gets or sets how long the data of the current user is cached, in minutes.
    /// </summary>
    public int ActiveUserLazyDataCacheTimeout { get; set; }

    /// <summary>
    /// Gets or sets who can use the search (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int SearchPermissions { get; set; }

    /// <summary>
    /// Gets or sets the spam check that is used for the posts (a <see cref="YAF.Types.Constants.SpamService"/> value).
    /// </summary>
    public string SpamServiceType { get; set; }

    /// <summary>
    /// Gets or sets what is done with a post that is detected as spam (a <see cref="YAF.Types.Constants.SpamPostHandling"/> value: nothing, flag it as unapproved or reject it).
    /// </summary>
    public string SpamMessageHandling { get; set; }

    /// <summary>
    /// Gets or sets the service that checks new users for bots (a <see cref="YAF.Types.Constants.BotSpamService"/> value: none, StopForumSpam.com, BotScout.com or both).
    /// </summary>
    public string BotSpamServiceType { get; set; }

    /// <summary>
    /// Gets or sets the number of posts from which on the posts of a user are no longer checked for spam (default <c>20</c>).
    /// </summary>
    public int IgnoreSpamWordCheckPostCount { get; set; }

    /// <summary>
    /// Gets or sets the API key of BotScout.com.
    /// </summary>
    public string BotScoutApiKey { get; set; }

    /// <summary>
    /// Gets or sets the API key of StopForumSpam.com.
    /// </summary>
    public string StopForumSpamApiKey { get; set; }

    /// <summary>
    /// Gets or sets what happens when the spam check finds a possible bot during the registration or a profile change:
    /// <c>0</c> nothing, <c>1</c> log it and send an email to the admins (a new account must be approved), <c>2</c> block the user.
    /// </summary>
    public string BotHandlingOnRegister { get; set; }

    /// <summary>
    /// Gets or sets how a new user is welcomed after the registration:
    /// <c>0</c> no welcome message, <c>1</c> an email, <c>2</c> a private message.
    /// </summary>
    public string SendWelcomeNotificationAfterRegister { get; set; }

    /// <summary>
    /// Gets or sets the file extensions (comma separated, stored in lower case) that can be uploaded as attachments.
    /// </summary>
    public string AllowedFileExtensions { get; set; }

    /// <summary>
    /// Gets or sets the maximum size of an uploaded file, in bytes (empty: no limit).
    /// </summary>
    public string MaxFileSize { get; set; }

    /// <summary>
    /// Gets or sets the maximum file size of an image attachment that is shown as image, in bytes; larger images are shown as links.
    /// </summary>
    public int PictureAttachmentDisplayTreshold { get; set; }

    /// <summary>
    /// Gets or sets the maximum width of the thumbnail of an attachment or album image, in pixels.
    /// </summary>
    public int ImageThumbnailMaxWidth { get; set; }

    /// <summary>
    /// Gets or sets the maximum height of the thumbnail of an attachment or album image, in pixels.
    /// </summary>
    public int ImageThumbnailMaxHeight { get; set; }

    /// <summary>
    /// Gets or sets the maximum width of a resized image attachment, in pixels.
    /// </summary>
    public int ImageAttachmentResizeWidth { get; set; }

    /// <summary>
    /// Gets or sets the maximum height of a resized image attachment, in pixels.
    /// </summary>
    public int ImageAttachmentResizeHeight { get; set; }

    /// <summary>
    /// Gets or sets the delay before the user info card opens, in milliseconds.
    /// </summary>
    public int HoverCardOpenDelay { get; set; }


    /// <summary>
    /// Gets or sets the number of views from which on a topic is hot (popular).
    /// </summary>
    public int PopularTopicViews { get; set; }

    /// <summary>
    /// Gets or sets the number of replies from which on a topic is hot (popular).
    /// </summary>
    public int PopularTopicReplys { get; set; }

    /// <summary>
    /// Gets or sets the number of days after its last post during which a topic can stay hot (popular).
    /// </summary>
    public int PopularTopicDays { get; set; }

    /// <summary>
    /// Gets or sets the maximum number of topics in a feed.
    /// </summary>
    public int TopicsFeedItemsCount { get; set; }

    /// <summary>
    /// Gets or sets who can open the feed of the posts of a topic (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int PostsFeedAccess { get; set; }

    /// <summary>
    /// Gets or sets who can open the feed of the latest posts (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int PostLatestFeedAccess { get; set; }

    /// <summary>
    /// Gets or sets who can open the feed of the topics (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int TopicsFeedAccess { get; set; }

    /// <summary>
    /// Gets or sets the lowest reputation value (the left end of the reputation bar).
    /// </summary>
    public int ReputationMaxNegative { get; set; }

    /// <summary>
    /// Gets or sets the highest reputation value (the right end of the reputation bar).
    /// </summary>
    public int ReputationMaxPositive { get; set; }

    /// <summary>
    /// Gets or sets the reputation a user needs to give reputation.
    /// </summary>
    public int ReputationMinUpVoting { get; set; }

    /// <summary>
    /// Gets or sets the reputation a user needs to remove reputation.
    /// </summary>
    public int ReputationMinDownVoting { get; set; }

    /// <summary>
    /// Gets or sets the posts a member needs to be no longer new (0: the post count does not make a member new).
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(0, 100000)]
    public int NewMemberPosts { get; set; }

    /// <summary>
    /// Gets or sets the days a member is new after the registration (0: the age of the account does not make a member new).
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(0, 100000)]
    public int NewMemberDays { get; set; }

    /// <summary>
    /// Gets or sets the most posts (topics and replies) of a new member in 24 hours (0: no limit).
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(0, 100000)]
    public int NewMemberPostsPerDay { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new members can not post links (in posts and the signature).
    /// </summary>
    public bool NewMemberNoLinks { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new members can not send private messages.
    /// </summary>
    public bool NewMemberNoPrivateMessages { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new members can not upload attachments.
    /// </summary>
    public bool NewMemberNoUploads { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether new members see a notice with their limits at the top of the pages.
    /// </summary>
    public bool NewMemberShowNotice { get; set; }

    /// <summary>
    /// Gets or sets the warning points that suspend a user.
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(0, 1000)]
    public int WarningSuspendPoints { get; set; }

    /// <summary>
    /// Gets or sets the days a user is suspended who reached the warning points.
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(1, 3650)]
    public int WarningSuspendDays { get; set; }

    /// <summary>
    /// Gets or sets the days the points of a warning count.
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(0, 3650)]
    public int WarningExpireDays { get; set; }

    /// <summary>
    /// Gets or sets who sees the moderation log.
    /// </summary>
    public int ShowModerationLogTo { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the moderation log shows the names of the moderators to the members.
    /// </summary>
    public bool ShowModeratorNamesInLog { get; set; }

    /// <summary>
    /// Gets or sets the days a member can appeal against a moderation action (0: no appeals).
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(0, 365)]
    public int AppealDays { get; set; }

    /// <summary>
    /// Gets or sets how long a notification message is shown, in seconds.
    /// </summary>
    public int MessageNotifcationDuration { get; set; }

    /// <summary>
    /// Gets or sets how long a user stays in the active users list after the last request, in minutes.
    /// </summary>
    public int ActiveListTime { get; set; }

    /// <summary>
    /// Gets or sets the number of topics in the active discussions list of the forum index.
    /// </summary>
    public int ActiveDiscussionsCount { get; set; }

    /// <summary>
    /// Gets or sets the number of posts on a page of a topic.
    /// </summary>
    public int PostsPerPage { get; set; }

    /// <summary>
    /// Gets or sets the number of sub forums that are listed below a forum in the forum list.
    /// </summary>
    public int SubForumsInForumList { get; set; }

    /// <summary>
    /// Gets or sets the template of the title of the browser window; <c>{title}</c> is replaced with the title of the page and <c>{boardName}</c> with the name of the board.
    /// </summary>
    public string TitleTemplate { get; set; }

    /// <summary>
    /// Gets or sets the part that is added to the page title on the second and later pages of a topic or forum; <c>{paging}</c> is replaced with the page number (e.g. "Page 2").
    /// </summary>
    public string PagingTitleTemplate { get; set; }

    /// <summary>
    /// Gets or sets the HTML code of the ad that is shown after the first post of a topic (empty: no ad).
    /// </summary>
    public string AdPost { get; set; }

    /// <summary>
    /// Gets or sets who can create a topic with the subject of an existing topic (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int AllowCreateTopicsSameName { get; set; }

    /// <summary>
    /// Gets or sets who can report posts (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ReportPostPermissions { get; set; }

    /// <summary>
    /// Gets or sets who can view the list of the active users (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ActiveUsersViewPermissions { get; set; }

    /// <summary>
    /// Gets or sets who can view the profiles of other users (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int ProfileViewPermissions { get; set; }

    /// <summary>
    /// Gets or sets who can view the members list (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int MembersListViewPermissions { get; set; }

    /// <summary>
    /// Gets or sets who can view the print view of a topic (a <see cref="YAF.Types.Constants.ViewPermissions"/> value).
    /// </summary>
    public int PrintTopicViewPermissions { get; set; }

    /// <summary>
    /// Gets or sets the maximum file size of an uploaded avatar, in bytes.
    /// </summary>
    public string AvatarSize { get; set; }

    /// <summary>
    /// Gets or sets the maximum width of an avatar, in pixels.
    /// </summary>
    public int AvatarWidth { get; set; }

    /// <summary>
    /// Gets or sets the maximum height of an avatar, in pixels.
    /// </summary>
    public int AvatarHeight { get; set; }

    /// <summary>
    /// Gets or sets the generated avatar of users without an own avatar (a <see cref="YAF.Types.Constants.AvatarStyle"/> value).
    /// </summary>
    public int AvatarStyle { get; set; }

    /// <summary>
    /// Gets or sets what the Enter key inserts in the editor (a <see cref="YAF.Types.Constants.EnterMode"/> value: a line break or a new paragraph).
    /// </summary>
    public int EditorEnterMode { get; set; }

    /// <summary>
    /// Gets or sets the tab of the host settings that was open (e.g. <c>Setup</c>), shown again after a post.
    /// </summary>
    public string LastTabId { get; set; } = "Setup";
}