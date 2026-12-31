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

using NSubstitute;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Services;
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

    private TestDatabase db;

    private int alice;

    private int forum;

    private int topic;

    private int post;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.db = this.board.Database;

        this.alice = this.db.AddUser("Alice");
        this.forum = this.db.AddForum("General");
        this.topic = this.db.AddTopic(this.forum, this.alice, "Hello");
        this.db.AddMessage(this.topic, this.alice, "first", posted: DateTime.UtcNow.AddHours(-3));
        this.post = this.db.AddMessage(this.topic, this.alice, "second", posted: DateTime.UtcNow.AddHours(-2));
        this.db.AddMessage(this.topic, this.alice, "third", posted: DateTime.UtcNow.AddHours(-1));
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A post is deleted and restored when the number of posts of its topic can't be updated, that is logged")]
    public void Post_Count_Failed_Test()
    {
        this.Refuse("NumPosts", "yaf_Topic");

        this.Messages.Delete(this.forum, this.topic, this.Messages.GetById(this.post), false, "test", false, false);

        this.Messages.GetById(this.post).MessageFlags.IsDeleted.Should().BeTrue();
        this.Logged().Should().Be(1);

        this.Messages.Restore(this.forum, this.topic, this.Messages.GetById(this.post));

        this.Messages.GetById(this.post).MessageFlags.IsDeleted.Should().BeFalse();
        this.Logged().Should().Be(2);
    }

    [Test]
    [Description("A post is erased when the positions of the next posts can't be updated, that is logged")]
    public void Positions_Failed_Test()
    {
        this.Refuse("Position", "yaf_Message");

        this.Messages.Delete(this.forum, this.topic, this.Messages.GetById(this.post), false, "test", false, true);

        this.Messages.GetById(this.post).Should().BeNull();
        this.Logged().Should().Be(1);
    }

    private IRepository<Message> Messages => this.board.Current.GetRepository<Message>();

    private void Refuse(string column, string table)
    {
        using var connection = this.db.Open();
        using var command = connection.CreateCommand();

        command.CommandText =
            $"create trigger refuse before update of {column} on {table} begin select raise(abort, 'refused'); end";
        command.ExecuteNonQuery();
    }

    private int Logged()
    {
        return this.board.Logger.ReceivedCalls().Count(c => c.GetMethodInfo().Name == nameof(ILoggerService.Log));
    }
}
