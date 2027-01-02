# Contributing to YAF.NET

Thanks for helping to make YAF.NET better! Bug reports, translations, documentation and code are all welcome.

Everyone taking part in the project follows the [Code of Conduct](CODE_OF_CONDUCT.md).

## Questions, bugs and ideas

- **Questions** about installing, configuring or using the forum: ask in the [support forum](https://yetanotherforum.net/Forums), you get an answer faster there.
- **Bugs**: open a [bug report](https://github.com/YAFNET/YAFNET/issues/new/choose). Search the [existing issues](https://github.com/YAFNET/YAFNET/issues?q=is%3Aissue) first and report one bug per issue.
- **Features**: open a feature request. New features go into YAF.NET 4.x only.
- **Security vulnerabilities**: never in a public issue, see [SECURITY.md](SECURITY.md).

## Which branch?

| Version   | Platform                       | Branch   |
|-----------|--------------------------------|----------|
| YAF 4.x   | ASP.NET Core                   | `master` |
| YAF 3.2.x | ASP.NET / .NET Framework 4.8.1 | `netfx`  |

This branch (`netfx`) is YAF.NET 3.x and only gets bug fixes, no new features. If a bug is in both versions, a pull request for `master` is enough, mention in it that 3.x has the bug too. The [contributing guide of `master`](https://github.com/YAFNET/YAFNET/blob/master/CONTRIBUTING.md) describes the 4.x side.

## Building and testing

Prerequisites: Visual Studio 2026 (or its Build Tools) with the .NET Framework 4.8.1 targeting pack, the .NET SDK (for `dotnet test`) and [Node.js](https://nodejs.org/).

```bash
cd yafsrc/YetAnotherForum.NET
npm install
npm run build                           # compile the JS and CSS files (build.js)

cd ..
msbuild YAF.NET-SqlServer.slnx -t:restore -p:RestorePackagesConfig=true
msbuild YAF.NET-SqlServer.slnx          # or YAF.NET-MySql / -PostgreSQL / -Sqlite
dotnet test ../tests/YAF.Tests/YAF.Tests.csproj
```

The unit tests need nothing else. The browser tests (Playwright, IIS Express and LocalDB) are described in the [UI tests README](tests/YAF.Tests.UITests/README.md). Some code is only compiled in the Debug or the Release build (`#if DEBUG`), so build both before you send a pull request. The provider solutions share the `bin` folder of the site: build the SqlServer solution last before you run the site or the UI tests.

## Pull requests

1. Fork the repository and create a branch from `netfx`.
2. Keep a pull request to one fix. Several unrelated fixes are easier to review (and to revert) as separate pull requests, or at least as separate commits.
3. Add or update tests for what you changed where it is possible (`tests`).
4. Add a line to [CHANGES.md](CHANGES.md) under the version in development, starting with `* [FIXED]` (a bug fix) or `* [CHANGES]` (a changed behavior, e.g. a new `web.config` setting). Describe the change from the point of view of the forum users and admins: what was wrong, not which method changed.
5. Make sure the solution builds (Debug and Release) and the tests pass.
6. Fill in the pull request template.

### Code style

- Follow the existing code and the settings of `yafsrc/.editorconfig`: four spaces, `this.` for members, the license header of the other files.
- The code targets .NET Framework 4.8.1: some newer APIs are not available (e.g. `string.Contains(string, StringComparison)`, `Convert.ToHexString`).
- Public types and members get XML documentation comments; write them for what the code does now.
- Keep the encoding and the line endings of the files you change (most `.cs` and `.csproj` files are UTF-8 with BOM and CRLF). Some tools (e.g. `sed -i` in Git Bash, PowerShell `WriteAllText`) change them, which makes every line show up in the diff.
- No unrelated reformatting or renaming in the same pull request.

### Where to change things

- **Scripts and styles** are built from the sources in `yafsrc/YetAnotherForum.NET` with `npm run build`. Commit the sources, and the built files only where they are already in the repository (e.g. the `.min.js` and `.min.css` files).
- **Database changes** need a migration (`yafsrc/YAF.Core/Migrations`) that works on all databases: SQL Server, MySQL / MariaDB, PostgreSQL and SQLite.

## Translations

The texts are in `yafsrc/YetAnotherForum.NET/languages`, one JSON file per language. `english.json` is the reference:

- A new text is added to **all** language files (in English where you can't translate it), so no language is missing a key.
- Fixes for a single language are welcome as a pull request with the changed file or as a [translation issue](https://github.com/YAFNET/YAFNET/issues/new/choose).

## License

YAF.NET is licensed under the [Apache License 2.0](LICENSE.md). By sending a pull request you agree that your contribution is licensed under the same license.
