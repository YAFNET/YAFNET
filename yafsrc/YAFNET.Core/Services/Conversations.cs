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

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

using ServiceStack.OrmLite;

using YAF.Core.Helpers;
using YAF.Types.Models;

/// <summary>
/// A post in the reply graph of a topic.
/// </summary>
/// <param name="MessageID">The post.</param>
/// <param name="Position">The position of the post in the topic (0 is the first post).</param>
/// <param name="UserID">The author.</param>
/// <param name="UserName">The name of the author.</param>
/// <param name="UserDisplayName">The display name of the author.</param>
/// <param name="Parents">The posts the post replies to or quotes (without the first post of the topic).</param>
public record ConversationPost(
    int MessageID,
    int Position,
    int UserID,
    string UserName,
    string UserDisplayName,
    IReadOnlyList<int> Parents);

/// <summary>
/// A post of a conversation in the order of the reply tree.
/// </summary>
/// <param name="Post">The post.</param>
/// <param name="Depth">The depth in the reply tree (0: the post starts the conversation).</param>
/// <param name="ParentID">The post it replies to in the tree, <see langword="null"/> for the start.</param>
public record ConversationNode(ConversationPost Post, int Depth, int? ParentID);

/// <summary>
/// The reply graph of a topic with the size of the conversation of each post.
/// </summary>
/// <param name="Graph">The posts by id.</param>
/// <param name="Sizes">The number of posts of the conversation of each post (posts without a conversation are missing).</param>
public record ConversationIndex(Dictionary<int, ConversationPost> Graph, Dictionary<int, int> Sizes);

/// <summary>
/// The reply graph of a topic: a post replies to a post (the reply button of a post), quotes posts of the topic or
/// mentions members (then it answers their last post before);
/// the posts connected that way are a conversation. The first post is not part of a conversation (every reply answers
/// it).
/// </summary>
public partial class Conversations(IServiceLocator serviceLocator) : IHaveServiceLocator
{
    /// <summary>
    /// The most posts of a topic that are read for the graph (the first ones).
    /// </summary>
    public const int MaxPosts = 5000;

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; } = serviceLocator;

    /// <summary>
    /// The posts of a topic with the posts they reply to or quote (the shown posts: approved, not deleted unless
    /// <paramref name="showDeleted"/>), cached until the topic gets a new post.
    /// </summary>
    /// <param name="topic">The topic.</param>
    /// <param name="showDeleted">Whether the deleted posts are shown.</param>
    /// <returns>The graph and the sizes of the conversations.</returns>
    public ConversationIndex GetIndex(Topic topic, bool showDeleted)
    {
        return this.Get<IDataCache>().GetOrSet(
            $"Conversations{topic.ID}_{topic.LastMessageID}_{topic.NumPosts}_{showDeleted}",
            () =>
                {
                    var graph = this.Load(topic.ID, showDeleted);

                    return new ConversationIndex(graph, GetSizes(graph));
                },
            TimeSpan.FromMinutes(10));
    }

    /// <summary>
    /// Builds the graph of the posts.
    /// </summary>
    /// <param name="posts">The posts (id, position, reply to, text, author).</param>
    /// <returns>The posts by id.</returns>
    public static Dictionary<int, ConversationPost> Build(
        IEnumerable<(int ID, int Position, int? ReplyTo, string Text, int UserID, string UserName, string UserDisplayName)> posts)
    {
        var list = posts.ToList();
        var ids = list.Select(p => p.ID).ToHashSet();
        var first = list.Count == 0 ? 0 : list.MinBy(p => p.Position).ID;

        return list.ToDictionary(
            p => p.ID,
            p =>
                {
                    var parents = new List<int>();

                    if (p.ReplyTo is { } replyTo)
                    {
                        parents.Add(replyTo);
                    }

                    if (p.Text.IsSet())
                    {
                        parents.AddRange(
                            QuoteRegex().Matches(p.Text).Select(m => int.TryParse(m.Groups[1].Value, out var id) ? id : 0));

                        // a mention answers the last post of the member before
                        parents.AddRange(
                            BBCodeHelper.FindMentions(p.Text).Select(
                                name => list.Where(
                                        x => x.Position < p.Position && x.UserID != p.UserID
                                             && (string.Equals(x.UserName, name, StringComparison.OrdinalIgnoreCase)
                                                 || string.Equals(x.UserDisplayName, name, StringComparison.OrdinalIgnoreCase)))
                                    .OrderByDescending(x => x.Position).Select(x => x.ID).FirstOrDefault()));
                    }

                    return new ConversationPost(
                        p.ID,
                        p.Position,
                        p.UserID,
                        p.UserName,
                        p.UserDisplayName,
                        [.. parents.Where(id => id != p.ID && id != first && ids.Contains(id)).Distinct()]);
                });
    }

    /// <summary>
    /// The conversation of a post: the posts connected to it by replies and quotes, in the order of the reply tree
    /// (a reply below the post it replies to, the replies of a post in the order they were written).
    /// </summary>
    /// <param name="graph">The graph of the topic.</param>
    /// <param name="messageId">The post.</param>
    /// <returns>The posts of the conversation, empty if the post is not part of one.</returns>
    public static List<ConversationNode> GetConversation(Dictionary<int, ConversationPost> graph, int messageId)
    {
        var members = Component(graph, Replies(graph), messageId);

        if (members.Count < 2)
        {
            return [];
        }

        var children = members.SelectMany(id => graph[id].Parents.Where(members.Contains).Take(1).Select(parent => (Parent: parent, Child: id)))
            .GroupBy(x => x.Parent)
            .ToDictionary(g => g.Key, g => g.Select(x => x.Child).OrderBy(id => graph[id].Position).ToList());

        var tree = new List<ConversationNode>();
        var visited = new HashSet<int>();

        void Visit(int id, int depth, int? parent)
        {
            if (!visited.Add(id))
            {
                return;
            }

            tree.Add(new ConversationNode(graph[id], depth, parent));

            foreach (var child in children.GetValueOrDefault(id) ?? [])
            {
                Visit(child, depth + 1, id);
            }
        }

        // the posts without a parent in the conversation start it (the oldest first), a cycle starts at its oldest post
        foreach (var id in members.Where(id => !graph[id].Parents.Any(members.Contains)).OrderBy(id => graph[id].Position)
                     .Concat(members.OrderBy(id => graph[id].Position)))
        {
            Visit(id, 0, null);
        }

        return tree;
    }

    /// <summary>
    /// The number of posts of the conversation of each post (posts without a conversation are missing).
    /// </summary>
    /// <param name="graph">The graph of the topic.</param>
    /// <returns>The size of the conversation by post.</returns>
    public static Dictionary<int, int> GetSizes(Dictionary<int, ConversationPost> graph)
    {
        var sizes = new Dictionary<int, int>();
        var replies = Replies(graph);

        foreach (var id in graph.Keys.Where(id => !sizes.ContainsKey(id)))
        {
            var members = Component(graph, replies, id);

            if (members.Count < 2)
            {
                continue;
            }

            foreach (var member in members)
            {
                sizes[member] = members.Count;
            }
        }

        return sizes;
    }

    /// <summary>
    /// The posts connected to a post (in both directions).
    /// </summary>
    /// <param name="graph">The graph.</param>
    /// <param name="replies">The replies of each post (see <see cref="Replies"/>).</param>
    /// <param name="messageId">The post.</param>
    /// <returns>The posts.</returns>
    private static HashSet<int> Component(Dictionary<int, ConversationPost> graph, ILookup<int, int> replies, int messageId)
    {
        if (!graph.ContainsKey(messageId))
        {
            return [];
        }

        var members = new HashSet<int> { messageId };
        var queue = new Queue<int>([messageId]);

        while (queue.TryDequeue(out var id))
        {
            foreach (var next in graph[id].Parents.Concat(replies[id]).Where(members.Add))
            {
                queue.Enqueue(next);
            }
        }

        return members;
    }

    /// <summary>
    /// The replies (and quotes) of each post.
    /// </summary>
    /// <param name="graph">The graph.</param>
    /// <returns>The replies by post.</returns>
    private static ILookup<int, int> Replies(Dictionary<int, ConversationPost> graph)
    {
        return graph.Values.SelectMany(p => p.Parents.Select(parent => (Parent: parent, Child: p.MessageID)))
            .ToLookup(x => x.Parent, x => x.Child);
    }

    /// <summary>
    /// The quote of a post: [quote=name;id].
    /// </summary>
    [GeneratedRegex(@"\[quote=[^\]\[;]*;(\d+)\]", RegexOptions.IgnoreCase)]
    private static partial Regex QuoteRegex();

    /// <summary>
    /// Reads the posts of a topic.
    /// </summary>
    /// <param name="topicId">The topic.</param>
    /// <param name="showDeleted">Whether the deleted posts are shown.</param>
    /// <returns>The graph.</returns>
    private Dictionary<int, ConversationPost> Load(int topicId, bool showDeleted)
    {
        var messages = this.GetRepository<Message>().DbAccess.Execute(
            db =>
                {
                    var expression = OrmLiteConfig.DialectProvider.SqlExpression<Message>();

                    expression.Where(m => m.TopicID == topicId && (m.Flags & 16) == 16);

                    if (!showDeleted)
                    {
                        expression.And(m => (m.Flags & 8) != 8);
                    }

                    expression.OrderBy(m => m.Position).Limit(MaxPosts).Select(
                        m => new { m.ID, m.Position, m.ReplyTo, m.MessageText, m.UserID, m.UserName, m.UserDisplayName });

                    return db.Connection.Select<Message>(expression);
                });

        return Build(messages.Select(m => (m.ID, m.Position, m.ReplyTo, m.MessageText, m.UserID, m.UserName, m.UserDisplayName)));
    }
}
