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
namespace YAF.Tests.Data;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The groups of a user: a role without a group creates the group.
/// </summary>
[TestFixture]
[NonParallelizable]
public class UserGroupRepositoryTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private int alice;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.db = this.board.Database;
        this.alice = this.db.AddUser("Alice");
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The group of a new role gets the forum access of the start groups, not of the other groups")]
    public void New_Role_Gets_The_Access_Of_The_Start_Groups_Test()
    {
        // the ids of the categories and the forums are different
        this.db.AddCategory("Empty");
        var category = this.db.AddCategory("Forums");
        var open = this.db.AddForum("Open", category);
        var hidden = this.db.AddForum("Hidden", category);
        var member = this.db.AddUser("Member");

        this.db.AddForumAccess(member, open, AccessFlags.Flags.ReadAccess, GroupFlags.Flags.IsStart);
        this.db.AddForumAccess(member, hidden, AccessFlags.Flags.ReadAccess | AccessFlags.Flags.ReplyAccess);

        this.UserGroups.SetRole(TestDatabase.BoardId, this.alice, "New role");

        var group = this.Repository<Group>().GetSingle(g => g.Name == "New role");

        this.Repository<ForumAccess>().Get(a => a.GroupID == group.ID).Select(a => a.ForumID).Should().Equal(open);
        this.UserGroups.Exists(g => g.UserID == this.alice && g.GroupID == group.ID).Should().BeTrue();

        // the group is used again, the user is only once in it
        this.UserGroups.SetRole(TestDatabase.BoardId, this.alice, "New role");

        this.Repository<Group>().Count(g => g.Name == "New role").Should().Be(1);
        this.UserGroups.Count(g => g.UserID == this.alice).Should().Be(1);

        this.UserGroups.SetRole(TestDatabase.BoardId, this.alice, string.Empty);
        this.UserGroups.Count(g => g.UserID == this.alice).Should().Be(0, "an empty role removes all groups");
    }

    [Test]
    [Description("Without a start group the group of a new role has no access")]
    public void New_Role_Without_Start_Groups_Has_No_Access_Test()
    {
        this.db.AddForumAccess(this.db.AddUser("Member"), this.db.AddForum(), AccessFlags.Flags.ReadAccess | AccessFlags.Flags.ReplyAccess);

        this.UserGroups.SetRole(TestDatabase.BoardId, this.alice, "New role");

        var group = this.Repository<Group>().GetSingle(g => g.Name == "New role");

        this.Repository<ForumAccess>().Count(a => a.GroupID == group.ID).Should().Be(0);
    }

    private IRepository<UserGroup> UserGroups => this.Repository<UserGroup>();

    private IRepository<T> Repository<T>()
        where T : IEntity
    {
        return this.board.Current.GetRepository<T>();
    }
}
