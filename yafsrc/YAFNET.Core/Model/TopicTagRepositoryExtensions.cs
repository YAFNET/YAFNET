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

using System.Threading.Tasks;

namespace YAF.Core.Model;

using System;
using System.Collections.Generic;

using YAF.Types.Models;

/// <summary>
/// The Topic Tag repository extensions.
/// </summary>
public static class TopicTagRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    extension(IRepository<TopicTag> repository)
    {
        /// <summary>
        /// Adds a tag to a topic.
        /// </summary>
        /// <param name="tagId">
        /// The tag Id.
        /// </param>
        /// <param name="topicId">
        /// The topic ID.
        /// </param>
        public void Add(int tagId, int topicId)
        {
            repository.Insert(new TopicTag { TagID = tagId, TopicID = topicId });
        }

        /// <summary>
        /// Adds tags to a topic: the tags are trimmed and stripped of HTML, duplicates and common words (from the
        /// <c>COMMON_WORDS</c> text) are skipped, tags the board doesn't have yet are added to the board.
        /// </summary>
        /// <param name="tagsString">
        /// The tags as comma separated string.
        /// </param>
        /// <param name="topicId">
        /// The topic id.
        /// </param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task AddTagsToTopicAsync(string tagsString, int topicId)
        {
            if (tagsString.IsNotSet())
            {
                return;
            }

            var tags = tagsString.Split(',');

            var boardTags = await BoardContext.Current.GetRepository<Tag>().GetByBoardIdAsync();

            // a tag entered twice is added once (the topic tag has a primary key of tag and topic)
            var added = new HashSet<string>();

            tags.ForEach(
                tag =>
                {
                    tag = HtmlTagHelper.StripHtml(tag).Trim();

                    if (tag.IsNotSet() || !added.Add(tag))
                    {
                        return;
                    }

                    // Filter common words
                    var commonWords = BoardContext.Current.Get<ILocalization>().GetText("COMMON", "COMMON_WORDS")
                        .StringToList(',');

                    if (commonWords.Contains(tag))
                    {
                        return;
                    }

                    var existTag = boardTags.Find(t => t.TagName == tag);

                    if (existTag != null)
                    {
                        // add to topic
                        repository.Add(existTag.ID, topicId);
                    }
                    else
                    {
                        // save new Tag
                        var newTagId = BoardContext.Current.GetRepository<Tag>().Add(tag);

                        boardTags.Add(new Tag { ID = newTagId, TagName = tag });

                        // add to topic
                        repository.Add(newTagId, topicId);
                    }
                });
        }

        /// <summary>
        /// Gets the tags of a topic.
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <returns>
        /// The topic tags with their tags.
        /// </returns>
        public List<Tuple<TopicTag, Tag>> List(int topicId)
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<TopicTag>();

            expression.Join<Tag>((topicTag, tag) => tag.ID == topicTag.TagID)
                .Where<TopicTag>(t => t.TopicID == topicId);

            return repository.DbAccess.Execute(db => db.Connection.SelectMulti<TopicTag, Tag>(expression));
        }

        /// <summary>
        /// Gets the tags of all topics that have tags, one entry per topic.
        /// </summary>
        /// <returns>One <see cref="Tag"/> per topic: its <see cref="Tag.ID"/> is the topic id and its
        /// <see cref="Tag.TagName"/> the comma separated tag names of the topic.</returns>
        public List<Tag> ListAll()
        {
            var expression = OrmLiteConfig.DialectProvider.SqlExpression<TopicTag>();

            expression.Join<Tag>((topicTag, tag) => tag.ID == topicTag.TagID);

            expression.Select<TopicTag, Tag>(
                (topicTag, tag) => new {
                    topicTag.TopicID,
                    tag.TagName
                });

            var tags = repository.DbAccess.Execute(
                db => db.Connection.Select<(int TopicID, string TagName)>(expression)).GroupBy(x => x.TopicID);

            var topicTags = tags.ToList();

            return [.. topicTags.Select(topicTag => new Tag
                { ID = topicTag.Key, TagName = topicTag.Select(t => t.TagName).ToDelimitedString(",") })];
        }

        /// <summary>
        /// Gets the tag names of a topic.
        /// </summary>
        /// <param name="topicId">
        /// The topic Id.
        /// </param>
        /// <returns>
        /// The tag names as comma separated string.
        /// </returns>
        public string ListAsDelimitedString(int topicId)
        {
            return repository.List(topicId).Select(t => t.Item2.TagName).ToDelimitedString(",");
        }
    }
}