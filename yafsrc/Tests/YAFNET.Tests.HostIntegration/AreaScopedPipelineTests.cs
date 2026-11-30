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

namespace YAF.Tests.HostIntegration;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The forum inside of an application with its own pipeline (<c>UseYafCoreForArea</c>): the forum middlewares
/// only run for the forum requests.
/// </summary>
[TestFixture]
[NonParallelizable]
public class AreaScopedPipelineTests() : HostIntegrationTests(HostIdentityMode.HostWithForumTypes, true)
{
    [Test]
    public async Task Forum_Pages_Get_The_Forum_Middlewares()
    {
        using var browser = this.Host.CreateBrowser();

        using var response = await browser.GetAsync("/");

        await ShouldBeOkAsync(response);

        response.Headers.Contains("X-Frame-Options").Should().BeTrue("the forum adds its security headers");
        response.Headers.GetValues(HostApplication.ForumRequestHeader).Should()
            .Equal(["True"], "the middleware of the host runs for the forum requests, with the session");
    }

    [Test]
    public async Task Host_Pages_Do_Not_Get_The_Forum_Middlewares()
    {
        using var browser = this.Host.CreateBrowser();

        using var request = new HttpRequestMessage(HttpMethod.Get, HostApplication.SitePage);

        request.Headers.AcceptLanguage.ParseAdd("fr");

        using var response = await browser.SendAsync(request);

        var culture = await ShouldBeOkAsync(response);

        response.Headers.Contains("X-Frame-Options").Should().BeFalse("the security headers are only for the forum");
        response.Headers.Contains("Set-Cookie").Should().BeFalse("the forum session is only for the forum");
        response.Headers.Contains(HostApplication.ForumRequestHeader).Should().BeFalse();
        culture.Should().NotBe("fr", "the languages of the forum are only for the forum");
    }

    [Test]
    public async Task Forum_Pages_Get_The_Forum_Languages()
    {
        using var browser = this.Host.CreateBrowser();

        using var request = new HttpRequestMessage(HttpMethod.Get, "/host/culture");

        request.Headers.AcceptLanguage.ParseAdd("fr");

        using var response = await browser.SendAsync(request);

        (await ShouldBeOkAsync(response)).Should().Be("fr");
    }

    [Test]
    public async Task Category_Url_Is_Routed_Again_After_The_Rewrite()
    {
        var categoryId = this.ScalarOfForumDatabase("select CategoryID from yaf_Category order by CategoryID limit 1");

        using var browser = this.Host.CreateBrowser();

        using var response = await browser.GetAsync($"/category/{categoryId}/test");

        (await ShouldBeOkAsync(response)).Should().Contain(HostApplication.ForumName);
    }
}
