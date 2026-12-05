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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The two-factor code of the login (Account/Authorize): a wrong code is counted, the tenth wrong code locks the user
/// out, a locked out user is not asked for the code, without a login the page goes to the login.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Wrong_Two_Factor_Codes_Lock_The_User_Out()
    {
        await this.RegisterAsync("CodeGuesser");

        // an authenticator key that the user doesn't know
        this.Scalar("update yaf_AspNetUsers set TwoFactorEnabled = 1, MobilePIN = 'A-key-of-the-code-guesser' where UserName = 'CodeGuesser'; select 1");

        const string Failed = "select AccessFailedCount from yaf_AspNetUsers where UserName = 'CodeGuesser'";

        async Task<(HttpClient Browser, string Authorize)> LoginAsync()
        {
            var browser = this.Host.CreateBrowser();

            var (login, loginBody) = await HtmlForms.SubmitAsync(
                browser,
                "/Account/Login",
                values: new Dictionary<string, string> { ["Input.UserName"] = "CodeGuesser", ["Input.Password"] = HostApplication.Password });

            OkPage(login, loginBody);

            login.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/Account/Authorize", Shorten(loginBody));

            return (browser, login.RequestMessage.RequestUri.PathAndQuery);
        }

        try
        {
            var (browser, authorize) = await LoginAsync();

            using (browser)
            {
                var (response, body) = await HtmlForms.SubmitAsync(
                    browser,
                    authorize,
                    values: new Dictionary<string, string> { ["ValidationCode"] = "000000" });

                OkPage(response, body);
                body.Should().Contain("You have entered the wrong 2FA Code!");
                this.Scalar(Failed).Should().Be(1, "the wrong code is counted");

                // the tenth wrong code
                this.Scalar("update yaf_AspNetUsers set AccessFailedCount = 9 where UserName = 'CodeGuesser'; select 1");

                (response, body) = await HtmlForms.SubmitAsync(
                    browser,
                    authorize,
                    values: new Dictionary<string, string> { ["ValidationCode"] = "000000" });

                OkPage(response, body);
                response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/Account/Login");
                body.Should().Contain("You have been locked out because of too many failed login attempts.");
                this.Scalar("select count(*) from yaf_AspNetUsers where UserName = 'CodeGuesser' and LockoutEndDateUtc is not null")
                    .Should().Be(1);

                // the login is gone: the page goes to the login
                (response, _) = await HtmlForms.GetAsync(browser, authorize);

                response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf("/Account/Login");
            }

            // locked out after the code was asked for: the code is not checked
            this.Scalar("update yaf_AspNetUsers set AccessFailedCount = 0, LockoutEndDateUtc = null where UserName = 'CodeGuesser'; select 1");

            (browser, authorize) = await LoginAsync();

            using (browser)
            {
                var (page, pageBody) = await HtmlForms.GetAsync(browser, authorize);

                OkPage(page, pageBody);

                this.Scalar("update yaf_AspNetUsers set LockoutEndDateUtc = '2099-01-01 00:00:00' where UserName = 'CodeGuesser'; select 1");

                var (response, body) = await HtmlForms.SubmitAsync(
                    browser,
                    authorize,
                    values: new Dictionary<string, string> { ["ValidationCode"] = "000000" });

                OkPage(response, body);
                body.Should().Contain("You have been locked out because of too many failed login attempts.");
                this.Scalar(Failed).Should().Be(0, "the code of a locked out user is not checked");
            }
        }
        finally
        {
            this.Scalar("update yaf_AspNetUsers set AccessFailedCount = 0, LockoutEndDateUtc = null where UserName = 'CodeGuesser'; select 1");
        }
    }
}
