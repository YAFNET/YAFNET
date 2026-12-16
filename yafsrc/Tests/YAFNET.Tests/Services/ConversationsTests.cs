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

namespace YAF.Tests.Services;

using System.Collections.Generic;
using System.Linq;

using YAF.Core.Services;

/// <summary>
/// The reply graph of a topic (<see cref="Conversations"/>): replies and quotes connect posts, the first post does
/// not, a conversation is shown as a reply tree.
/// </summary>
[TestFixture]
public class ConversationsTests
{
    /// <summary>
    /// A topic: 1 is the first post, 2 replies to 1, 3 replies to 2, 4 quotes 2 and 3, 5 replies to 1, 6 quotes 5,
    /// 7 quotes a post of another topic and itself.
    /// </summary>
    private static Dictionary<int, ConversationPost> Topic()
    {
        var posts = new List<(int ID, int Position, int? ReplyTo, string Text, int UserID, string UserName, string UserDisplayName)>
        {
            (1, 0, null, "The question", 1, "Ann", "Ann A."),
            (2, 1, 1, "First answer", 2, "Bob", "Bob B."),
            (3, 2, 2, "Reply to Bob", 1, "Ann", "Ann A."),
            (4, 3, null, "[quote=Bob;2]First answer[/quote][QUOTE=Ann;3]Reply to Bob[/QUOTE] Both", 3, "Cid", "Cid C."),
            (5, 4, 1, "Another answer", 4, "Dan", "Dan D."),
            (6, 5, null, "[quote=Dan;5]Another answer[/quote] Agreed", 2, "Bob", "Bob B."),
            (7, 6, null, "[quote=Eve;999]elsewhere[/quote][quote=Eve;7]me[/quote][quote=Ann;1]q[/quote]", 5, "Eve", "Eve E.")
        };

        return Conversations.Build(posts);
    }

    [Test]
    [Description("Replies and quotes are the parents of a post, the first post, the own post and posts of other topics are not")]
    public void Build_Test()
    {
        var graph = Topic();

        graph[2].Parents.Should().BeEmpty("2 replies to the first post");
        graph[3].Parents.Should().Equal(2);
        graph[4].Parents.Should().Equal(2, 3);
        graph[6].Parents.Should().Equal(5);
        graph[7].Parents.Should().BeEmpty();
    }

    [Test]
    [Description("The conversation of a post: the connected posts as a reply tree")]
    public void GetConversation_Test()
    {
        var graph = Topic();

        var tree = Conversations.GetConversation(graph, 3);

        tree.Select(n => (n.Post.MessageID, n.Depth, n.ParentID)).Should().Equal((2, 0, null), (3, 1, 2), (4, 1, 2));

        Conversations.GetConversation(graph, 5).Select(n => n.Post.MessageID).Should().Equal(5, 6);
        Conversations.GetConversation(graph, 1).Should().BeEmpty("the first post is not part of a conversation");
        Conversations.GetConversation(graph, 7).Should().BeEmpty();
        Conversations.GetConversation(graph, 42).Should().BeEmpty();
    }

    [Test]
    [Description("The size of the conversation of each post")]
    public void GetSizes_Test()
    {
        var sizes = Conversations.GetSizes(Topic());

        sizes.Should().BeEquivalentTo(new Dictionary<int, int> { [2] = 3, [3] = 3, [4] = 3, [5] = 2, [6] = 2 });
    }

    [Test]
    [Description("A cycle (two posts quoting each other after an edit) starts at its oldest post")]
    public void Cycle_Test()
    {
        var graph = Conversations.Build(
        [
            (1, 0, null, "Q", 1, "Ann", null),
            (2, 1, null, "[quote=Ann;3]x[/quote]", 2, "Bob", null),
            (3, 2, 2, "y", 1, "Ann", null)
        ]);

        Conversations.GetConversation(graph, 3).Select(n => (n.Post.MessageID, n.Depth)).Should().Equal((2, 0), (3, 1));
    }
    [Test]
    [Description("A mention answers the last post of the mentioned member before (by name or display name), not the first post and not a later post")]
    public void Mention_Test()
    {
        var graph = Conversations.Build(
        [
            (1, 0, null, "Q", 1, "Ann", "Ann A."),
            (2, 1, null, "a", 2, "Bob", "Bob B."),
            (3, 2, null, "b", 2, "Bob", "Bob B."),
            (4, 3, null, "@[userlink]bob[/userlink] and @[userlink]Ann A.[/userlink] and @[userlink]Cid[/userlink]", 3, "Cid", null),
            (5, 4, null, "c", 3, "Cid", null)
        ]);

        graph[4].Parents.Should().Equal(3);
        graph[5].Parents.Should().BeEmpty();
    }
}
