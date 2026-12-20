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

namespace YAF.Tests.Services;

using System.IO;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using NSubstitute;

using ServiceStack.OrmLite;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Identity;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Core.Services.Cache;
using YAF.Core.Services.Import;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.EventProxies;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

/// <summary>
/// The upgrade of an installed forum: the migrations since the installed version, the default BBCodes and spam
/// words of all boards and the new version.
/// </summary>
[TestFixture]
[NonParallelizable]
public class UpgradeServiceTests
{
    private readonly static string WebProjectRoot = Path.GetFullPath(
        Path.Combine(TestContext.CurrentContext.TestDirectory, "..", "..", "..", "..", "..", "YetAnotherForum.NET", "wwwroot"));

    private string webRoot;

    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        this.webRoot = Path.Combine(Path.GetTempPath(), $"yaf-upgrade-{Guid.NewGuid():N}");

        var resources = Path.Combine(this.webRoot, "resources");
        Directory.CreateDirectory(resources);

        foreach (var file in new[] { "BBCodeExtensions.xml", "SpamWords.xml" })
        {
            File.Copy(Path.Combine(WebProjectRoot, "resources", file), Path.Combine(resources, file));
        }
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();

        if (Directory.Exists(this.webRoot))
        {
            Directory.Delete(this.webRoot, true);
        }
    }

    [Test]
    [Description("The upgrade saves the new version, imports the defaults into every board and starts a new search index")]
    public async Task Upgrade_Test()
    {
        var upgrade = this.CreateUpgradeService();
        var secondBoard = this.AddBoard();

        this.Registry.Save("version", "1004");
        this.board.Cache[Constants.Cache.Version] = 1004;

        (await upgrade.UpgradeAsync()).Should().BeTrue();

        this.Global("version").Should().Be(this.board.Resolve<BoardInfo>().AppVersion.ToString());
        this.board.Cache[Constants.Cache.Version].Should().BeNull("the cached version is old");

        this.Global("forceupdatesearchindex").Should().BeNull("it is a setting of the board");
        this.Global("baseurlmask").Should().Be("https://forum.example.com/", "the address of the forum is taken from the request");

        this.board.Events.OfType<ImportStaticDataEvent>().Select(e => e.BoardID).Should()
            .BeEquivalentTo([TestDatabase.BoardId, secondBoard]);

        foreach (var boardId in new[] { TestDatabase.BoardId, secondBoard })
        {
            (await this.Repository<BBCode>().CountAsync(b => b.BoardID == boardId)).Should().BePositive();
            (await this.Repository<SpamWords>().CountAsync(s => s.BoardID == boardId)).Should().BePositive();

            this.board.Resolve<BoardSettingsService>().LoadBoardSettings(boardId, null).ForceUpdateSearchIndex.Should()
                .BeTrue("there is no search index yet");
        }
    }

    [Test]
    [Description("Only the boards without a search index get a new one, the setting saved without a board by older versions is removed")]
    public async Task Upgrade_Forces_Search_Index_Of_Boards_Without_Index_Test()
    {
        var upgrade = this.CreateUpgradeService();
        var secondBoard = this.AddBoard();

        this.Registry.Save("version", "1004");
        this.Registry.Save("forceupdatesearchindex", "1");
        this.Registry.Save("lastsearchindexupdated", "12/01/2026 02:00:00", TestDatabase.BoardId);

        await upgrade.UpgradeAsync();

        var settings = this.board.Resolve<BoardSettingsService>();

        settings.LoadBoardSettings(TestDatabase.BoardId, null).ForceUpdateSearchIndex.Should().BeFalse();
        settings.LoadBoardSettings(secondBoard, null).ForceUpdateSearchIndex.Should().BeTrue();
        this.Global("forceupdatesearchindex").Should().BeNull();
    }

    [Test]
    [Description("The address of the forum and an existing search index are kept, upgrading twice imports the defaults once")]
    public async Task Upgrade_Keeps_Settings_Test()
    {
        var upgrade = this.CreateUpgradeService();

        this.Registry.Save("version", "1004");
        this.Registry.Save("baseurlmask", "https://old.example.com");
        this.Registry.Save("lastsearchindexupdated", "yesterday", TestDatabase.BoardId);

        await upgrade.UpgradeAsync();

        var bbCodes = await this.Repository<BBCode>().CountAsync(b => b.BoardID == TestDatabase.BoardId);
        var spamWords = await this.Repository<SpamWords>().CountAsync(s => s.BoardID == TestDatabase.BoardId);

        await upgrade.UpgradeAsync();

        this.Global("baseurlmask").Should().Be("https://old.example.com");
        (await this.Registry.CountAsync(r => r.Name == "forceupdatesearchindex")).Should().Be(0);

        (await this.Repository<BBCode>().CountAsync(b => b.BoardID == TestDatabase.BoardId)).Should().Be(bbCodes);
        (await this.Repository<SpamWords>().CountAsync(s => s.BoardID == TestDatabase.BoardId)).Should().Be(spamWords);
    }

    [Test]
    [Description("Missing tables are created, an upgrade from 4.0.0 imports the old private messages")]
    public async Task Upgrade_From_4_0_0_Test()
    {
        var upgrade = this.CreateUpgradeService();

        var alice = this.board.Database.AddUser("Alice");
        var bob = this.board.Database.AddUser("Bob");

        using (var db = this.board.Database.Open())
        {
            db.DropTable<Thanks>();

            db.CreateTable<PMessage>();
            db.CreateTable<UserPMessage>();

            var message = (int)db.Insert(
                new PMessage { FromUserID = alice, Created = DateTime.UtcNow, Subject = "Hi", Body = "old message" },
                selectIdentity: true);
            db.Insert(new UserPMessage { UserID = bob, PMessageID = message });
        }

        this.Registry.Save("version", "1000");

        await upgrade.UpgradeAsync();

        using (var db = this.board.Database.Open())
        {
            (await db.TableExistsAsync<Thanks>()).Should().BeTrue();
            (await db.TableExistsAsync<PMessage>()).Should().BeFalse();
            db.Select<PrivateMessage>().Should().ContainSingle(m => m.FromUserId == alice && m.ToUserId == bob);
        }
    }

    [Test]
    [Description("The upgrade is finished when the default BBCodes are imported")]
    public async Task Upgrade_Waits_For_BBCode_Import_Test()
    {
        var importer = Substitute.For<IDataImporter>();
        var import = new TaskCompletionSource<int>();
        importer.BBCodeExtensionImportAsync(Arg.Any<int>(), Arg.Any<Stream>(), Arg.Any<bool>()).Returns(import.Task);

        var upgrade = this.CreateUpgradeService(b => b.RegisterInstance(importer).As<IDataImporter>());

        this.Registry.Save("version", "1004");

        var upgrading = upgrade.UpgradeAsync();

        upgrading.IsCompleted.Should().BeFalse("the BBCodes are still imported");

        import.SetResult(1);
        (await upgrading).Should().BeTrue();
    }

    [Test]
    [Description("The old \"Registered\" role is renamed to \"Registered Users\", the name of the member group")]
    public async Task Upgrade_Renames_Registered_Role_Test()
    {
        var upgrade = this.CreateUpgradeService();

        this.InsertRoles(new AspNetRoles("r1", "Registered"));

        this.Registry.Save("version", "1004");

        await upgrade.UpgradeAsync();

        (await this.Repository<AspNetRoles>().GetAsync(_ => true)).Should().ContainSingle(r => r.Id == "r1" && r.Name == "Registered Users");
    }

    [Test]
    [Description("If both roles exist the members of \"Registered\" are moved to \"Registered Users\" and \"Registered\" is deleted")]
    public async Task Upgrade_Merges_Registered_Role_Test()
    {
        var upgrade = this.CreateUpgradeService();

        this.InsertRoles(new AspNetRoles("r1", "Registered"), new AspNetRoles("r2", "Registered Users"));

        using (var db = this.board.Database.Open())
        {
            db.Insert(new AspNetUsers { Id = "alice", UserName = "alice", Email = "alice@example.com" });
            db.Insert(new AspNetUsers { Id = "bob", UserName = "bob", Email = "bob@example.com" });
            db.Insert(new AspNetUserRoles { UserId = "alice", RoleId = "r1" });
            db.Insert(new AspNetUserRoles { UserId = "bob", RoleId = "r1" });
            db.Insert(new AspNetUserRoles { UserId = "bob", RoleId = "r2" });
        }

        this.Registry.Save("version", "1004");

        await upgrade.UpgradeAsync();

        (await this.Repository<AspNetRoles>().GetAsync(_ => true)).Select(r => r.Name).Should().Equal("Registered Users");
        (await this.Repository<AspNetUserRoles>().GetAsync(_ => true)).Select(r => $"{r.UserId}:{r.RoleId}").Should()
            .BeEquivalentTo("alice:r2", "bob:r2");
    }

    private IRepository<Registry> Registry => this.Repository<Registry>();

    private void InsertRoles(params AspNetRoles[] roles)
    {
        using var db = this.board.Database.Open();

        foreach (var role in roles)
        {
            db.Insert(role);
        }
    }

    private string Global(string name)
    {
        return this.Registry.GetSingle(r => r.Name == name && r.BoardID == null)?.Value;
    }

    private IRepository<T> Repository<T>()
        where T : class, IEntity, new()
    {
        return this.board.Current.GetRepository<T>();
    }

    private int AddBoard()
    {
        using var db = this.board.Database.Open();

        return (int)db.Insert(new Board { Name = "Second Board" }, selectIdentity: true);
    }

    private UpgradeService CreateUpgradeService(Action<ContainerBuilder> configure = null)
    {
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootPath.Returns(this.webRoot);

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterType<CurrentBoardSettings>().AsSelf();
                b.RegisterType<BoardSettingsService>().AsSelf();
                b.RegisterType<TreatCacheKeyWithBoard>().As<ITreatCacheKey>();
                b.RegisterType<BoardInfo>().AsSelf();
                b.RegisterType<BoardFolders>().AsSelf();
                b.RegisterInstance(new BoardConfiguration());
                b.RegisterInstance(environment).As<IWebHostEnvironment>();
                b.RegisterType<DataImporter>().As<IDataImporter>();
                b.Register(
                    c => new AspNetUsersManager(
                        new UserStore(c.Resolve<IServiceLocator>()),
                        Options.Create(new IdentityOptions()),
                        null,
                        [],
                        [],
                        new UpperInvariantLookupNormalizer(),
                        new IdentityErrorDescriber(),
                        null,
                        NullLogger<AspNetUsersManager>.Instance)).AsSelf().SingleInstance();
                b.Register(
                    c => new AspNetRoleManager(
                        new RoleStore(c.Resolve<IServiceLocator>()),
                        [],
                        new UpperInvariantLookupNormalizer(),
                        new IdentityErrorDescriber(),
                        NullLogger<AspNetRoleManager>.Instance)).As<IAspNetRoleManager>().SingleInstance();

                configure?.Invoke(b);
            },
            useDatabase: true);

        this.board.HttpContext.Request.Scheme = "https";
        this.board.HttpContext.Request.Host = new Microsoft.AspNetCore.Http.HostString("forum.example.com");

        return new UpgradeService(
            this.board.Resolve<IServiceLocator>(),
            this.board.Events,
            this.board.Resolve<IDbAccess>());
    }
}
