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

using System.Web.UI.WebControls;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;
using YAF.Web.Extensions;

/// <summary>
/// Expected cases (a wrong value, a missing entry) are checked and not caught as an error.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ChecksInsteadOfCatchTests
{
    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("Without a start group a new group gets the access mask without rights in every forum of the board")]
    public void Start_Group_Access_Without_Start_Group_Test()
    {
        var first = this.board.Database.AddForum("First");
        var second = this.board.Database.AddForum("Second");

        this.AddMask(TestDatabase.BoardId, "Admin Access", 1023);
        this.AddMask(TestDatabase.BoardId + 1, "No Access of another board", 0);

        // the board has no mask without rights: no access
        var group = this.Repository<Group>().Insert(new Group { BoardID = TestDatabase.BoardId, Name = "New" });
        this.Repository<ForumAccess>().AddStartGroupAccess(TestDatabase.BoardId, group);
        this.Repository<ForumAccess>().Get(a => a.GroupID == group).Should().BeEmpty();

        var noAccess = this.AddMask(TestDatabase.BoardId, "No Access", 0);

        this.Repository<ForumAccess>().AddStartGroupAccess(TestDatabase.BoardId, group);

        this.Repository<ForumAccess>().Get(a => a.GroupID == group).Select(a => (a.ForumID, a.AccessMaskID))
            .Should().BeEquivalentTo([(first, noAccess), (second, noAccess)]);

        // the page of the group shows the forums
        this.Repository<ForumAccess>().ListByGroups(group).Select(f => f.ForumID).Should().BeEquivalentTo([first, second]);
    }

    [Test]
    [Description("The page size of the user is selected, the first one if it is not in the list")]
    [TestCase(20, "20")]
    [TestCase(15, "5")]
    [TestCase(0, "5")]
    public void Select_Page_Size_Test(int pageSize, string expected)
    {
        var list = new DropDownList();
        list.Items.AddRange([.. new[] { "5", "10", "20", "25", "50" }.Select(x => new ListItem(x, x))]);

        list.SelectPageSize(pageSize);

        list.SelectedValue.Should().Be(expected);
    }

    [Test]
    [Description("A date field with the persian calendar")]
    public void Persian_Date_Field_Test()
    {
        DateTimeHelper.TryReadPersianDateField("1403/01/01", out var date).Should().BeTrue();
        date.Date.Should().Be(new DateTime(2024, 3, 20));

        DateTimeHelper.TryReadPersianDateField("no date", out date).Should().BeFalse();
        date.Should().Be(default);

        DateTimeHelper.TryReadPersianDateField(null, out _).Should().BeFalse();
    }

    [Test]
    [Description("An unknown time zone is the one of the server")]
    [TestCase(null)]
    [TestCase("")]
    [TestCase("-60")]
    [TestCase("Middle Earth")]
    public void Unknown_Time_Zone_Test(string timeZone)
    {
        DateTimeHelper.GetTimeZoneOffset(timeZone).Should().Be(DateTimeHelper.GetTimeZoneOffset(TimeZoneInfo.Local));
    }

    private int AddMask(int boardId, string name, int flags)
    {
        return this.Repository<AccessMask>().Insert(new AccessMask { BoardID = boardId, Name = name, Flags = flags });
    }

    private IRepository<T> Repository<T>()
        where T : class, IEntity, new()
    {
        return this.board.Current.GetRepository<T>();
    }
}
