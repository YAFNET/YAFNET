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

namespace YAF.Tests.Services;

using Autofac;

using Microsoft.Owin.Security.DataProtection;

using NSubstitute;

using YAF.Core.Context.Start;
using YAF.Core.Extensions;
using YAF.Core.Identity;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// The admin actions for the not approved users of the start page: approve all and delete all.
/// </summary>
[TestFixture]
[NonParallelizable]
public class AspNetUsersHelperTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private IAspNetUsersHelper helper;

    private IDataProtectionProvider previousProvider;

    [SetUp]
    public void SetUp()
    {
        // the user manager creates its token provider from the OWIN data protection
        this.previousProvider = Startup.DataProtectionProvider;
        Startup.DataProtectionProvider = Substitute.For<IDataProtectionProvider>();
        Startup.DataProtectionProvider.Create(Arg.Any<string[]>()).Returns(Substitute.For<IDataProtector>());

        this.board = new TestBoardContext(
            b =>
            {
                b.Register(c => new AspNetUsersManager(new UserStore(c.Resolve<IServiceLocator>()))).AsSelf()
                    .SingleInstance();
                b.RegisterType<AspNetUsersHelper>().As<IAspNetUsersHelper>();
            },
            useDatabase: true);

        this.db = this.board.Database;

        // no user of the tests is the guest (a deleted guest would be skipped)
        this.board.PageLoad.GuestUserID = 9999;

        this.helper = this.board.Resolve<IAspNetUsersHelper>();
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
        Startup.DataProtectionProvider = this.previousProvider;
    }

    [Test]
    [Description("Approve all approves the not approved users and removes their e-mail check, disabled (deleted) accounts stay disabled")]
    public void Approve_All_Test()
    {
        var waiting = this.AddUser("waiting", UserFlags.Flags.None);
        var disabled = this.AddUser("disabled", UserFlags.Flags.IsDeleted);

        this.Repository<CheckEmail>().Insert(new CheckEmail { UserID = waiting, Email = "waiting@example.com", Created = DateTime.UtcNow, Hash = "x" });

        this.helper.ApproveAll();

        this.Repository<User>().GetById(waiting).UserFlags.IsApproved.Should().BeTrue();
        this.Identity("waiting").IsApproved.Should().BeTrue();
        this.Repository<CheckEmail>().Count(c => c.UserID == waiting).Should().Be(0);

        this.Repository<User>().GetById(disabled).UserFlags.IsApproved.Should().BeFalse("disabled accounts are not listed");
        this.Identity("disabled").IsApproved.Should().BeFalse();
    }

    [Test]
    [Description("Delete all deletes the not approved users created before the cutoff, not the newer and not the disabled (deleted) accounts")]
    public void Delete_All_Unapproved_Test()
    {
        var old = this.AddUser("old", UserFlags.Flags.None, DateTime.UtcNow.AddDays(-10));
        var recent = this.AddUser("recent", UserFlags.Flags.None, DateTime.UtcNow);
        var disabled = this.AddUser("disabled", UserFlags.Flags.IsDeleted, DateTime.UtcNow.AddDays(-10));

        this.helper.DeleteAllUnapproved(DateTime.UtcNow.AddDays(-5));

        this.Repository<User>().GetById(old).Should().BeNull();
        this.Repository<User>().GetById(recent).Should().NotBeNull();
        this.Repository<User>().GetById(disabled).Should().NotBeNull("disabled accounts are not listed");
    }

    [Test]
    [Description("The inactive accounts are locked with their login, not the admins, the guest, the current user and active users")]
    public void Lock_Inactive_Accounts_Test()
    {
        var old = DateTime.UtcNow.AddYears(-2);
        var inactive = this.AddMember("inactive", old);
        var active = this.AddMember("active", DateTime.UtcNow);
        var me = this.AddMember("me", old);
        var host = this.AddMember("host", old, UserFlags.Flags.IsHostAdmin);
        var guest = this.AddMember("guest", old, UserFlags.Flags.IsGuest);
        this.board.PageUser.ID = me;

        this.helper.LockInactiveAccounts(DateTime.UtcNow.AddYears(-1));

        var flags = this.Repository<User>().GetById(inactive).UserFlags;
        flags.IsApproved.Should().BeFalse();
        flags.IsDeleted.Should().BeTrue();
        this.Identity("inactive").IsApproved.Should().BeFalse();

        foreach (var id in new[] { active, me, host, guest })
        {
            this.Repository<User>().GetById(id).UserFlags.IsApproved.Should().BeTrue();
        }
    }

    [Test]
    [Description("The login with the user name, the e-mail address or the display name (only if they are enabled)")]
    public void Validate_User_Test()
    {
        var id = this.AddMember("alice", DateTime.UtcNow);
        this.Repository<User>().UpdateOnly(() => new User { DisplayName = "Wonder" }, u => u.ID == id);

        this.helper.ValidateUser("alice").Id.Should().Be("alice-key");
        this.helper.ValidateUser("alice@example.com").Id.Should().Be("alice-key");
        this.helper.ValidateUser("nobody@example.com").Should().BeNull();

        this.board.BoardSettings.EnableDisplayName = false;
        this.helper.ValidateUser("Wonder").Should().BeNull();

        this.board.BoardSettings.EnableDisplayName = true;
        this.helper.ValidateUser("Wonder").Id.Should().Be("alice-key");
        this.helper.ValidateUser("nobody").Should().BeNull();
    }

    [Test]
    [Description("The user is found by name, e-mail address and id")]
    public void Find_User_Test()
    {
        var id = this.AddMember("alice", DateTime.UtcNow);

        this.helper.UserExists("alice", null).Should().BeTrue();
        this.helper.UserExists("bob", null).Should().BeFalse();
        this.helper.UserExists(null, "alice@example.com").Should().BeTrue();
        this.helper.UserExists(null, "bob@example.com").Should().BeFalse();
        this.helper.UserExists(null, null).Should().BeFalse();

        this.helper.GetMembershipUserById(id).UserName.Should().Be("alice");
        this.helper.GetUserProviderKeyFromUserID(id).Should().Be("alice-key");
        this.helper.GetUserFromProviderUserKey("alice-key").ID.Should().Be(id);
        this.helper.IsGuestUser(9999).Should().BeTrue();
        this.helper.IsGuestUser(id).Should().BeFalse();
    }

    [Test]
    [Description("A new e-mail address is saved for the login and the forum user, the other logins end")]
    public void Update_Email_Test()
    {
        var id = this.AddMember("alice", DateTime.UtcNow);
        var user = this.Identity("alice");
        var stamp = user.SecurityStamp;

        this.helper.UpdateEmail(user, "new@example.com").Should().BeTrue();

        this.Identity("alice").Email.Should().Be("new@example.com");
        this.Identity("alice").SecurityStamp.Should().NotBe(stamp).And.NotBeNullOrEmpty();
        this.Repository<User>().GetById(id).Email.Should().Be("new@example.com");
    }

    [Test]
    [Description("Only one external login is saved for a user")]
    public void Add_Login_Test()
    {
        this.AddMember("alice", DateTime.UtcNow);

        this.helper.AddLogin("alice-key", new Microsoft.AspNet.Identity.UserLoginInfo("Google", "g1"));
        this.helper.AddLogin("alice-key", new Microsoft.AspNet.Identity.UserLoginInfo("Google", "g2"));

        this.Repository<AspNetUserLogins>().Get(l => l.UserId == "alice-key").Should().ContainSingle().Which.ProviderKey
            .Should().Be("g1");
    }

    [Test]
    [Description("Approving a single user, an unknown user is not approved")]
    public void Approve_User_Test()
    {
        var waiting = this.AddUser("waiting", UserFlags.Flags.None);
        this.Repository<CheckEmail>().Insert(new CheckEmail { UserID = waiting, Email = "waiting@example.com", Created = DateTime.UtcNow, Hash = "x" });

        this.helper.ApproveUser(waiting).Should().BeTrue();
        this.helper.ApproveUser(8888).Should().BeFalse();

        this.Repository<User>().GetById(waiting).UserFlags.IsApproved.Should().BeTrue();
        this.Identity("waiting").IsApproved.Should().BeTrue();
        this.Repository<CheckEmail>().Count(c => c.UserID == waiting).Should().Be(0);
    }

    [Test]
    [Description("The guest is found in the database, two guests are an error")]
    public void Guest_User_Test()
    {
        var guest = this.AddMember("guest", DateTime.UtcNow, UserFlags.Flags.IsGuest);

        this.helper.GuestUser(1).ID.Should().Be(guest);

        this.AddMember("guest2", DateTime.UtcNow, UserFlags.Flags.IsGuest);
        this.board.Cache.Remove(YAF.Types.Constants.Constants.Cache.GuestUser);

        FluentActions.Invoking(() => this.helper.GuestUser(1)).Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Description("The filters and the pages of the user list of the admin")]
    public void Users_Paged_Test()
    {
        var rank = this.AddRank("Newbie");
        var alice = this.AddMember("alice", DateTime.UtcNow, UserFlags.Flags.None, rank);
        var bob = this.AddMember("bob", DateTime.UtcNow, UserFlags.Flags.None, rank);
        this.AddMember("guest", DateTime.UtcNow, UserFlags.Flags.IsGuest, rank);
        this.AddUser("waiting", UserFlags.Flags.None);

        this.Repository<User>().UpdateOnly(() => new User { Suspended = DateTime.UtcNow.AddDays(1), Joined = DateTime.UtcNow.AddYears(-1) }, u => u.ID == bob);
        this.Repository<User>().UpdateOnly(() => new User { Joined = DateTime.UtcNow, Email = "alice@example.com" }, u => u.ID == alice);
        this.Repository<UserGroup>().Insert(new UserGroup { UserID = alice, GroupID = 7 }, false);

        List<string> Names(
            string name = null,
            string email = null,
            DateTime? joined = null,
            bool suspended = false,
            int? group = null,
            int? rankId = null,
            bool guests = true)
        {
            return [.. this.helper.GetUsersPaged(1, 0, 10, name, email, joined, suspended, group, rankId, guests).Select(u => u.Name)];
        }

        Names().Should().Equal("alice", "bob", "guest");
        Names(guests: false).Should().Equal("alice", "bob");
        Names(name: "li").Should().Equal("alice");
        Names(email: "alice@").Should().Equal("alice");
        Names(joined: DateTime.UtcNow.AddDays(-2), guests: false).Should().Equal("alice");
        Names(suspended: true).Should().Equal("bob");
        Names(group: 7).Should().Equal("alice");
        Names(rankId: rank + 1).Should().BeEmpty();

        var second = this.helper.GetUsersPaged(1, 1, 2, null, null, null, false, null, null).Should().ContainSingle().Subject;
        second.Name.Should().Be("guest");
        second.IsGuest.Should().BeTrue();
        second.RankName.Should().Be("Newbie");
        second.TotalRows.Should().Be(3);
    }

    [Test]
    [Description("The filters and the order of the member list")]
    public void Members_Paged_Test()
    {
        var low = this.AddRank("A Rank");
        var high = this.AddRank("B Rank");
        var alice = this.AddMember("alice", DateTime.UtcNow.AddDays(-1), UserFlags.Flags.None, high);
        var bob = this.AddMember("bob", DateTime.UtcNow, UserFlags.Flags.None, low);
        this.AddMember("guest", DateTime.UtcNow, UserFlags.Flags.IsGuest, low);
        this.AddMember("deleted", DateTime.UtcNow, UserFlags.Flags.IsDeleted, low);

        this.Repository<User>().UpdateOnly(() => new User { NumPosts = 5, Joined = DateTime.UtcNow }, u => u.ID == alice);
        this.Repository<User>().UpdateOnly(() => new User { NumPosts = 9, Joined = DateTime.UtcNow.AddYears(-1) }, u => u.ID == bob);
        this.Repository<UserGroup>().Insert(new UserGroup { UserID = alice, GroupID = 7 }, false);

        List<string> Names(
            char letter = char.MinValue,
            string name = null,
            int? group = null,
            int? rank = null,
            int? byName = null,
            int? byRank = null,
            int? byJoined = null,
            int? byPosts = null,
            int? byVisit = null,
            int? posts = null,
            int compare = 0)
        {
            return
            [
                .. this.helper.ListMembersPaged(
                    1, group, rank, letter, name, 0, 10, byName, byRank, byJoined, byPosts, byVisit, posts, compare).Select(u => u.Name)
            ];
        }

        Names(byName: 1).Should().Equal("alice", "bob");
        Names(byName: 2).Should().Equal("bob", "alice");
        Names(byRank: 1).Should().Equal("bob", "alice");
        Names(byRank: 2).Should().Equal("alice", "bob");
        Names(byJoined: 1).Should().Equal("bob", "alice");
        Names(byJoined: 2).Should().Equal("alice", "bob");
        Names(byPosts: 1).Should().Equal("alice", "bob");
        Names(byPosts: 2).Should().Equal("bob", "alice");
        Names(byVisit: 1).Should().Equal("alice", "bob");
        Names(byVisit: 2).Should().Equal("bob", "alice");

        // the page sends 0 for the other columns
        Names(byName: 0, byRank: 2, byJoined: 0, byPosts: 0, byVisit: 0).Should().Equal("alice", "bob");
        Names(byName: 0, byRank: 0, byJoined: 0, byPosts: 1, byVisit: 0).Should().Equal("alice", "bob");

        Names(letter: 'a').Should().Equal("alice");
        Names(letter: 'x').Should().BeEmpty();
        Names(name: "ob").Should().Equal("bob");
        Names(group: 7).Should().Equal("alice");
        Names(rank: low).Should().Equal("bob");
        Names(posts: 5, compare: 1).Should().Equal("alice");
        Names(posts: 5, compare: 2).Should().Equal("alice");
        Names(posts: 6, compare: 3).Should().Equal("bob");

        this.helper.ListMembersPaged(1, null, null, char.MinValue, null, 1, 1, 1, null, null, null, null, null, 0)
            .Should().ContainSingle().Which.TotalRows.Should().Be(2);
    }

    private int AddRank(string name)
    {
        return this.Repository<Rank>().Insert(new Rank { BoardID = 1, Name = name });
    }

    private int AddMember(string name, DateTime lastVisit, UserFlags.Flags flags = UserFlags.Flags.None, int rankId = 1)
    {
        var id = this.AddUser(name, flags | UserFlags.Flags.IsApproved);

        this.Repository<AspNetUsers>().UpdateOnly(() => new AspNetUsers { IsApproved = true }, u => u.UserName == name);
        this.Repository<User>().UpdateOnly(
            () => new User { LastVisit = lastVisit, RankID = rankId },
            u => u.ID == id);

        return id;
    }

    private int AddUser(string name, UserFlags.Flags flags, DateTime? created = null)
    {
        var aspNetUser = new AspNetUsers
        {
            Id = $"{name}-key",
            UserName = name,
            LoweredUserName = name,
            Email = $"{name}@example.com",
            LoweredEmail = $"{name}@example.com",
            IsApproved = false,
            CreateDate = created ?? DateTime.UtcNow
        };

        this.Repository<AspNetUsers>().Insert(aspNetUser, false);

        return this.db.AddUser(
            name,
            u =>
            {
                u.ProviderUserKey = aspNetUser.Id;
                u.Flags = (int)flags;
            });
    }

    private AspNetUsers Identity(string name)
    {
        return this.Repository<AspNetUsers>().GetSingle(u => u.UserName == name);
    }

    private IRepository<T> Repository<T>()
        where T : class, IEntity, new()
    {
        return this.board.Current.GetRepository<T>();
    }
}
