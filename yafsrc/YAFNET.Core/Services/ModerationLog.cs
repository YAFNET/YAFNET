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

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// The moderation log: what the moderators did with the posts, topics and accounts of the members, and the appeals of
/// the members against it (another moderator decides).
/// </summary>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="boardSettings">Gets the current settings of the board (they change when an administrator saves them).</param>
/// <param name="activityStream">The activity stream.</param>
/// <param name="raiseEvent">The raise event.</param>
/// <param name="moderationActionRepository">The moderation action repository.</param>
/// <param name="activeAccessRepository">The active access repository.</param>
/// <param name="userRepository">The user repository.</param>
/// <param name="messageRepository">The message repository.</param>
/// <param name="topicRepository">The topic repository.</param>
/// <param name="userWarningRepository">The user warning repository.</param>
public class ModerationLog(
    BoardContext boardContext,
    Func<BoardSettings> boardSettings,
    IActivityStream activityStream,
    IRaiseEvent raiseEvent,
    IRepository<ModerationAction> moderationActionRepository,
    IRepository<ActiveAccess> activeAccessRepository,
    IRepository<User> userRepository,
    IRepository<Message> messageRepository,
    IRepository<Topic> topicRepository,
    IRepository<UserWarning> userWarningRepository) : IModerationLog
{
    /// <summary>
    /// The most characters of the reason, the subject and the details of an entry.
    /// </summary>
    private const int MaxLength = 255;

    /// <summary>
    /// The most characters of an appeal and of the answer.
    /// </summary>
    private const int MaxAppealLength = 1000;

    /// <summary>
    /// Checks whether a member can appeal against an action of this kind (not against an action that undid an
    /// action, like a restored post).
    /// </summary>
    /// <param name="action">The kind of the action.</param>
    /// <returns><c>true</c> if the action can be appealed.</returns>
    public static bool IsAppealable(ModerationActionType action)
    {
        return action is ModerationActionType.DeletePost or ModerationActionType.DeleteTopic
                   or ModerationActionType.LockTopic or ModerationActionType.MoveTopic or ModerationActionType.MovePost
                   or ModerationActionType.MergeTopic or ModerationActionType.SplitTopic
                   or ModerationActionType.EditPost or ModerationActionType.EditTopic or ModerationActionType.Warn
                   or ModerationActionType.Suspend;
    }

    /// <summary>
    /// Checks whether an accepted appeal undoes an action of this kind (a moved, merged, split or edited post is
    /// changed back by the moderator).
    /// </summary>
    /// <param name="action">The kind of the action.</param>
    /// <returns><c>true</c> if the action is undone automatically.</returns>
    public static bool IsUndoable(ModerationActionType action)
    {
        return action is ModerationActionType.DeletePost or ModerationActionType.DeleteTopic
                   or ModerationActionType.LockTopic or ModerationActionType.Warn or ModerationActionType.Suspend;
    }

    /// <summary>
    /// Checks whether the action is about the account of the member (a warning, a suspension): only moderators and
    /// the member see it.
    /// </summary>
    /// <param name="action">The kind of the action.</param>
    /// <returns><c>true</c> if the action is about the account.</returns>
    public static bool IsPersonal(ModerationActionType action)
    {
        return action is ModerationActionType.Warn or ModerationActionType.Suspend or ModerationActionType.Unsuspend;
    }

    /// <inheritdoc />
    public async Task<ModerationAction> AddAsync(
        ModerationActionType action,
        int? userId,
        Topic topic = null,
        int? messageId = null,
        string reason = null,
        string details = null,
        int? itemId = null)
    {
        var context = boardContext;

        // a moderator who deletes or moves the own post does not moderate
        if (userId == context.PageUserID)
        {
            return null;
        }

        var entry = new ModerationAction
                        {
                            BoardID = context.PageBoardID,
                            Action = (int)action,
                            ModeratorID = context.PageUserID,
                            UserID = userId,
                            ForumID = topic?.ForumID,
                            TopicID = topic?.ID,
                            MessageID = messageId,
                            ItemID = itemId,
                            Subject = Limit(topic?.TopicName, MaxLength),
                            Reason = Limit(reason, MaxLength),
                            Details = Limit(details, MaxLength),
                            Created = DateTime.UtcNow
                        };

        entry.ID = await moderationActionRepository.InsertAsync(entry);

        this.Notify(entry, false);

        return entry;
    }

    /// <inheritdoc />
    public async Task<(List<ModerationAction> Actions, long Total)> GetLogAsync(
        int boardId,
        int userId,
        bool isAdmin,
        bool mine,
        bool openAppeals,
        int pageIndex,
        int pageSize)
    {
        var expression = moderationActionRepository.DbAccess.From<ModerationAction>()
            .Where(a => a.BoardID == boardId);

        if (mine)
        {
            expression.And(a => a.UserID == userId);
        }
        else if (!isAdmin)
        {
            var access = await activeAccessRepository.GetAsync(a => a.UserID == userId);

            // an empty list would be no valid sql
            List<int?> readable = [-1, .. access.Where(a => a.ReadAccess).Select(a => (int?)a.ForumID)];
            List<int?> moderated = [-1, .. access.Where(a => a.ModeratorAccess).Select(a => (int?)a.ForumID)];

            var personal = Enum.GetValues<ModerationActionType>().Where(IsPersonal).Select(action => (int)action).ToArray();

            expression.And(
                a => a.UserID == userId || Sql.In(a.ForumID, moderated)
                                        || Sql.In(a.ForumID, readable) && !Sql.In(a.Action, personal));
        }

        if (openAppeals)
        {
            expression.And(a => a.AppealStatus == (int)AppealStatus.Open);
        }

        var total = await moderationActionRepository.DbAccess.ExecuteAsync(db => db.RowCountAsync(expression));

        expression.OrderByDescending(a => a.Created).ThenByDescending(a => a.ID).Page(pageIndex + 1, pageSize);

        var actions = await moderationActionRepository.DbAccess.ExecuteAsync(db => db.SelectAsync(expression));

        return (actions, total);
    }

    /// <inheritdoc />
    public bool CanAppeal(ModerationAction action, int userId)
    {
        var days = boardSettings().AppealDays;

        return days > 0 && action.UserID == userId && action.AppealStatus == (int)AppealStatus.None
               && IsAppealable((ModerationActionType)action.Action) && action.Created.AddDays(days) >= DateTime.UtcNow;
    }

    /// <inheritdoc />
    public async Task<bool> AppealAsync(ModerationAction action, int userId, string text)
    {
        if (!this.CanAppeal(action, userId) || text.IsNotSet() || text.Trim().Length == 0)
        {
            return false;
        }

        var appealText = Limit(text, MaxAppealLength);
        var appealed = DateTime.UtcNow;

        var updated = await moderationActionRepository.UpdateOnlyAsync(
            () => new ModerationAction
                      {
                          AppealStatus = (int)AppealStatus.Open, AppealText = appealText, Appealed = appealed
                      },
            a => a.ID == action.ID && a.AppealStatus == (int)AppealStatus.None);

        return updated > 0;
    }

    /// <inheritdoc />
    public async Task<bool> CanDecideAsync(ModerationAction action, int userId, bool isAdmin)
    {
        if (action.AppealStatus != (int)AppealStatus.Open || action.UserID == userId)
        {
            return false;
        }

        if (isAdmin)
        {
            return true;
        }

        // another moderator decides, a suspension only an administrator
        if (action.ModeratorID == userId || !action.ForumID.HasValue
                                         || (ModerationActionType)action.Action is ModerationActionType.Suspend
                                             or ModerationActionType.Unsuspend)
        {
            return false;
        }

        return await activeAccessRepository.ExistsAsync(
                   a => a.UserID == userId && a.ForumID == action.ForumID.Value && a.ModeratorAccess);
    }

    /// <inheritdoc />
    public async Task<bool> DecideAsync(ModerationAction action, int userId, bool accept, string answer)
    {
        var status = accept ? AppealStatus.Accepted : AppealStatus.Rejected;
        var decided = DateTime.UtcNow;
        var answerText = Limit(answer, MaxAppealLength);

        // only once (two moderators could decide at the same time)
        var updated = await moderationActionRepository.UpdateOnlyAsync(
            () => new ModerationAction
                      {
                          AppealStatus = (int)status, DecidedBy = userId, Decided = decided, Answer = answerText
                      },
            a => a.ID == action.ID && a.AppealStatus == (int)AppealStatus.Open);

        if (updated == 0)
        {
            return false;
        }

        action.AppealStatus = (int)status;
        action.DecidedBy = userId;
        action.Decided = decided;
        action.Answer = answerText;

        if (accept)
        {
            await this.UndoAsync(action);
        }

        this.Notify(action, true);

        return true;
    }

    /// <summary>
    /// Trims a text and cuts it to the length of its column (<c>null</c> for an empty text).
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="length">The length of the column.</param>
    /// <returns>The text.</returns>
    private static string Limit(string text, int length)
    {
        if (text.IsNotSet() || text.Trim().Length == 0)
        {
            return null;
        }

        text = text.Trim();

        return text.Length > length ? text[..length] : text;
    }

    /// <summary>
    /// Tells the member the action concerns about it (not a guest, not a deleted member).
    /// </summary>
    /// <param name="action">The action.</param>
    /// <param name="decided">The appeal was decided.</param>
    private void Notify(ModerationAction action, bool decided)
    {
        if (!action.UserID.HasValue)
        {
            return;
        }

        var user = userRepository.GetById(action.UserID.Value);

        if (user is null || user.UserFlags.IsGuest)
        {
            return;
        }

        activityStream.AddModerationToStream(user, action, decided);
    }

    /// <summary>
    /// Undoes the action of an accepted appeal: restores the deleted post or topic, unlocks the topic, removes the
    /// warning or ends the suspension (if nothing has changed it since).
    /// </summary>
    /// <param name="action">The action.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    private async Task UndoAsync(ModerationAction action)
    {
        switch ((ModerationActionType)action.Action)
        {
            case ModerationActionType.DeletePost when action.MessageID.HasValue:
                {
                    var message = await messageRepository.GetByIdAsync(action.MessageID.Value);

                    if (message is null || !message.MessageFlags.IsDeleted)
                    {
                        return;
                    }

                    var topic = await topicRepository.GetByIdAsync(message.TopicID);

                    if (topic is null)
                    {
                        return;
                    }

                    // the first post deletes the topic with it
                    if (message.Position == 0 && topic.TopicFlags.IsDeleted)
                    {
                        await topicRepository.RestoreAsync(topic);
                    }
                    else
                    {
                        await messageRepository.RestoreAsync(topic.ForumID, topic.ID, message, false);
                    }

                    return;
                }

            case ModerationActionType.DeleteTopic when action.TopicID.HasValue:
                {
                    var topic = await topicRepository.GetByIdAsync(action.TopicID.Value);

                    if (topic is not null && topic.TopicFlags.IsDeleted)
                    {
                        await topicRepository.RestoreAsync(topic);
                    }

                    return;
                }

            case ModerationActionType.LockTopic when action.TopicID.HasValue:
                {
                    var topic = await topicRepository.GetByIdAsync(action.TopicID.Value);

                    if (topic is null || !topic.TopicFlags.IsLocked)
                    {
                        return;
                    }

                    var flags = topic.TopicFlags;

                    flags.IsLocked = false;

                    topicRepository.Lock(topic.ID, flags.BitValue);

                    return;
                }

            case ModerationActionType.Warn when action.ItemID.HasValue:
                await userWarningRepository.DeleteAsync(
                    w => w.ID == action.ItemID.Value && w.UserID == action.UserID);

                return;

            case ModerationActionType.Suspend when action.UserID.HasValue:
                {
                    var user = await userRepository.GetByIdAsync(action.UserID.Value);

                    if (user?.Suspended is null)
                    {
                        return;
                    }

                    await userRepository.SuspendAsync(user.ID);

                    raiseEvent.Raise(new UpdateUserEvent(user.ID));

                    return;
                }
        }
    }
}
