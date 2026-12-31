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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

namespace YAF.Tests.HostIntegration;

/// <summary>
/// Admin > Restart Application, on a forum of its own: the application stops after the page was sent.
/// </summary>
[TestFixture]
[NonParallelizable]
public class RestartAppTests : ForumHostTests
{
    private const string RestartPage = "/Admin/RestartApp";

    [Test]
    [Description("The restart sends the page that waits for the application, then the application stops")]
    public async Task Host_Admin_Restarts_The_Application()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.GetAsync(admin, RestartPage);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain("restart-card").And.NotContain("RestartPending");

        var token = Regex.Match(body, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value;

        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        await using var registration = this.Host.App.Lifetime.ApplicationStopping.Register(stopped.SetResult);

        using var restart = await admin.PostAsync(RestartPage, new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }));

        restart.StatusCode.Should().Be(HttpStatusCode.OK);
        (await restart.Content.ReadAsStringAsync()).Should().Contain("RestartPending").And.Contain("/Admin/Admin");

        await stopped.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }
}