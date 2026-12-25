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
/// The pages of the default UI of ASP.NET Core Identity (/Identity/Account/...) are not a part of the forum: they know neither the
/// settings of the forum (e.g. no registrations) nor its checks (spam, banned names, captcha).
/// </summary>
[TestFixture]
[NonParallelizable]
public class IdentityPagesTests : ForumHostTests
{
    [TestCase("Register")]
    [TestCase("Login")]
    [TestCase("ForgotPassword")]
    [TestCase("Manage/PersonalData")]
    public async Task Page_Does_Not_Exist(string page)
    {
        using var browser = this.Host.CreateBrowser();

        using var response = await browser.GetAsync($"/Identity/Account/{page}");

        TestContext.Out.WriteLine($"{page}: {(int)response.StatusCode} {response.RequestMessage!.RequestUri}");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task Guest_Can_Not_Register_There()
    {
        using (var admin = await this.SignInAsync(HostApplication.AdminName))
        {
            var (saved, _) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/HostSettings",
                "Save",
                new Dictionary<string, string> { ["Input.DisableRegistrations"] = "true" });

            saved.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        using var browser = this.Host.CreateBrowser();

        var token = System.Text.RegularExpressions.Regex.Match(
            await browser.GetStringAsync("/Privacy"),
            "name=\"__RequestVerificationToken\"[^>]*value=\"(?<token>[^\"]+)\"");

        using var content = new FormUrlEncodedContent(
            new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = WebUtility.HtmlDecode(token.Groups["token"].Value),
                ["Input.Email"] = "backdoor@example.com",
                ["Input.Password"] = "Backdoor1234?",
                ["Input.ConfirmPassword"] = "Backdoor1234?"
            });

        using var response = await browser.PostAsync("/Identity/Account/Register", content);

        TestContext.Out.WriteLine($"{(int)response.StatusCode} {response.RequestMessage!.RequestUri}");

        this.Scalar("select count(*) from yaf_AspNetUsers where Email = 'backdoor@example.com'").Should().Be(0);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
