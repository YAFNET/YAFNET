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
using System.Net.Http.Json;
using System.Text;

using SkiaSharp;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The checks of the logo upload and the app icons: a file that is too big, an image format the forum does not
/// use (BMP), an image with too many pixels, no file; an svg logo without the icons; the icons with an invalid
/// background color (white) and only by a host admin.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Board_Logo_Upload_Refuses_Files_The_Forum_Can_Not_Use()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Logo = "select Value from yaf_Registry where lower(Name) = 'forumlogo' and BoardID = 1";
        const string TooBig = "The image is too big, at most 5 MB and 5000";
        const string Invalid = "The file is not an image the forum can use";

        var oldLogo = this.Value(Logo);

        async Task<string> UploadAsync(string name, byte[] data, string type, Dictionary<string, string> values = null)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings/UploadLogo",
                form: "form",
                values: values,
                files: new Dictionary<string, HtmlForms.FormFile> { ["file"] = new(name, data, type) });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);

            return body;
        }

        try
        {
            // more than 5 MB
            (await UploadAsync("huge.png", new byte[(5 * 1024 * 1024) + 1], "image/png")).Should().Contain(TooBig);

            // a BMP image: an image, but no format of a logo
            (await UploadAsync("logo.bmp", BmpImage(), "image/bmp")).Should().Contain(Invalid);

            // more than 5000 pixels wide
            (await UploadAsync("wide.png", LogoPng(5001, 1), "image/png")).Should().Contain(TooBig);

            this.Value(Logo).Should().Be(oldLogo, "no logo was saved");

            // an svg logo without the icons
            var body = await UploadAsync(
                "plain.svg",
                Encoding.UTF8.GetBytes("""<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 4 4"><rect width="4" height="4"/></svg>"""),
                "image/svg+xml",
                new Dictionary<string, string> { ["CreateAppIcons"] = "false" });

            this.Value(Logo).Should().Be("plain.svg", body);

            var settings = await admin.GetStringAsync("/Admin/Settings");

            settings.Should().Contain("The logo was uploaded and is now the logo of the board")
                .And.NotContain("the icons cannot be created from it. Upload", "no icons were asked for");

            // the icons with an invalid background color: white
            await UploadAsync("for-icons.png", LogoPng(64, 64), "image/png", new Dictionary<string, string> { ["CreateAppIcons"] = "false" });

            var (response, iconsBody) = await HtmlForms.SubmitDialogAsync(
                admin,
                "/Admin/Settings/CreateIcons",
                new Dictionary<string, string> { ["AppIconBackground"] = "no color" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, iconsBody);

            using var apple = SKBitmap.Decode(Path.Combine(this.Host.App.Environment.WebRootPath, "assets", "apple-icon-180.webp"));

            apple.GetPixel(1, 1).Red.Should().BeGreaterThan(245, "the background is white");
        }
        finally
        {
            await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.BoardLogo"] = "YAFLogo.svg" });

            foreach (var file in new[] { "plain.svg", "for-icons.png" })
            {
                File.Delete(Path.Combine(this.Host.App.Environment.WebRootPath, "images", "Logos", file));
            }
        }
    }

    [Test]
    public async Task A_Board_Admin_Can_Not_Post_The_App_Icons()
    {
        var userId = await this.RegisterAsync("BoardAdminIconsPost");

        this.Scalar(
            $"""
             insert into yaf_UserGroup (UserID, GroupID) values ({userId}, {this.AdministratorsGroupId()});
             insert into yaf_AdminPageUserAccess (UserID, PageName) values ({userId}, 'Admin_Settings');
             select 1
             """);

        using var boardAdmin = await this.SignInAsync("BoardAdminIconsPost");

        var favicon = Path.Combine(this.Host.App.Environment.WebRootPath, "assets", "favicon.ico");
        var before = await File.ReadAllBytesAsync(favicon);

        // the dialog is not shown to a board admin: the post of its script
        var token = (await AntiforgeryAsync(boardAdmin, "/")).First(v => v.Key == "__RequestVerificationToken").Value;

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/BoardLogo/CreateIcons")
        {
            Content = JsonContent.Create(new { AppIconBackground = "#000000" })
        };

        request.Headers.Add("RequestVerificationToken", token);

        using var response = await boardAdmin.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await File.ReadAllBytesAsync(favicon)).Should().Equal(before, "the icons stay");
    }

    [Test]
    public async Task The_App_Icons_That_Can_Not_Be_Written_Are_Reported()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Failed = "The favicon and the app icons could not be created, see the event log.";

        var oldLogo = this.Value("select Value from yaf_Registry where lower(Name) = 'forumlogo' and BoardID = 1")?.ToString();

        // a folder with the name of an icon: the icon can not be written
        var icon = Path.Combine(this.Host.App.Environment.WebRootPath, "assets", "apple-icon-180.webp");
        var saved = $"{icon}.saved";

        File.Move(icon, saved);
        Directory.CreateDirectory(icon);

        try
        {
            // the upload saves the logo, the icons fail
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings/UploadLogo",
                form: "form",
                values: new Dictionary<string, string> { ["CreateAppIcons"] = "true", ["AppIconBackground"] = "#ffffff" },
                files: new Dictionary<string, HtmlForms.FormFile> { ["file"] = new("icons-fail.png", LogoPng(100, 100), "image/png") });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);
            body.Should().Contain("/Admin/Settings", "the logo is saved, the page is loaded again");

            // the page shows the message
            (await admin.GetStringAsync("/Admin/Settings")).Should().Contain("The logo was uploaded").And.Contain(Failed);

            // the icons from the current logo
            (response, body) = await HtmlForms.SubmitDialogAsync(
                admin,
                "/Admin/Settings/CreateIcons",
                new Dictionary<string, string> { ["AppIconBackground"] = "#000000" });

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);
            body.Should().Contain(Failed);

            Convert.ToInt64(this.Scalar("select sum(Occurrences) from yaf_EventLog where Description like '%Creating the app icons failed%'"))
                .Should().BeGreaterThanOrEqualTo(2, "the errors are logged (the same error once, with the number of occurrences)");

            // the errors of the test
            this.errorsBefore = this.EventLogErrors();
        }
        finally
        {
            Directory.Delete(icon);
            File.Move(saved, icon);

            await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Settings",
                "Save",
                new Dictionary<string, string> { ["Input.BoardLogo"] = oldLogo ?? "YAFLogo.svg" });
        }
    }

    /// <summary>
    /// A png image with a red area.
    /// </summary>
    private static byte[] LogoPng(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);

        bitmap.Erase(SKColors.Transparent);

        using (var canvas = new SKCanvas(bitmap))
        {
            using var paint = new SKPaint { Color = SKColors.Red };

            canvas.DrawRect(width / 4f, height / 4f, width / 2f, height / 2f, paint);
        }

        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }

    /// <summary>
    /// A BMP image of 1 x 1 pixel (24 bit).
    /// </summary>
    private static byte[] BmpImage()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);

        // file header
        writer.Write((byte)'B');
        writer.Write((byte)'M');
        writer.Write(58);
        writer.Write(0);
        writer.Write(54);

        // info header
        writer.Write(40);
        writer.Write(1);
        writer.Write(1);
        writer.Write((short)1);
        writer.Write((short)24);
        writer.Write(0);
        writer.Write(4);
        writer.Write(2835);
        writer.Write(2835);
        writer.Write(0);
        writer.Write(0);

        // one blue pixel, padded to 4 bytes
        writer.Write(new byte[] { 255, 0, 0, 0 });

        writer.Flush();

        return stream.ToArray();
    }
}
