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

    private async Task StartAsync(IDictionary<string, string> configuration)
    {
        this.host = await HostApplication.StartAsync(
            HostIdentityMode.Forum,
            configureContainer: builder => builder.RegisterInstance(this.mails).As<IMailService>(),
            configuration: configuration);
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
