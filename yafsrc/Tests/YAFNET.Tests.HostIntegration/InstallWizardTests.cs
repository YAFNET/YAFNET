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

using System.Data.SQLite;
using System.Net;
using System.Net.Http.Json;
using System.Text.RegularExpressions;

using Autofac;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Interfaces.Services;

/// <summary>
/// The install wizard of a forum without a database: the steps (the test of the database and of the mail settings,
/// the creation of the database and of the forum), the checks of the forum values, the admin who signs in to the new
/// forum, and the wizard that is closed afterwards.
/// </summary>
[TestFixture]
[NonParallelizable]
public class InstallWizardTests
{
    /// <summary>
    /// The address of the wizard (the forum sends all requests there before the install).
    /// </summary>
    private const string Wizard = "/Install/Install";

    private readonly RecordingMailService mails = new();

    private HostApplication host;

    [OneTimeSetUp]
    public async Task StartHost()
    {
        this.host = await HostApplication.StartAsync(
            HostIdentityMode.Forum,
            configureContainer: builder => builder.RegisterInstance(this.mails).As<IMailService>());
    }

    [OneTimeTearDown]
    public async Task StopHost()
    {
        if (this.host != null)
        {
            await this.host.DisposeAsync();
        }
    }

    [Test]
    public async Task Admin_Installs_The_Forum_With_The_Wizard()
    {
        using var browser = this.host.CreateBrowser();

        var welcome = await PageAsync(await browser.GetAsync(Wizard));

        welcome.Should().Contain("InstallTestSettings", "the wizard starts with the welcome step");

        var token = Regex.Match(welcome, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value;

        token.Should().NotBeEmpty("the form has an antiforgery token");

        async Task<string> StepAsync(string handler, Dictionary<string, string> values = null)
        {
            var form = new Dictionary<string, string>(values ?? []) { ["__RequestVerificationToken"] = token };

            using var response = await browser.PostAsync($"{Wizard}?handler={handler}", new FormUrlEncodedContent(form));

            return await PageAsync(response);
        }

        // the database and the mail settings
        var settings = await StepAsync("InstallTestSettings");

        settings.Should().Contain("TestSmtp", "the mail settings can be tested").And.Contain("InstallInitDatabase");

        var missingAddress = await StepAsync("TestSmtp", new Dictionary<string, string> { ["fromEmail"] = "forum@example.com" });

        missingAddress.Should().Contain("fa-circle-xmark", "both addresses are needed");
        this.mails.Sent.Should().BeEmpty();

        var testMail = await StepAsync(
            "TestSmtp",
            new Dictionary<string, string> { ["fromEmail"] = "forum@example.com", ["toEmail"] = "admin@example.com" });

        testMail.Should().Contain("fa-circle-check", "the test mail is sent");
        this.mails.Sent.Should().ContainSingle(m => m.Subject == "Test Email From Yet Another Forum.NET");

        // the database is created
        (await StepAsync("InstallInitDatabase")).Should().Contain("InstallCreateForum");

        var createForum = await StepAsync("InstallCreateForum");

        createForum.Should().Contain("name=\"forumName\"", "the forum values are asked");

        // the forum values are checked: a missing value, a different confirmation of the password
        var forum = new Dictionary<string, string>
        {
            ["forumName"] = "The installed forum",
            ["forumDescription"] = "Installed by the wizard",
            ["cultures"] = "en-US",
            ["forumEmailAddress"] = "forum@example.com",
            ["forumBaseUrlMask"] = "https://localhost/",
            ["userName"] = "Installer",
            ["adminEmail"] = "installer@example.com",
            ["password1"] = HostApplication.Password,
            ["password2"] = HostApplication.Password
        };

        var missing = await StepAsync("InstallFinished", new Dictionary<string, string>(forum) { ["forumEmailAddress"] = " " });

        missing.Should().Contain("name=\"forumName\"", "the forum is not created without a value")
            .And.Contain("value=\"The installed forum\"", "the entered values stay")
            .And.NotContain(HostApplication.Password, "the passwords are not shown again");

        var different = await StepAsync(
            "InstallFinished",
            new Dictionary<string, string>(forum) { ["password2"] = "Another-Password-1" });

        different.Should().Contain("name=\"forumName\"", "the forum is not created with different passwords");

        this.Count("select count(*) from yaf_Board").Should().Be(0, "no forum is created yet");

        var finished = await StepAsync("InstallFinished", forum);

        finished.Should().Contain("Complete", $"the forum is created: {finished[..Math.Min(500, finished.Length)]}");

        this.Count("select count(*) from yaf_Board where Name = 'The installed forum'").Should().Be(1);
        this.Count("select count(*) from yaf_AspNetUsers where UserName = 'Installer' and EmailConfirmed = 1")
            .Should().Be(1, "the admin is created with the confirmed address of the wizard");

        // the wizard is closed: it goes to the forum, the install page is no longer shown
        using (var complete = await browser.PostAsync(
                   $"{Wizard}?handler=Complete",
                   new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token })))
        {
            complete.StatusCode.Should().Be(HttpStatusCode.Found);
            complete.Headers.Location!.OriginalString.Should().NotContain("Install", "the wizard goes to the forum");
        }

        using (var again = await browser.GetAsync(Wizard))
        {
            again.StatusCode.Should().Be(HttpStatusCode.Found, "the installed forum has no wizard");
            again.Headers.Location!.OriginalString.Should().NotContain("Install");
        }

        // the admin signs in to the new forum
        using var admin = this.host.CreateBrowser();

        // a sign-in that requires a confirmed account (the sign-in manager of identity, like a host application)
        using (var login = await admin.PostAsync(
                   $"/host/login?name=Installer&password={Uri.EscapeDataString(HostApplication.Password)}",
                   null))
        {
            login.StatusCode.Should().Be(HttpStatusCode.OK, "the admin signs in with the password of the wizard");
        }

        var identity = await admin.GetFromJsonAsync<ForumIdentity>("/host/whoami");

        identity!.IsAdmin.Should().BeTrue("the user of the wizard is the admin of the forum");
    }

    private async static Task<string> PageAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, body[..Math.Min(2000, body.Length)]);

        return body;
    }

    private long Count(string sql)
    {
        using var connection = new SQLiteConnection($"Data Source={this.host.DatabaseFile};Version=3;");

        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = sql;

        return (long)command.ExecuteScalar()!;
    }
}
