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
namespace YAF.Tests.HostIntegration;

/// <summary>
/// The error page shows the status codes without a page of their own: a page that does not exist (404) and the
/// requests the rate limiter refuses (429).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Missing_Page_Shows_The_Error_Page()
    {
        using var guest = this.Host.CreateBrowser();

        using var response = await guest.GetAsync("/this-page-does-not-exist");

        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        body.Should().Contain("<title>404 - Page not found</title>")
            .And.Contain("Oops! The page you&#x27;re looking for doesn&#x27;t exist.")
            .And.Contain("Back to the forum")
            .And.NotContain("Try again", "a missing page is not tried again")
            .And.NotContain("Show Full Error");
    }

    [Test]
    public async Task Too_Many_Requests_Show_The_Error_Page()
    {
        // the limit counts the requests of an address (1000 a minute in the tests), this address is only used here
        using var guest = this.Host.CreateBrowser(IPAddress.Parse("203.0.113.77"));

        HttpResponseMessage refused = null;

        // requests at the same time until the limiter refuses one: the first two over the limit wait in its queue
        // until the next minute, they are cancelled
        for (var batch = 0; batch < 60 && refused is null; batch++)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));

            var requests = Enumerable.Range(0, 25).Select(async _ =>
                {
                    try
                    {
                        return await guest.GetAsync("/api/LoginBox/ShowModal", timeout.Token);
                    }
                    catch (OperationCanceledException)
                    {
                        return null;
                    }
                });

            var responses = await Task.WhenAll(requests);

            refused = responses.FirstOrDefault(r => r?.StatusCode == HttpStatusCode.TooManyRequests);

            foreach (var response in responses.Where(r => r != null && r != refused))
            {
                response.Dispose();
            }
        }

        refused.Should().NotBeNull("the limiter refuses the requests over the limit");

        using (refused)
        {
            var body = await refused.Content.ReadAsStringAsync();

            // before, the error page had the same limit, it was refused too and the answer was empty
            body.Should().Contain("<title>429 - Too many requests</title>")
                .And.Contain("You sent too many requests in a short time. Please wait a minute and try again.")
                .And.Contain("href=\"/api/LoginBox/ShowModal\"", "the request can be tried again");

            refused.Headers.RetryAfter.Should().NotBeNull("the browser is told when to try again");
            refused.Headers.RetryAfter!.Delta.Should().BeGreaterThan(TimeSpan.Zero).And.BeLessThanOrEqualTo(TimeSpan.FromSeconds(60));
        }
    }
}
