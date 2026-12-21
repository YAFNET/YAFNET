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

using System.Threading.Tasks;

using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces.Services;
using YAF.Types.Constants;
using YAF.Types.Objects;

/// <summary>
/// The default members of <see cref="ISearch"/> (a search of an extension that has only the older members).
/// </summary>
[TestFixture]
public class SearchDefaultsTests
{
    [Test]
    [Description("The search page of an extension uses its paged search")]
    public async Task SearchAsync_Uses_Paged_Search_Test()
    {
        var fake = new FakeSearch();

        fake.Results.AddRange([new SearchMessage { MessageId = 1 }, new SearchMessage { MessageId = 2 }]);

        ISearch search = fake;

        var data = await search.SearchAsync(
                       new SearchTopic { ForumId = 4, SearchTerm = "fox", Page = 2, PageSize = 25, SearchType = SearchResultType.Topics });

        fake.LastSearch.Should().Be((4, "fox", 2, 25, true));
        data.PageNumber.Should().Be(2);
        data.PageSize.Should().Be(25);
        data.TotalRecords.Should().Be(2);
        data.SearchResults.Select(r => r.MessageId).Should().Equal(1, 2);
    }

    [Test]
    [Description("The number of similar topics is limited")]
    public void SearchSimilar_Limit_Test()
    {
        var fake = new FakeSearch();

        fake.Results.AddRange([new SearchMessage { MessageId = 1 }, new SearchMessage { MessageId = 2 }, new SearchMessage { MessageId = 3 }]);

        ((ISearch)fake).SearchSimilar(string.Empty, "fox", "Topic", 2).Select(r => r.MessageId).Should().Equal(1, 2);
    }
}
