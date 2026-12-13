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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */
namespace YAF.Tests.HostIntegration;

using System.IO;

using SkiaSharp;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The avatar tab of Admin > Edit user: the tab and its buttons need the opened editor, an avatar that is not in the
/// gallery is refused, an avatar of the avatars folder that no longer exists is shown as the letter avatar, the tab
/// without the gallery, and a second upload with a long file name replaces the first file.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Avatar_Tab_Checks()
    {
        var userId = await this.RegisterAsync("AvatarTabUser");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarUpload"] = "true", ["Input.AvatarGallery"] = "true" });

        var page = $"/Admin/EditUser/UsersAvatar?userId={userId}";
        var avatar = $"select Avatar from yaf_User where UserID = {userId}";
        var avatarFile = Path.Combine(this.Host.App.Environment.WebRootPath, "uploads", $"{userId}.webp");

        // without the opened editor the tab and its buttons go to the editor
        using (var tab = await admin.GetAsync(page))
        {
            tab.Headers.Location!.OriginalString.Should().BeEquivalentTo($"/Admin/EditUser/{userId}", "the tab needs the editor");
        }

        var form = await AntiforgeryAsync(admin, "/Admin/Admin");

        form["Input.UserId"] = userId.ToString();
        form["AvatarGallery"] = "/images/Avatars/any.png";

        foreach (var handler in new[] { "DeleteAvatar", "Gallery", "UploadUpdate" })
        {
            using var content = new FormUrlEncodedContent(form);
            using var response = await admin.PostAsync($"/Admin/EditUser/UsersAvatar?handler={handler}", content);

            response.Headers.Location!.OriginalString.Should().BeEquivalentTo($"/Admin/EditUser/{userId}", handler);
        }

        this.Value(avatar).Should().BeOfType<DBNull>("nothing was changed");

        try
        {
            // an avatar that is not one of the gallery is refused
            await this.OpenEditUserAsync(userId, admin);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                page,
                "Gallery",
                new Dictionary<string, string> { ["AvatarGallery"] = "/images/Avatars/../../web.config" });

            OkPage(response, body);

            this.Value(avatar).Should().BeOfType<DBNull>("only an avatar of the gallery is saved");

            // an avatar of the avatars folder that no longer exists: the letter avatar
            this.Scalar($"update yaf_User set Avatar = '/images/Avatars/removed-avatar.png' where UserID = {userId}; select 1");

            await this.OpenEditUserAsync(userId, admin);

            (_, body) = await HtmlForms.GetAsync(admin, page);

            body.Should().Contain("GetTextAvatar").And.NotContain("removed-avatar.png");

            // without the gallery the tab has no gallery
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarGallery"] = "false" });

            await this.OpenEditUserAsync(userId, admin);

            (_, body) = await HtmlForms.GetAsync(admin, page);

            body.Should().NotContain("name=\"AvatarGallery\"").And.Contain("name=\"Upload\"");

            // the second upload replaces the file of the first, a long file name is no problem
            var longName = $"{new string('a', 300)}.png";

            foreach (var size in new[] { 20, 30 })
            {
                await this.OpenEditUserAsync(userId, admin);

                (response, body) = await HtmlForms.SubmitAsync(
                    admin,
                    page,
                    "UploadUpdate",
                    files: new Dictionary<string, HtmlForms.FormFile> { ["Upload"] = new(longName, Image(size, size), "image/png") });

                OkPage(response, body);
            }

            this.Value(avatar).Should().Be($"/uploads/{userId}.webp");

            using var saved = SKBitmap.Decode(avatarFile);

            saved.Width.Should().Be(30, "the file of the second upload");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarGallery"] = "true" });

            File.Delete(avatarFile);
        }
    }
}
