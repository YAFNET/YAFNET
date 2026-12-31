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

namespace YAF.Tests.HostIntegration.TestInfrastructure;

using Autofac;

using YAF.Types.Interfaces.Services;

/// <summary>
/// An installed forum (the forum manages the accounts) whose mails are recorded, with helpers to sign in, register
/// and read its database.
/// </summary>
public abstract class ForumHostTests
{
    /// <summary>
    /// Gets the mails the forum sent.
    /// </summary>
    protected RecordingMailService Mails { get; } = new();

    /// <summary>
    /// Gets the oEmbed service of the forum (the media of the [media] BB code).
    /// </summary>
    protected FakeOEmbed OEmbed { get; } = new();

    /// <summary>
    /// Gets the menu links of a test plugin (none until a test sets them).
    /// </summary>
    protected FakeMenuItemProvider PluginMenuItems { get; } = new();

    /// <summary>
    /// Gets the running application with the installed forum.
    /// </summary>
    protected HostApplication Host { get; private set; }

    /// <summary>
    /// Gets a value indicating whether the host handles errors like the published forum (the error page of the
    /// forum) instead of the developer exception page.
    /// </summary>
    protected virtual bool ProductionErrors => false;

    /// <summary>
    /// Gets the area of the forum pages, null for a forum in the root.
    /// </summary>
    protected virtual string Area => null;

    /// <summary>
    /// Gets a value indicating whether the site has its own frame of the forum pages (_SiteLayout.cshtml).
    /// </summary>
    protected virtual bool HostViews => false;

    /// <summary>
    /// Gets a value indicating whether the host has its own pipeline (<c>UseYafCoreForArea</c>), with the output cache.
    /// </summary>
    protected virtual bool AreaScoped => false;

    [OneTimeSetUp]
    public async Task StartForumHost()
    {
        this.Host = await HostApplication.StartAsync(
            HostIdentityMode.Forum,
            areaScoped: this.AreaScoped,
            configureContainer: builder =>
                {
                    builder.RegisterInstance(this.Mails).As<IMailService>();
                    builder.RegisterInstance(this.OEmbed).As<OEmbed.Core.Interfaces.IOEmbed>();
                    builder.RegisterInstance(this.PluginMenuItems).As<YAF.Core.Plugins.IForumMenuItemProvider>();
                },
            productionErrors: this.ProductionErrors,
            area: this.Area,
            hostViews: this.HostViews,
            hostOutputCache: this.AreaScoped);

        using var browser = this.Host.CreateBrowser();

        using var install = await browser.PostAsync("/host/Install", null);

        install.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [OneTimeTearDown]
    public async Task StopForumHost()
    {
        if (this.Host != null)
        {
            await this.Host.DisposeAsync();
        }
    }

    /// <summary>
    /// Returns a browser that is signed in as the user (the host signs in without a password).
    /// </summary>
    /// <param name="name">The name of the user.</param>
    /// <param name="remoteAddress">The address of the browser, the test server has none.</param>
    protected async Task<HttpClient> SignInAsync(string name, IPAddress remoteAddress = null)
    {
        var browser = this.Host.CreateBrowser(remoteAddress);

        using var response = await browser.PostAsync($"/host/login?name={name}", null);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        return browser;
    }

    /// <summary>
    /// Registers an approved member with the password <see cref="HostApplication.Password"/> and returns its user id.
    /// </summary>
    protected async Task<int> RegisterAsync(string name)
    {
        using var browser = this.Host.CreateBrowser();

        using var response = await browser.PostAsync($"/host/register?name={name}", null);

        // the error of the identity (e.g. a name or e-mail that is taken) is the body of the answer
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());

        return this.UserId(name);
    }

    /// <summary>
    /// The user id of a user name, or 0.
    /// </summary>
    protected int UserId(string name)
    {
        return (int)this.Scalar($"select coalesce(max(UserID), 0) from yaf_User where Name = '{name}'");
    }

    /// <summary>
    /// Runs a query in the database of the forum and returns the first value as a number (0 for null).
    /// </summary>
    protected long Scalar(string sql)
    {
        var value = this.Value(sql);

        return value is null or DBNull ? 0 : Convert.ToInt64(value);
    }

    /// <summary>
    /// Runs a query in the database of the forum and returns the first value.
    /// </summary>
    protected object Value(string sql)
    {
        return this.Host.QueryValue(sql);
    }

    /// <summary>
    /// Runs a query in the database of the forum and returns the first values of all rows, separated by commas.
    /// </summary>
    protected string Values(string sql)
    {
        return this.Host.Query(connection =>
            {
                using var command = connection.CreateCommand();

                command.CommandText = this.Host.Database.Sql(connection, sql);

                using var reader = command.ExecuteReader();

                var values = new List<object>();

                while (reader.Read())
                {
                    values.Add(reader.GetValue(0));
                }

                return string.Join(",", values);
            });
    }

    /// <summary>
    /// Waits until a date saved now is in the past: MySQL and MariaDB save whole seconds.
    /// </summary>
    protected static Task SavedDateIsPastAsync() =>
        HostDatabase.Kind == HostDatabaseKind.MySql ? Task.Delay(1000) : Task.CompletedTask;

    /// <summary>
    /// The errors of the event log.
    /// </summary>
    protected List<string> EventLogErrors()
    {
        return this.Host.Query(connection =>
            {
                using var command = connection.CreateCommand();

                command.CommandText = this.Host.Database.Sql(
                    connection,
                    "select EventLogID, Source, Description from yaf_EventLog where Type in (0, 3)");

                using var reader = command.ExecuteReader();

                var errors = new List<string>();

                while (reader.Read())
                {
                    var description = reader.GetValue(2)?.ToString() ?? string.Empty;

                    errors.Add($"#{reader.GetValue(0)} {reader.GetValue(1)}: {description[..Math.Min(description.Length, 500)]}");
                }

                return errors;
            });
    }
}
