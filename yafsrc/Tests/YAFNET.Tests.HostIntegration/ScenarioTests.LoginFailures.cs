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
/// The login refuses an unknown user and a wrong password, locks the account after 10 failed attempts (then even
/// the right password is refused) and shows the state of an account that is not approved only with the right
/// password.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Login_Refuses_Wrong_Passwords_And_Locks_The_Account()
    {
        await this.RegisterAsync("Guesser");

        using var browser = this.Host.CreateBrowser();

        var body = await this.LoginBodyAsync(browser, "NoSuchUser", HostApplication.Password);

        HtmlForms.PageMessages(body).Should().Contain("password", "the unknown user is refused");
        (await this.WhoAmIAsync(browser)).Should().BeNull();

        const string Failed = "select AccessFailedCount from yaf_AspNetUsers where UserName = 'Guesser'";

        await this.LoginBodyAsync(browser, "Guesser", "Wrong-Password-1");

        this.Scalar(Failed).Should().Be(1, "the failed attempt is counted");
        this.Scalar("select count(*) from yaf_EventLog where Description like '%Login Failure for User: Guesser%'")
            .Should().BeGreaterThan(0, "the failed attempt is logged");

        for (var attempt = 2; attempt <= 10; attempt++)
        {
            await this.LoginBodyAsync(browser, "Guesser", $"Wrong-Password-{attempt}");
        }

        this.Scalar("select count(*) from yaf_AspNetUsers where UserName = 'Guesser' and LockoutEndDateUtc is not null")
            .Should().Be(1, "the 10th failed attempt locks the account");

        await this.LoginBodyAsync(browser, "Guesser", HostApplication.Password);

        (await this.WhoAmIAsync(browser)).Should().BeNull("the locked account is refused, even with the right password");
    }

    [Test]
    public async Task Login_Shows_The_State_Of_An_Account_That_Is_Not_Approved()
    {
        using var browser = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            "/Account/Register",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = "Waiter",
                ["Input.DisplayName"] = "Waiter",
                ["Input.Email"] = "waiter@example.com",
                ["Input.Password"] = HostApplication.Password,
                ["Input.ConfirmPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        body = await this.LoginBodyAsync(browser, "Waiter", "Wrong-Password");

        body.Should().NotContain("id=\"NotApproved\"", "the state is not shown without the right password");

        body = await this.LoginBodyAsync(browser, "Waiter", HostApplication.Password);

        body.Should().Contain("id=\"NotApproved\"", "the right password shows that the account waits for the approval");
        (await this.WhoAmIAsync(browser)).Should().BeNull();
    }

    [Test]
    public async Task A_Deleted_Member_Gets_The_Message_Of_A_Failed_Login()
    {
        const string Name = "LoginDeleted";

        var userId = await this.RegisterAsync(Name);

        // the state of a deleted account (Profile > Delete Account)
        this.Scalar(
            $"""
             update yaf_AspNetUsers set IsApproved = 0 where UserName = '{Name}';
             update yaf_User set Flags = 32 where UserID = {userId};
             select 1
             """);

        using var browser = this.Host.CreateBrowser();

        var body = await this.LoginBodyAsync(browser, Name, HostApplication.Password);
        var wrong = await this.LoginBodyAsync(browser, Name, "wrong password");

        const string Message = "The user name or password entered is incorrect.";

        wrong.Contains(Message).Should().BeTrue();
        body.Contains(Message).Should().BeTrue("the login failed without a message");
        body.Should().NotContain("id=\"NotApproved\"");
    }

    /// <summary>
    /// Submits the login form and returns the page.
    /// </summary>
    private async Task<string> LoginBodyAsync(HttpClient browser, string name, string password)
    {
        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            "/Account/Login",
            values: new Dictionary<string, string> { ["Input.UserName"] = name, ["Input.Password"] = password });

        OkPage(response, body);

        return body;
    }
}
