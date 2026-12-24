<p align="center">
  <picture>
  <!-- User prefers light mode: -->
  <source srcset="https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/images/Logos/YAFLogo.svg" media="(prefers-color-scheme: light)"/>

  <!-- User prefers dark mode: -->
  <source srcset="https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/images/Logos/YAFLogo-dark.svg"  media="(prefers-color-scheme: dark)"/>

  <!-- User has no color preference: -->
  <img src="https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/images/Logos/YAFLogo.svg" alt="Description of what the image shows" alt="YAF.NET logo" width="400"/>
</picture>
</p>

<p align="center">
  <a href="LICENSE.md"><img src="https://img.shields.io/github/license/yafnet/yafnet" alt="license"></a>
  <a href="https://github.com/YAFNET/YAFNET/actions/workflows/build.yml"><img src="https://github.com/yafnet/yafnet/actions/workflows/build.yml/badge.svg" alt="build status (4.x)"></a>
  <a href="https://github.com/YAFNET/YAFNET/actions/workflows/build-netfx.yml"><img src="https://github.com/yafnet/yafnet/actions/workflows/build-netfx.yml/badge.svg" alt="build status (3.x)"></a>
  <a href="https://github.com/YAFNET/YAFNET/actions/workflows/build.yml"><img src="https://github.com/YAFNET/YAFNET/raw/badges/badge_linecoverage.svg" alt="code coverage (4.x)"></a>
  <a href="https://github.com/YAFNET/YAFNET/actions/workflows/build-netfx.yml"><img src="https://github.com/YAFNET/YAFNET/raw/badges-netfx/badge_linecoverage.svg" alt="code coverage (3.x)"></a>
  <a href="https://hub.docker.com/r/yafnet/yafnet"><img src="https://img.shields.io/docker/pulls/yafnet/yafnet" alt="docker pulls"></a>
  <a href="https://ko-fi.com/w8tcha"><img src="https://img.shields.io/badge/Ko--fi-Support%20Me-ff5e5b?logo=ko-fi&logoColor=white" alt="Support Me"></a>
</p>

**YetAnotherForum.NET** (YAF.NET) is an open source forum for ASP.NET. The project is an international collaboration of like-minded, skilled and creative people who strive to make YAF.NET the most robust and flexible forum solution available.

See a live YAF.NET forum in action at the [community support forum](https://yetanotherforum.net/Forums).

## Contents

- [Versions](#versions)
- [Quick start with Docker](#quick-start-with-docker)
- [Installation & upgrade](#installation--upgrade)
- [Building from source](#building-from-source)
- [Plugins: custom pages and menu links](#plugins-custom-pages-and-menu-links)
- [Screenshots](#screenshots)
- [Support](#support)
- [Contributing](#contributing)
- [Accessibility](#accessibility)
- [Security](#security)
- [License](#license)

## Versions

| Version   | Platform                       | Branch                                                 | Status         |
|-----------|--------------------------------|--------------------------------------------------------|----------------|
| YAF 4.x   | ASP.NET Core / .NET 10 or 11   | [`master`](https://github.com/YAFNET/YAFNET)           | Stable         |
| YAF 3.2.x | ASP.NET / .NET Framework 4.8.1 | [`netfx`](https://github.com/YAFNET/YAFNET/tree/netfx) | Stable         |

YAF supports the following databases:

- Microsoft SQL Server
- MySQL / MariaDB
- PostgreSQL
- SQLite, in YAF 4.x with one of two providers:
  - System.Data.SQLite (`YAF.NET-Sqlite.slnx`, release package `YAF.Sqlite`)
  - Microsoft.Data.Sqlite (`YAF.NET-SqliteData.slnx`, release package `YAF.SqliteData`), which also runs on ARM64 (e.g. Windows on ARM, Apple silicon, Raspberry Pi)

  Both use the same database file format, so a forum can switch between them.

YAF 4.x can run inside an **Umbraco** 18 site: the [YAF.Umbraco.Plugins.Forums project](https://github.com/YAFNET/YAF.Umbraco.Plugins.Forums) (NuGet package [`YAFNET.Umbraco.Forums`](https://www.nuget.org/packages/YAFNET.Umbraco.Forums)) serves the forum under `/Forums`, with single sign-on through Umbraco Members.

YAF 3.x is also available as a module for these CMSs:

- **DNN** (DotNetNuke): see the [YAFNET-DNN project](https://github.com/YAFNET/YAFNET-DNN).
- **mojoPortal**: see the [YAFNET-mojoPortal project](https://github.com/YAFNET/YAFNET-mojoPortal).

Release notes are in [CHANGES.md](CHANGES.md).

## Quick start with Docker

Prebuilt images are published on Docker Hub as [`yafnet/yafnet`](https://hub.docker.com/r/yafnet/yafnet), with a Docker Compose file for each database provider. From the `yafsrc` folder:

```bash
docker compose -f docker-compose-SqlServer.yml up -d
```

Then open <http://localhost:8001>. On the first start you are taken to the installation wizard, which creates the database tables and the admin account.

> [!IMPORTANT]
> Change the default database password `MyPass@word` in the compose file before starting the stack.

Compose files for MySQL, PostgreSQL and SQLite, configuration via environment variables, mail setup and data volumes are described in the [Docker guide](https://github.com/YAFNET/YAFNET/wiki/Docker).

## Installation & upgrade

- [New installation](https://github.com/YAFNET/YAFNET/wiki#getting-started) (IIS, Linux with nginx, Docker)
- [Upgrade YAF.NET v4 to a newer v4 version](https://github.com/YAFNET/YAFNET/wiki/Upgrade-YAF.NET-v4.x.x) (IIS, Linux, Docker, NuGet)
- [Upgrade from YAF.NET 3.x or older](https://github.com/YAFNET/YAFNET/wiki/Upgrade-to-YAF-v4)
- [Troubleshooting](https://github.com/YAFNET/YAFNET/wiki/Troubleshooting)

### Install without the wizard

The values of the install wizard can come from the configuration (section `BoardConfiguration:Install`): when they are set, the forum installs itself on the first request (also a request of the install wizard), nobody can use the wizard before. Like every setting, they can be in the `appsettings.json`, in the user secrets (development) or in environment variables:

| Key | |
| --- | --- |
| `ForumName`, `ForumEmail` | needed |
| `AdminUserName`, `AdminEmail`, `AdminPassword` | needed, the host admin |
| `ForumDescription` | optional |
| `Culture` | optional, default `en-US` |
| `ForumBaseUrlMask` | optional, default the address of the first request |

```bash
# environment variables (e.g. in the docker-compose file), "__" separates the sections
BoardConfiguration__Install__ForumName="My Forum"
BoardConfiguration__Install__ForumEmail=forum@example.com
BoardConfiguration__Install__AdminUserName=Admin
BoardConfiguration__Install__AdminEmail=admin@example.com
BoardConfiguration__Install__AdminPassword=...

# or user secrets (development)
cd yafsrc/YetAnotherForum.NET
dotnet user-secrets set "BoardConfiguration:Install:AdminPassword" "..." --project YAF-SqlServer.csproj
```

The values are only used while no forum is installed: remove the password after the first start. If a value is missing or the install fails, the error is logged and the install wizard is shown.

More documentation can be found in the [GitHub wiki](https://yafnet.github.io/YAFNET/).

## Building from source

Prerequisites: the [.NET 11.0 SDK](https://dotnet.microsoft.com/download) and [Node.js](https://nodejs.org/).

```bash
cd yafsrc/YetAnotherForum.NET
npm install
npm run build                           # compile the JS and CSS files (build.js)

cd ..
dotnet build YAF.NET-SqlServer.slnx     # or YAF.NET-MySql / -PostgreSQL / -Sqlite / -SqliteData
```

See the wiki for the full instructions: [command line](https://github.com/YAFNET/YAFNET/wiki/Build-with-Command-Line) and [Visual Studio](https://github.com/YAFNET/YAFNET/wiki/Build-with-Visual-Studio). How to run the unit and UI tests is described in the [tests README](yafsrc/Tests/README.md).

## Plugins: custom pages and menu links

A plugin is a Razor class library (dll) that the forum loads when it starts. It can add pages (Razor pages that inherit from `ForumPage`, with the layout, the breadcrumb and the access checks of the forum), links in the menus, controllers, event handlers and Autofac modules. Nothing in the forum has to be changed or rebuilt.

Put the build output of the plugin into its own folder in `Plugins` (next to `appsettings.json`, another folder can be set with `BoardConfiguration:PluginsFolder`) and restart the application:

```
Plugins/
  MyPlugin/
    MyPlugin.dll          # the plugin (it references YAF.Core)
    SomeDependency.dll    # its own dependencies, loaded from this folder
    wwwroot/css/my.css    # static files, served at /plugins/MyPlugin/css/my.css
```

Copies of the forum assemblies (YAF.Core.dll, YAF.Types.dll...) in the folder are ignored, the forum uses its own.

**The project** (`MyPlugin.csproj`):

```xml
<Project Sdk="Microsoft.NET.Sdk.Razor">
  <PropertyGroup>
    <TargetFramework>net10.0</TargetFramework>  <!-- the target framework of the forum -->
    <AddRazorSupportForMvc>true</AddRazorSupportForMvc>
    <StaticWebAssetsEnabled>false</StaticWebAssetsEnabled>
  </PropertyGroup>
  <ItemGroup>
    <FrameworkReference Include="Microsoft.AspNetCore.App" />
    <!-- the version of the forum; the forum assemblies are not copied with the plugin, the forum has them -->
    <PackageReference Include="YAFNET.Core" Version="4.2.0" />
    <PackageReference Include="YAFNET.Web" Version="4.2.0" />
    <Content Update="wwwroot\**" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

**A page** (`Pages/Downloads.cshtml` and `Pages/Downloads.cshtml.cs`, with a `Pages/_ViewImports.cshtml` that adds `@addTagHelper YAF.Web.TagHelpers.*, YAF.Web`):

```cshtml
@page
@model DownloadsModel

<h2 class="h4">@Html.Icon("download")Downloads</h2>
```

```csharp
public class DownloadsModel : ForumPage
{
    public DownloadsModel()
    {
        this.PageTitle = "Downloads";
        // this.IsRegisteredPage = true;  members only
        // this.IsAdminPage = true;       host admins only
    }

    public override void CreatePageLinks() => this.PageBoardContext.PageLinks.AddLink("Downloads");

    public IActionResult OnGet() => this.Page();
}
```

The page is at `/Downloads`. `base("PAGE")` uses the texts of a page of the language files (its `TITLE` is the page title).

**Menu links**: every class of a plugin that implements `IForumMenuItemProvider` is asked on each page, it decides who sees a link:

```csharp
public class MenuItems : IForumMenuItemProvider
{
    public IEnumerable<ForumMenuItem> GetMenuItems(BoardContext context)
    {
        yield return new ForumMenuItem { Menu = ForumMenu.Main, Text = "Downloads", Page = "/Downloads", Icon = "download" };

        if (!context.IsGuest)
        {
            yield return new ForumMenuItem { Menu = ForumMenu.User, Text = "My downloads", Page = "/Downloads", Icon = "download" };
        }
    }
}
```

`ForumMenu.Main` is the main menu, `ForumMenu.User` the user menu (members) and `ForumMenu.Host` the host menu (host admins). A link has a `Page` (in the area of the forum) or a `Url`; the icons are the Font Awesome icons of the forum (a subset). When the forum runs in an area of another application (YAFNET.RazorPages), the pages of a plugin are in `Areas/Forums/Pages`.

## Screenshots

**Board index**

![Board index](https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/assets/main.webp)

**Forum**

![Forum](https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/assets/forum.webp)

**Topic**

![Topic](https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/assets/topic.webp)

**Admin control panel**

![Admin control panel](https://raw.githubusercontent.com/YAFNET/YAFNET/master/yafsrc/YetAnotherForum.NET/wwwroot/assets/admin.webp)

## Support

- Ask questions and get help from the community at the [YAF.NET support forum](https://yetanotherforum.net/Forums).
- Report bugs and request features in the [issue tracker](https://github.com/YAFNET/YAFNET/issues).
- Read the [wiki](https://yafnet.github.io/YAFNET/) for documentation.

## Contributing

Bug fixes, features, translations and documentation are welcome: see [CONTRIBUTING.md](CONTRIBUTING.md) for how to build, test and send a pull request. Everyone taking part in the project follows the [Code of Conduct](CODE_OF_CONDUCT.md).

## Accessibility

YAF.NET aims for WCAG 2.2 level AA. See [ACCESSIBILITY.md](ACCESSIBILITY.md) for how it is checked, the known limitations, what the admins of a forum control and how to report a barrier.

## Security

Please do **not** report security vulnerabilities in public issues. See [SECURITY.md](SECURITY.md) for how to report them.

## License

YAF.NET is licensed under the [Apache License 2.0](LICENSE.md).
