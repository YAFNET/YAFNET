# YAF.NET developer documentation

The source of the API documentation site, built with [DocFX](https://dotnet.github.io/docfx/). The API pages are
generated from the compiled libraries and their XML comments (`GenerateDocumentationFile` in the projects), the
articles are the Markdown files in `articles`, the guide is imported from the
[GitHub wiki](https://github.com/YAFNET/YAFNET/wiki) (`scripts/import-wiki.mjs`, into `wiki`, not committed).

```bash
# from the repository root: build the libraries with their dependencies into docs/obj/bin
dotnet build yafsrc/YAFNET.Web/YAFNET.Web.csproj -c Release -o docs/obj/bin -p:CopyLocalLockFileAssemblies=true
dotnet build yafsrc/YAFNET.UI/YAFNET.UI.Chat/YAFNET.UI.Chat.csproj -c Release -o docs/obj/bin -p:CopyLocalLockFileAssemblies=true

# the wiki pages (the wiki cloned next to the repository)
node docs/scripts/import-wiki.mjs ../YAFNET.wiki

dotnet tool install -g docfx
docfx docs/docfx.json --serve           # http://localhost:8080
```

The API docs are read from the assemblies and not from the source, because DocFX skips the members of the C# 14
`extension` blocks when it reads the source; the compiler writes them as ordinary extension methods.

The site is published to GitHub Pages by the workflow `.github/workflows/docs.yml`, also after every change of the
wiki (the `gollum` event).
