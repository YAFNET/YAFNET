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

namespace YAF.Tests.Controllers;

using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Mvc;

using NSubstitute;

using YAF.Core.Controllers;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;

/// <summary>
/// The buttons of a post need no page data of the session (it can be expired). Without such a post the user comes back
/// to it, the page shows the error.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ExpiredSessionTests
{
    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
                {
                    b.RegisterInstance(Substitute.For<ISessionService>()).As<ISessionService>();
                    b.RegisterInstance(Substitute.For<IAchievementService>()).As<IAchievementService>();
                },
            useDatabase: true);

        this.board.LoginAs(this.board.Database.AddUser("Alice"));
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("Every button of a post redirects to the post")]
    public async Task No_Page_Data_Test()
    {
        await this.AssertRedirectAsync(1, () => this.board.CreateController<PostsController>().MarkAsAnswer(1));
        await this.AssertRedirectAsync(2, () => this.board.CreateController<ReputationController>().AddReputation(2));
        await this.AssertRedirectAsync(3, () => this.board.CreateController<ReputationController>().RemoveReputation(3));
        await this.AssertRedirectAsync(4, () => this.board.CreateController<IgnoredUserController>().AddIgnoredUser(4));
        await this.AssertRedirectAsync(5, () => this.board.CreateController<IgnoredUserController>().RemoveIgnoredUser(5));
        await this.AssertRedirectAsync(6, () => Task.FromResult(this.board.CreateController<FriendsController>().AddFriend(6)));
        await this.AssertRedirectAsync(7, () => Task.FromResult(this.board.CreateController<FriendsController>().RemoveFriend(7)));
    }

    private async Task AssertRedirectAsync(int message, Func<Task<IActionResult>> action)
    {
        await action();

        this.board.LinkBuilder.Received(1).Redirect(
            ForumPages.Post,
            Arg.Is<object>(o => (int)o.GetType().GetProperty("m")!.GetValue(o) == message));
    }
}
