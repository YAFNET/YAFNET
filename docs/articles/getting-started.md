# Getting started

## Run the forum

The [guide](../wiki/Home.md) explains how to run the forum with [Docker](../wiki/Docker.md), on
[IIS](../wiki/Installation-YAF.NET-v4.x.x.md) or [Linux with nginx](../wiki/Hosting-on-Linux-with-nginx.md) and how
to [add it to an existing ASP.NET Core application](../wiki/YAF.NET-Integration-in-to-an-existing-ASP.NET-Core-Application.md).

## Build from source

Prerequisites: the [.NET 11.0 SDK](https://dotnet.microsoft.com/download) and [Node.js](https://nodejs.org/).

```bash
cd yafsrc/YetAnotherForum.NET
npm install
npm run build                           # compile the JS and CSS files

cd ..
dotnet build YAF.NET-SqlServer.slnx     # or YAF.NET-MySql / -PostgreSQL / -Sqlite / -SqliteData
```

## The libraries

| Package | What it contains |
| --- | --- |
| `YAFNET.Types` | The interfaces, models, flags and constants that everything else uses. |
| `YAFNET.Configuration` | The board settings and the configuration (`BoardConfiguration`). |
| `YAFNET.Core` | The services, the base pages (<xref:YAF.Core.BasePages.ForumPage>), BB code, events, tasks and [plugins](plugins.md). |
| `YAFNET.Web` | Tag helpers, HTML helpers and filters for the Razor pages. |
| `YAFNET.RazorPages` | The forum as a Razor class library, to add it to your own ASP.NET Core application. |
| `YAFNET.Data.*` | The database providers (SQL Server, MySQL, PostgreSQL, SQLite). |
| `YAFNET.UI.Chat` | The chat. |

Most services are reached from a page through its <xref:YAF.Core.Context.BoardContext> (the current board, user and
page) and the service locator (`this.Get<IService>()`).

## Build this documentation

The site is built with [DocFX](https://dotnet.github.io/docfx/) from the `docs` folder; the API pages are generated
from the compiled libraries and their XML comments, the guide from the [GitHub wiki](https://github.com/YAFNET/YAFNET/wiki).
From the repository root (with the wiki cloned next to the repository):

```bash
dotnet build yafsrc/YAFNET.Web/YAFNET.Web.csproj -c Release -o docs/obj/bin -p:CopyLocalLockFileAssemblies=true
dotnet build yafsrc/YAFNET.UI/YAFNET.UI.Chat/YAFNET.UI.Chat.csproj -c Release -o docs/obj/bin -p:CopyLocalLockFileAssemblies=true

node docs/scripts/import-wiki.mjs ../YAFNET.wiki   # the wiki pages into docs/wiki

dotnet tool install -g docfx
docfx docs/docfx.json --serve           # http://localhost:8080
```

Every public type and member of the libraries needs an XML comment: the projects generate the documentation file
and treat the missing comments as errors.
