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

namespace YAF.Tests.Helpers;

using YAF.Types.Objects.Model;

/// <summary>
/// The posts changed since the last visit and the quoted posts in <see cref="PostChangeHelper"/>.
/// </summary>
[TestFixture]
public class PostChangeHelperTests
{
    private static readonly DateTime Posted = new(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);

    private static PagedMessage Post(DateTime edited, int? editedBy = 2, bool deleted = false) =>
        new() { MessageID = 5, Posted = Posted, Edited = edited, EditedBy = editedBy, IsDeleted = deleted };

    [Test]
    [Description("A post edited after the visit by another user shows the note")]
    public void IsChangedSinceVisit_Edited_After_Visit_Test()
    {
        PostChangeHelper.IsChangedSinceVisit(Post(Posted.AddHours(3)), Posted.AddHours(1), 1, 30).Should().BeTrue();
    }

    [Test]
    [Description("No note: first visit, edit before the visit, own edit, new post, deleted post, edit in the first seconds")]
    public void IsChangedSinceVisit_No_Note_Test()
    {
        PostChangeHelper.IsChangedSinceVisit(Post(Posted.AddHours(3)), null, 1, 30).Should().BeFalse("first visit");
        PostChangeHelper.IsChangedSinceVisit(Post(Posted.AddHours(1)), Posted.AddHours(2), 1, 30).Should().BeFalse("seen");
        PostChangeHelper.IsChangedSinceVisit(Post(Posted.AddHours(3), editedBy: 1), Posted.AddHours(1), 1, 30).Should().BeFalse("own edit");
        PostChangeHelper.IsChangedSinceVisit(Post(Posted.AddHours(3)), Posted.AddMinutes(-1), 1, 30).Should().BeFalse("the post is new");
        PostChangeHelper.IsChangedSinceVisit(Post(Posted.AddHours(3), deleted: true), Posted.AddHours(1), 1, 30).Should().BeFalse("deleted");
        PostChangeHelper.IsChangedSinceVisit(Post(Posted.AddSeconds(20)), Posted.AddSeconds(10), 1, 30).Should().BeFalse("grace time");
        PostChangeHelper.IsChangedSinceVisit(Post(Posted), Posted, 1, 30).Should().BeFalse("never edited");
    }

    [Test]
    [Description("Only the outer quotes of posts count, each post once, names may contain a semicolon")]
    public void GetQuotedPosts_Test()
    {
        var text = "[quote=Alice;12]hi [quote=Bob;7]inner[/quote][/quote] text [QUOTE=Some;Name;15]x[/QUOTE] [quote]plain[/quote] [quote=Alice;12]again[/quote] [quote=Carl;abc]bad[/quote]";

        PostChangeHelper.GetQuotedPosts(text).Should().Equal(("Alice", 12), ("Some;Name", 15));
    }

    [Test]
    [Description("A text without quotes or with an unclosed nested quote")]
    public void GetQuotedPosts_Edge_Cases_Test()
    {
        PostChangeHelper.GetQuotedPosts(null).Should().BeEmpty();
        PostChangeHelper.GetQuotedPosts("no quotes").Should().BeEmpty();
        PostChangeHelper.GetQuotedPosts("[/quote][quote=A;1]x[/quote]").Should().Equal(("A", 1));
    }

    [Test]
    [Description("The version at a time is the newest version written before it, the first for an earlier time")]
    public void FindVersionAt_Test()
    {
        var versions = new List<DateTime> { Posted, Posted.AddHours(1), Posted.AddHours(2) };

        PostChangeHelper.FindVersionAt(versions, Posted.AddMinutes(-5)).Should().Be(0);
        PostChangeHelper.FindVersionAt(versions, Posted.AddMinutes(30)).Should().Be(0);
        PostChangeHelper.FindVersionAt(versions, Posted.AddHours(1)).Should().Be(1);
        PostChangeHelper.FindVersionAt(versions, Posted.AddHours(5)).Should().Be(2);
    }
}
