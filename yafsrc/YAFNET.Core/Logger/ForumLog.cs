/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

namespace YAF.Core.Logger;

using System;

using Microsoft.Extensions.Logging;

/// <summary>
/// The log messages of the forum with a fixed text, as <c>[LoggerMessage]</c> methods: the values are named values of a
/// structured entry (e.g. <c>{UserName}</c>) and the text is only formatted when a logger writes the entry. The event log
/// of the forum writes them with the event log type of their level; a value <c>{UserId}</c> (an <see cref="int"/>) is
/// the user of the entry, a value <c>{Source}</c> its source (otherwise the category of the logger).
/// </summary>
/// <remarks>
/// The event ids start at 10001, apart from the numbers of the event log types the logger extensions use as event ids
/// (e.g. <c>Information</c> = 2, <c>UserDeleted</c> = 1002). New messages get the next free id.
/// </remarks>
public static partial class ForumLog
{
    /// <summary>
    /// Logs that a background task failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="taskName">The value of <c>{TaskName}</c>.</param>
    [LoggerMessage(EventId = 10001, Level = LogLevel.Error, Message = "Error In {TaskName} Task")]
    public static partial void TaskFailed(this ILogger logger, Exception exception, string taskName);

    /// <summary>
    /// Logs that the search index was updated.
    /// </summary>
    /// <param name="logger">The logger.</param>
    [LoggerMessage(EventId = 10002, Level = LogLevel.Information, Message = "search index updated")]
    public static partial void SearchIndexUpdated(this ILogger logger);

    /// <summary>
    /// Logs that the prune task started.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="forumId">The value of <c>{ForumId}</c>.</param>
    /// <param name="days">The value of <c>{Days}</c>.</param>
    /// <param name="permDelete">The value of <c>{PermDelete}</c>.</param>
    [LoggerMessage(EventId = 10003, Level = LogLevel.Information, Message = "Starting Prune Task for ForumID {ForumId}, {Days} Days, Perm Delete {PermDelete}.")]
    public static partial void PruneTaskStarted(this ILogger logger, int forumId, int days, bool permDelete);

    /// <summary>
    /// Logs that the prune task is complete.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="count">The value of <c>{Count}</c>.</param>
    [LoggerMessage(EventId = 10004, Level = LogLevel.Information, Message = "Prune Task Complete. Pruned {Count} topics.")]
    public static partial void PruneTaskCompleted(this ILogger logger, int count);

    /// <summary>
    /// Logs that the prune task failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="message">The value of <c>{Message}</c>.</param>
    [LoggerMessage(EventId = 10005, Level = LogLevel.Error, Message = "Error In Prune Topic Task: {Message}")]
    public static partial void PruneTaskFailed(this ILogger logger, Exception exception, string message);

    /// <summary>
    /// Logs that a forum was deleted.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="forumId">The value of <c>{ForumId}</c>.</param>
    [LoggerMessage(EventId = 10006, Level = LogLevel.Information, Message = "Forum (ID: {ForumId}) Delete Task Complete.")]
    public static partial void ForumDeleteCompleted(this ILogger logger, int forumId);

    /// <summary>
    /// Logs that a forum was deleted and its topics were moved.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="forumId">The value of <c>{ForumId}</c>.</param>
    /// <param name="newForumId">The value of <c>{NewForumId}</c>.</param>
    [LoggerMessage(EventId = 10007, Level = LogLevel.Information, Message = "Forum (ID: {ForumId}) Delete Task Complete, and Topics has been moved to Forum (ID: {NewForumId})")]
    public static partial void ForumDeleteCompletedTopicsMoved(this ILogger logger, int forumId, int newForumId);

    /// <summary>
    /// Logs that the delete of a forum failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="forumId">The value of <c>{ForumId}</c>.</param>
    [LoggerMessage(EventId = 10008, Level = LogLevel.Error, Message = "Error In (ID: {ForumId}) Delete Task")]
    public static partial void ForumDeleteFailed(this ILogger logger, Exception exception, int forumId);

    /// <summary>
    /// Logs that the digest found no user.
    /// </summary>
    /// <param name="logger">The logger.</param>
    [LoggerMessage(EventId = 10009, Level = LogLevel.Information, Message = "no user found")]
    public static partial void DigestNoUsers(this ILogger logger);

    /// <summary>
    /// Logs that the digest of a user failed (the entry has the user).
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="userId">The value of <c>{UserId}</c>.</param>
    [LoggerMessage(EventId = 10010, Level = LogLevel.Error, Message = "Error In Creating Digest for PageUser {UserId}")]
    public static partial void DigestFailedForUser(this ILogger logger, Exception exception, int userId);

    /// <summary>
    /// Logs that the digest mails were queued.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="count">The value of <c>{Count}</c>.</param>
    [LoggerMessage(EventId = 10011, Level = LogLevel.Information, Message = "Digest queued for {Count} user(s)")]
    public static partial void DigestQueued(this ILogger logger, int count);

    /// <summary>
    /// Logs that a database backup was created.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="name">The value of <c>{Name}</c>.</param>
    [LoggerMessage(EventId = 10012, Level = LogLevel.Information, Message = "Database backup created: {Name}")]
    public static partial void DatabaseBackupCreated(this ILogger logger, string name);

    /// <summary>
    /// Logs that old topics were locked.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="taskName">The value of <c>{TaskName}</c>.</param>
    /// <param name="count">The value of <c>{Count}</c>.</param>
    [LoggerMessage(EventId = 10013, Level = LogLevel.Information, Message = "{TaskName}: {Count} topics locked")]
    public static partial void TopicsAutoLocked(this ILogger logger, string taskName, int count);

    /// <summary>
    /// Logs that a user was locked out after failed logins.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="userName">The value of <c>{UserName}</c>.</param>
    /// <param name="lockoutEnd">The value of <c>{LockoutEnd}</c>.</param>
    [LoggerMessage(EventId = 10014, Level = LogLevel.Information, Message = "User: {UserName} has reached the Limit of 10 failed login attempts and is locked out until {LockoutEnd}")]
    public static partial void UserLockedOut(this ILogger logger, string userName, DateTime? lockoutEnd);

    /// <summary>
    /// Logs that an error with its (e.g. localized) message.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="message">The value of <c>{Message}</c>.</param>
    [LoggerMessage(EventId = 10015, Level = LogLevel.Error, Message = "{Message}")]
    public static partial void Failure(this ILogger logger, Exception exception, string message);

    /// <summary>
    /// Logs that the upload of an attachment failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10016, Level = LogLevel.Error, Message = "Error during Attachment upload")]
    public static partial void AttachmentUploadFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the mime type of a file extension is unknown.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="extension">The value of <c>{Extension}</c>.</param>
    /// <param name="contentType">The value of <c>{ContentType}</c>.</param>
    [LoggerMessage(EventId = 10017, Level = LogLevel.Information, Message = "Mimetype for Extension: '{Extension}' with type: '{ContentType}' not found!")]
    public static partial void MimeTypeNotFound(this ILogger logger, string extension, string contentType);

    /// <summary>
    /// Logs that the user or page data of a request could not be loaded.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="url">The value of <c>{Url}</c>.</param>
    [LoggerMessage(EventId = 10018, Level = LogLevel.Error, Message = "Failure Initializing User/Page (URL: {Url}).")]
    public static partial void PageLoadFailed(this ILogger logger, Exception exception, string url);

    /// <summary>
    /// Logs that the app icons of the board logo could not be created.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10019, Level = LogLevel.Error, Message = "Creating the app icons failed")]
    public static partial void AppIconsFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that no posts were found for a topic.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10020, Level = LogLevel.Error, Message = "No posts were found for topic")]
    public static partial void TopicPostsNotFound(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that an event handler failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="handler">The value of <c>{Handler}</c>.</param>
    [LoggerMessage(EventId = 10021, Level = LogLevel.Error, Message = "Exception Raising Event to Handler: {Handler}")]
    public static partial void EventHandlerFailed(this ILogger logger, Exception exception, string handler);

    /// <summary>
    /// Logs that the check of the achievements failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10022, Level = LogLevel.Error, Message = "Checking the achievements failed")]
    public static partial void AchievementsCheckFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that a start task of the application failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="task">The value of <c>{Task}</c>.</param>
    [LoggerMessage(EventId = 10023, Level = LogLevel.Error, Message = "Failed to start: {Task}")]
    public static partial void AppInitTaskFailed(this ILogger logger, Exception exception, string task);

    /// <summary>
    /// Logs that the application stopped while background tasks were still working.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="tasks">The value of <c>{Tasks}</c>.</param>
    [LoggerMessage(EventId = 10062, Level = LogLevel.Warning, Message = "The application stopped before these background tasks were finished: {Tasks}")]
    public static partial void TasksNotFinished(this ILogger logger, string tasks);

    /// <summary>
    /// Logs that the forum user of an identity user could not be created.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10024, Level = LogLevel.Error, Message = "Error in CreateForumUser")]
    public static partial void CreateForumUserFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the forums of the board could not be loaded.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10025, Level = LogLevel.Error, Message = "Loading the forums of the board failed")]
    public static partial void BoardForumsLoadFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the check whether the database can be backed up failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10026, Level = LogLevel.Error, Message = "Database backup support check failed")]
    public static partial void BackupSupportCheckFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that a file was skipped in a database backup.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="file">The value of <c>{File}</c>.</param>
    /// <param name="message">The value of <c>{Message}</c>.</param>
    [LoggerMessage(EventId = 10027, Level = LogLevel.Warning, Message = "Database backup: {File} skipped: {Message}")]
    public static partial void BackupFileSkipped(this ILogger logger, string file, string message);

    /// <summary>
    /// Logs that a file could not be deleted.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="path">The value of <c>{Path}</c>.</param>
    /// <param name="message">The value of <c>{Message}</c>.</param>
    [LoggerMessage(EventId = 10028, Level = LogLevel.Warning, Message = "Could not delete {Path}: {Message}")]
    public static partial void FileDeleteFailed(this ILogger logger, string path, string message);

    /// <summary>
    /// Logs that the verification mail could not be sent.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="email">The value of <c>{Email}</c>.</param>
    [LoggerMessage(EventId = 10029, Level = LogLevel.Error, Message = "Verification mail to {Email} failed")]
    public static partial void VerificationMailFailed(this ILogger logger, Exception exception, string email);

    /// <summary>
    /// Logs that a spam bot check failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10030, Level = LogLevel.Error, Message = "Error while Checking for Bot")]
    public static partial void BotCheckFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the check of an e-mail address against a banned mask failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="mask">The value of <c>{Mask}</c>.</param>
    [LoggerMessage(EventId = 10031, Level = LogLevel.Error, Message = "Error while Checking for Bot Email (Check: {Mask})")]
    public static partial void BotEmailCheckFailed(this ILogger logger, Exception exception, string mask);

    /// <summary>
    /// Logs that the check of a name against a banned mask failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="mask">The value of <c>{Mask}</c>.</param>
    [LoggerMessage(EventId = 10032, Level = LogLevel.Error, Message = "Error while Checking for Bot Name (Check: {Mask})")]
    public static partial void BotNameCheckFailed(this ILogger logger, Exception exception, string mask);

    /// <summary>
    /// Logs that the IP address could not be converted.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10033, Level = LogLevel.Error, Message = "Exception in GetIpAddressAsString")]
    public static partial void IpAddressFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the forum was upgraded.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="version">The value of <c>{Version}</c>.</param>
    [LoggerMessage(EventId = 10034, Level = LogLevel.Information, Message = "YAF.NET Upgraded to Version {Version}")]
    public static partial void ForumUpgraded(this ILogger logger, string version);

    /// <summary>
    /// Logs that the blacklist of AbuseIPDB could not be loaded.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10035, Level = LogLevel.Error, Message = "The blacklist of AbuseIPDB could not be loaded")]
    public static partial void AbuseIpDbBlacklistFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that a database backup failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10036, Level = LogLevel.Error, Message = "Database backup failed")]
    public static partial void BackupFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that a bad word expression could not be used.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="expression">The value of <c>{Expression}</c>.</param>
    [LoggerMessage(EventId = 10037, Level = LogLevel.Warning, Message = "Couldn't run RegEx for Bad Word Replace value: {Expression}")]
    public static partial void BadWordRegexFailed(this ILogger logger, string expression);

    /// <summary>
    /// Logs that a spam word expression could not be used.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="expression">The value of <c>{Expression}</c>.</param>
    [LoggerMessage(EventId = 10038, Level = LogLevel.Warning, Message = "Couldn't run RegEx for Spam Word Replace value: {Expression}")]
    public static partial void SpamWordRegexFailed(this ILogger logger, string expression);

    /// <summary>
    /// Logs that the latest version information could not be loaded.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10039, Level = LogLevel.Error, Message = "Exception In LatestInformationService")]
    public static partial void LatestInformationFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the database provider could not be read.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10040, Level = LogLevel.Error, Message = "Unable to get the database provider")]
    public static partial void DatabaseProviderUnknown(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that a mail could not be sent.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10041, Level = LogLevel.Error, Message = "Mail Error")]
    public static partial void MailFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the mail server throttled the mails.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="reason">The value of <c>{Reason}</c>.</param>
    /// <param name="detail">The value of <c>{Detail}</c>.</param>
    [LoggerMessage(EventId = 10042, Level = LogLevel.Warning, Message = "{Reason} ({Detail})")]
    public static partial void MailThrottled(this ILogger logger, string reason, string detail);

    /// <summary>
    /// Logs that the menu items of a plugin failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="plugin">The value of <c>{Plugin}</c>.</param>
    [LoggerMessage(EventId = 10043, Level = LogLevel.Error, Message = "The menu items of the plugin {Plugin} failed")]
    public static partial void PluginMenuFailed(this ILogger logger, Exception exception, string plugin);

    /// <summary>
    /// Logs that the mail queue failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10044, Level = LogLevel.Error, Message = "Error in the mail queue")]
    public static partial void MailQueueFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that a changed BB code extension was not updated by the import.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="name">The value of <c>{Name}</c>.</param>
    [LoggerMessage(EventId = 10045, Level = LogLevel.Warning, Message = "The BBCode extension {Name} was changed by an admin and is not updated. The forum has a new version of it in BBCodeExtensions.xml, import the file to use it.")]
    public static partial void BBCodeExtensionNotUpdated(this ILogger logger, string name);

    /// <summary>
    /// Logs that a user was not imported.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="userName">The value of <c>{UserName}</c>.</param>
    /// <param name="errors">The value of <c>{Errors}</c>.</param>
    [LoggerMessage(EventId = 10046, Level = LogLevel.Warning, Message = "User {UserName} not imported: {Errors}")]
    public static partial void UserNotImported(this ILogger logger, string userName, string errors);

    /// <summary>
    /// Logs that the notification of a reported post failed (the entry has the user).
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="userId">The value of <c>{UserId}</c>.</param>
    [LoggerMessage(EventId = 10047, Level = LogLevel.Error, Message = "Send Message Report Notification Error for UserID {UserId}")]
    public static partial void ReportNotificationFailed(this ILogger logger, Exception exception, int userId);

    /// <summary>
    /// Logs that a notification failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="notification">The value of <c>{Notification}</c>.</param>
    [LoggerMessage(EventId = 10048, Level = LogLevel.Error, Message = "{Notification} Notification Error")]
    public static partial void NotificationFailed(this ILogger logger, Exception exception, string notification);

    /// <summary>
    /// Logs that a search failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10049, Level = LogLevel.Error, Message = "Search Error")]
    public static partial void SearchFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that a banned user agent pattern is invalid.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="pattern">The value of <c>{Pattern}</c>.</param>
    [LoggerMessage(EventId = 10050, Level = LogLevel.Error, Message = "Invalid banned user agent pattern: {Pattern}")]
    public static partial void BannedUserAgentPatternInvalid(this ILogger logger, Exception exception, string pattern);

    /// <summary>
    /// Logs that a scheduled topic was not published (the entry has the user).
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="subject">The value of <c>{Subject}</c>.</param>
    /// <param name="userId">The value of <c>{UserId}</c>.</param>
    /// <param name="forumId">The value of <c>{ForumId}</c>.</param>
    [LoggerMessage(EventId = 10051, Level = LogLevel.Warning, Message = "The scheduled topic \"{Subject}\" of the user {UserId} was not published: the user can't post in the forum {ForumId} (anymore).")]
    public static partial void ScheduledTopicNotPublished(this ILogger logger, string subject, int userId, int forumId);

    /// <summary>
    /// Logs that a scheduled topic was published (the entry has the user).
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="subject">The value of <c>{Subject}</c>.</param>
    /// <param name="userId">The value of <c>{UserId}</c>.</param>
    /// <param name="topicId">The value of <c>{TopicId}</c>.</param>
    [LoggerMessage(EventId = 10052, Level = LogLevel.Information, Message = "The scheduled topic \"{Subject}\" of the user {UserId} was published (topic {TopicId}).")]
    public static partial void ScheduledTopicPublished(this ILogger logger, string subject, int userId, int topicId);

    /// <summary>
    /// Logs that the mail server refused a mail.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="email">The value of <c>{Email}</c>.</param>
    /// <param name="subject">The value of <c>{Subject}</c>.</param>
    /// <param name="error">The value of <c>{Error}</c>.</param>
    [LoggerMessage(EventId = 10053, Level = LogLevel.Warning, Message = "The mail to {Email} (\"{Subject}\") was refused by the mail server and is not sent again: {Error}")]
    public static partial void MailRefused(this ILogger logger, string email, string subject, string error);

    /// <summary>
    /// Logs that a mail was given up.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="email">The value of <c>{Email}</c>.</param>
    /// <param name="subject">The value of <c>{Subject}</c>.</param>
    /// <param name="days">The value of <c>{Days}</c>.</param>
    /// <param name="error">The value of <c>{Error}</c>.</param>
    [LoggerMessage(EventId = 10054, Level = LogLevel.Warning, Message = "The mail to {Email} (\"{Subject}\") could not be sent for {Days} days and is not sent again: {Error}")]
    public static partial void MailGivenUp(this ILogger logger, string email, string subject, double days, string error);

    /// <summary>
    /// Logs that the mail server throttles the mails.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="error">The value of <c>{Error}</c>.</param>
    /// <param name="until">The value of <c>{Until}</c>.</param>
    [LoggerMessage(EventId = 10055, Level = LogLevel.Warning, Message = "The mail server throttles the sending ({Error}), the waiting mails are sent after {Until:u}.")]
    public static partial void MailServerThrottles(this ILogger logger, string error, DateTime until);

    /// <summary>
    /// Logs that mails are sent again later.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="count">The value of <c>{Count}</c>.</param>
    /// <param name="error">The value of <c>{Error}</c>.</param>
    [LoggerMessage(EventId = 10056, Level = LogLevel.Warning, Message = "{Count} mail(s) could not be sent, they are sent again later: {Error}")]
    public static partial void MailsRetryLater(this ILogger logger, int count, string error);

    /// <summary>
    /// Logs that the notification of an unlocked achievement failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10057, Level = LogLevel.Error, Message = "Achievement notification failed")]
    public static partial void AchievementNotificationFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the real-time update of a new post failed.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10058, Level = LogLevel.Error, Message = "Real-time update failed")]
    public static partial void RealTimeUpdateFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the file of an attachment could not be deleted.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10059, Level = LogLevel.Error, Message = "Error Deleting Attachment")]
    public static partial void AttachmentDeleteFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that a mail of the mail queue could not be read.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="mailId">The value of <c>{MailId}</c>.</param>
    [LoggerMessage(EventId = 10060, Level = LogLevel.Error, Message = "The mail {MailId} of the mail queue can not be read")]
    public static partial void MailUnreadable(this ILogger logger, Exception exception, int mailId);

    /// <summary>
    /// Logs that the daily mail with the errors and warnings of the event log was queued.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="entries">The value of <c>{Entries}</c>.</param>
    /// <param name="count">The value of <c>{Count}</c>.</param>
    [LoggerMessage(EventId = 10061, Level = LogLevel.Information, Message = "Event log digest with {Entries} error(s) and warning(s) queued for {Count} administrator(s)")]
    public static partial void EventLogDigestQueued(this ILogger logger, int entries, int count);

    /// <summary>
    /// Logs that a feed could not be created, the feed reader gets "not found".
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10062, Level = LogLevel.Error, Message = "The feed could not be created")]
    public static partial void FeedFailed(this ILogger logger, Exception exception);

    /// <summary>
    /// Logs that the number of posts of a topic is wrong after a post was deleted or restored.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="topicId">The topic id.</param>
    [LoggerMessage(EventId = 10063, Level = LogLevel.Warning, Message = "The number of posts of the topic {TopicId} could not be updated")]
    public static partial void TopicPostCountFailed(this ILogger logger, Exception exception, int topicId);

    /// <summary>
    /// Logs that the positions of the posts of a topic are wrong after a post was erased.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    /// <param name="topicId">The topic id.</param>
    [LoggerMessage(EventId = 10064, Level = LogLevel.Warning, Message = "The positions of the posts of the topic {TopicId} could not be updated")]
    public static partial void PostPositionsFailed(this ILogger logger, Exception exception, int topicId);

    /// <summary>
    /// Logs that the files of an uploaded theme could not be saved.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="exception">The exception.</param>
    [LoggerMessage(EventId = 10065, Level = LogLevel.Error, Message = "The uploaded theme could not be saved")]
    public static partial void ThemeNotSaved(this ILogger logger, Exception exception);
}
