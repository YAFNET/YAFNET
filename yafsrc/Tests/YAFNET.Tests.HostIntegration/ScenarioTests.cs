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

using System.Net.Http.Json;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The actions the crawler leaves out because they end the session or remove data (accounts, passwords,
/// suspensions, deleting posts and users), each with its own users, sent with the forms of the pages.
/// </summary>
[TestFixture]
[NonParallelizable]
public partial class ScenarioTests : ForumHostTests
{
    private const string NewPassword = "New-Password-5678";

    private List<string> errorsBefore;

    [SetUp]
    public void RememberErrors()
    {
        this.errorsBefore = this.EventLogErrors();
    }

    [TearDown]
    public void NoNewErrors()
    {
        // a failed test keeps its own message (a failure of the tear down would replace it)
        if (TestContext.CurrentContext.Result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Failed)
        {
            return;
        }

        this.EventLogErrors().Except(this.errorsBefore).Should().BeEmpty("the action logs no error");
    }

    [Test]
    public async Task Guest_Registers_An_Account()
    {
        using var guest = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.SubmitAsync(
            guest,
            "/Account/Register",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = "Newcomer",
                ["Input.DisplayName"] = "Newcomer",
                ["Input.Email"] = "newcomer@example.com",
                ["Input.Password"] = HostApplication.Password,
                ["Input.ConfirmPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        this.UserId("Newcomer").Should().BeGreaterThan(0, Shorten(body));
        this.Mails.Sent.SelectMany(m => m.To.Mailboxes).Select(m => m.Address)
            .Should().Contain("newcomer@example.com", "the new user verifies the e-mail address");
    }

    [Test]
    public async Task Member_Signs_In_And_Out_With_The_Forms()
    {
        await this.RegisterAsync("Walker");

        using var browser = this.Host.CreateBrowser();

        await this.LoginAsync(browser, "Walker", HostApplication.Password);

        (await this.WhoAmIAsync(browser)).Should().Be("Walker");

        var (response, body) = await HtmlForms.SubmitAsync(browser, "/", form: "#LogoutForm");

        OkPage(response, body);

        (await this.WhoAmIAsync(browser)).Should().BeNull("the user is signed out");
    }

    [Test]
    public async Task Member_Gets_A_Mail_To_Reset_The_Password()
    {
        await this.RegisterAsync("Forgetful");

        using var guest = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.SubmitAsync(
            guest,
            "/Account/ForgotPassword",
            values: new Dictionary<string, string> { ["Input.UserName"] = "Forgetful" });

        OkPage(response, body);

        this.Mails.Sent.SelectMany(m => m.To.Mailboxes).Select(m => m.Address)
            .Should().Contain("forgetful@example.com");
    }

    [Test]
    public async Task Member_Changes_The_Own_Password()
    {
        await this.RegisterAsync("Changer");

        using var member = await this.SignInAsync("Changer");

        var (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/ChangePassword",
            values: new Dictionary<string, string>
            {
                ["Input.Password"] = HostApplication.Password,
                ["Input.NewPassword"] = NewPassword,
                ["Input.ConfirmNewPassword"] = NewPassword
            });

        OkPage(response, body);

        using var browser = this.Host.CreateBrowser();

        await this.LoginAsync(browser, "Changer", NewPassword);

        (await this.WhoAmIAsync(browser)).Should().Be("Changer", "the new password signs in");
    }

    [Test]
    public async Task Admin_Changes_The_Password_Of_A_User()
    {
        var userId = await this.RegisterAsync("Locked");

        using var admin = await this.OpenEditUserAsync(userId);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditUser/UsersChangePass?userId={userId}",
            "ChangePassword",
            new Dictionary<string, string>
            {
                ["Input.NewPassword"] = NewPassword,
                ["Input.NewPasswordConfirm"] = NewPassword
            });

        OkPage(response, body);

        using var browser = this.Host.CreateBrowser();

        await this.LoginAsync(browser, "Locked", NewPassword);

        (await this.WhoAmIAsync(browser)).Should().Be("Locked", "the new password signs in");
    }

    [Test]
    public async Task Admin_Suspends_A_User_And_Ends_The_Suspension()
    {
        var userId = await this.RegisterAsync("Suspended");

        using var admin = await this.OpenEditUserAsync(userId);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditUser/UsersSuspend?userId={userId}",
            "Suspend",
            new Dictionary<string, string> { ["Input.SuspendCount"] = "2", ["Input.SuspendedReason"] = "Spam" });

        OkPage(response, body);

        this.Value($"select Suspended from yaf_User where UserID = {userId}").Should().NotBeOfType<DBNull>(Shorten(body));

        await this.OpenEditUserAsync(userId, admin);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditUser/UsersSuspend?userId={userId}",
            "RemoveSuspension");

        OkPage(response, body);

        this.Value($"select Suspended from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>(Shorten(body));
    }

    [Test]
    public async Task Admin_Kills_A_Spammer()
    {
        var userId = await this.RegisterAsync("Spammer");

        await this.PostTopicAsync("Spammer", "Cheap pills", "Buy [b]now[/b]");

        using var admin = await this.OpenEditUserAsync(userId);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditUser/UsersKill?userId={userId}",
            "Kill",
            new Dictionary<string, string>
            {
                ["Input.BanIps"] = "true", ["Input.BanEmail"] = "true", ["Input.BanName"] = "true"
            });

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Message where UserID = {userId} and (Flags & 8) = 0")
            .Should().Be(0, "the posts of the spammer are deleted");
        // the masks are regular expressions that match only the name and the address
        this.Scalar("select count(*) from yaf_BannedName where Mask like '%Spammer%'").Should().Be(1);
        this.Scalar("select count(*) from yaf_BannedEmail where Mask like '%spammer@example%'").Should().Be(1);
    }

    [Test]
    public async Task Admin_Deletes_A_User()
    {
        var userId = await this.RegisterAsync("Leaving");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Users",
            "Delete",
            new Dictionary<string, string> { ["id"] = userId.ToString() });

        OkPage(response, body);

        this.UserId("Leaving").Should().Be(0, Shorten(body));
    }

    [Test]
    public async Task Member_Deletes_The_Own_Account()
    {
        var userId = await this.RegisterAsync("Quitter");

        using var member = await this.SignInAsync("Quitter");

        var (response, body) = await HtmlForms.SubmitAsync(
            member,
            "/Profile/DeleteAccount",
            values: new Dictionary<string, string> { ["CurrentPassword"] = HostApplication.Password });

        OkPage(response, body);

        // deleted, or suspended / not approved (the option of the board)
        var row = this.Scalar(
            $"select count(*) from yaf_User where UserID = {userId} and Suspended is null and (Flags & 2) = 2");

        row.Should().Be(0, Shorten(body));
    }

    [Test]
    public async Task Member_Posts_Edits_And_Deletes_A_Topic()
    {
        await this.RegisterAsync("Author");

        var messageId = await this.PostTopicAsync("Author", "A topic of the author", "The [i]first[/i] post");

        using var author = await this.SignInAsync("Author");

        var (response, body) = await HtmlForms.SubmitAsync(
            author,
            $"/EditMessage/{messageId}",
            "PostReply",
            new Dictionary<string, string>
            {
                ["Input.Editor"] = "The edited post", ["Input.ReasonEditor"] = "typo"
            });

        OkPage(response, body);

        this.Value($"select Message from yaf_Message where MessageID = {messageId}").Should().Be("The edited post");

        (response, body) = await HtmlForms.SubmitAsync(
            author,
            $"/DeleteMessage/{messageId}",
            "Delete",
            new Dictionary<string, string> { ["ReasonEditor"] = "not needed" });

        OkPage(response, body);

        this.Scalar($"select Flags & 8 from yaf_Message where MessageID = {messageId}").Should().Be(8, "the post is deleted");

        // the topic without a post is not shown any more (the topic page showed "invalid" and logged an error)
        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWith("/topic/", "the user gets the topics of the forum");
    }

    /// <summary>
    /// The user posts a topic in the first forum and returns the id of its post.
    /// </summary>
    private async Task<int> PostTopicAsync(string user, string subject, string message)
    {
        using var browser = await this.SignInAsync(user);

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            $"/PostTopic/{forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.TopicSubject"] = subject, ["Input.Editor"] = message });

        OkPage(response, body);

        var messageId = (int)this.Scalar(
            $"select max(m.MessageID) from yaf_Message m join yaf_Topic t on t.TopicID = m.TopicID where t.Topic = '{subject}'");

        messageId.Should().BeGreaterThan(0, $"the topic is posted: {Shorten(body)}");

        return messageId;
    }

    /// <summary>
    /// Opens Admin > Edit user (it decides which user the tabs edit) as the admin.
    /// </summary>
    private async Task<HttpClient> OpenEditUserAsync(int userId, HttpClient admin = null)
    {
        admin ??= await this.SignInAsync(HostApplication.AdminName);

        using var response = await admin.GetAsync($"/Admin/EditUser/{userId}");

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return admin;
    }

    /// <summary>
    /// Signs in with the login page of the forum.
    /// </summary>
    private async Task LoginAsync(HttpClient browser, string name, string password)
    {
        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            "/Account/Login",
            values: new Dictionary<string, string> { ["Input.UserName"] = name, ["Input.Password"] = password });

        OkPage(response, body);
    }

    /// <summary>
    /// The name of the signed in user, or null for a guest.
    /// </summary>
    private async Task<string> WhoAmIAsync(HttpClient browser)
    {
        var identity = await browser.GetFromJsonAsync<ForumIdentity>("/host/whoami");

        return identity!.IsGuest ? null : identity.ForumUserName;
    }

    private static void OkPage(HttpResponseMessage response, string body)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK, $"{response.RequestMessage?.RequestUri}: {Shorten(body)}");
    }

    /// <summary>
    /// What a failing test needs of a page: its title, its notifications (toasts) and its validation errors.
    /// </summary>
    private static string Shorten(string body)
    {
        return HtmlForms.PageMessages(body);
    }
}
