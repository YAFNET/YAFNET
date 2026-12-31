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

namespace YAF.Tests.Data;

using YAF.Orm;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Models;

/// <summary>
/// The views of the forum access: the models have the columns of the views, the access of the roles is combined.
/// </summary>
[TestFixture]
public class AccessViewsTests
{
    [Test]
    [Description("The access of a user with two roles: each role has its row, the full view has the highest rights")]
    public void Access_Of_Roles_Test()
    {
        using var database = new TestDatabase();

        var user = database.AddUser("Alice");
        var forum = database.AddForum();
        var reader = database.AddForumAccess(user, forum, AccessFlags.Flags.ReadAccess);
        var moderator = database.AddForumAccess(
            user, forum, AccessFlags.Flags.ReadAccess | AccessFlags.Flags.ModeratorAccess);

        using var db = database.Open();

        var groups = db.Select<vaccess_group>(v => v.UserID == user && v.ForumID == forum);

        groups.Select(g => g.GroupID).Should().BeEquivalentTo([reader, moderator]);
        groups.Should().OnlyContain(g => g.BoardID == TestDatabase.BoardId && g.ReadAccess > 0 && g.PostAccess == 0);
        groups.Single(g => g.GroupID == reader).ModeratorAccess.Should().Be(0);
        groups.Single(g => g.GroupID == moderator).ModeratorAccess.Should().BeGreaterThan(0);

        db.Select<vaccessfull>(v => v.UserID == user && v.ForumID == forum).Max(v => v.ModeratorAccess)
            .Should().BeGreaterThan(0);

        db.Single<VAccess>(v => v.UserID == user && v.ForumID == forum).ModeratorAccess.Should().BeGreaterThan(0);
    }

    [Test]
    [Description("The access mask of a single user (without a role)")]
    public void Access_Of_User_Test()
    {
        using var database = new TestDatabase();

        var user = database.AddUser("Alice");
        var forum = database.AddForum();

        using var db = database.Open();

        var mask = (int)db.Insert(
            new AccessMask
            {
                BoardID = TestDatabase.BoardId, Name = "Reader", Flags = (int)AccessFlags.Flags.ReadAccess, SortOrder = 1
            },
            selectIdentity: true);

        db.Insert(
            new UserForum { UserID = user, ForumID = forum, AccessMaskID = mask, Invited = DateTime.UtcNow, Accepted = true });

        var access = db.Single<vaccessfull>(v => v.UserID == user && v.ForumID == forum);

        access.ReadAccess.Should().BeGreaterThan(0);
        access.PostAccess.Should().Be(0);
    }
}
