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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.Data;

using System.Text.RegularExpressions;
using System.Threading.Tasks;

using ServiceStack.OrmLite;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The access rights of one user (<see cref="VAccessRepositoryExtensions"/>): the same rows as the view
/// <see cref="VAccess"/>, which SQLite computed for all users.
/// </summary>
[TestFixture]
[NonParallelizable]
public class VAccessRepositoryTests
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
    [Description("The rights of a user are the rows of the view: members, admins, moderators, two groups on a forum, the rights of a user on a forum, users without group; the view itself is not read")]
    public async Task Same_Rows_As_The_View_Test()
    {
        var forum1 = this.db.AddForum("One");
        var forum2 = this.db.AddForum("Two");
        var forum3 = this.db.AddForum("Three");

        var member = this.db.AddUser("Member");
        this.db.AddForumAccess(member, forum1);

        var admin = this.db.AddUser("Admin");
        this.db.AddForumAccess(admin, forum1, TestDatabase.MemberAccess | AccessFlags.Flags.EditAccess, GroupFlags.Flags.IsAdmin);
        this.db.AddForumAccess(admin, forum2, AccessFlags.Flags.ReadAccess | AccessFlags.Flags.ModeratorAccess);

        // two groups on the same forum (the highest right counts), a forum moderator group, the rights of the user
        var moderator = this.db.AddUser("Moderator");
        this.db.AddForumAccess(moderator, forum1, AccessFlags.Flags.ReadAccess);
        this.db.AddForumAccess(moderator, forum1, AccessFlags.Flags.PostAccess | AccessFlags.Flags.DeleteAccess, GroupFlags.Flags.IsModerator);
        this.db.AddForumAccess(moderator, forum2, AccessFlags.Flags.ModeratorAccess | AccessFlags.Flags.ReadAccess);
        this.db.AddForumAccess(moderator, forum2, AccessFlags.Flags.ModeratorAccess | AccessFlags.Flags.PriorityAccess);
        this.AddUserForum(moderator, forum3, AccessFlags.Flags.ReadAccess | AccessFlags.Flags.PollAccess);
        this.AddUserForum(moderator, forum1, AccessFlags.Flags.VoteAccess);

        // the rights of a user without group are not in the view
        var withoutGroup = this.db.AddUser("Without group");
        this.AddUserForum(withoutGroup, forum1, AccessFlags.Flags.ReadAccess);

        var nobody = this.db.AddUser("Nobody");

        var repository = this.board.Resolve<IRepository<VAccess>>();

        foreach (var userId in new[] { member, admin, moderator, withoutGroup, nobody, 12345 })
        {
            var view = (await repository.GetAsync(v => v.UserID == userId)).OrderBy(v => v.ForumID).ToList();

            var statements = new List<string>();
            OrmLiteConfig.BeforeExecFilter = cmd => statements.Add(cmd.CommandText);

            try
            {
                GetUserAccessSync(repository, userId).Should().BeEquivalentTo(view, o => o.WithStrictOrdering(), $"user {userId}");
                (await repository.GetUserAccessAsync(userId)).Should().BeEquivalentTo(view, o => o.WithStrictOrdering());
            }
            finally
            {
                OrmLiteConfig.BeforeExecFilter = null;
            }

            statements.Should().NotContain(s => Regex.IsMatch(s, "vaccess\\W*\\s+WHERE", RegexOptions.IgnoreCase), "the view of all users is not read");
        }

        (await repository.GetUserAccessAsync(moderator)).Should().Contain(v => v.ForumID == forum2 && v.IsModerator == 2, "the test has data in all columns");
        (await repository.GetUserAccessAsync(nobody)).Should().BeEmpty();
    }

    /// <summary>
    /// The synchronous method, which has its own code and is tested next to the asynchronous one.
    /// </summary>
    private static List<VAccess> GetUserAccessSync(IRepository<VAccess> repository, int userId)
    {
        return repository.GetUserAccess(userId);
    }

    private void AddUserForum(int userId, int forumId, AccessFlags.Flags access)
    {
        using var connection = this.db.Open();

        var maskId = (int)connection.Insert(
            new AccessMask { BoardID = TestDatabase.BoardId, Name = $"User mask {userId} {forumId}", Flags = (int)access, SortOrder = 1 },
            selectIdentity: true);

        connection.Insert(new UserForum { UserID = userId, ForumID = forumId, AccessMaskID = maskId, Invited = DateTime.UtcNow, Accepted = true });
    }
}
