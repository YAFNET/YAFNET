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

using System.Web;
using System.Web.SessionState;

using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;

/// <summary>
/// The messages that are shown on the next page of a user.
/// </summary>
[TestFixture]
[NonParallelizable]
public class LoadMessageTests
{
    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext();
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A message is shown on the next page of its user, not to another user who opens a page first (the messages of all users were in one list)")]
    public void Message_Is_Only_Shown_To_Its_User_Test()
    {
        var alice = CreateSession("alice");

        this.SetSession(alice);
        new LoadMessage().AddSession("Your password was changed", MessageTypes.success);

        this.SetSession(CreateSession("bob"));
        new LoadMessage().LoadStringList.Should().BeEmpty("it is the message of another user");

        this.SetSession(alice);

        var nextPage = new LoadMessage();

        nextPage.GetMessage().Message.Should().Be("Your password was changed");
        nextPage.GetMessage().MessageType.Should().Be(MessageTypes.success);

        new LoadMessage().LoadStringList.Should().BeEmpty("it is only shown once");
    }

    [Test]
    [Description("All messages for the next page are kept, a message of the current page is not shown on the next one")]
    public void Messages_Test()
    {
        var page = new LoadMessage();

        page.AddSession("first", MessageTypes.danger);
        page.AddSession("second", MessageTypes.success);
        page.Add("only this page", MessageTypes.info);

        page.LoadStringList.Select(m => m.Message).Should().Equal("only this page");
        new LoadMessage().LoadStringList.Select(m => m.Message).Should().Equal("first", "second");
    }

    [Test]
    [Description("Without a session (e.g. an api controller) there is no message for the next page, and no error")]
    public void No_Session_Test()
    {
        SessionStateUtility.RemoveHttpSessionStateFromContext(this.board.HttpContext);

        var page = new LoadMessage();

        page.Invoking(p => p.AddSession("text", MessageTypes.info)).Should().NotThrow();
        new LoadMessage().LoadStringList.Should().BeEmpty();
    }

    private static HttpSessionStateContainer CreateSession(string id)
    {
        return new HttpSessionStateContainer(
            id,
            new SessionStateItemCollection(),
            new HttpStaticObjectsCollection(),
            20,
            true,
            HttpCookieMode.UseCookies,
            SessionStateMode.InProc,
            false);
    }

    private void SetSession(HttpSessionStateContainer session)
    {
        SessionStateUtility.RemoveHttpSessionStateFromContext(this.board.HttpContext);
        SessionStateUtility.AddHttpSessionStateToContext(this.board.HttpContext, session);
    }
}
