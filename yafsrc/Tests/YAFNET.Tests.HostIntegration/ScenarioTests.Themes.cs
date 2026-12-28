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
using System.IO.Compression;
using System.Text;

using YAF.Core.Helpers;
using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Themes: the themes with their information, the preview, the download, the upload and the theme of the board.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Manages_The_Themes()
    {
        const string BoardTheme = "select Value from yaf_Registry where lower(Name) = 'theme' and BoardID = 1";

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var guest = this.Host.CreateBrowser();

        var folder = Path.Combine(this.Host.App.Environment.WebRootPath, "css", "themes");
        var oldTheme = $"{this.Value(BoardTheme) ?? "yaf"}";

        // every theme of the release is listed and known as an included theme
        Directory.GetDirectories(folder).Select(Path.GetFileName).Should().BeEquivalentTo(ThemePackageHelper.IncludedThemes);

        var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/Themes");

        OkPage(response, body);

        foreach (var theme in ThemePackageHelper.IncludedThemes)
        {
            body.Should().Contain($"data-theme-name=\"{theme}\"");
        }

        body.Should().Contain("Thomas Park").And.Contain("https://bootswatch.com/cosmo/");

        try
        {
            // the preview is only shown to the admin
            (response, body) = await this.PostThemeAsync(admin, "Preview", "cosmo");

            OkPage(response, body);
            body.Should().Contain("/css/themes/cosmo/bootstrap-forum.min.css").And.Contain("id=\"ThemePreview\"");
            (await guest.GetStringAsync("/")).Should().NotContain("/css/themes/cosmo/").And.NotContain("ThemePreview");
            (this.Value(BoardTheme) ?? "yaf").Should().Be(oldTheme);

            (response, body) = await HtmlForms.SubmitAsync(admin, "/", "EndPreview");

            OkPage(response, body);
            body.Should().NotContain("/css/themes/cosmo/bootstrap-forum.min.css").And.NotContain("id=\"ThemePreview\"");

            // the theme of the board
            (response, body) = await this.PostThemeAsync(admin, "Set", "darkly");

            OkPage(response, body);
            this.Value(BoardTheme).Should().Be("darkly");
            (await guest.GetStringAsync("/")).Should().Contain("/css/themes/darkly/bootstrap-forum.min.css");

            // the download, with a new name it can be uploaded
            using var download = await admin.GetAsync("/Admin/Themes/Download?theme=cosmo");

            download.StatusCode.Should().Be(HttpStatusCode.OK);
            download.Content.Headers.ContentType!.MediaType.Should().Be("application/zip");

            using var notFound = await admin.GetAsync("/Admin/Themes/Download?theme=..%2F..%2Flanguages");

            notFound.IsSuccessStatusCode.Should().BeFalse();

            var package = await download.Content.ReadAsByteArrayAsync();

            (await this.UploadThemeAsync(admin, package)).Should().Contain("cosmo is included in YAF.NET");

            package = RenamePackage(package, "my-cosmo");

            (await this.UploadThemeAsync(admin, package)).Should().Contain("/Admin/Themes");
            File.Exists(Path.Combine(folder, "my-cosmo", "bootstrap-forum.min.css")).Should().BeTrue();

            (await this.UploadThemeAsync(admin, package)).Should().Contain("my-cosmo already exists");
            (await this.UploadThemeAsync(admin, Encoding.UTF8.GetBytes("no zip"))).Should().Contain("not a theme package");

            // the mail templates opened as a page run no scripts
            using var template = await guest.GetAsync("/css/themes/my-cosmo/EmailTemplate.html");

            template.Headers.GetValues("Content-Security-Policy").Single().Should().Contain("sandbox");

            // included themes can not be deleted, uploaded themes can
            await this.PostThemeAsync(admin, "Delete", "my-cosmo", "/Admin/Themes");

            Directory.Exists(Path.Combine(folder, "my-cosmo")).Should().BeFalse();

            // members have no access
            await this.RegisterAsync("ThemeMember");

            using var member = await this.SignInAsync("ThemeMember");

            (_, body) = await HtmlForms.GetAsync(member, "/Admin/Themes");

            body.Should().NotContain("data-theme-name");
        }
        finally
        {
            await this.PostThemeAsync(admin, "Set", oldTheme);
        }

        (this.Value(BoardTheme) ?? "yaf").Should().Be(oldTheme);
    }

    private Task<(HttpResponseMessage Response, string Body)> PostThemeAsync(
        HttpClient admin,
        string handler,
        string theme,
        string page = "/Admin/Themes")
    {
        return HtmlForms.SubmitAsync(
            admin,
            page,
            handler,
            button: b => b.GetAttribute("formaction")?.EndsWith($"theme={theme}", StringComparison.Ordinal) == true);
    }

    private async Task<string> UploadThemeAsync(HttpClient admin, byte[] package)
    {
        var (response, body) = await HtmlForms.SubmitAsync(
                                   admin,
                                   "/Admin/Themes/Upload",
                                   form: "form",
                                   files: new Dictionary<string, HtmlForms.FormFile>
                                          {
                                              ["file"] = new("theme.zip", package, "application/zip")
                                          });

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);

        return body;
    }

    private static byte[] RenamePackage(byte[] package, string name)
    {
        using var stream = new MemoryStream();

        stream.Write(package);

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Update, true))
        {
            var entry = archive.Entries.Single(e => e.Name == "package.json");
            var path = entry.FullName;

            entry.Delete();

            using var writer = new StreamWriter(archive.CreateEntry(path).Open());

            writer.Write($$"""{ "name": "{{name}}", "version": "1.0.0" }""");
        }

        return stream.ToArray();
    }
}
