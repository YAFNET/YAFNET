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

using System.IO;
using System.Text.RegularExpressions;

using Autofac;

using Microsoft.Extensions.DependencyInjection;

using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The start of the forum (the middleware InitializeDb): the forum installs itself with the values of the
/// configuration section BoardConfiguration:Install on the first request (also when two requests come at once),
/// invalid values show the install wizard; a database the forum can't open shows the error page with the reason
/// (also without the database). Each test has its own host and database.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ConfigurationInstallTests
{
    private const string Wizard = "/Install/Install";

    private readonly RecordingMailService mails = new();

    private HostApplication host;

    [TearDown]
    public async Task StopHost()
    {
        if (this.host != null)
        {
            // the install wizard marks the install in the cache of the process, the hosts of the other tests would
            // be sent to the wizard
            this.host.App.Services.GetRequiredService<IDataCache>().Remove("Install");

            await this.host.DisposeAsync();
            this.host = null;
        }
    }

    [Test]
    public async Task Forum_Is_Installed_With_The_Values_Of_The_Configuration()
    {
        await this.StartAsync(Install("ConfiguredAdmin", HostApplication.Password));

        // two requests at once: one installs the forum, the other waits and does not install it again
        using var first = this.host.CreateBrowser();
        using var second = this.host.CreateBrowser();

        var responses = await Task.WhenAll(first.GetAsync("/"), second.GetAsync("/"));

        foreach (var response in responses)
        {
            response.StatusCode.Should().NotBe(HttpStatusCode.InternalServerError);
            response.Headers.Location?.ToString().Should().NotContain(Wizard);
            response.Dispose();
        }

        this.host.QueryValue("select count(*) from yaf_Board").Should().Be(1L);
        this.host.QueryValue("select Name from yaf_Board").Should().Be("Configured Forum");
        this.host.QueryValue("select Description from yaf_Board").Should().Be("Installed from the configuration");
        this.host.QueryValue("select count(*) from yaf_User where Name = 'ConfiguredAdmin' and (Flags & 1) = 1")
            .Should().Be(1L, "the admin of the configuration is the host admin");

        // the admin signs in with the password of the configuration
        using var admin = this.host.CreateBrowser();

        var (login, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Account/Login",
            values: new Dictionary<string, string>
            {
                ["Input.UserName"] = "ConfiguredAdmin",
                ["Input.Password"] = HostApplication.Password
            });

        login.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().Contain("ConfiguredAdmin", "the admin is signed in");

    }

    [Test]
    public async Task The_Background_Tasks_Start_Without_A_Visitor_And_Stop_With_The_Application()
    {
        await this.StartAsync(Install("ConfiguredAdmin", HostApplication.Password));

        var tasks = this.host.App.Services.GetRequiredService<ITaskModuleManager>();

        tasks.TaskCount.Should().Be(0, "the forum is not installed");

        // installs the forum and redirects: no page of the forum is shown
        using (var browser = this.host.CreateBrowser())
        {
            using var response = await browser.GetAsync("/");
        }

        // the service checks every 10 seconds if the forum is ready
        for (var i = 0; i < 300 && !tasks.IsTaskRunning("MailSendTask"); i++)
        {
            await Task.Delay(100);
        }

        tasks.IsTaskRunning("MailSendTask").Should().BeTrue();
        tasks.IsTaskRunning("DigestSendTask").Should().BeTrue();

        await this.host.App.StopAsync();

        tasks.TaskCount.Should().Be(0);
    }

    [Test]
    public async Task Invalid_Install_Configuration_Shows_The_Wizard()
    {
        // the admin name is set, the password is missing
        await this.StartAsync(Install("ConfiguredAdmin", null));

        using var browser = this.host.CreateBrowser();

        using var response = await browser.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().EndWith(Wizard);

        this.host.Query(
                connection =>
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = HostDatabase.Kind == HostDatabaseKind.Sqlite
                                              ? "select count(*) from sqlite_master where name = 'yaf_Board'"
                                              : $"select count(*) from information_schema.tables where table_name = 'yaf_Board' and '{this.host.Database.Name}' in (table_schema, table_catalog)";
                    return Convert.ToInt64(command.ExecuteScalar());
                })
            .Should().Be(0, "nothing is installed");
    }

    [Test]
    public async Task A_Database_That_Cannot_Be_Opened_Shows_The_Error_Page()
    {
        HostDatabase.RequiresSqlite("the message of the driver for a missing folder");

        var missing = Path.Combine(Path.GetTempPath(), $"yaf-missing-{Guid.NewGuid():N}", "folder", "yafnet.db");

        await this.StartAsync(
            new Dictionary<string, string>
            {
                ["ConnectionStrings:DefaultConnection"] = SqliteHostProvider.ExistingFileConnectionString(missing)
            });

        using var browser = this.host.CreateBrowser();

        using var response = await browser.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().EndWith("/Error");

        using var error = await browser.GetAsync(response.Headers.Location);
        var body = await error.Content.ReadAsStringAsync();

        error.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().Contain("unable to open database file", "the reason of the startup error is shown")
            .And.Contain("<html lang=\"en\">");
        Directory.Exists(Path.GetDirectoryName(missing)).Should().BeFalse("no database is created");
    }

    /// <summary>
    /// The error page in the area: there is no /Error.
    /// </summary>
    [Test]
    public async Task A_Database_That_Cannot_Be_Opened_Shows_The_Error_Page_Of_The_Area()
    {
        HostDatabase.RequiresSqlite("a missing folder");

        var missing = Path.Combine(Path.GetTempPath(), $"yaf-missing-{Guid.NewGuid():N}", "folder", "yafnet.db");

        await this.StartAsync(
            new Dictionary<string, string>
            {
                ["ConnectionStrings:DefaultConnection"] = SqliteHostProvider.ExistingFileConnectionString(missing)
            },
            "Forums");

        using var browser = this.host.CreateBrowser();

        using var response = await browser.GetAsync("/Forums");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Be("/Forums/Error");

        using var error = await browser.GetAsync(response.Headers.Location);

        error.StatusCode.Should().Be(HttpStatusCode.OK);
        (await error.Content.ReadAsStringAsync()).Should().Contain("unable to open database file");
    }

    /// <summary>
    /// A connection string that is none.
    /// </summary>
    [Test]
    public async Task A_Wrong_Connection_String_Shows_The_Error_Page()
    {
        HostDatabase.RequiresSqlite("the messages of the driver");

        await this.StartAsync(new Dictionary<string, string> { ["ConnectionStrings:DefaultConnection"] = "yafnet.db" });

        using var browser = this.host.CreateBrowser();

        using var response = await browser.GetAsync("/");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);

        using var error = await browser.GetAsync(response.Headers.Location);

        var body = await error.Content.ReadAsStringAsync();

        error.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().Contain("Format of the initialization string", "the reason is shown");
    }

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase(null, "Forums")]
    public async Task Without_A_Connection_String_The_Wizard_Is_Shown(string connectionString, string area)
    {
        await this.StartAsync(
            new Dictionary<string, string> { ["ConnectionStrings:DefaultConnection"] = connectionString },
            area);

        using var browser = this.host.CreateBrowser();

        var wizard = await this.ShouldShowWizardAsync(browser, area);

        // the next step shows what is missing
        (await WizardStepAsync(browser, area, wizard, "InstallTestSettings"))
            .Should().Contain("fa-circle-xmark").And.Contain("DefaultConnection");
    }

    /// <summary>
    /// The install stopped after the database was created (the browser was closed or the application restarted):
    /// there are tables, but no board. The next visitor continues with the wizard.
    /// </summary>
    [TestCase(null)]
    [TestCase("Forums")]
    public async Task An_Install_That_Stopped_Is_Continued(string area)
    {
        await this.StartAsync(new Dictionary<string, string>(), area);

        using var browser = this.host.CreateBrowser();

        var wizard = await this.ShouldShowWizardAsync(browser, area);

        (await WizardStepAsync(browser, area, wizard, "InstallCreateForum"))
            .Should().Contain("name=\"forumName\"", "the database is created, the forum values are asked");

        this.host.QueryValue("select count(*) from yaf_Board").Should().Be(0L);

        // the wizard is open: the visitors are sent to it
        await this.ShouldShowWizardAsync(browser, area);

        // the application was restarted
        this.host.App.Services.GetRequiredService<IDataCache>().Remove("Install");

        wizard = await this.ShouldShowWizardAsync(browser, area);

        await WizardStepAsync(browser, area, wizard, "InstallCreateForum");

        var finished = await WizardStepAsync(
            browser,
            area,
            wizard,
            "InstallFinished",
            new Dictionary<string, string>
            {
                ["forumName"] = "Continued Forum",
                ["forumDescription"] = "Continued",
                ["cultures"] = "en-US",
                ["forumEmailAddress"] = "forum@example.com",
                ["forumBaseUrlMask"] = "https://localhost/",
                ["userName"] = "Installer",
                ["adminEmail"] = "installer@example.com",
                ["password1"] = HostApplication.Password,
                ["password2"] = HostApplication.Password
            });

        finished.Should().Contain("Complete");

        // the last button opens the new forum
        using var complete = await PostWizardAsync(browser, area, wizard, "Complete");

        complete.StatusCode.Should().Be(HttpStatusCode.Redirect);

        using var forum = await browser.GetAsync(complete.Headers.Location);

        forum.StatusCode.Should().Be(HttpStatusCode.OK, complete.Headers.Location!.ToString());
        (await forum.Content.ReadAsStringAsync()).Should().Contain("Continued Forum");
    }

    [Test]
    public async Task Http_Is_Redirected_To_Https()
    {
        await this.StartAsync(
            new Dictionary<string, string>
            {
                ["BoardConfiguration:UseHttpsRedirection"] = "true",
                ["https_port"] = "443"
            });

        using var browser = this.host.CreateBrowser();

        using var response = await browser.GetAsync("http://localhost/Members?x=1");

        response.StatusCode.Should().Be(HttpStatusCode.TemporaryRedirect);
        response.Headers.Location.Should().Be("https://localhost/Members?x=1");
    }

    private async Task<string> ShouldShowWizardAsync(HttpClient browser, string area)
    {
        using var response = await browser.GetAsync($"{Prefix(area)}/");

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.ToString().Should().Be($"{Prefix(area)}{Wizard}");

        using var wizard = await browser.GetAsync(response.Headers.Location);

        var body = await wizard.Content.ReadAsStringAsync();

        wizard.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().Contain("InstallTestSettings", "the wizard starts with the welcome step");

        return body;
    }

    private static async Task<string> WizardStepAsync(
        HttpClient browser,
        string area,
        string wizard,
        string handler,
        Dictionary<string, string> values = null)
    {
        using var response = await PostWizardAsync(browser, area, wizard, handler, values);

        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);

        return body;
    }

    private static Task<HttpResponseMessage> PostWizardAsync(
        HttpClient browser,
        string area,
        string wizard,
        string handler,
        Dictionary<string, string> values = null)
    {
        var token = Regex.Match(wizard, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value;

        return browser.PostAsync(
            $"{Prefix(area)}{Wizard}?handler={handler}",
            new FormUrlEncodedContent(new Dictionary<string, string>(values ?? []) { ["__RequestVerificationToken"] = token }));
    }

    private static string Prefix(string area) => area is null ? string.Empty : $"/{area}";

    private async Task StartAsync(IDictionary<string, string> configuration, string area = null)
    {
        this.host = await HostApplication.StartAsync(
            HostIdentityMode.Forum,
            configureContainer: builder => builder.RegisterInstance(this.mails).As<IMailService>(),
            configuration: configuration,
            area: area);
    }

    private static Dictionary<string, string> Install(string adminName, string password)
    {
        return new Dictionary<string, string>
        {
            ["BoardConfiguration:Install:ForumName"] = "Configured Forum",
            ["BoardConfiguration:Install:ForumDescription"] = "Installed from the configuration",
            ["BoardConfiguration:Install:ForumEmail"] = "forum@example.com",
            ["BoardConfiguration:Install:AdminUserName"] = adminName,
            ["BoardConfiguration:Install:AdminEmail"] = "configured@example.com",
            ["BoardConfiguration:Install:AdminPassword"] = password
        };
    }
}
