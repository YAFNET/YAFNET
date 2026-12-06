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

using System;
using System.Threading.Tasks;

using ServiceStack.OrmLite;

using YAF.Core.Extensions;
using YAF.Core.Migrations;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The auto-lock of the topics of a forum: after days without a new post and solved topics.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TopicAutoLockTests
{
    private TestBoardContext board;

    private int user;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);

        this.user = this.board.Database.AddUser("Author");
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    private IRepository<Topic> Topics => this.board.Current.GetRepository<Topic>();

    private int AddTopic(int forumId, int daysAgo, Action<Topic> configure = null)
    {
        var date = DateTime.UtcNow.AddDays(-daysAgo);

        return this.board.Database.AddTopic(
            forumId,
            this.user,
            $"Topic {daysAgo}",
            t =>
            {
                t.Posted = date;
                t.LastPosted = date;
                configure?.Invoke(t);
            });
    }

    private bool IsLocked(int topicId) => this.Topics.GetById(topicId).TopicFlags.IsLocked;

    [Test]
    [Description("Topics without a new post for the days of the forum are locked, sticky topics, newer topics and other forums not")]
    public async Task Lock_Inactive_Topics_Test()
    {
        var forum = this.board.Database.AddForum(configure: f => f.AutoLockDays = 30);
        var other = this.board.Database.AddForum();

        var old = this.AddTopic(forum, 40, t => t.Flags = 2048);
        var recent = this.AddTopic(forum, 10);
        var sticky = this.AddTopic(forum, 40, t => t.Priority = 1);
        var otherForum = this.AddTopic(other, 400);

        (await this.Topics.AutoLockAsync(DateTime.UtcNow)).Should().Be(1);

        this.IsLocked(old).Should().BeTrue();
        (await this.Topics.GetByIdAsync(old)).Flags.Should().Be(2048 | 1, "the other flags stay");
        this.IsLocked(recent).Should().BeFalse();
        this.IsLocked(sticky).Should().BeFalse();
        this.IsLocked(otherForum).Should().BeFalse();

        (await this.Topics.AutoLockAsync(DateTime.UtcNow)).Should().Be(0, "a locked topic is not locked again");
    }

    [Test]
    [Description("Solved topics are locked the days of the forum after their last post, deleted and moved topics are skipped")]
    public async Task Lock_Solved_Topics_Test()
    {
        var forum = this.board.Database.AddForum(configure: f => f.AutoLockSolvedDays = 7);

        var solved = this.AddTopic(forum, 8, t => t.AnswerMessageId = 1);
        var solvedRecent = this.AddTopic(forum, 3, t => t.AnswerMessageId = 1);
        var open = this.AddTopic(forum, 100);
        var deleted = this.AddTopic(forum, 100, t => { t.AnswerMessageId = 1; t.Flags = 8; });
        var moved = this.AddTopic(forum, 100, t => { t.AnswerMessageId = 1; t.TopicMovedID = open; });

        (await this.Topics.AutoLockAsync(DateTime.UtcNow)).Should().Be(1);

        this.IsLocked(solved).Should().BeTrue();
        this.IsLocked(solvedRecent).Should().BeFalse();
        this.IsLocked(open).Should().BeFalse("only solved topics");
        this.IsLocked(deleted).Should().BeFalse();
        this.IsLocked(moved).Should().BeFalse();
    }

    [Test]
    [Description("A topic that matches both settings is locked once")]
    public async Task Both_Settings_Test()
    {
        var forum = this.board.Database.AddForum(configure: f => { f.AutoLockDays = 5; f.AutoLockSolvedDays = 5; });

        var topic = this.AddTopic(forum, 10, t => t.AnswerMessageId = 1);

        (await this.Topics.AutoLockAsync(DateTime.UtcNow)).Should().Be(1);

        this.IsLocked(topic).Should().BeTrue();
    }

    [Test]
    [Description("The upgrade (migration 1008) adds the auto-lock columns of the forums")]
    public void Migration_Test()
    {
        using var db = this.board.Database.Open();

        db.DropColumn<Forum>(x => x.AutoLockDays);
        db.DropColumn<Forum>(x => x.AutoLockSolvedDays);

        new Migration1008 { Db = db }.Up();

        db.ColumnExists<Forum>(x => x.AutoLockDays).Should().BeTrue();
        db.ColumnExists<Forum>(x => x.AutoLockSolvedDays).Should().BeTrue();
    }
}
