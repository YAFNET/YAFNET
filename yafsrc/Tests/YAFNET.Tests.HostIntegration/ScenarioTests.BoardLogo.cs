/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed to the Apache Software Foundation (ASF) under one
 * or more contributor license agreements.  See the NOTICE file
 * distributed with this work for additional information
 * regarding copyright ownership.  The ASF licenses this file
 * to you under the Apache License, Version 2.0 (the
 * "License"); you may not use this file except in compliance
 * with the License.  You may obtain a copy of the License at

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */
namespace YAF.Tests.HostIntegration;

using System.IO;
using System.Text;

using SkiaSharp;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The dialog "Upload logo" of Admin > Board Settings: the logo is saved in the logos folder and becomes the logo of
/// the board, the favicon and the app icons are created from it in the assets folder; files that are no images are
/// refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Uploads_A_Board_Logo_And_Creates_The_App_Icons()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Logo = "select Value from yaf_Registry where lower(Name) = 'forumlogo' and BoardID = 1";

        var webRoot = this.Host.App.Environment.WebRootPath;
        var favicon = Path.Combine(webRoot, "assets", "favicon.ico");
        var splash = Path.Combine(webRoot, "assets", "apple-splash-1136-640.webp");

        var oldFavicon = await File.ReadAllBytesAsync(favicon);
        var oldLogo = this.Value(Logo);

        try
        {
            // a file that is no image is refused, the logo stays
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings/UploadLogo",
                form: "form",
                files: new Dictionary<string, HtmlForms.FormFile>
                       {
                           ["file"] = new("logo.png", Encoding.UTF8.GetBytes("<svg onload='alert(1)'/>"), "image/png")
                       });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);
            body.Should().Contain("The file is not an image the forum can use");
            this.Value(Logo).Should().Be(oldLogo);

            // a logo with the app icons on a dark background
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings/UploadLogo",
                form: "form",
                values: new Dictionary<string, string> { ["AppIconBackground"] = "#102030" },
                files: new Dictionary<string, HtmlForms.FormFile>
                       {
                           ["file"] = new("My Forum Logo!.png", LogoImage(300, 100), "image/png")
                       });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);

            this.Value(Logo).Should().Be("My-Forum-Logo.png", body);
            File.Exists(Path.Combine(webRoot, "images", "Logos", "My-Forum-Logo.png")).Should().BeTrue();

            var newFavicon = await File.ReadAllBytesAsync(favicon);

            newFavicon.Should().NotEqual(oldFavicon, "the favicon is created from the logo");
            newFavicon.Take(4).Should().Equal(0, 0, 1, 0);

            using var splashImage = SKBitmap.Decode(splash);

            splashImage.Width.Should().Be(1136);
            splashImage.Height.Should().Be(640);
            var corner = splashImage.GetPixel(2, 2);

            // the background of the start screen (WebP is lossy)
            Math.Abs(corner.Red - 0x10).Should().BeLessThan(8);
            Math.Abs(corner.Green - 0x20).Should().BeLessThan(8);
            Math.Abs(corner.Blue - 0x30).Should().BeLessThan(8);

            // the links of the icons get a new version
            var page = await admin.GetStringAsync("/");

            page.Should().Contain("assets/favicon.ico?v=");
        }
        finally
        {
            // the default logo again
            await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.BoardLogo"] = "YAFLogo.svg" });
        }
    }

    [Test]
    public async Task Admin_Creates_The_App_Icons_From_The_Current_Logo()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var favicon = Path.Combine(this.Host.App.Environment.WebRootPath, "assets", "favicon.ico");

        try
        {
            // the svg logo of YAF.NET can not be used, the dialog says so and has no create button
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.BoardLogo"] = "YAFLogo.svg" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);

            var dialog = await admin.GetStringAsync("/Admin/Settings/CreateIcons");

            dialog.Should().Contain("The current logo is not a PNG, JPG, GIF or WebP image");
            dialog.Should().NotContain("data-bs-save=\"modal\"");

            (response, body) = await HtmlForms.SubmitDialogAsync(admin, "/Admin/Settings/CreateIcons");

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);
            body.Should().Contain("The current logo is not a PNG, JPG, GIF or WebP image");

            // a png logo without the icons, then the icons from it
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings/UploadLogo",
                form: "form",
                values: new Dictionary<string, string> { ["CreateAppIcons"] = "false" },
                files: new Dictionary<string, HtmlForms.FormFile>
                       {
                           ["file"] = new("current.png", LogoImage(200, 200), "image/png")
                       });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);

            var before = await File.ReadAllBytesAsync(favicon);

            (response, body) = await HtmlForms.SubmitDialogAsync(
                admin,
                "/Admin/Settings/CreateIcons",
                new Dictionary<string, string> { ["AppIconBackground"] = "#000000" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);
            body.Should().Contain("/Admin/Settings", "the page is loaded again");

            (await File.ReadAllBytesAsync(favicon)).Should().NotEqual(before, "the favicon is created from the logo");

            using var apple = SKBitmap.Decode(Path.Combine(this.Host.App.Environment.WebRootPath, "assets", "apple-icon-180.webp"));

            apple.GetPixel(1, 1).Red.Should().BeLessThan(8, "the black background");
        }
        finally
        {
            await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.BoardLogo"] = "YAFLogo.svg" });
        }
    }

    [Test]
    public async Task An_Uploaded_Svg_Logo_Is_Saved_Without_Scripts()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Logo = "select Value from yaf_Registry where lower(Name) = 'forumlogo' and BoardID = 1";

        var svg = """
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 10 10" onload="alert(1)">
              <script>alert(2)</script><rect width="10" height="10" fill="#f00"/>
            </svg>
            """;

        try
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings/UploadLogo",
                form: "form",
                files: new Dictionary<string, HtmlForms.FormFile>
                       {
                           ["file"] = new("vector logo.svg", Encoding.UTF8.GetBytes(svg), "image/svg+xml")
                       });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);

            this.Value(Logo).Should().Be("vector-logo.svg", body);

            var saved = await File.ReadAllTextAsync(
                Path.Combine(this.Host.App.Environment.WebRootPath, "images", "Logos", "vector-logo.svg"));

            saved.Should().Contain("<rect").And.NotContain("alert").And.NotContain("script");

            // the icons can not be created from an svg logo, the page says so
            var settings = await admin.GetStringAsync("/Admin/Settings");

            settings.Should().Contain("The current logo is not a PNG, JPG, GIF or WebP image");

            // an svg file opened on its own runs no scripts
            using var file = await admin.GetAsync("/images/Logos/vector-logo.svg");

            file.StatusCode.Should().Be(HttpStatusCode.OK);
            file.Headers.GetValues("Content-Security-Policy").Single().Should().Contain("default-src 'none'").And.Contain("sandbox");
            file.Headers.GetValues("X-Content-Type-Options").Single().Should().Be("nosniff");
        }
        finally
        {
            await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.BoardLogo"] = "YAFLogo.svg" });
        }
    }

    [Test]
    public async Task Only_Host_Admins_Create_The_App_Icons()
    {
        var userId = await this.RegisterAsync("BoardAdminIcons");

        // an admin of the board (no host admin) with the access to the board settings
        this.Scalar(
            $"""
             insert into yaf_UserGroup (UserID, GroupID) values ({userId}, {this.AdministratorsGroupId()});
             insert into yaf_AdminPageUserAccess (UserID, PageName) values ({userId}, 'Admin_Settings');
             select 1
             """);

        using var boardAdmin = await this.SignInAsync("BoardAdminIcons");

        (await boardAdmin.GetAsync("/Admin/Settings/CreateIcons")).StatusCode.Should().NotBe(HttpStatusCode.OK);

        var settings = await boardAdmin.GetStringAsync("/Admin/Settings");

        settings.Should().NotContain("id=\"CreateIcons\"");
        settings.Should().Contain("id=\"UploadLogo\"");
    }

    [Test]
    public async Task The_Dark_Logo_Is_Shown_In_The_Dark_Mode()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var logos = Path.Combine(this.Host.App.Environment.WebRootPath, "images", "Logos");
        var noDarkLogo = Path.Combine(logos, "NoDarkLogo.svg");

        File.Copy(Path.Combine(logos, "YAFLogo.svg"), noDarkLogo, true);

        try
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.BoardLogo"] = "YAFLogo.svg" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);

            // YAFLogo-dark.svg next to YAFLogo.svg: both images, the css shows one of them
            var page = await admin.GetStringAsync("/");

            page.Should().Contain("class=\"my-3 img-fluid board-logo-light\"");
            page.Should().Contain("/YAFLogo-dark.svg\" class=\"my-3 img-fluid board-logo-dark\"");

            // the dark logo is no logo of its own in the list of the board settings
            var settings = await admin.GetStringAsync("/Admin/Settings");

            settings.Should().Contain("<option value=\"YAFLogo.svg\"");
            settings.Should().Contain("<option value=\"NoDarkLogo.svg\"");
            settings.Should().NotContain("<option value=\"YAFLogo-dark.svg\"");

            // a logo without a dark logo: one image
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.BoardLogo"] = "NoDarkLogo.svg" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);

            page = await admin.GetStringAsync("/");

            page.Should().Contain("/NoDarkLogo.svg\" class=\"my-3 img-fluid\"");
            page.Should().NotContain("board-logo-dark\"");
        }
        finally
        {
            await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.BoardLogo"] = "YAFLogo.svg" });

            File.Delete(noDarkLogo);
        }
    }

    /// <summary>
    /// A logo: a red bar on a transparent background.
    /// </summary>
    private static byte[] LogoImage(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);

        bitmap.Erase(SKColors.Transparent);

        using (var canvas = new SKCanvas(bitmap))
        {
            using var paint = new SKPaint { Color = SKColors.Red };

            canvas.DrawRect(10, 10, width - 20, height - 20, paint);
        }

        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }
}
