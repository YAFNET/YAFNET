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

using System.Threading.Tasks;

using Autofac;

using Microsoft.Extensions.Logging;

using NSubstitute;

using ServiceStack.OrmLite;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Core.Tasks;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;
using YAF.Types.Models;

/// <summary>
/// The <see cref="EventLogCleanUpTask"/> deletes the old entries of the event log with the settings of each board.
/// </summary>
[TestFixture]
public class EventLogCleanUpTaskTests
{
    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            builder => builder.RegisterType<BoardSettingsService>().AsSelf(),
            useDatabase: true);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The task deletes the entries that are older than the days the board keeps them (the setting of the board), a failure would be logged")]
    public async Task Deletes_The_Old_Entries_Test()
    {
        this.AddEvent(DateTime.UtcNow.AddDays(-400));
        this.AddEvent(DateTime.UtcNow.AddDays(-20));
        this.AddEvent(DateTime.UtcNow.AddDays(-1));

        var logger = Substitute.For<ILogger<BaseBackgroundTask>>();
        logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);

        var task = new EventLogCleanUpTask { ServiceLocator = this.board.Resolve<IServiceLocator>(), Logger = logger };
        task.TaskName.Should().Be(nameof(EventLogCleanUpTask));
        task.TaskDescription.Should().NotBeNullOrEmpty();

        // the default setting keeps the entries 365 days
        await task.RunOnceAsync();
        this.Ages().Should().BeEquivalentTo([20, 1]);

        // the board keeps them 10 days
        this.board.Current.GetRepository<Registry>().Save("eventlogmaxdays", 10, TestDatabase.BoardId);
        await task.RunOnceAsync();
        this.Ages().Should().Equal(1);

        logger.ReceivedCalls().Should().BeEmpty("the task did not fail");
    }

    private List<int> Ages()
    {
        return [.. this.board.Current.GetRepository<EventLog>().Get(_ => true).Select(e => (DateTime.UtcNow - e.EventTime).Days)];
    }

    private void AddEvent(DateTime time)
    {
        using var connection = this.board.Database.Open();

        connection.Insert(
            new EventLog
            {
                EventTime = time, Type = (int)EventLogTypes.Error, BoardID = TestDatabase.BoardId, Source = "test", Description = "d"
            });
    }
}
