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

using AngleSharp.Html.Parser;

using SkiaSharp;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Constants;

/// <summary>
/// The avatar of a user: uploaded by the user and by an admin (into the uploads folder or the database, resized when
/// it is too big), chosen from the gallery and deleted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_And_Admin_Change_The_Avatar()
    {
        var userId = await this.RegisterAsync("Painter");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarUpload"] = "true", ["Input.AvatarGallery"] = "true" });

        // the uploads folder is the one of the web root of the host
        var avatarFile = Path.Combine(this.Host.App.Environment.WebRootPath, "uploads", $"{userId}.webp");

        try
        {
            using var member = await this.SignInAsync("Painter");

            // a small image is saved as it is, in the uploads folder
            await this.UploadAvatarAsync(member, "/Profile/EditAvatar", Image(20, 20));

            this.Value($"select Avatar from yaf_User where UserID = {userId}").Should().Be($"/uploads/{userId}.webp");
            File.Exists(avatarFile).Should().BeTrue("the avatar is saved in the uploads folder");

            // a big image is resized
            await this.UploadAvatarAsync(member, "/Profile/EditAvatar", Image(800, 600));

            File.Exists(avatarFile).Should().BeTrue("the resized avatar is saved in the uploads folder");

            var (response, body) = await HtmlForms.SubmitAsync(member, "/Profile/EditAvatar", "DeleteAvatar");

            OkPage(response, body);

            this.Value($"select Avatar from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>(Shorten(body));
            File.Exists(avatarFile).Should().BeFalse("the file of the avatar is deleted");

            // an avatar of the gallery
            var gallery = await GalleryAvatarAsync(member, "/Profile/EditAvatar");

            (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditAvatar",
                "Gallery",
                new Dictionary<string, string> { ["AvatarGallery"] = gallery });

            OkPage(response, body);

            this.Value($"select Avatar from yaf_User where UserID = {userId}").Should().Be(gallery, Shorten(body));

            // the admin uploads a big image for the user into the uploads folder: resized
            await this.OpenEditUserAsync(userId, admin);

            await this.UploadAvatarAsync(admin, $"/Admin/EditUser/UsersAvatar?userId={userId}", Image(800, 600));

            this.Value($"select Avatar from yaf_User where UserID = {userId}").Should().Be($"/uploads/{userId}.webp");

            using (var saved = SKBitmap.Decode(avatarFile))
            {
                saved.Width.Should().BeLessThan(800, "the admin saves the resized image");
            }

            // the admin uploads an avatar for the user into the database
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseFileTable"] = "true" });

            await this.OpenEditUserAsync(userId, admin);

            await this.UploadAvatarAsync(admin, $"/Admin/EditUser/UsersAvatar?userId={userId}", Image(800, 600));

            this.Scalar($"select count(*) from yaf_User where UserID = {userId} and AvatarImage is not null")
                .Should().Be(1, "the avatar is saved in the database");

            await this.OpenEditUserAsync(userId, admin);

            (response, body) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditUser/UsersAvatar?userId={userId}", "DeleteAvatar");

            OkPage(response, body);

            this.Scalar($"select count(*) from yaf_User where UserID = {userId} and AvatarImage is not null")
                .Should().Be(0, $"the avatar is deleted: {Shorten(body)}");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseFileTable"] = "false" });
        }
    }

    [Test]
    public async Task Avatar_Upload_Refuses_Wrong_Files()
    {
        var userId = await this.RegisterAsync("WrongPainter");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarUpload"] = "true" });

        using var member = await this.SignInAsync("WrongPainter");

        async Task<string> UploadAsync(HtmlForms.FormFile file)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditAvatar",
                "UploadUpdate",
                files: file is null ? null : new Dictionary<string, HtmlForms.FormFile> { ["Upload"] = file });

            OkPage(response, body);

            return body;
        }

        const string Avatar = "select count(*) from yaf_User where UserID = {0} and (Avatar is not null or AvatarImage is not null)";

        try
        {
            (await UploadAsync(null)).Should().Contain("Select an image to upload.");
            (await UploadAsync(new HtmlForms.FormFile("me.txt", Image(20, 20), "text/plain"))).Should().Contain("not a proper image file");
            (await UploadAsync(new HtmlForms.FormFile("me.png", [1, 2, 3, 4], "image/png"))).Should().Contain("not a proper image file");

            // the broken image is logged as an error (the TearDown expects none)
            this.Scalar("delete from yaf_EventLog where Description like '%Invalid image file.%'; select 1");

            // a small file that is too big
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarSize"] = "10" });

            (await UploadAsync(new HtmlForms.FormFile("me.png", Image(20, 20), "image/png"))).Should().Contain("more than 10 bytes.");

            this.Scalar(string.Format(Avatar, userId)).Should().Be(0, "no avatar is saved");

            // a small image in the database
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarSize"] = "50000", ["Input.UseFileTable"] = "true" });

            await UploadAsync(new HtmlForms.FormFile("me.png", Image(20, 20), "image/png"));

            this.Scalar($"select count(*) from yaf_User where UserID = {userId} and AvatarImage is not null")
                .Should().Be(1, "the avatar is saved in the database");

            // a too large image in the database is resized
            (await UploadAsync(new HtmlForms.FormFile("big.png", Image(800, 600), "image/png"))).Should().Contain("The image was resized to fit.");

            var stored = (byte[])this.Value($"select AvatarImage from yaf_User where UserID = {userId}");

            using (var resized = SKBitmap.Decode(stored))
            {
                resized.Width.Should().BeLessThan(800, "the resized image is saved");
            }

            this.Value($"select AvatarImageType from yaf_User where UserID = {userId}").Should().Be("image/webp");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseFileTable"] = "false", ["Input.AvatarSize"] = "50000" });
        }
    }

    [Test]
    [Description("The host chooses the generated avatar of users without an avatar, the page shows every style")]
    public async Task Host_Changes_The_Generated_Avatar_Style()
    {
        var userId = await this.RegisterAsync("Faceless");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var avatar = $"/api/Avatar/GetTextAvatar?userId={userId}";

        try
        {
            // a guest without cookies (the output cache only keeps the responses of guests)
            using (var guest = this.Host.CreateBrowser())
            {
                var (response, svg) = await HtmlForms.GetAsync(guest, avatar);

                response.Content.Headers.ContentType!.MediaType.Should().Be("image/svg+xml");
                svg.Should().Contain("<text", "the initials are the default");
            }

            var (_, page) = await HtmlForms.GetAsync(admin, "/Admin/HostSettings/Avatars");

            var document = await new HtmlParser().ParseDocumentAsync(page);

            document.QuerySelectorAll("select[name='Input.AvatarStyle'] option").Select(o => o.GetAttribute("value"))
                .Should().Equal(Enum.GetValues<AvatarStyle>().Select(s => ((int)s).ToString()));
            document.QuerySelectorAll(".avatar-style-preview img").Select(i => i.GetAttribute("src"))
                .Should().HaveCount(Enum.GetValues<AvatarStyle>().Length)
                .And.OnlyContain(src => src.Contains("GetTextAvatar") && src.Contains("style="));

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarStyle"] = "1" });

            using (var guest = this.Host.CreateBrowser())
            {
                var (_, svg) = await HtmlForms.GetAsync(guest, avatar);

                svg.Should().NotContain("<text", "the cached avatar of the old style is removed").And.Contain("#f0f0f0");
            }
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarStyle"] = "0" });
        }
    }

    /// <summary>
    /// Changes host settings.
    /// </summary>
    private async Task HostSettingsAsync(HttpClient admin, Dictionary<string, string> values)
    {
        var (response, body) = await HtmlForms.SubmitAsync(admin, "/Admin/HostSettings", "Save", values);

        OkPage(response, body);
    }

    /// <summary>
    /// Uploads an avatar with the upload form of the page.
    /// </summary>
    private async Task UploadAvatarAsync(HttpClient browser, string page, byte[] image)
    {
        var (response, body) = await HtmlForms.SubmitAsync(
            browser,
            page,
            "UploadUpdate",
            files: new Dictionary<string, HtmlForms.FormFile> { ["Upload"] = new("me.png", image, "image/png") });

        OkPage(response, body);
    }

    /// <summary>
    /// The first avatar of the gallery of the page.
    /// </summary>
    private async static Task<string> GalleryAvatarAsync(HttpClient browser, string page)
    {
        var (_, html) = await HtmlForms.GetAsync(browser, page);

        var document = await new HtmlParser().ParseDocumentAsync(html);

        var option = document.QuerySelectorAll("select[name=AvatarGallery] option")
            .Select(o => o.GetAttribute("value"))
            .FirstOrDefault(v => !string.IsNullOrEmpty(v));

        option.Should().NotBeNull("the gallery has avatars");

        return option;
    }

    /// <summary>
    /// A PNG image of the size.
    /// </summary>
    private static byte[] Image(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);

        bitmap.Erase(SKColors.CornflowerBlue);

        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);

        return data.ToArray();
    }
}
