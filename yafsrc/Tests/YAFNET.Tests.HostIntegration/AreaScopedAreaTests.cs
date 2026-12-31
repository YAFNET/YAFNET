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

namespace YAF.Tests.HostIntegration;

using YAF.Tests.HostIntegration.TestInfrastructure;
/// <summary>
/// The forum in an area (/Forums/...) of an application with its own pipeline (<c>UseYafCoreForArea</c>), which also
/// uses the output cache, e.g. a CMS.
/// </summary>
[TestFixture]
[NonParallelizable]
public class AreaScopedAreaTests : ForumHostTests
{
    protected override string Area => "Forums";

    protected override bool AreaScoped => true;

    [Test]
    public async Task Category_Url_Is_Routed_Again_After_The_Rewrite()
    {
        var categoryId = this.Scalar("select CategoryID from yaf_Category order by CategoryID limit 1");

        using var browser = this.Host.CreateBrowser();

        using var response = await browser.GetAsync($"/Forums/category/{categoryId}/test");

        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().Contain(HostApplication.ForumName);
    }

    [Test]
    public async Task Unknown_Forum_Page_Shows_The_Error_Page_Of_The_Forum()
    {
        using var browser = this.Host.CreateBrowser();

        using var response = await browser.GetAsync("/Forums/NoSuchPage");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        HtmlForms.PageMessages(await response.Content.ReadAsStringAsync()).Should().Contain("404");
    }

    [Test]
    public async Task Unknown_Page_Of_The_Host_Does_Not_Show_The_Error_Page_Of_The_Forum()
    {
        using var browser = this.Host.CreateBrowser();

        using var response = await browser.GetAsync("/NoSuchPage");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await response.Content.ReadAsStringAsync()).Should().BeEmpty();
    }

    [Test]
    public async Task Cached_Responses_Of_The_Forum_Work_With_The_Output_Cache_Of_The_Host()
    {
        var userId = this.UserId(HostApplication.AdminName);

        using var browser = this.Host.CreateBrowser();

        // the second one is from the cache
        foreach (var fromCache in new[] { false, true })
        {
            using var response = await browser.GetAsync($"/api/Avatar/GetTextAvatar?userId={userId}");

            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);
            body.Should().NotBeEmpty();
            response.Headers.Contains("Age").Should().Be(fromCache);
        }
    }
}
