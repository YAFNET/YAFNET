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

using Microsoft.Extensions.DependencyInjection;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;

/// <summary>
/// The info page shows every message (an unknown one with the default icon), the message of the address, and the
/// suspension of the user with and without the reason.
/// </summary>
public partial class ScenarioTests
{
    [TestCase(1, "hourglass-half")]
    [TestCase(3, "envelope")]
    [TestCase(4, "lock")]
    [TestCase(5, "lock")]
    [TestCase(6, "exclamation-triangle")]
    [TestCase(7, "exclamation-triangle")]
    [TestCase(8, "info-circle")]
    [TestCase(11, "lock")]
    [TestCase(99, "info-circle")]
    public async Task Info_Page_Shows_The_Message(int info, string icon)
    {
        using var browser = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.GetAsync(browser, $"/Info/{info}");

        OkPage(response, body);

        body.Should().Contain("id=\"InfoMessage\"", $"the message {info} is shown: {Shorten(body)}")
            .And.Contain($"fa-{icon}", "the message has its icon");
    }

    [Test]
    public async Task Info_Page_Shows_The_Message_Of_The_Address_As_Text_And_The_Suspension()
    {
        using var guest = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.GetAsync(guest, $"/Info/6/{Uri.EscapeDataString("Fish & chips")}");

        OkPage(response, body);

        body.Should().Contain("Fish & chips", "the message of the address is shown (the middleware refuses html in the address)");

        var userId = await this.RegisterAsync("Suspendee");

        using var member = await this.SignInAsync("Suspendee");

        foreach (var reason in new[] { "Too <many> links", null })
        {
            this.Scalar(
                $"update yaf_User set Suspended = '2099-01-01 10:00:00Z', SuspendedReason = {(reason is null ? "null" : $"'{reason}'")} where UserID = {userId}; select 1");

            // the admin pages clear the cached data of the member (here changed in the database)
            this.Host.App.Services.GetRequiredService<IDataCache>().Remove(string.Format(Constants.Cache.ActiveUserLazyData, userId));

            (response, body) = await HtmlForms.GetAsync(member, "/Info/2");

            OkPage(response, body);

            body.Should().Contain("2099", $"the end of the suspension is shown: {Shorten(body)}");

            if (reason is not null)
            {
                body.Should().Contain("Too &lt;many&gt; links", "the reason is shown as text");
            }
            else
            {
                body.Should().NotContain("Too &lt;many&gt; links", "the suspension without a reason shows no (old) reason");
            }
        }

        this.Scalar($"update yaf_User set Suspended = null, SuspendedReason = null where UserID = {userId}; select 1");
    }
}
