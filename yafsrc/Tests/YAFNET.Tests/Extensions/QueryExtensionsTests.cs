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

namespace YAF.Tests.Extensions;

using SlimRow;
using SlimRow.SqlServer;

using YAF.Core.Extensions;
using YAF.Types.Models;

/// <summary>
/// Tests for QueryExtensions
/// </summary>
[TestFixture]
public class QueryExtensionsTests
{
    [Test]
    [Description("Page sets the offset and the rows of the page")]
    public void Page_Test()
    {
        PageSql(3, 20).Should().EndWith("OFFSET 40 ROWS FETCH NEXT 20 ROWS ONLY");
    }

    [Test]
    [Description("A page of 0 or less (from the url) is the first page")]
    public void Page_Not_Positive_Test()
    {
        PageSql(0, 20).Should().Be(PageSql(1, 20));
        PageSql(-5, 20).Should().Be(PageSql(1, 20));
    }

    [Test]
    [Description("A huge page number (from the url) does not overflow to a negative offset")]
    public void Page_Huge_Page_Number_Test()
    {
        PageSql(int.MaxValue, 100).Should().EndWith($"OFFSET {int.MaxValue} ROWS FETCH NEXT 100 ROWS ONLY");
    }

    [Test]
    [Description("The page size must be greater than 0")]
    public void Page_Size_Not_Positive_Test()
    {
        var action = () => PageSql(1, 0);

        action.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Test]
    [Description("SelectCount counts the rows without their order")]
    public void Select_Count_Test()
    {
        new SqlServerDialect().From<Topic>().Where(t => t.ForumID == 5).SelectCount().ToInlineSql()
            .Should().Contain("COUNT(1)").And.EndWith("= 5");
    }

    [Test]
    [Description("AndAlso combines two conditions with their own values")]
    public void And_Also_Test()
    {
        System.Linq.Expressions.Expression<Func<Topic, bool>> condition = t => t.ForumID == 5 || t.ForumID == 6;

        new SqlServerDialect().From<Topic>().Where(condition.AndAlso(x => x.UserID == 7)).ToInlineSql()
            .Should().MatchRegex("\\(.*= 5.* OR .*= 6.*\\) AND .*= 7");
    }

    private static string PageSql(int page, int size)
    {
        return new SqlServerDialect().From<Topic>().OrderBy(t => t.ID).Page(page, size).ToInlineSql();
    }
}
