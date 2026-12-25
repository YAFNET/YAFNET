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

using NSubstitute;

using YAF.Core.Data;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Interfaces.Events;
using YAF.Types.Models;

/// <summary>
/// The repository of a table.
/// </summary>
[TestFixture]
public class BasicRepositoryTests
{
    [Test]
    [Description("The repository of another table has the same database access, event raisers and board id")]
    public void GetRepository_Test()
    {
        var haveBoardId = Substitute.For<IHaveBoardID>();
        haveBoardId.BoardID.Returns(7);

        IRepository<Topic> topics = new BasicRepository<Topic>(
            Substitute.For<IDbAccess>(),
            Substitute.For<IRaiseEvent>(),
            Substitute.For<IRaiseEventAsync>(),
            haveBoardId);

        var messages = topics.GetRepository<Message>();

        messages.DbAccess.Should().BeSameAs(topics.DbAccess);
        messages.DbEvent.Should().BeSameAs(topics.DbEvent);
        messages.DbAsyncEvent.Should().BeSameAs(topics.DbAsyncEvent);
        messages.BoardID.Should().Be(7);
    }
}
