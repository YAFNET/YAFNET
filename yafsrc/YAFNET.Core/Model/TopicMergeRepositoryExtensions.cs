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

namespace YAF.Core.Model;

using System;
using System.Linq;
using System.Threading.Tasks;

using YAF.Types.EventProxies;
using YAF.Types.Models;

/// <summary>
/// Merges a topic into another topic.
/// </summary>
public static class TopicMergeRepositoryExtensions
{
    /// <param name="repository">The repository.</param>
    extension(IRepository<Topic> repository)
    {
        /// <summary>
        /// Merges the topic into another topic: all its posts are moved to the other topic (sorted by their dates),
        /// the watches, tags, reply drafts and the poll and answer (if the other topic has none) go with them. The
        /// merged topic is erased, or kept as a link to the other topic for the given days.
        /// </summary>
        /// <param name="source">The topic that is merged.</param>
        /// <param name="target">The topic that gets the posts.</param>
        /// <param name="leavePointer">Leave a link to the other topic in the forum of the merged topic.</param>
        /// <param name="linkDays">The days the link is kept.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task MergeAsync(Topic source, Topic target, bool leavePointer, int linkDays)
        {
            if (source.ID == target.ID)
            {
                throw new ArgumentException("A topic can't be merged into itself.", nameof(target));
            }

            var messages = BoardContext.Current.GetRepository<Message>();

            // the posts of both topics, sorted by their dates
            await messages.UpdateOnlyAsync(() => new Message { TopicID = target.ID }, m => m.TopicID == source.ID);

            var posts = (await messages.GetAsync(m => m.TopicID == target.ID)).OrderBy(m => m.Posted).ThenBy(m => m.ID)
                .ToList();

            for (var position = 0; position < posts.Count; position++)
            {
                var post = posts[position];

                if (post.Position != position)
                {
                    await messages.UpdateOnlyAsync(() => new Message { Position = position }, m => m.ID == post.ID);
                }
            }

            // the first post starts the topic, the posts that replied to no post reply to it
            var first = posts.FirstOrDefault();

            if (first is not null)
            {
                await messages.UpdateOnlyAsync(() => new Message { ReplyTo = null }, m => m.ID == first.ID);
                await messages.UpdateOnlyAsync(
                    () => new Message { ReplyTo = first.ID },
                    m => m.TopicID == target.ID && m.ReplyTo == null && m.ID != first.ID);

                await repository.UpdateOnlyAsync(
                    () => new Topic
                    {
                        Posted = first.Posted,
                        UserID = first.UserID,
                        UserName = first.UserName,
                        UserDisplayName = first.UserDisplayName,
                        Views = target.Views + source.Views
                    },
                    t => t.ID == target.ID);
            }

            // the answer: the other topic keeps its answer, else the answer of the merged topic is the answer
            if (source.AnswerMessageId is { } answerId)
            {
                if (target.AnswerMessageId is null)
                {
                    await repository.SetAnswerMessageAsync(target.ID, answerId);
                }
                else
                {
                    var answer = await messages.GetByIdAsync(answerId);

                    if (answer is not null)
                    {
                        var flags = answer.MessageFlags;

                        flags.IsAnswer = false;

                        await messages.UpdateFlagsAsync(answerId, flags.BitValue);
                    }
                }
            }

            if (target.PollID is null && source.PollID is not null)
            {
                await repository.UpdateOnlyAsync(() => new Topic { PollID = source.PollID }, t => t.ID == target.ID);
            }

            await MoveWatchesAsync(source.ID, target.ID);
            await MoveTagsAsync(source.ID, target.ID);
            await MoveDraftsAsync(source.ID, target.ID);
            await BoardContext.Current.GetRepository<TopicEvent>().MoveEventAsync(source.ID, target.ID);

            await BoardContext.Current.GetRepository<Activity>().UpdateOnlyAsync(
                () => new Activity { TopicID = target.ID },
                a => a.TopicID == source.ID);

            await BoardContext.Current.GetRepository<Active>().UpdateOnlyAsync(
                () => new Active { TopicID = target.ID },
                a => a.TopicID == source.ID);

            // the links to the merged topic lead to the other topic
            await repository.UpdateOnlyAsync(() => new Topic { TopicMovedID = target.ID }, t => t.TopicMovedID == source.ID);

            if (leavePointer)
            {
                await BoardContext.Current.GetRepository<TopicReadTracking>().DeleteAsync(x => x.TopicID == source.ID);

                await repository.UpdateOnlyAsync(
                    () => new Topic
                    {
                        TopicMovedID = target.ID,
                        LinkDate = DateTime.UtcNow.AddDays(Math.Clamp(linkDays, 1, 36500)),
                        NumPosts = 0,
                        PollID = null,
                        AnswerMessageId = null,
                        LastMessageID = null,
                        LastMessageFlags = null
                    },
                    t => t.ID == source.ID);

                await BoardContext.Current.GetRepository<Forum>().UpdateOnlyAsync(
                    () => new Forum
                    {
                        LastPosted = null,
                        LastTopicID = null,
                        LastMessageID = null,
                        LastUserID = null,
                        LastUserName = null,
                        LastUserDisplayName = null
                    },
                    f => f.LastTopicID == source.ID);
            }
            else
            {
                // the topic has no posts anymore
                await repository.DeleteAsync(source.ForumID, source.ID, true);
            }

            // the posts are in the other topic (and maybe forum) now
            var postCount = (await messages.CountAsync(m => m.TopicID == target.ID && (m.Flags & 8) != 8)).ToType<int>();

            await repository.UpdateOnlyAsync(() => new Topic { NumPosts = postCount }, t => t.ID == target.ID);

            await messages.UpdateSearchIndexOfTopicAsync(target.ID);

            await BoardContext.Current.Get<IRaiseEventAsync>().RaiseAsync(new UpdateTopicLastPostEvent(target.ForumID, target.ID));

            BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(target.ForumID));

            if (source.ForumID != target.ForumID)
            {
                BoardContext.Current.Get<IRaiseEvent>().Raise(new UpdateForumStatsEvent(source.ForumID));
            }
        }
    }

    /// <summary>
    /// The watchers of the merged topic watch the other topic.
    /// </summary>
    /// <param name="sourceId">The merged topic.</param>
    /// <param name="targetId">The topic it was merged into.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    private static async Task MoveWatchesAsync(int sourceId, int targetId)
    {
        var watches = BoardContext.Current.GetRepository<WatchTopic>();

        var watching = (await watches.GetAsync(w => w.TopicID == targetId)).Select(w => w.UserID).ToList();

        await watches.UpdateOnlyAsync(
            () => new WatchTopic { TopicID = targetId },
            w => w.TopicID == sourceId && !Sql.In(w.UserID, watching));

        await watches.DeleteAsync(w => w.TopicID == sourceId);
    }

    /// <summary>
    /// The other topic gets the tags of the merged topic.
    /// </summary>
    /// <param name="sourceId">The merged topic.</param>
    /// <param name="targetId">The topic it was merged into.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    private static async Task MoveTagsAsync(int sourceId, int targetId)
    {
        var tags = BoardContext.Current.GetRepository<TopicTag>();

        var targetTags = (await tags.GetAsync(t => t.TopicID == targetId)).Select(t => t.TagID).ToHashSet();

        foreach (var tag in (await tags.GetAsync(t => t.TopicID == sourceId)).Where(t => !targetTags.Contains(t.TagID)))
        {
            await tags.InsertAsync(new TopicTag { TagID = tag.TagID, TopicID = targetId });
        }

        await tags.DeleteAsync(t => t.TopicID == sourceId);
    }

    /// <summary>
    /// The reply drafts of the merged topic are replies to the other topic (a user who has a draft there keeps it).
    /// </summary>
    /// <param name="sourceId">The merged topic.</param>
    /// <param name="targetId">The topic it was merged into.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    private static async Task MoveDraftsAsync(int sourceId, int targetId)
    {
        var drafts = BoardContext.Current.GetRepository<Draft>();

        var writers = (await drafts.GetAsync(d => d.TopicID == targetId)).Select(d => d.UserID).ToList();

        await drafts.UpdateOnlyAsync(
            () => new Draft { TopicID = targetId },
            d => d.TopicID == sourceId && !Sql.In(d.UserID, writers));

        await drafts.DeleteAsync(d => d.TopicID == sourceId);
    }
}
