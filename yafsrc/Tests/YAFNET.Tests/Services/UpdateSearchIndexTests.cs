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

namespace YAF.Tests.Services;

using Autofac;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using YAF.Core.Events;
using YAF.Tests.TestInfrastructure;
using YAF.Types.EventProxies;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;
using YAF.Types.Objects;

/// <summary>
/// The handler that keeps the search index up to date.
/// </summary>
[TestFixture]
[NonParallelizable]
public class UpdateSearchIndexTests
{
    [Test]
    [Description("An error of the search index is logged, the post is saved anyway")]
    public void Error_Is_Not_Thrown_Test()
    {
        var search = Substitute.For<ISearch>();

        search.When(s => s.UpdateSearchIndexItem(Arg.Any<SearchMessage>(), Arg.Any<bool>()))
            .Throw(new InvalidOperationException("The index is locked"));

        using var board = new TestBoardContext(b => b.RegisterInstance(search).As<ISearch>());

        var handler = new UpdateSearchIndex(board.Resolve<IServiceLocator>());

        handler.Invoking(h => h.Handle(new MessageSavedEvent(new SearchMessage { MessageId = 1 }, false)))
            .Should().NotThrow();

        search.Received(1).UpdateSearchIndexItem(Arg.Any<SearchMessage>(), true);
        search.DidNotReceive().AddSearchIndexItem(Arg.Any<SearchMessage>());
    }
}
