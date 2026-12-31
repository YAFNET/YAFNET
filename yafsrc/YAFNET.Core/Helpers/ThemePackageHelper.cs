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

namespace YAF.Core.Helpers;

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;

using Microsoft.AspNetCore.Http.Features;

using YAF.Core.Services;
using YAF.Types.Objects;

/// <summary>
/// The installed themes: their packages (zip files with the folder of a theme) and the preview of a theme.
/// </summary>
public static partial class ThemePackageHelper
{
    /// <summary>
    /// The default theme.
    /// </summary>
    public const string DefaultTheme = "yaf";

    /// <summary>
    /// The largest theme package (10 MB).
    /// </summary>
    public const int MaxFileSize = 10 * 1024 * 1024;

    /// <summary>
    /// The largest size of the unpacked files (40 MB).
    /// </summary>
    private const int MaxUnpackedSize = 40 * 1024 * 1024;

    /// <summary>
    /// The largest number of files in a package.
    /// </summary>
    private const int MaxFiles = 500;

    /// <summary>
    /// The style sheet every theme needs.
    /// </summary>
    private const string StyleSheet = "bootstrap-forum.min.css";

    /// <summary>
    /// The file with the name, version, author and website of the theme.
    /// </summary>
    private const string PackageFile = "package.json";

    /// <summary>
    /// The session key of the previewed theme.
    /// </summary>
    private const string PreviewSessionKey = "ThemePreview";

    /// <summary>
    /// The mail templates of a theme (the only html files of a package).
    /// </summary>
    private readonly static string[] MailTemplates = ["EmailTemplate.html", "DigestTopicTemplate.html"];

    /// <summary>
    /// The file types of the preview images.
    /// </summary>
    private readonly static string[] PreviewExtensions = [".webp", ".png", ".jpg"];

    /// <summary>
    /// The file types a package can contain (besides the package.json and the mail templates).
    /// </summary>
    private readonly static HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".css", ".scss", ".map", ".md", ".txt", ".png", ".jpg", ".jpeg", ".gif", ".webp", ".svg", ".woff", ".woff2",
        ".ttf", ".otf"
    };

    /// <summary>
    /// Gets the names of the themes included in YAF.NET: an update replaces them, so they can't be replaced or deleted.
    /// </summary>
    public static IReadOnlySet<string> IncludedThemes { get; } = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "bootstrap", "brite", "cerulean", "cosmo", "cyborg", "darkly", "flatly", "journal", "litera", "lumen", "lux",
        "materia", "minty", "morph", "pulse", "quartz", "sandstone", "simplex", "sketchy", "slate", "solar", "spacelab",
        "superhero", "united", "vapor", "versa", DefaultTheme, "yeti", "zephyr"
    };

    /// <summary>
    /// Gets the installed themes, sorted by their name.
    /// </summary>
    /// <param name="themesFolder">The folder of the themes.</param>
    /// <returns>The themes.</returns>
    public static List<ThemePackage> List(string themesFolder)
    {
        return
        [
            .. new DirectoryInfo(themesFolder).GetDirectories()
                .OrderBy(folder => folder.Name, StringComparer.OrdinalIgnoreCase)
                .Select(Read)
        ];
    }

    /// <summary>
    /// Gets the folder of the themes.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>The full path.</returns>
    public static string GetThemesFolder(BoardContext context)
    {
        return Path.Combine(context.Get<BoardInfo>().WebRootPath, "css", "themes");
    }

    /// <summary>
    /// Creates the package of a theme: a zip file with the folder of the theme.
    /// </summary>
    /// <param name="themesFolder">The folder of the themes.</param>
    /// <param name="theme">The name of an installed theme.</param>
    /// <returns>The zip file.</returns>
    public static byte[] CreatePackage(string themesFolder, string theme)
    {
        using var stream = new MemoryStream();

        ZipFile.CreateFromDirectory(
            Path.Combine(themesFolder, theme),
            stream,
            CompressionLevel.Optimal,
            includeBaseDirectory: true);

        return stream.ToArray();
    }

    /// <summary>
    /// Installs a theme package. The files can be in the root of the zip file or in a folder; the name of the theme
    /// is the one of the package.json, else the one of the folder or of the zip file. Missing mail templates are
    /// copied from the default theme (without them the forum can't send mails).
    /// </summary>
    /// <param name="themesFolder">The folder of the themes.</param>
    /// <param name="package">The zip file.</param>
    /// <param name="fileName">The name of the zip file.</param>
    /// <param name="replace">Replace an uploaded theme with the same name.</param>
    /// <returns>
    /// The name of the theme (or the refused file), and the tag of the error message (null when the theme is installed).
    /// </returns>
    public static (string Name, string Error) Install(string themesFolder, byte[] package, string fileName, bool replace)
    {
        Dictionary<string, byte[]> files;
        string folderName;

        try
        {
            // not the stream of the upload, it fails with another exception for files that are too short
            using var stream = new MemoryStream(package);
            using var archive = new ZipArchive(stream, ZipArchiveMode.Read);

            (files, folderName, var refused) = ReadFiles(archive);

            if (refused != null)
            {
                return (refused, "MSG_FILE_TYPE");
            }
        }
        catch (InvalidDataException)
        {
            // no zip file, or a damaged one
            return (null, "MSG_INVALID");
        }

        if (files is null)
        {
            return (null, "MSG_INVALID");
        }

        var name = files.TryGetValue(PackageFile, out var json) ? Parse(json).Name : null;

        // a scope is not part of the name (@company/theme)
        name = name?[(name.LastIndexOf('/') + 1)..];

        if (name.IsNotSet())
        {
            name = folderName.IsSet() ? folderName : Path.GetFileNameWithoutExtension(fileName);
        }

        if (!ValidName().IsMatch(name ?? string.Empty))
        {
            return (name, "MSG_NAME");
        }

        if (IncludedThemes.Contains(name))
        {
            return (name, "MSG_INCLUDED");
        }

        foreach (var template in MailTemplates.Where(template => !files.ContainsKey(template)))
        {
            files[template] = File.ReadAllBytes(Path.Combine(themesFolder, DefaultTheme, template));
        }

        // the names of the folders are case-sensitive on linux
        var existing = new DirectoryInfo(themesFolder).GetDirectories()
            .FirstOrDefault(folder => folder.Name.Equals(name, StringComparison.OrdinalIgnoreCase));

        if (existing != null)
        {
            if (!replace)
            {
                return (existing.Name, "MSG_EXISTS");
            }

            name = existing.Name;
            existing.Delete(true);
        }

        foreach (var (file, content) in files)
        {
            var path = Path.Combine([themesFolder, name, .. file.Split('/')]);

            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, content);
        }

        return (name, null);
    }

    /// <summary>
    /// Deletes an uploaded theme (not a theme included in YAF.NET).
    /// </summary>
    /// <param name="themesFolder">The folder of the themes.</param>
    /// <param name="theme">The name of an installed theme.</param>
    /// <returns><see langword="true"/> if the theme was deleted.</returns>
    public static bool Delete(string themesFolder, string theme)
    {
        if (IncludedThemes.Contains(theme))
        {
            return false;
        }

        Directory.Delete(Path.Combine(themesFolder, theme), true);

        return true;
    }

    /// <summary>
    /// Gets the theme the admin previews in this session.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>The name of the theme, null without a preview.</returns>
    public static string GetPreview(BoardContext context)
    {
        // a session is not available in every request (e.g. of the hubs)
        var session = GetSession(context);

        if (session is null || context.PageData is null)
        {
            return null;
        }

        var theme = session.GetString(PreviewSessionKey);

        // the session is kept after a logout
        return theme.IsSet() && context.IsAdmin && Theme.IsValidTheme(theme) ? theme : null;
    }

    /// <summary>
    /// Starts or ends the preview of a theme.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <param name="theme">The name of the theme, null ends the preview.</param>
    public static void SetPreview(BoardContext context, string theme)
    {
        if (theme is null)
        {
            GetSession(context)?.Remove(PreviewSessionKey);
        }
        else
        {
            GetSession(context)?.SetString(PreviewSessionKey, theme);
        }
    }

    /// <summary>
    /// Gets the session of the request.
    /// </summary>
    /// <param name="context">The board context.</param>
    /// <returns>The session, null without a request or without sessions.</returns>
    private static ISession GetSession(BoardContext context)
    {
        return context.Get<IHttpContextAccessor>().HttpContext?.Features.Get<ISessionFeature>()?.Session;
    }

    /// <summary>
    /// Reads the information of a theme.
    /// </summary>
    /// <param name="folder">The folder of the theme.</param>
    /// <returns>The theme.</returns>
    private static ThemePackage Read(DirectoryInfo folder)
    {
        var files = folder.GetFiles().Select(file => file.Name).ToHashSet(StringComparer.Ordinal);

        var theme = files.Contains(PackageFile)
                        ? Parse(File.ReadAllBytes(Path.Combine(folder.FullName, PackageFile)))
                        : new ThemePackage();

        theme.Name = folder.Name;
        theme.IsIncluded = IncludedThemes.Contains(folder.Name);
        theme.PreviewLight = Array.Find(PreviewExtensions, e => files.Contains($"preview-light{e}")) is { } light
                                 ? $"preview-light{light}"
                                 : null;
        theme.PreviewDark = Array.Find(PreviewExtensions, e => files.Contains($"preview-dark{e}")) is { } dark
                                ? $"preview-dark{dark}"
                                : null;

        return theme;
    }

    /// <summary>
    /// Reads a package.json. Everything in it is optional, an invalid file is the same as no file.
    /// </summary>
    /// <param name="json">The file.</param>
    /// <returns>The information of the theme.</returns>
    private static ThemePackage Parse(byte[] json)
    {
        try
        {
            using var stream = new MemoryStream(json);
            using var document = JsonDocument.Parse(
                stream,
                new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });

            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object)
            {
                return new ThemePackage();
            }

            // the author is "Name <mail> (website)" or an object with the name and the url
            var author = GetText(root, "author");
            string authorUrl = null;

            if (author != null)
            {
                var match = AuthorText().Match(author);

                author = match.Groups["name"].Value.Trim();
                authorUrl = match.Groups["url"].Value;
            }
            else if (root.TryGetProperty("author", out var person) && person.ValueKind == JsonValueKind.Object)
            {
                author = GetText(person, "name");
                authorUrl = GetText(person, "url");
            }

            return new ThemePackage
                   {
                       Name = GetText(root, "name"),
                       Description = GetText(root, "description"),
                       Version = GetText(root, "version"),
                       Author = author,
                       Homepage = GetWebsite(GetText(root, "homepage")) ?? GetWebsite(authorUrl),
                       License = GetText(root, "license")
                   };
        }
        catch (JsonException)
        {
            return new ThemePackage();
        }
    }

    /// <summary>
    /// Gets a text of a json object.
    /// </summary>
    /// <param name="element">The object.</param>
    /// <param name="name">The name of the property.</param>
    /// <returns>The text, null if it is missing, empty or no text.</returns>
    private static string GetText(JsonElement element, string name)
    {
        if (!element.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.String)
        {
            return null;
        }

        var text = value.GetString()!.Trim();

        return text.Length switch
            {
                0 => null,
                > 300 => text[..300],
                _ => text
            };
    }

    /// <summary>
    /// Gets a link that can be shown (no script links).
    /// </summary>
    /// <param name="url">The url.</param>
    /// <returns>The url, null if it is no http or https url.</returns>
    private static string GetWebsite(string url)
    {
        return Uri.TryCreate(url, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
                   ? uri.AbsoluteUri
                   : null;
    }

    /// <summary>
    /// Reads the files of the theme from a zip file: the folder with the style sheet, everything next to that folder
    /// is ignored.
    /// </summary>
    /// <param name="archive">The zip file.</param>
    /// <returns>
    /// The files by their path in the theme (null when the zip file is no theme package), the name of the folder in the
    /// zip file, and the first file that is not allowed.
    /// </returns>
    private static (Dictionary<string, byte[]> Files, string FolderName, string Refused) ReadFiles(ZipArchive archive)
    {
        // zip files of older windows tools have backslashes, folders are entries without a name
        var entries = archive.Entries.Select(entry => (Path: entry.FullName.Replace('\\', '/'), Entry: entry))
            .Where(item => !item.Path.EndsWith('/') && !item.Path.StartsWith("__MACOSX/", StringComparison.Ordinal))
            .ToList();

        var styleSheet = entries.Select(item => item.Path)
            .Where(path => path == StyleSheet || path.EndsWith($"/{StyleSheet}", StringComparison.Ordinal))
            .MinBy(path => path.Count(c => c == '/'));

        if (styleSheet is null)
        {
            return default;
        }

        var root = styleSheet[..^StyleSheet.Length];
        var files = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        var size = 0L;

        foreach (var (path, entry) in entries.Where(item => item.Path.StartsWith(root, StringComparison.Ordinal)))
        {
            var file = path[root.Length..];

            // files of the operating system
            if (Path.GetFileName(file) is ".DS_Store" or "Thumbs.db" or "desktop.ini")
            {
                continue;
            }

            if (!IsAllowed(file))
            {
                return (null, null, file);
            }

            if (!TryReadEntry(entry, MaxUnpackedSize - size, out var content) || files.Count == MaxFiles
                || !files.TryAdd(file, content))
            {
                return default;
            }

            size += content.Length;
        }

        return (files, root.TrimEnd('/').Split('/')[^1], null);
    }

    /// <summary>
    /// Unpacks a file. The size in the zip file can be wrong, so the unpacked bytes are counted.
    /// </summary>
    /// <param name="entry">The entry of the zip file.</param>
    /// <param name="maxSize">The largest size.</param>
    /// <param name="content">The file.</param>
    /// <returns><see langword="false"/> if the file is too big.</returns>
    private static bool TryReadEntry(ZipArchiveEntry entry, long maxSize, out byte[] content)
    {
        content = [];

        using var stream = entry.Open();
        using var memory = new MemoryStream();

        var buffer = new byte[81920];
        int read;

        while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
        {
            if (memory.Length + read > maxSize)
            {
                return false;
            }

            memory.Write(buffer, 0, read);
        }

        content = memory.ToArray();

        return true;
    }

    /// <summary>
    /// Checks a file of a package: a path inside of the theme folder and a file type a theme needs. Other html files
    /// and scripts would run on the website of the forum.
    /// </summary>
    /// <param name="file">The path in the theme.</param>
    /// <returns><see langword="true"/> if the file can be installed.</returns>
    private static bool IsAllowed(string file)
    {
        if (!Array.TrueForAll(file.Split('/'), part => ValidPathPart().IsMatch(part)))
        {
            return false;
        }

        return file is PackageFile or "LICENSE" or "NOTICE" || MailTemplates.Contains(file)
                                                            || AllowedExtensions.Contains(Path.GetExtension(file));
    }

    /// <summary>
    /// The name of a theme.
    /// </summary>
    /// <returns>The regex.</returns>
    [GeneratedRegex(@"\A[A-Za-z0-9][A-Za-z0-9_-]{0,49}\z")]
    private static partial Regex ValidName();

    /// <summary>
    /// A file or folder name in a package: no parent folder, no drive, no hidden file.
    /// </summary>
    /// <returns>The regex.</returns>
    [GeneratedRegex(@"\A[A-Za-z0-9_@-][A-Za-z0-9_@ .()+-]*(?<![ .])\z")]
    private static partial Regex ValidPathPart();

    /// <summary>
    /// The author of a package.json: Name &lt;mail&gt; (website).
    /// </summary>
    /// <returns>The regex.</returns>
    [GeneratedRegex(@"\A(?<name>[^<(]*)(<[^>]*>)?\s*(\((?<url>[^)]*)\))?")]
    private static partial Regex AuthorText();
}
