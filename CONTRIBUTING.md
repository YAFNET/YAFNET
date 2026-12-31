# Contributing to YAF.NET

Thanks for helping to make YAF.NET better! Bug reports, translations, documentation and code are all welcome.

Everyone taking part in the project follows the [Code of Conduct](CODE_OF_CONDUCT.md).

## Questions, bugs and ideas

- **Questions** about installing, configuring or using the forum: ask in the [support forum](https://yetanotherforum.net/Forums), you get an answer faster there.
- **Bugs**: open a [bug report](https://github.com/YAFNET/YAFNET/issues/new/choose). Search the [existing issues](https://github.com/YAFNET/YAFNET/issues?q=is%3Aissue) first and report one bug per issue.
- **Features**: open a feature request. For a bigger change please open the issue before you write the code, so we can agree on the way to do it first.
- **Security vulnerabilities**: never in a public issue, see [SECURITY.md](SECURITY.md).

## Which branch?

| Version   | Platform                       | Branch   |
|-----------|--------------------------------|----------|
| YAF 4.x   | ASP.NET Core                   | `master` |
| YAF 3.2.x | ASP.NET / .NET Framework 4.8.1 | `netfx`  |

New features go into 4.x (`master`). 3.x (`netfx`) only gets bug fixes. If a bug is in both versions, a pull request for `master` is enough, mention in it that 3.x has the bug too.

## Building and testing

Prerequisites: the [.NET 11.0 SDK](https://dotnet.microsoft.com/download) and [Node.js](https://nodejs.org/).

```bash
cd yafsrc/YetAnotherForum.NET
npm install
npm run build                           # compile the JS and CSS files

cd ..
dotnet build YAF.NET-SqlServer.slnx     # or YAF.NET-MySql / -PostgreSQL / -Sqlite / -SqliteData
dotnet test Tests/YAFNET.Tests/YAFNET.Tests.csproj
```

The unit tests need nothing else (in-memory SQLite database). The host integration, upgrade and UI tests are described in the [tests README](yafsrc/Tests/README.md). See [BUILDING.md](BUILDING.md) and the wiki for more.

The build treats warnings as errors, so a pull request has to build without warnings.

## Pull requests

1. Fork the repository and create a branch from `master` (or `netfx` for 3.x).
2. Keep a pull request to one fix or one feature. Several unrelated fixes are easier to review (and to revert) as separate pull requests, or at least as separate commits.
3. Add or update tests for what you changed where it is possible (`yafsrc/Tests`).
4. Add a line to [CHANGES.md](CHANGES.md) under the version in development, in the right section (💫 New Features, 🛠️ Improvements, 🐞 Bug fixes). Describe the change from the point of view of the forum users and admins: what was wrong or what is new, not which method changed.
5. Make sure the solution builds and the tests pass.
6. Fill in the pull request template.

### Code style

- Follow the existing code and the settings of `yafsrc/.editorconfig`: file-scoped namespaces, four spaces, `this.` for members, the license header of the other files.
- Public types and members get XML documentation comments (they are part of the [API documentation](docs/README.md)); write them for what the code does now.
- Keep the encoding and the line endings of the files you change (most `.cs` and `.csproj` files are UTF-8 with BOM and CRLF). Some tools (e.g. `sed -i` in Git Bash, PowerShell `WriteAllText`) change them, which makes every line show up in the diff.
- No unrelated reformatting or renaming in the same pull request.

### Where to change things

- **NuGet packages**: the versions of all projects are in `yafsrc/Directory.Packages.props`, the projects reference the packages without a version. What the five `YAF-*.csproj` projects have in common is in `yafsrc/YetAnotherForum.NET/YAF-Common.props`, they only contain their data provider. The metadata of the library packages (author, license, icon, ...) is in `yafsrc/YAF-Package.props`.
- **Razor pages, language files, scripts and styles** are edited in `yafsrc/YetAnotherForum.NET`. `YAFNET.UI/YAFNET.RazorPages` links them from there in its project file (the pages as area Forums, the images in `wwwroot/Forums/images`), it has no copies. The built scripts (`wwwroot/js/*.min.js`) are committed, the RazorPages package is packed from them.
- **JavaScript and CSS** are built from the sources in `YetAnotherForum.NET` with `npm run build`. Commit the sources, and the built files only where they are already in the repository (e.g. the `.min.css` files).
- **Database changes** need a migration (`yafsrc/YAFNET.Data`) that works on all databases: SQL Server, MySQL / MariaDB, PostgreSQL and SQLite.

## Translations

The texts are in `yafsrc/YetAnotherForum.NET/wwwroot/languages`, one JSON file per language. `english.json` is the reference:

- A new text is added to **all** language files (in English where you can't translate it), so no language is missing a key.
- Fixes for a single language are welcome as a pull request with the changed file or as a [translation issue](https://github.com/YAFNET/YAFNET/issues/new/choose).

## License

YAF.NET is licensed under the [Apache License 2.0](LICENSE.md). By sending a pull request you agree that your contribution is licensed under the same license.
