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
using System.Threading.Tasks;

using Microsoft.AspNetCore.Http;

using YAF.Orm;

using YAF.Core.Data;
using YAF.Core.Middleware;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Models;

/// <summary>
/// The connection of a request: the commands share one connection, which is lent to one command at a time.
/// </summary>
[TestFixture]
public class DbConnectionScopeTests
{
    private TestDatabase database;

    [SetUp]
    public void SetUp()
    {
        this.database = new TestDatabase();
    }

    [TearDown]
    public void TearDown()
    {
        this.database.Dispose();
    }

    [Test]
    [Description("The commands of a scope, synchronous and asynchronous, use one connection (a topic page opened 33 connections)")]
    public async Task Commands_Share_One_Connection_Test()
    {
        using var scope = DbConnectionScope.Begin();

        IDbConnection first = null;
        IDbConnection second = null;
        IDbConnection third = null;

        this.database.DbAccess.Execute(db =>
        {
            first = Inner(db);
            return db.Select<Board>();
        }).Should().HaveCount(1);

        this.database.DbAccess.Execute(db =>
        {
            second = Inner(db);
            return db.Select<Board>();
        }).Should().HaveCount(1);

        (await this.database.DbAccess.ExecuteAsync(db =>
        {
            third = Inner(db);
            return db.SelectAsync<Board>();
        })).Should().HaveCount(1);

        second.Should().BeSameAs(first);
        third.Should().BeSameAs(first);
        scope.Opened.Should().Be(1);
        first.State.Should().Be(ConnectionState.Open);

        scope.Dispose();

        IsClosed(first).Should().BeTrue("the scope closes its connection");

        // after the scope a command opens its own connection
        this.database.DbAccess.Execute(db => db.Select<Board>()).Should().HaveCount(1);
        scope.Opened.Should().Be(1);
    }

    [Test]
    [Description("A command while the connection is lent (nested) opens its own connection, a connection never runs two commands")]
    public void Nested_Command_Opens_Its_Own_Connection_Test()
    {
        using var scope = DbConnectionScope.Begin();

        IDbConnection outer = null;
        IDbConnection inner = null;

        this.database.DbAccess.Execute(db =>
        {
            outer = Inner(db);

            return this.database.DbAccess.Execute(innerDb =>
            {
                inner = Inner(innerDb);
                return innerDb.Select<Board>();
            });
        }).Should().HaveCount(1);

        inner.Should().NotBeSameAs(outer);
        scope.Opened.Should().Be(1);

        // the connection of the scope is lent again
        IDbConnection next = null;
        this.database.DbAccess.Execute(db =>
        {
            next = Inner(db);
            return 0;
        });

        next.Should().BeSameAs(outer);
    }

    [Test]
    [Description("A command that fails or leaves a transaction open closes the connection, the next command opens a new one")]
    public async Task Failed_Command_Closes_The_Connection_Test()
    {
        using var scope = DbConnectionScope.Begin();

        IDbConnection failed = null;

        this.database.DbAccess.Invoking(d => d.Execute<int>(db =>
        {
            failed = Inner(db);
            return db.Execute("select * from no_such_table");
        })).Should().Throw<Exception>();

        IsClosed(failed).Should().BeTrue();

        IDbConnection withTransaction = null;

        await this.database.DbAccess.ExecuteAsync(db =>
        {
            withTransaction = Inner(db);
            ((DatabaseConnection)db).BeginTransaction();
            return Task.FromResult(0);
        });

        withTransaction.Should().NotBeSameAs(failed);
        IsClosed(withTransaction).Should().BeTrue("a transaction was left open");

        this.database.DbAccess.Execute(db => db.Select<Board>()).Should().HaveCount(1);
        scope.Opened.Should().Be(3);
    }

    [Test]
    [Description("Only a part of the connections is kept: when the requests kept the whole pool, the forum hardly answered with more than 100 simultaneous requests")]
    public void Requests_Keep_Only_A_Part_Of_The_Connections_Test()
    {
        using var first = DbConnectionScope.Begin();
        using var second = DbConnectionScope.Begin();
        using var third = DbConnectionScope.Begin();

        this.Run(first, 2);
        this.Run(second, 2);

        // the limit is reached: a connection for each command
        IsClosed(this.Run(third, 2)).Should().BeTrue();
        IsClosed(this.Run(third, 2)).Should().BeTrue();
        third.Opened.Should().Be(2);

        // the others still have their connection
        this.Run(first, 2);
        first.Opened.Should().Be(1);

        // a request has ended, its place is free (only once)
        first.Dispose();
        first.Dispose();

        this.Run(third, 2).State.Should().Be(ConnectionState.Open);
        this.Run(third, 2);
        third.Opened.Should().Be(3);

        using var fourth = DbConnectionScope.Begin();

        IsClosed(this.Run(fourth, 2)).Should().BeTrue();

        // a failed command gives the place back too
        this.Run(third, 2, false);

        this.Run(fourth, 2).State.Should().Be(ConnectionState.Open);
    }

    [TestCase("Server=localhost;Database=yafnet;", 50)]
    [TestCase("Host=localhost;Maximum Pool Size=400", 200)]
    [TestCase("Data Source=(local);max pool size=20;Integrated Security=True", 10)]
    [TestCase("Server=localhost;MaxPoolSize=30", 15)]
    [TestCase("Server=localhost;Max Pool Size=1", 0)]
    [TestCase("Server=localhost;Max Pool Size=many", 50)]
    [TestCase("not a connection string", 50)]
    [TestCase("", 50)]
    [Description("The requests keep half of the connection pool")]
    public void Kept_Limit_Is_Half_Of_The_Pool_Test(string connectionString, int expected)
    {
        DbConnectionScope.GetKeptLimit(connectionString).Should().Be(expected);
    }

    [Test]
    [Description("Outside of a scope every command opens its own connection")]
    public void Without_Scope_Test()
    {
        DbConnectionScope.Current.Should().BeNull();

        IDbConnection used = null;
        this.database.DbAccess.Execute(db =>
        {
            used = Inner(db);
            return 0;
        });

        IsClosed(used).Should().BeTrue();
    }

    /// <summary>
    /// Runs a command with the connection of a scope.
    /// </summary>
    /// <param name="scope">The scope.</param>
    /// <param name="limit">The number of connections all scopes can keep.</param>
    /// <param name="succeeds">Whether the command succeeds.</param>
    /// <returns>The connection of the driver.</returns>
    private IDbConnection Run(DbConnectionScope scope, int limit, bool succeeds = true)
    {
        using var lease = scope.TryLend();

        var connection = lease.Open(((DbAccessBase)this.database.DbAccess).CreateConnectionOpen);

        if (succeeds)
        {
            lease.Complete(limit);
        }

        return connection.InnerConnection;
    }

    /// <summary>
    /// Gets the connection of the driver, which the commands share.
    /// </summary>
    /// <param name="connection">The connection of a command.</param>
    /// <returns>The connection of the driver.</returns>
    private static IDbConnection Inner(IDbConnection connection)
    {
        return ((DatabaseConnection)connection).InnerConnection;
    }

    /// <summary>
    /// Checks if a connection is closed or disposed (a disposed connection throws for its state).
    /// </summary>
    /// <param name="connection">The connection.</param>
    /// <returns>Whether it is closed.</returns>
    private static bool IsClosed(IDbConnection connection)
    {
        try
        {
            return connection.State == ConnectionState.Closed;
        }
        catch (ObjectDisposedException)
        {
            return true;
        }
    }

    [TestCase("/", true)]
    [TestCase("/topic/5/installing-the-forum", true)]
    [TestCase("/Install/Install", false)]
    [TestCase("/forum/install", false)]
    [TestCase("/ChatHub/negotiate", false)]
    [TestCase("/NotificationHub", false)]
    [Description("The hubs (their connection lasts as long as a page is open) and the install wizard open a connection for each command")]
    public void Requests_With_One_Connection_Test(string path, bool expected)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;

        RequestDbConnection.UsesOneConnection(context).Should().Be(expected);
    }
}
