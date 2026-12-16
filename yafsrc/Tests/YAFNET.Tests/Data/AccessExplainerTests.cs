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

namespace YAF.Tests.Data;

using ServiceStack.OrmLite;

using YAF.Core.Extensions;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The access of a user or a role in <see cref="AccessExplainer"/>: the permissions of all masks of the roles and of
/// the user together, which mask gives a permission, the order of the forums.
/// </summary>
[TestFixture]
[NonParallelizable]
public class AccessExplainerTests
{
    private TestBoardContext board;

    private TestDatabase db;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.db = this.board.Database;
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The permissions in a forum are all permissions of the masks of the roles and of the user together")]
    public void ForUser_Combines_Roles_And_User_Masks_Test()
    {
        var user = this.db.AddUser("Reader");
        var category = this.db.AddCategory("Category");
        var forum = this.db.AddForum("Forum", category);
        var hidden = this.db.AddForum("Hidden", category);

        var readers = this.db.AddForumAccess(user, forum, AccessFlags.Flags.ReadAccess);
        this.db.AddForumAccess(user, forum, AccessFlags.Flags.ReadAccess | AccessFlags.Flags.ReplyAccess, GroupFlags.Flags.AllowUpload);

        // the own mask of the user: moderator access
        var moderatorMask = this.Insert(new AccessMask { BoardID = TestDatabase.BoardId, Name = "Own mask", Flags = (int)AccessFlags.Flags.ModeratorAccess, SortOrder = 5 });
        this.Insert(new UserForum { UserID = user, ForumID = forum, AccessMaskID = moderatorMask, Invited = DateTime.UtcNow, Accepted = true });

        var result = AccessExplainer.ForUser(this.board.Current, TestDatabase.BoardId, this.board.Current.GetRepository<User>().GetById(user));

        result.Groups.Should().HaveCount(2);
        result.UploadAccess.Should().BeTrue();
        result.DownloadAccess.Should().BeFalse();
        result.IsAdmin.Should().BeFalse();
        result.Forums.Select(f => f.Forum.ID).Should().Equal(forum, hidden);
        result.ReadableForums.Should().Be(1);

        var access = result.Forums[0];

        access.Has(AccessFlags.Flags.ReadAccess).Should().BeTrue();
        access.Has(AccessFlags.Flags.ReplyAccess).Should().BeTrue();
        access.Has(AccessFlags.Flags.ModeratorAccess).Should().BeTrue();
        access.Has(AccessFlags.Flags.PostAccess).Should().BeFalse();

        access.GrantedBy(AccessFlags.Flags.ReadAccess).Should().HaveCount(2);
        access.GrantedBy(AccessFlags.Flags.ReadAccess).Should().Contain(s => s.GroupId == readers);
        access.GrantedBy(AccessFlags.Flags.ModeratorAccess).Should().ContainSingle().Which.GroupId.Should().BeNull("the own mask of the user");

        result.Forums[1].Sources.Should().BeEmpty("no role has a mask in the hidden forum");
    }

    [Test]
    [Description("A locked forum is locked for a user without the moderator access")]
    public void LockedForUser_Test()
    {
        var user = this.db.AddUser("Poster");
        var forum = this.db.AddForum("Locked", configure: f => f.Flags = (int)ForumFlags.Flags.IsLocked);

        this.db.AddForumAccess(user, forum);

        var result = AccessExplainer.ForUser(this.board.Current, TestDatabase.BoardId, this.board.Current.GetRepository<User>().GetById(user));

        result.Forums.Single(f => f.Forum.ID == forum).LockedForUser.Should().BeTrue();

        this.db.AddForumAccess(user, forum, AccessFlags.Flags.ModeratorAccess);

        result = AccessExplainer.ForUser(this.board.Current, TestDatabase.BoardId, this.board.Current.GetRepository<User>().GetById(user));

        result.Forums.Single(f => f.Forum.ID == forum).LockedForUser.Should().BeFalse("moderators post in locked forums");
    }

    [Test]
    [Description("A role shows only its own masks, the sub forums follow their forum")]
    public void ForGroup_Test()
    {
        var user = this.db.AddUser("Member");
        var category = this.db.AddCategory("Category");
        var parent = this.db.AddForum("Parent", category);
        var child = this.db.AddForum("Child", category, f => f.ParentID = parent);
        var other = this.db.AddForum("Other", category, f => f.SortOrder = 5);

        var group = this.db.AddForumAccess(user, child, AccessFlags.Flags.ReadAccess, GroupFlags.Flags.IsAdmin);
        this.db.AddForumAccess(user, other);

        var result = AccessExplainer.ForGroup(this.board.Current, TestDatabase.BoardId, this.board.Current.GetRepository<Group>().GetById(group));

        result.User.Should().BeNull();
        result.IsAdmin.Should().BeTrue();
        result.Forums.Select(f => (f.Forum.ID, f.Depth)).Should().Equal((parent, 0), (child, 1), (other, 0));
        result.ReadableForums.Should().Be(1, "the mask of the other role does not count");
    }

    private int Insert<T>(T entity)
    {
        using var connection = this.db.Open();

        return (int)connection.Insert(entity, selectIdentity: true);
    }
}
