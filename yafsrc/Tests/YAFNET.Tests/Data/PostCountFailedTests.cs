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

using System.Threading.Tasks;

using Autofac;

using Microsoft.Extensions.Logging;

using NSubstitute;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// A post is deleted, restored or erased also when the numbers of its topic can't be updated, the reason is in the
/// event log.
/// </summary>
[TestFixture]
[NonParallelizable]
public class PostCountFailedTests
{
    private TestBoardContext board;

    private ILogger<Message> logger;

    private int forum;

    private int topic;

    private int post;

    [SetUp]
    public void SetUp()
    {
        this.logger = Substitute.For<ILogger<Message>>();
        this.logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);

        this.board = new TestBoardContext(
            b => b.RegisterInstance(this.logger).As<ILogger<Message>>(),
            useDatabase: true);

        var db = this.board.Database;
        var alice = db.AddUser("Alice");

        this.forum = db.AddForum();
        this.topic = db.AddTopic(this.forum, alice);
        db.AddMessage(this.topic, alice, "first", posted: DateTime.UtcNow.AddHours(-3));
        this.post = db.AddMessage(this.topic, alice, "second", posted: DateTime.UtcNow.AddHours(-2));
        db.AddMessage(this.topic, alice, "third", posted: DateTime.UtcNow.AddHours(-1));
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The number of posts can't be updated")]
    public async Task Post_Count_Test()
    {
        this.Refuse("NumPosts", "yaf_Topic");

        await this.Messages.DeleteAsync(this.forum, this.topic, await this.Messages.GetByIdAsync(this.post), false, "test", false, false);

        (await this.Messages.GetByIdAsync(this.post)).MessageFlags.IsDeleted.Should().BeTrue();
        this.Logged().Should().Be(1);

        await this.Messages.RestoreAsync(this.forum, this.topic, await this.Messages.GetByIdAsync(this.post));

        (await this.Messages.GetByIdAsync(this.post)).MessageFlags.IsDeleted.Should().BeFalse();
        this.Logged().Should().Be(2);
    }

    [Test]
    [Description("The positions of the posts after the erased one can't be updated")]
    public async Task Positions_Test()
    {
        this.Refuse("Position", "yaf_Message");

        await this.Messages.DeleteAsync(this.forum, this.topic, await this.Messages.GetByIdAsync(this.post), false, "test", false, true);

        (await this.Messages.GetByIdAsync(this.post)).Should().BeNull();
        this.Logged().Should().Be(1);
    }

    private IRepository<Message> Messages => this.board.Current.GetRepository<Message>();

    private void Refuse(string column, string table)
    {
        using var connection = this.board.Database.Open();
        using var command = connection.CreateCommand();

        command.CommandText =
            $"create trigger refuse before update of {column} on {table} begin select raise(abort, 'refused'); end";
        command.ExecuteNonQuery();
    }

    private int Logged()
    {
        return this.logger.ReceivedCalls().Count(c => c.GetMethodInfo().Name == nameof(ILogger.Log));
    }
}
