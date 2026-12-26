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

using System.Data;
using System.Data.Common;
using System.Dynamic;

using NSubstitute;

using YAF.Orm;

using YAF.Core.Data;
using YAF.Core.Extensions;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Extensions.Data;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The <see cref="IDbAccess"/> helpers (updates, existence checks, maintenance and script execution)
/// and the command parameter helper.
/// </summary>
[TestFixture]
[NonParallelizable]
public class DbAccessExtensionsTests
{
    private TestBoardContext board;

    private IDbAccess db;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.db = this.board.Database.DbAccess;
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("Update, upsert, update only / add and the existence checks")]
    public void Update_And_Exists_Test()
    {
        var id = this.board.Database.AddUser("Alice");
        var user = this.board.Current.GetRepository<User>().GetById(id);

        user.DisplayName = "Alice A";
        (this.db.Update(user)).Should().Be(1);

        user.DisplayName = "Alice B";
        (this.db.Update(user)).Should().Be(1);

        (this.db.UpdateOnly(() => new User { NumPosts = 5 }, u => u.ID == id)).Should().Be(1);
        (this.db.UpdateAdd(() => new User { NumPosts = 2 }, u => u.ID == id)).Should().Be(1);
        (this.db.UpdateAdd(() => new User { NumPosts = 1 }, u => u.ID == id)).Should().Be(1);
        (this.db.UpdateOnly(() => new User { Points = 9 }, u => u.ID == id)).Should().Be(1);

        var stored = this.board.Current.GetRepository<User>().GetById(id);
        stored.DisplayName.Should().Be("Alice B");
        stored.NumPosts.Should().Be(8);
        stored.Points.Should().Be(9);

        this.db.Upsert(new Registry { Name = "upsert", Value = "1" }, r => r.Name == "upsert");
        this.db.Upsert(new Registry { Name = "upsert", Value = "2" }, r => r.Name == "upsert");

        (this.db.Exists<Registry>(r => r.Name == "upsert" && r.Value == "2")).Should().BeTrue();
        (this.db.Exists<Registry>(r => r.Name == "nope")).Should().BeFalse();
        (this.db.TableExists<User>()).Should().BeTrue();
        (this.db.TableExists<User>()).Should().BeTrue();
    }

    [Test]
    [Description("Table and column checks find the tables of the board (with the table prefix), used by the migrations")]
    public void Table_And_Column_Exist_Test()
    {
        this.db.Execute(c => c.TableExists<User>()).Should().BeTrue();
        this.db.Execute(c => c.ColumnExists<User>(u => u.DisplayName)).Should().BeTrue();
        this.db.Execute(c => c.TableExists<NoSuchTable>()).Should().BeFalse();
    }

    [Test]
    [Description("Database information: version, size and fragmentation")]
    public void Database_Info_Test()
    {
        (this.db.GetSQLVersion()).Should().StartWith("SQLite");
        (this.db.GetDatabaseSize()).Should().BeGreaterThanOrEqualTo(0);
        (this.db.GetDatabaseFragmentationInfo()).Should().NotBeNull();
        this.db.Invoking(d => d.ReIndexDatabase("yaf_")).Should().NotThrow();
    }

    [Test]
    [Description("SQLite has no recovery mode: the change is refused as not supported (it was reported as a success) and runs no statement")]
    public void Change_Recovery_Mode_Test()
    {
        var statements = new List<string>();
        var previous = DbAccessBase.BeforeExecute;
        DbAccessBase.BeforeExecute = cmd => statements.Add(cmd.CommandText);

        try
        {
            this.db.Invoking(d => d.ChangeRecoveryMode("FULL")).Should().Throw<NotSupportedException>()
                .WithMessage("Not Supported by *");
        }
        finally
        {
            DbAccessBase.BeforeExecute = previous;
        }

        statements.Should().BeEmpty();
    }

    [Test]
    [Description("Re-index and shrink on SQLite run REINDEX and VACUUM (they only changed the vacuum mode)")]
    public void ReIndex_And_Shrink_Statements_Test()
    {
        var statements = new List<string>();
        var previous = DbAccessBase.BeforeExecute;
        DbAccessBase.BeforeExecute = cmd => statements.Add(cmd.CommandText);

        try
        {
            this.db.ReIndexDatabase("yaf_");
            this.db.ShrinkDatabase("yaf_");
        }
        finally
        {
            DbAccessBase.BeforeExecute = previous;
        }

        statements.Should().Contain(s => s.Contains("REINDEX")).And.Contain(s => s.Contains("VACUUM"));
        statements.Should().NotContain(s => s.Contains("auto_vacuum"));
    }

    [Test]
    [Description("The result of the shrink statement is no message (SQL Server returns the id of the database: \"5 Shrink operation was Successful\")")]
    public void Shrink_Returns_No_Database_Id_Test()
    {
        var access = this.WithStatement(i => i.GetShrinkDatabaseSql(Arg.Any<string>()), "select 5");

        access.ShrinkDatabase("yaf_").Should().BeNull();
    }

    [Test]
    [Description("An error of the fragmentation statement (e.g. the user is not allowed to read it) is no \"Not Supported\"")]
    public void Fragmentation_Error_Is_Thrown_Test()
    {
        var access = this.WithStatement(i => i.GetFragmentationInfoSql(), "select * from nosuchtable");

        access.Invoking(a => a.GetDatabaseFragmentationInfo()).Should().Throw<DbException>().WithMessage("*nosuchtable*");
    }

    [TestCase(null, "The connection string \"*\" is not set*")]
    [TestCase("", "The connection string \"*\" is not set*")]
    [TestCase("yafnet", "Invalid ConnectionString format*")]
    [Description("A missing or wrong connection string is a failed connection with a reason (it was an error on every page)")]
    public void Wrong_Connection_String_Test(string connectionString, string reason)
    {
        var information = this.db.Information;
        var previous = information.ConnectionString;

        information.ConnectionString = () => connectionString;

        try
        {
            this.db.TestConnection(out var message).Should().BeFalse();

            message.Should().Match(reason);
        }
        finally
        {
            information.ConnectionString = previous;
        }

        this.db.TestConnection(out _).Should().BeTrue();
    }

    /// <summary>
    /// The database of the test with another statement of the data provider.
    /// </summary>
    private IDbAccess WithStatement(Func<IDbInformation, string> statement, string sql)
    {
        var access = Substitute.For<IDbAccess>();

        access.Dialect.Returns(this.db.Dialect);
        statement(access.Information).Returns(sql);

        access.Execute(Arg.Any<Func<IDbConnection, string>>())
            .Returns(call => this.db.Execute(call.Arg<Func<IDbConnection, string>>()));
        access.Execute(Arg.Any<Func<IDbConnection, List<dynamic>>>())
            .Returns(call => this.db.Execute(call.Arg<Func<IDbConnection, List<dynamic>>>()));

        return access;
    }

    [Test]
    [Description("RunSql returns the results of the statement")]
    public void Run_Sql_Test()
    {
        this.db.RunSQL("select 42 as Answer", 30).Should().Contain("42");
    }

    [Test]
    [Description("Install scripts run statement by statement (GO separated) in one transaction")]
    public void Execute_Scripts_Test()
    {
        this.db.SystemInitializeExecuteScripts(
            "create table script_test (id int)\nGO\ninsert into script_test values (1)\nGO\n",
            "test.sql",
            30);

        this.db.Execute(c => c.Scalar<int>("select count(*) from script_test")).Should().Be(1);

        this.db.Invoking(
                d => d.SystemInitializeExecuteScripts(
                    "insert into script_test values (2)\nGO\nthis is not sql\nGO\n",
                    "broken.sql",
                    30))
            .Should().Throw<Exception>().WithMessage("*broken.sql*");

        this.db.Execute(c => c.Scalar<int>("select count(*) from script_test"))
            .Should().Be(1, "the failing script is rolled back");
    }

    [Test]
    [Description("Command parameters: null, strings, guids and expando values")]
    public void Add_Param_Test()
    {
        using var connection = this.board.Database.Open();
        using var cmd = connection.CreateCommand();

        cmd.AddParam("empty", null);
        cmd.AddParam("short", "abc");
        cmd.AddParam("long", new string('x', 5000));
        var guid = Guid.NewGuid();
        cmd.AddParam("guid", guid);
        dynamic expando = new ExpandoObject();
        expando.Value = 7;
        cmd.AddParam("expando", (object)expando);
        cmd.AddParam(new KeyValuePair<string, object>(null, 3));

        var parameters = cmd.Parameters.Cast<IDbDataParameter>().ToList();

        parameters[0].Value.Should().Be(DBNull.Value);
        parameters[1].Size.Should().Be(4000);
        parameters[2].Size.Should().Be(-1);
        parameters[3].Value.Should().Be(guid.ToString());
        parameters[4].Value.Should().Be(7);
        parameters[5].ParameterName.Should().Be("5");
    }

    private class NoSuchTable
    {
        [YAF.Orm.Attributes.PrimaryKey]
        public int ID { get; set; }
    }
}