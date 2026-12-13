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
namespace YAF.Tests.Services;

using NSubstitute;

using YAF.Core.Extensions;
using YAF.Core.Tasks;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;

/// <summary>
/// Starting a task by its type: the name of the task is the name of the type, the task gets the data.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TaskModuleManagerExtensionsTests
{
    [Test]
    public void Start_Uses_The_Type_Name_And_Sets_The_Data()
    {
        // a task belongs to the board of the current context
        using var board = new TestBoardContext();

        var manager = Substitute.For<ITaskModuleManager>();
        Func<IBackgroundTask> started = null;

        manager.StartTask(Arg.Any<string>(), Arg.Do<Func<IBackgroundTask>>(f => started = f)).Returns(true);

        manager.Start<PruneTopicTask>(42).Should().BeTrue();

        manager.Received(1).StartTask(typeof(PruneTopicTask).ToString(), Arg.Any<Func<IBackgroundTask>>());
        started().Should().BeOfType<PruneTopicTask>().Which.Data.Should().Be(42);
    }

    [Test]
    public void Start_Needs_A_Manager_And_A_Task()
    {
        ITaskModuleManager manager = null;

        FluentActions.Invoking(() => manager.Start<PruneTopicTask>(1)).Should().Throw<ArgumentNullException>();
        FluentActions.Invoking(() => Substitute.For<ITaskModuleManager>().Start<PruneTopicTask>(null))
            .Should().Throw<ArgumentNullException>();
    }
}
