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

namespace YAF.Core.Helpers;

using System;
using System.Linq;
using System.Threading.Tasks;
using System.Web;

using YAF.Core.Model;
using YAF.Types.Modals;
using YAF.Types.Models;

/// <summary>
/// The rules for changing the title and the options of a topic, used by the edit topic dialog and the edit message page.
/// </summary>
public static class TopicEditHelper
{
    /// <summary>
    /// Checks whether the user can edit the current topic with the dialog: a moderator, or the topic starter as long as
    /// the first post can be edited (the post, topic and forum are not locked); both need the edit access of the forum.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns><c>true</c> if the user can edit the topic.</returns>
    public async static Task<bool> CanEditAsync(BoardContext context)
    {
        var topic = context.PageTopic;

        // all guests are the same user: they edit the first post
        if (topic is null || topic.TopicMovedID.HasValue || context.IsGuest || !context.ForumEditAccess)
        {
            return false;
        }

        if (context.ForumModeratorAccess)
        {
            return true;
        }

        if (topic.UserID != context.PageUserID || topic.TopicFlags.IsLocked || context.PageForum.ForumFlags.IsLocked)
        {
            return false;
        }

        var firstPost = (await context.GetRepository<Message>().GetAsync(m => m.TopicID == topic.ID && m.Position == 0))
            .FirstOrDefault();

        if (firstPost is null || firstPost.UserID != context.PageUserID || firstPost.MessageFlags.IsLocked
            || firstPost.MessageFlags.IsDeleted)
        {
            return false;
        }

        // the lock period starts when the post was written
        return context.IsAdmin || context.BoardSettings.LockPosts <= 0
                               || firstPost.Posted.AddDays(context.BoardSettings.LockPosts) >= DateTime.UtcNow;
    }

    /// <summary>
    /// Checks whether the user can change the styles of the topic title.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns><c>true</c> if the user can change the styles.</returns>
    public static bool CanEditStyles(BoardContext context)
    {
        return context.BoardSettings.UseStyledTopicTitles && (context.ForumModeratorAccess || context.IsAdmin);
    }

    /// <summary>
    /// Creates the dialog with the current values of the topic.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>The dialog.</returns>
    public static EditTopicModal CreateModal(BoardContext context)
    {
        var topic = context.PageTopic;

        var topicEvent = TopicEventHelper.ToInput(
            context.GetRepository<TopicEvent>().GetByTopic(topic.ID),
            context.PageUser.TimeZoneInfo);

        return new EditTopicModal {
                   Subject = HttpUtility.HtmlDecode(topic.TopicName),
                   Description = HttpUtility.HtmlDecode(topic.Description),
                   Priority = topic.Priority,
                   PriorityEnd = GetPriorityEnd(context),
                   Styles = topic.Styles,
                   Version = topic.Version,
                   StatusId = topic.StatusID ?? 0,
                   TagsValue = string.Join(',', context.GetRepository<TopicTag>().List(topic.ID).Select(t => t.Item2.TagName)),
                   Persistent = topic.TopicFlags.IsPersistent,
                   AddEvent = topicEvent.AddEvent,
                   AllDay = topicEvent.AllDay,
                   Start = topicEvent.Start,
                   End = topicEvent.End,
                   Location = topicEvent.Location
               };
    }

    /// <summary>
    /// Checks the new subject of the current topic: it is needed, and it must not be the subject of another topic (the
    /// same check as for a new topic) unless the user is allowed to.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="subject">The subject the user entered.</param>
    /// <returns>The tag of the POSTMESSAGE text of the error or null.</returns>
    public static string ValidateSubject(BoardContext context, string subject)
    {
        subject = HtmlTagHelper.StripHtml(subject)?.Trim();

        if (subject.IsNotSet())
        {
            return "NEED_SUBJECT";
        }

        return !context.Get<IPermissions>().Check(context.BoardSettings.AllowCreateTopicsSameName)
               && !subject.Equals(context.PageTopic.TopicName.Trim(), StringComparison.OrdinalIgnoreCase)
               && context.GetRepository<Topic>().CheckForDuplicate(subject, context.PageTopicID)
                   ? "SUBJECT_EXISTS"
                   : null;
    }

    /// <summary>
    /// Gets the end of the priority of the current topic for the form: in the time zone of the user, in minutes (the
    /// field has no seconds).
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>The end or null.</returns>
    public static DateTime? GetPriorityEnd(BoardContext context)
    {
        if (context.PageTopic.PriorityEnd is not { } priorityEnd)
        {
            return null;
        }

        var userTime = context.Get<IDateTimeService>().GetUserDateTime(priorityEnd, context.PageUser.TimeZoneInfo);

        return userTime.AddSeconds(-userTime.Second).AddMilliseconds(-userTime.Millisecond);
    }

    /// <summary>
    /// Converts the end of the priority the user entered to UTC; a normal topic has no end.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="priority">The new priority.</param>
    /// <param name="priorityEnd">The end in the time zone of the user.</param>
    /// <returns>The end or null.</returns>
    public static DateTime? ToPriorityEndUtc(BoardContext context, int priority, DateTime? priorityEnd)
    {
        return priority > 0 && priorityEnd.HasValue
                   ? DateTimeHelper.UserTimeToUtc(priorityEnd.Value, context.PageUser.TimeZoneInfo)
                   : null;
    }

    /// <summary>
    /// Gets the version to save for the current topic: a version of the forum, or the version the topic already has (the
    /// forum may no longer have it).
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="version">The version the user selected.</param>
    /// <returns>The version or null (any version).</returns>
    public static string FindVersion(BoardContext context, string version)
    {
        var topicVersion = context.PageTopic.Version;

        return ProductVersions.Find(version, context.PageForum.Versions)
               ?? (topicVersion.IsSet() && string.Equals(version, topicVersion, StringComparison.OrdinalIgnoreCase)
                       ? topicVersion
                       : null);
    }

    /// <summary>
    /// Replaces the tags of the current topic and updates the search index of the topic.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="tags">The tags, separated by commas.</param>
    /// <returns>A task.</returns>
    public async static Task SaveTagsAsync(BoardContext context, string tags)
    {
        var topicId = context.PageTopicID;

        await context.GetRepository<TopicTag>().DeleteAsync(x => x.TopicID == topicId);

        await context.GetRepository<TopicTag>().AddTagsToTopicAsync(
            tags,
            topicId,
            context.Get<ILocalization>().GetText("COMMON", "COMMON_WORDS").StringToList(','));

        // the search finds the topic with the changed title and tags
        await context.GetRepository<Message>().UpdateSearchIndexOfTopicAsync(topicId);
    }

    /// <summary>
    /// Saves the checked dialog. Options the user can not change (their fields are not shown) keep their value.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="model">The dialog.</param>
    /// <returns>A task.</returns>
    public async static Task SaveAsync(BoardContext context, EditTopicModal model)
    {
        var topic = context.PageTopic;
        var topicId = topic.ID;

        var subject = Limit(HtmlTagHelper.StripHtml(model.Subject).Trim(), 100);
        var description = Limit(HtmlTagHelper.StripHtml(model.Description), 255);
        var styles = CanEditStyles(context) ? Limit(HtmlTagHelper.StripHtml(model.Styles), 255) : topic.Styles;

        var priority = topic.Priority;
        var priorityEnd = topic.PriorityEnd;

        if (context.ForumPriorityAccess)
        {
            priority = (short)Math.Clamp(model.Priority, 0, 2);
            priorityEnd = ToPriorityEndUtc(context, priority, model.PriorityEnd);
        }

        var version = ProductVersions.Parse(context.PageForum.Versions).Count > 0
                          ? FindVersion(context, model.Version)
                          : topic.Version;

        var statusId = TopicStatusHelper.GetNewStatus(context, model.StatusId);

        var topicFlags = topic.TopicFlags;

        if (context.ForumModeratorAccess || context.IsAdmin)
        {
            topicFlags.IsPersistent = model.Persistent;
        }

        var flags = topicFlags.BitValue;

        await context.GetRepository<Topic>().UpdateOnlyAsync(
            () => new Topic {
                      TopicName = subject,
                      Description = description,
                      Styles = styles,
                      Priority = priority,
                      PriorityEnd = priorityEnd,
                      Version = version,
                      StatusID = statusId,
                      Flags = flags
                  },
            t => t.ID == topicId);

        await TopicEventHelper.SaveAsync(topicId, model, context.PageUser.TimeZoneInfo);

        await SaveTagsAsync(context, model.TagsValue);
    }

    /// <summary>
    /// Cuts a text to the length of its column (the fields of the dialog are limited too).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="length">The maximum length.</param>
    /// <returns>The text.</returns>
    private static string Limit(string text, int length)
    {
        return text?.Length > length ? text[..length] : text;
    }
}
