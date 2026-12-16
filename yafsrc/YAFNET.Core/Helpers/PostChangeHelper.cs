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
using System.Text.RegularExpressions;

using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// A changed post that was quoted: the name of the quote, the quoted post and the time of its last edit.
/// </summary>
/// <param name="Name">The name in the quote.</param>
/// <param name="MessageId">The quoted post.</param>
/// <param name="Edited">The time of the last edit of the quoted post.</param>
public record ChangedQuote(string Name, int MessageId, DateTime Edited);

/// <summary>
/// Changes of posts after the reader saw them: the posts edited since the last visit of the topic and the quoted
/// posts edited after the quote. Edits in the first seconds of a post (see
/// <see cref="BoardSettings.EditTimeOut"/>) don't count, like the edit note of the post.
/// </summary>
public static partial class PostChangeHelper
{
    /// <summary>
    /// The key of the time of the previous visit of the topic in the items of the request (set by the topic page
    /// before it marks the topic as read).
    /// </summary>
    public const string PreviousVisitItem = "TopicPreviousVisit";

    /// <summary>
    /// Gets whether the post was changed after the previous visit of the topic by another user: the post existed at
    /// the visit and the last edit is newer than the visit and not one of the first seconds of the post.
    /// </summary>
    /// <param name="post">The post.</param>
    /// <param name="previousVisit">The previous visit of the topic, <see langword="null"/> for the first visit.</param>
    /// <param name="readerId">The reader.</param>
    /// <param name="editTimeOut">The seconds after a post in which an edit doesn't count.</param>
    /// <returns>Whether the post shows the change note.</returns>
    public static bool IsChangedSinceVisit(PagedMessage post, DateTime? previousVisit, int readerId, int editTimeOut)
    {
        if (post is null || previousVisit is not { } visit || post.MessageID <= 0)
        {
            return false;
        }

        if (post.IsDeleted || post.EditedBy == readerId)
        {
            return false;
        }

        return post.Posted <= visit && post.Edited > visit && IsEdit(post.Posted, post.Edited, editTimeOut);
    }

    /// <summary>
    /// Gets whether the time is an edit of the post (later than the first seconds after the post).
    /// </summary>
    /// <param name="posted">The time of the post.</param>
    /// <param name="edited">The time of the last edit, <see langword="null"/> if it was never edited.</param>
    /// <param name="editTimeOut">The seconds after a post in which an edit doesn't count.</param>
    /// <returns>Whether the post was edited.</returns>
    public static bool IsEdit(DateTime posted, DateTime? edited, int editTimeOut)
    {
        return edited is { } time && time > posted.AddSeconds(Math.Max(editTimeOut, 0));
    }

    /// <summary>
    /// Gets the posts quoted by the text with <c>[quote=name;post id]</c>, only the outer quotes (a quote in a quote
    /// is the quote of the quoted post), each post once.
    /// </summary>
    /// <param name="text">The BBCode of the post.</param>
    /// <returns>The names and post ids of the quotes.</returns>
    public static List<(string Name, int MessageId)> GetQuotedPosts(string text)
    {
        var quoted = new List<(string Name, int MessageId)>();

        if (text.IsNotSet() || !text.Contains("[quote", StringComparison.OrdinalIgnoreCase))
        {
            return quoted;
        }

        var depth = 0;

        foreach (Match tag in QuoteTagRegex().Matches(text))
        {
            if (tag.Value.StartsWith("[/", StringComparison.Ordinal))
            {
                depth = Math.Max(depth - 1, 0);
                continue;
            }

            if (depth == 0 && tag.Groups["author"].Success)
            {
                var author = tag.Groups["author"].Value;
                var separator = author.LastIndexOf(';');

                if (separator > 0 && int.TryParse(author[(separator + 1)..], out var messageId) && messageId > 0
                    && !quoted.Exists(q => q.MessageId == messageId))
                {
                    quoted.Add((author[..separator].Trim(), messageId));
                }
            }

            depth++;
        }

        return quoted;
    }

    /// <summary>
    /// Gets the quoted posts that were edited after the quote (by anyone, the quote shows the old text).
    /// </summary>
    /// <param name="messages">The message repository.</param>
    /// <param name="text">The BBCode of the quoting post.</param>
    /// <param name="quoted">The time of the quoting post.</param>
    /// <param name="editTimeOut">The seconds after a post in which an edit doesn't count.</param>
    /// <returns>The changed quoted posts, in the order of the quotes.</returns>
    public static List<ChangedQuote> GetChangedQuotes(
        IRepository<Message> messages,
        string text,
        DateTime quoted,
        int editTimeOut)
    {
        var quotes = GetQuotedPosts(text);

        if (quotes.Count == 0)
        {
            return [];
        }

        var ids = quotes.Select(q => q.MessageId).ToList();

        var edited = messages.DbAccess.Execute(
            db => db.Connection.Select<Message>(
                db.Connection.From<Message>().Where(m => Sql.In(m.ID, ids))
                    .Select(m => new { m.ID, m.Posted, m.Edited, m.Flags })));

        return [.. quotes.Select(q => (Quote: q, Post: edited.Find(m => m.ID == q.MessageId)))
            .Where(x => x.Post is not null && !x.Post.MessageFlags.IsDeleted
                        && IsEdit(x.Post.Posted, x.Post.Edited, editTimeOut) && x.Post.Edited > quoted)
            .Select(x => new ChangedQuote(x.Quote.Name, x.Quote.MessageId, x.Post.Edited!.Value))];
    }

    /// <summary>
    /// Finds the version of a post that was shown at the given time: the newest version that was written at or
    /// before it (the versions are ordered by their time, the current text is the last).
    /// </summary>
    /// <param name="versions">The versions of the post, oldest first.</param>
    /// <param name="time">The time.</param>
    /// <returns>The index of the version, the first version for a time before all versions.</returns>
    public static int FindVersionAt(IReadOnlyList<DateTime> versions, DateTime time)
    {
        var index = 0;

        for (var i = 0; i < versions.Count; i++)
        {
            if (versions[i] <= time)
            {
                index = i;
            }
        }

        return index;
    }

    /// <summary>
    /// The opening and closing quote tags.
    /// </summary>
    /// <returns>The regex.</returns>
    [GeneratedRegex(@"\[quote(?:=(?<author>[^\]]*))?\]|\[/quote\]", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex QuoteTagRegex();
}
