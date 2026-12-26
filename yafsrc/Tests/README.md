# YAF.NET Tests

This folder contains the automated tests for YAF.NET 4.x. All projects use [NUnit](https://nunit.org/) and target .NET 10.0.

| Project                          | What it tests                                                                      | Needs                                    |
|----------------------------------|------------------------------------------------------------------------------------|------------------------------------------|
| `YAFNET.Tests`                   | Unit and repository tests (services, helpers, data access, migrations)             | Nothing, uses an in-memory SQLite database |
| `YAFNET.Tests.HostIntegration`  | The forum inside of a web application that manages the accounts and sets up ASP.NET Core Identity itself (options, cookie, and the forum stores or its own), the pages and requests of the forum (also the HTTP level: security headers, banned IPs and user agents, site map) | Nothing, runs in-process with SQLite database files |
| `YAFNET.Tests.UpgradeTests`      | The upgrade of the databases of old releases (0.9.9 and later) to the current version | Docker (SQL Server, MariaDB, PostgreSQL), for new snapshots also Windows with IIS Express and Chromium |
| `YAFNET.Tests.UITests`           | End-to-end browser tests with [Playwright](https://playwright.dev/dotnet/), run against every database provider | Docker, Chromium for Playwright |
| `YAFNET.Tests.LighthouseTests`   | [Lighthouse](https://developer.chrome.com/docs/lighthouse) audits of the forum pages | An installed forum database            |
| `YAFNET.Tests.Utils`             | Shared helpers: test configuration, Docker Compose fixture, in-process test host   | -                                        |

`YAFNET.Tests` is part of every solution (`YAF.NET-SqlServer.slnx`, `YAF.NET-MySql.slnx`, ...) except `YAF.NET-SqliteData.slnx`, and is run by the CI build. All other test projects are only in `YAF.NET-Core.slnx`.

All commands below are run from the `yafsrc` folder.

## Unit tests

```bash
dotnet test Tests/YAFNET.Tests/YAFNET.Tests.csproj
```

The tests create their own in-memory SQLite database, no setup is needed. They use System.Data.SQLite (`YAFNET.Data.Sqlite`), to run them with Microsoft.Data.Sqlite (`YAFNET.Data.Sqlite.Data`, the provider of `YAF.NET-SqliteData.slnx`):

```bash
dotnet test Tests/YAFNET.Tests/YAFNET.Tests.csproj -p:SqliteProvider=Microsoft.Data.Sqlite
```

With code coverage (Cobertura report in `Tests/YAFNET.Tests/TestResults`):

```bash
dotnet test Tests/YAFNET.Tests/YAFNET.Tests.csproj --settings Tests/YAFNET.Tests/coverage.runsettings --collect "XPlat Code Coverage"
```

## Host integration tests

```bash
dotnet test Tests/YAFNET.Tests.HostIntegration/YAFNET.Tests.HostIntegration.csproj
```

The tests start a web application with the forum pages on the ASP.NET Core test server, install the forum into a temporary SQLite database and request pages as guest, user and admin. The application manages the accounts (`HostManagesAccounts`) and sets up identity itself (`useHostIdentity`) in two ways: for the identity models of the forum, with the accounts in the forum stores; and for its own user and role types in an EF Core database of its own, with adapter stores for the forum. A third fixture leaves identity to the forum. The fixtures with an application pipeline of its own (`UseYafCoreForArea`) check that the forum middlewares only run for the forum requests.

The project is part of `YAF.NET-SqlServer.slnx`, so the CI build runs it. It uses the pages of that forum application with the SQLite data provider. Building that application runs `node build.js`, so run `npm install` in `YetAnotherForum.NET` first.

The tests can also run on SQL Server, MySQL, MariaDB or PostgreSQL. This is off by default: build with `-p:HostDatabaseServers=true` and set two environment variables, the database and the connection string of an administrator of the server **without** a database name. Every application of the tests creates its own database (`yaf_host_...`), they are deleted at the end of the run. Use a server that is only for tests, e.g. a container.

```bash
# bash
export YAF_TEST_DATABASE=PostgreSQL   # SqlServer, MySql (also MariaDB) or PostgreSQL
export YAF_TEST_DATABASE_CONNECTION='Host=localhost;Port=5432;Username=postgres;Password=...'
dotnet build Tests/YAFNET.Tests.HostIntegration/YAFNET.Tests.HostIntegration.csproj -p:HostDatabaseServers=true
dotnet test Tests/YAFNET.Tests.HostIntegration/YAFNET.Tests.HostIntegration.csproj --no-build
```

The tests write their own SQL for SQLite, `HostDatabase.Sql` translates it for the server. A test that only works on SQLite starts with `HostDatabase.RequiresSqlite(reason)`.

## Upgrade tests

```bash
dotnet test Tests/YAFNET.Tests.UpgradeTests/YAFNET.Tests.UpgradeTests.csproj
```

Each test restores the database of an old release (a snapshot in `Tests/YAFNET.Tests.UpgradeTests/Snapshots`), starts the current forum on the ASP.NET Core test server with that database and lets the first request upgrade it, like a real update. Then it checks:

- the database version is the one of the application, the upgrade and the pages write no errors into the event log
- the data of the old release is still there (users, the topic and its posts), the files of the attachments of 1.x and 2.x are renamed (the test puts a file for each attachment into the uploads folder of its own web root before the upgrade)
- the admin and the user of the old release sign in with their old passwords (the login page), the user replies to the old topic, the admin posts a new topic, a guest registers
- the differences between the models and the upgraded database (the ones a new install does not have) are the approved ones in `<snapshot>.schema.txt`. A change of the migrations that changes them fails the test, the new list is written to `<snapshot>.schema.received.txt`. If the change is expected, run the tests with `UPDATE_SCHEMA_BASELINE=1` and commit the new `.schema.txt`

The releases are listed in `Infrastructure/ForumRelease.cs`: 0.9.9 and 1.0.2 (made with the SQL scripts `yafsrc/install/version-*.sql` of the tags `release_0_9_9b` and `release_1_0_2`: run them, then `yaf_system_initialize` and `yaf_system_updateversion`, and add the data with the procedures of the forum), 1.9.1 (the users are only in the forum tables, before the membership provider), 1.9.6.1 (a forum installed and used by hand, with users of the old YAF membership provider), 2.2.4.x and the last release of each database version. `Seed` is the data the test expects of a snapshot (the generated data if not set). Before 3.0 the forum only runs on SQL Server, 3.2.19 is tested on all four database types. The SQL Server databases are restored into the container `yaf-upgrade-mssql` (port `8012`), the MySQL ones into `yaf-upgrade-mariadb` (`mariadb:12.2`, port `8013`), the PostgreSQL ones into `yaf-upgrade-postgres` (`postgres:18-alpine`, port `8014`); the tests start a container if it does not run and leave it running for the next run. The server versions are fixed, the dumps are restored into the version they were made with. The SQLite snapshots need nothing. In the SQL of a test, write the tables and columns in brackets (`[yaf_Topic].[TopicID]`): `TestDatabase` quotes them for MySQL and PostgreSQL (PostgreSQL only finds the mixed-case names of the forum quoted). The tests run one after the other (the cache and the background tasks of the forum are kept by the process).

`UpgradeTests.BetweenReleases.cs` tests versions without a snapshot: it turns a snapshot back to the tables of the old version (e.g. 3.2.19 to 3.0.0, on all four database types) before the upgrade.

### New snapshots

The snapshots are made once by the `SnapshotGenerator`, it is only run on demand:

```bash
dotnet test Tests/YAFNET.Tests.UpgradeTests/YAFNET.Tests.UpgradeTests.csproj --filter "FullyQualifiedName~SnapshotGenerator"
```

For each release and database type it downloads the install package from the GitHub release (kept in `%LOCALAPPDATA%\YAFNET.UpgradeTests\releases`; the 1.x packages are not on GitHub, copy them into that folder, e.g. `YAF-v1.9.1-FINAL-BIN.zip`), runs the old forum (.NET Framework; 1.x needs ASP.NET 2.0, the Windows feature .NET Framework 3.5) in IIS Express on port `8090`, installs it with the install wizard in Chromium (Playwright), signs in as the admin, registers a user, posts a topic, replies to it as the user, and writes the database into the Snapshots folder (a compressed SQL Server backup, a gzipped SQLite file, a gzipped SQL dump of MySQL or PostgreSQL). It needs Windows with IIS Express. Add `&Name~3.2.19` to the filter for one release, set `HEADED=1` to watch the browser. When a step fails, the screenshot of the page is in `%LOCALAPPDATA%\YAFNET.UpgradeTests`.

To test another release, add it to `ForumRelease.All` (the tag and the install package of each database type), run the generator for it and the tests with `UPDATE_SCHEMA_BASELINE=1`. When an install package does not start (the 3.2.19 PostgreSQL package misses System.Text.Json and System.Text.Encodings.Web, and the compilation of its pages misses the reference to netstandard), give the NuGet packages of the missing assemblies in `MissingAssemblies` (the generator copies their .NET Framework 4.6.2 assembly into the bin folder and adds a binding redirect) and the database type in `NetStandardReference`. A snapshot made by hand (e.g. the backup of a forum of a release that is not on GitHub) has no install package: give its `Databases` and its `Seed` (forum name, admin, password, a topic and its posts). Keep one backup set in the file (`BACKUP ... WITH INIT, COMPRESSION, COPY_ONLY`, the restore uses the first one) and remove private data (e.g. the event log, it has paths of the machine).

## UI tests

The UI tests drive a real browser through the forum: they run the installation wizard, register test users and then test the user and admin pages.

### Requirements

- [Docker](https://www.docker.com/) with the Compose plugin (`docker compose`), running
- The [.NET 10.0 SDK](https://dotnet.microsoft.com/download)
- PowerShell (`pwsh`). After the build the project runs `playwright install chromium` to download the browser. If that fails, run it manually:

  ```powershell
  pwsh Tests/YAFNET.Tests.UITests/bin/Debug/net10.0/playwright.ps1 install chromium
  ```

- The ports `8001` (forum) and `2525` (test mail server) must be free

### How a run works

By default (`"UseDocker": true`) each test class runs once for every database provider: SQL Server, MySQL, PostgreSQL and SQLite. For each provider the test

1. builds the forum image from the local source and starts the stack with the matching `docker-compose-<Db>-test.yml` file,
2. waits until the forum answers on <http://localhost:8001>,
3. installs the forum with the installation wizard and registers the test users,
4. runs the tests in a headless Chromium browser,
5. stops the stack with `docker compose down -v` (the database is deleted).

A stack is reused by all test classes of the same provider and only replaced when a class for another provider starts. Mails sent by the forum are caught by an in-process SMTP server on port `2525`.

### Running the tests

All providers (this takes a while, every provider builds its own image):

```bash
dotnet test Tests/YAFNET.Tests.UITests/YAFNET.Tests.UITests.csproj
```

Only one or some providers, with the `YAF_TEST_SCENARIOS` environment variable:

```bash
# bash
YAF_TEST_SCENARIOS=Sqlite dotnet test Tests/YAFNET.Tests.UITests/YAFNET.Tests.UITests.csproj
```

```powershell
# PowerShell
$env:YAF_TEST_SCENARIOS = "SqlServer,MySql"
dotnet test Tests/YAFNET.Tests.UITests/YAFNET.Tests.UITests.csproj
```

Valid names are `SqlServer`, `MySql`, `PostgreSQL`, `Sqlite` and `SqliteData`. SQLite starts the fastest and is the best choice while working on a test. `SqliteData` is SQLite with Microsoft.Data.Sqlite (`docker-compose-SqliteData-test.yml`), it only runs when `YAF_TEST_SCENARIOS` names it, not in a run of all providers.

Only some tests, with an NUnit filter:

```bash
dotnet test Tests/YAFNET.Tests.UITests/YAFNET.Tests.UITests.csproj --filter "FullyQualifiedName~AdminPagesTests"
```

Show the test progress (Docker commands, browser console, failed HTTP requests) while it runs:

```bash
dotnet test Tests/YAFNET.Tests.UITests/YAFNET.Tests.UITests.csproj --logger "console;verbosity=detailed"
```

The tests can also be run from the Visual Studio or Rider test explorer. Set `YAF_TEST_SCENARIOS` as a system or user environment variable and restart the IDE to limit the providers there.

### Configuration

The settings are in `Tests/YAFNET.Tests.UITests/appSettings.json` (section `TestSettings`). Each value can be overridden with an environment variable, e.g. `TestSettings__RecordVideos=false`.

| Setting                                  | Description                                                                   |
|------------------------------------------|-------------------------------------------------------------------------------|
| `UseDocker`                              | `true`: test against the Docker stacks. `false`: see [Without Docker](#without-docker) |
| `NewInstall`                             | Run the installation wizard and register the test users before the tests     |
| `RecordVideos`                           | Record a video of each browser session                                        |
| `TestForumUrl`                           | Forum url, only used without Docker                                           |
| `TestMailPort`                           | Port of the test SMTP server                                                  |
| `AdminUserName` / `AdminPassword`        | Admin account created by the installation wizard                             |
| `TestUserName` / `TestUserPassword`, `TestUserName2` / `TestUser2Password` | Test users registered after the installation |

Other environment variables:

| Variable               | Description                                                                      |
|------------------------|----------------------------------------------------------------------------------|
| `YAF_TEST_SCENARIOS`   | Comma separated list of the providers to test (default: all)                     |
| `YAF_TEST_DOCKER_LOGS` | `1`: print the forum container log before the stack is removed (server exceptions) |
| `COMPOSE_DIR`          | Folder of the compose files, if they are not found automatically                 |

### Results

- **Screenshots** of failed tests: `screenshots/<TestName>.png`
- **Videos** (with `RecordVideos`): `videos/`

Both folders are created in the output folder of the test project (`Tests/YAFNET.Tests.UITests/bin/<Configuration>/net10.0`).

### Without Docker

With `"UseDocker": false` the tests start the forum in-process on `TestForumUrl`, using the configuration of the `YetAnotherForum.NET` project (`appsettings.json`) and its database. Only the provider that matches the configured `BoardConfiguration:ConnectionProviderName` is tested, the other providers are skipped. Set `NewInstall` to `false` if that database is already installed.

### Troubleshooting

- **The forum shows "No data for board ID: 1", or the installation fails right at the start.** A previous run was stopped during the installation and left a half-installed database behind. Remove the stack and its volume, then run again:

  ```bash
  docker compose -f docker-compose-Sqlite-test.yml down -v --remove-orphans
  ```

  Use the compose file of the provider that was running. Don't stop a run while it installs the forum.
- **Port 8001 or 2525 is in use.** Stop the forum or stack that uses it (`docker ps`), e.g. a stack started with one of the non-test compose files.
- **The forum does not come up.** Run with `YAF_TEST_DOCKER_LOGS=1` and the detailed console logger to see the container log. SQL Server needs about 30 seconds until it is ready.
- **Requests fail with HTTP 429.** The test compose files raise the rate limit (`BoardConfiguration__RateLimiterPermitLimit`), because all test requests come from one IP address. Keep that setting when you change the compose files.

### Writing a UI test

- Derive the test class from `DatabaseTestBase` (`Infrastructure/DatabaseTestBase.cs`) and pass the `ComposeScenario` through the constructor. The class then runs once per provider.
- Use `this.Fixture.Context` (Playwright `IBrowserContext`, e.g. `this.Fixture.Context.GotoPageAsync(...)`) or `this.Fixture.Page`, together with `this.TestSettings`.
- Mails sent by the forum can be checked with `this.Fixture.SmtpServer`.
- Tests are grouped in `AdminTests` and `UserTests`, page helpers (installation wizard etc.) are in `Pages`.

To try out local changes in the browser with the same setup as the tests:

```bash
docker compose -f docker-compose-Sqlite-test.yml up --build -d
```

## Lighthouse tests

The project starts the forum in-process on `TestForumUrl` from their `appSettings.json` (default `https://localhost:44308/`), using the configuration and database of the `YetAnotherForum.NET` project. Install the forum on that database first, then run:

```bash
dotnet test Tests/YAFNET.Tests.LighthouseTests/YAFNET.Tests.LighthouseTests.csproj
```

The Lighthouse tests need Node.js with `npm install -g lighthouse playwright playwright-lighthouse`. `PageTests` audits the pages a guest can open; `LoggedInPageTests` logs in as `AdminUserName` once, saves the cookies as Playwright storage state and audits all other pages (profile, moderate, admin, host settings, edit user tabs) with it. Pages that need an id (message, user, album, language, ...) are opened by the first matching link on a list page, the test is ignored when there is no such link. The html reports are written to `bin/Debug/net10.0/lighthouse`. When Lighthouse could not load a page (e.g. the forum answered with an error because its database is not reachable), the test fails with the reason from the report. A full run takes about half an hour, one page:

```bash
dotnet test Tests/YAFNET.Tests.LighthouseTests/YAFNET.Tests.LighthouseTests.csproj --filter "Name=Lighthouse_User_MyAccount"
```
