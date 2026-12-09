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
namespace YAF.Core.Helpers;

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

using YAF.Core.Services;
using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// The copy of the data of a member ("Download my data", the right of access of the GDPR): a ZIP file with all data
/// the forum keeps about the member as JSON (data.json) and the files the member uploaded.
/// </summary>
public static class PersonalDataHelper
{
    /// <summary>
    /// The options of the JSON file.
    /// </summary>
    private readonly static JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>
    /// Gets the file name of the archive (<c>forum-data-{name}-{date}.zip</c>).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="now">The time of the export.</param>
    /// <returns>The file name.</returns>
    public static string FileName(User user, DateTime now)
    {
        var name = new string([.. user.Name.Select(c => char.IsLetterOrDigit(c) || c is '-' or '_' ? c : '_')]);

        return $"forum-data-{name}-{now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.zip";
    }

    /// <summary>
    /// Creates the archive of the data of the user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="membershipUser">The account of the user (null when the host manages the accounts).</param>
    /// <param name="now">The time of the export (UTC).</param>
    /// <returns>The ZIP file.</returns>
    public static async Task<byte[]> CreateArchiveAsync(User user, AspNetUsers membershipUser, DateTime now)
    {
        var context = BoardContext.Current;
        var userId = user.ID;

        var files = new List<(string Path, Func<Stream> Open)>();

        var messages = await context.GetRepository<Message>().GetAsync(m => m.UserID == userId);
        var topics = await context.GetRepository<Topic>().GetAsync(t => t.UserID == userId);

        // the names of the topics and the forums of the posts
        var topicIds = messages.Select(m => m.TopicID).Concat(topics.Select(t => t.ID)).Distinct().ToList();
        var allTopics = topicIds.Count == 0
                            ? []
                            : (await context.GetRepository<Topic>().GetAsync(t => topicIds.Contains(t.ID))).ToDictionary(t => t.ID);
        var forums = (await context.GetRepository<Forum>().GetAllAsync()).ToDictionary(f => f.ID, f => f.Name);

        string TopicName(int topicId) => allTopics.TryGetValue(topicId, out var t) ? t.TopicName : null;
        string ForumName(int? forumId) => forumId.HasValue ? forums.GetValueOrDefault(forumId.Value) : null;

        // the other members the data names
        var privateMessages = await context.GetRepository<PrivateMessage>()
                                  .GetAsync(p => p.FromUserId == userId || p.ToUserId == userId);
        var buddies = await context.GetRepository<Buddy>().GetAsync(b => b.FromUserID == userId || b.ToUserID == userId);
        var ignored = await context.GetRepository<IgnoreUser>().GetAsync(i => i.UserID == userId);
        var thanks = await context.GetRepository<Thanks>().GetAsync(t => t.ThanksFromUserID == userId);
        var reputation = await context.GetRepository<ReputationVote>().GetAsync(r => r.ReputationFromUserID == userId);

        var userIds = privateMessages.SelectMany(p => new[] { p.FromUserId, p.ToUserId })
            .Concat(buddies.SelectMany(b => new[] { b.FromUserID, b.ToUserID }))
            .Concat(ignored.Select(i => i.IgnoredUserID))
            .Concat(thanks.Select(t => t.ThanksToUserID))
            .Concat(reputation.Select(r => r.ReputationToUserID))
            .Distinct().ToList();
        var users = userIds.Count == 0
                        ? []
                        : (await context.GetRepository<User>().GetAsync(u => userIds.Contains(u.ID)))
                        .ToDictionary(u => u.ID, u => u.DisplayOrUserName());

        string UserName(int id) => users.GetValueOrDefault(id);

        // the attachments and the album images with their files
        var attachments = await context.GetRepository<Attachment>().GetAsync(a => a.UserID == userId);
        var uploadFolder = Path.Combine(context.Get<BoardInfo>().WebRootPath, context.Get<BoardFolders>().Uploads);

        var attachmentData = attachments.Select(
            a =>
                {
                    var path = $"files/attachments/{a.ID}-{SafeFileName(a.FileName)}";
                    var open = AttachmentFile(a, uploadFolder);

                    if (open is not null)
                    {
                        files.Add((path, open));
                    }

                    return new
                    {
                        a.ID, a.MessageID, a.FileName, a.ContentType, a.Bytes, a.Downloads,
                        File = open is null ? null : path
                    };
                }).ToList();

        var albums = await context.GetRepository<UserAlbum>().GetAsync(a => a.UserID == userId);
        var albumIds = albums.Select(a => a.ID).ToList();
        var images = albumIds.Count == 0
                         ? []
                         : await context.GetRepository<UserAlbumImage>().GetAsync(i => albumIds.Contains(i.AlbumID));

        var albumData = albums.Select(
            album => new
            {
                album.ID,
                album.Title,
                album.Updated,
                Images = images.Where(i => i.AlbumID == album.ID).Select(
                    i =>
                        {
                            var fileName = $"{uploadFolder}/{userId}.{i.AlbumID}.{i.FileName}";
                            fileName = File.Exists($"{fileName}.yafalbum") ? $"{fileName}.yafalbum" : fileName;
                            var path = $"files/albums/{album.ID}/{i.ID}-{SafeFileName(i.FileName)}";

                            var exists = File.Exists(fileName);

                            if (exists)
                            {
                                files.Add((path, () => File.OpenRead(fileName)));
                            }

                            return new { i.ID, i.Caption, i.FileName, i.ContentType, i.Bytes, i.Uploaded, File = exists ? path : null };
                        }).ToList()
            }).ToList();

        if (user.AvatarImage is { Length: > 0 })
        {
            var avatar = user.AvatarImage;
            files.Add(($"files/avatar{AvatarExtension(user.AvatarImageType)}", () => new MemoryStream(avatar)));
        }

        // the custom profile fields
        var definitions = (await context.GetRepository<ProfileDefinition>().GetAsync(d => d.BoardID == user.BoardID))
            .ToDictionary(d => d.ID, d => d.Name);
        var profileFields = (await context.GetRepository<ProfileCustom>().GetAsync(p => p.UserID == userId))
            .Select(p => new { Name = definitions.GetValueOrDefault(p.ProfileDefinitionID), p.Value }).ToList();

        // the groups, the achievements and the medals
        var groupIds = (await context.GetRepository<UserGroup>().GetAsync(g => g.UserID == userId)).Select(g => g.GroupID).ToList();
        var groups = groupIds.Count == 0
                         ? []
                         : (await context.GetRepository<Group>().GetAsync(g => groupIds.Contains(g.ID))).Select(g => g.Name).ToList();

        var achievements = await context.GetRepository<UserAchievement>().GetAsync(a => a.UserID == userId);
        var achievementNames = (await context.GetRepository<Achievement>().GetAsync(a => a.BoardID == user.BoardID))
            .ToDictionary(a => a.ID, a => context.Get<IAchievementService>().GetName(a));

        var medals = await context.GetRepository<UserMedal>().GetAsync(m => m.UserID == userId);
        var medalNames = (await context.GetRepository<Medal>().GetAsync(m => m.BoardID == user.BoardID)).ToDictionary(m => m.ID, m => m.Name);

        // the votes in polls
        var votes = await context.GetRepository<PollVote>().GetAsync(v => v.UserID == userId);
        var pollIds = votes.Select(v => v.PollID).Distinct().ToList();
        var polls = pollIds.Count == 0
                        ? []
                        : (await context.GetRepository<Poll>().GetAsync(p => pollIds.Contains(p.ID))).ToDictionary(p => p.ID, p => p.Question);
        var choiceIds = votes.Where(v => v.ChoiceID.HasValue).Select(v => v.ChoiceID.Value).Distinct().ToList();
        var choices = choiceIds.Count == 0
                          ? []
                          : (await context.GetRepository<Choice>().GetAsync(c => choiceIds.Contains(c.ID))).ToDictionary(c => c.ID, c => c.ChoiceName);

        // the events the member goes to
        var attending = await context.GetRepository<EventAttendee>().GetAsync(a => a.UserID == userId);
        var eventIds = attending.Select(a => a.TopicEventID).ToList();
        var events = eventIds.Count == 0
                         ? []
                         : (await context.GetRepository<TopicEvent>().GetAsync(e => eventIds.Contains(e.ID))).ToDictionary(e => e.ID);

        var passkeys = membershipUser is null
                           ? []
                           : await context.GetRepository<AspNetUserPasskeys>().GetAsync(p => p.UserId == membershipUser.Id);

        var data = new
        {
            Exported = now,
            Forum = new { context.BoardSettings.Name, Url = context.Get<BoardInfo>().ForumBaseUrl },
            Account = new
            {
                user.Name,
                user.DisplayName,
                user.Email,
                user.Joined,
                user.LastVisit,
                LastIP = user.IP,
                Posts = user.NumPosts,
                user.Points,
                user.TimeZone,
                Language = user.LanguageFile,
                user.Culture,
                Theme = user.ThemeFile,
                user.DarkMode,
                user.PageSize,
                user.Signature,
                Avatar = user.Avatar,
                user.AutoWatchTopics,
                user.DailyDigest,
                ActivityStream = user.Activity,
                user.NotificationType,
                HiddenFromOnlineList = user.UserFlags.IsActiveExcluded,
                user.Suspended,
                user.SuspendedReason,
                Groups = groups,
                EmailConfirmed = membershipUser?.EmailConfirmed,
                TwoFactorEnabled = membershipUser?.TwoFactorEnabled,
                Created = membershipUser?.CreateDate,
                LastLogin = membershipUser?.LastLoginDate,
                LastPasswordChange = membershipUser?.LastPasswordChangedDate
            },
            Profile = new
            {
                RealName = membershipUser?.Profile_RealName,
                Birthday = membershipUser?.Profile_Birthday,
                Gender = membershipUser?.Profile_Gender,
                Location = membershipUser?.Profile_Location,
                Country = membershipUser?.Profile_Country,
                Region = membershipUser?.Profile_Region,
                City = membershipUser?.Profile_City,
                Homepage = membershipUser?.Profile_Homepage,
                Blog = membershipUser?.Profile_Blog,
                Interests = membershipUser?.Profile_Interests,
                Occupation = membershipUser?.Profile_Occupation,
                CustomFields = profileFields
            },
            Topics = topics.OrderBy(t => t.Posted).Select(
                t => new
                {
                    t.ID, Forum = ForumName(t.ForumID), Subject = t.TopicName, t.Description, t.Posted, t.Views,
                    Deleted = t.TopicFlags.IsDeleted
                }),
            Posts = messages.OrderBy(m => m.Posted).Select(
                m => new
                {
                    m.ID, m.TopicID, Topic = TopicName(m.TopicID),
                    Forum = allTopics.TryGetValue(m.TopicID, out var t) ? ForumName(t.ForumID) : null,
                    m.Posted, m.Edited, m.EditReason, Text = m.MessageText, m.IP,
                    Deleted = m.MessageFlags.IsDeleted, Approved = m.MessageFlags.IsApproved
                }),
            PrivateMessages = privateMessages.OrderBy(p => p.Created).Select(
                p => new { p.ID, From = UserName(p.FromUserId), To = UserName(p.ToUserId), p.Created, p.Body }),
            Attachments = attachmentData,
            Albums = albumData,
            Bookmarks = (await context.GetRepository<Bookmark>().GetAsync(b => b.UserID == userId))
                .Select(b => new { b.MessageID, b.Note, b.Created }),
            Drafts = (await context.GetRepository<Draft>().GetAsync(d => d.UserID == userId))
                .Select(d => new { Forum = ForumName(d.ForumID), d.TopicID, d.Subject, d.Description, Text = d.MessageText, d.Updated }),
            WatchedTopics = (await context.GetRepository<WatchTopic>().GetAsync(w => w.UserID == userId))
                .Select(w => new { w.TopicID, w.Created }),
            WatchedForums = (await context.GetRepository<WatchForum>().GetAsync(w => w.UserID == userId))
                .Select(w => new { Forum = ForumName(w.ForumID), w.Created }),
            Friends = buddies.Select(
                b => new
                {
                    Name = UserName(b.FromUserID == userId ? b.ToUserID : b.FromUserID),
                    RequestedByYou = b.FromUserID == userId, b.Approved, b.Requested
                }),
            IgnoredUsers = ignored.Select(i => UserName(i.IgnoredUserID)),
            ReactionsGiven = thanks.Select(t => new { t.MessageID, To = UserName(t.ThanksToUserID), t.Reaction, Date = t.ThanksDate }),
            ReputationGiven = reputation.Select(r => new { To = UserName(r.ReputationToUserID), Date = r.VoteDate }),
            PollVotes = votes.Select(
                v => new
                {
                    Poll = polls.GetValueOrDefault(v.PollID),
                    Choice = v.ChoiceID.HasValue ? choices.GetValueOrDefault(v.ChoiceID.Value) : null
                }),
            EventsAttending = attending.Select(
                a => new
                {
                    TopicId = events.GetValueOrDefault(a.TopicEventID)?.TopicID,
                    Start = events.GetValueOrDefault(a.TopicEventID)?.StartDate,
                    a.Created
                }),
            Warnings = (await context.GetRepository<UserWarning>().GetAsync(w => w.UserID == userId))
                .Select(w => new { w.MessageID, w.Reason, w.Points, w.Created, w.Expires }),
            Achievements = achievements.Select(
                a => new { Name = achievementNames.GetValueOrDefault(a.AchievementID), a.DateAwarded }),
            Medals = medals.Select(m => new { Name = medalNames.GetValueOrDefault(m.MedalID), m.Message, m.DateAwarded }),
            Passkeys = passkeys.Select(p => new { p.Name, p.Created, p.LastUsed })
        };

        using var stream = new MemoryStream();

        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
        {
            await using (var entry = await zip.CreateEntry("data.json").OpenAsync())
            {
                await JsonSerializer.SerializeAsync(entry, data, JsonOptions);
            }

            foreach (var (path, open) in files)
            {
                try
                {
                    await using var source = open();
                    await using var entry = await zip.CreateEntry(path).OpenAsync();

                    await source.CopyToAsync(entry);
                }
                catch (IOException)
                {
                    // a file that can not be read is left out (it is listed in data.json)
                }
            }
        }

        return stream.ToArray();
    }

    /// <summary>
    /// Gets a function that opens the file of an attachment (stored in the database or in the uploads folder).
    /// </summary>
    /// <param name="attachment">The attachment.</param>
    /// <param name="uploadFolder">The full path of the uploads folder.</param>
    /// <returns>The function that opens the file, null when the file is missing.</returns>
    private static Func<Stream> AttachmentFile(Attachment attachment, string uploadFolder)
    {
        if (attachment.FileData is not null)
        {
            var bytes = attachment.FileData;

            return () => new MemoryStream(bytes);
        }

        var prefix = attachment.MessageID > 0 ? attachment.MessageID.ToString() : $"u{attachment.UserID}";

        string[] candidates =
        [
            Path.Combine(uploadFolder, $"{prefix}.{attachment.FileName}"),
            Path.Combine(uploadFolder, $"{(attachment.MessageID > 0 ? prefix : $"u{attachment.UserID}-{attachment.ID}")}.{attachment.FileName}.yafupload"),
            Path.Combine(uploadFolder, $"{prefix}.{attachment.FileName}.yafupload")
        ];

        var fileName = candidates.FirstOrDefault(File.Exists);

        return fileName is null ? null : () => File.OpenRead(fileName);
    }

    /// <summary>
    /// Makes a file name safe for the archive: without folders and characters a ZIP tool could misread.
    /// </summary>
    /// <param name="fileName">The file name.</param>
    /// <returns>The file name with the invalid characters replaced by <c>_</c>.</returns>
    private static string SafeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName ?? string.Empty);

        return new string([.. name.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c)]);
    }

    /// <summary>
    /// Gets the file extension of the uploaded avatar.
    /// </summary>
    /// <param name="contentType">The content type of the avatar.</param>
    /// <returns>The extension (<c>.jpg</c> for unknown types).</returns>
    private static string AvatarExtension(string contentType)
    {
        return contentType switch
        {
            "image/png" => ".png",
            "image/gif" => ".gif",
            "image/webp" => ".webp",
            _ => ".jpg"
        };
    }
}
