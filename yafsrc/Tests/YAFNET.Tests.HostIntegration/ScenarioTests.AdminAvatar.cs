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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The avatar tab of Admin > Edit user: an avatar of the gallery, an upload into the uploads folder, a file that is
/// not an image and a file over the size limit are refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Chooses_And_Uploads_The_Avatar_Of_A_User()
    {
        var userId = await this.RegisterAsync("Portrayed");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarUpload"] = "true", ["Input.AvatarGallery"] = "true" });

        var page = $"/Admin/EditUser/UsersAvatar?userId={userId}";
        var avatar = $"select Avatar from yaf_User where UserID = {userId}";

        // a local forum can have an avatar of a user with the same id in the uploads folder: it is restored at the end
        var avatarFile = Path.Combine(this.Host.App.Environment.WebRootPath, "uploads", $"{userId}.webp");
        var localAvatar = File.Exists(avatarFile) ? await File.ReadAllBytesAsync(avatarFile) : null;

        File.Delete(avatarFile);

        try
        {
            // an avatar of the gallery
            await this.OpenEditUserAsync(userId, admin);

            var gallery = await GalleryAvatarAsync(admin, page);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                page,
                "Gallery",
                new Dictionary<string, string> { ["AvatarGallery"] = gallery });

            OkPage(response, body);

            this.Value(avatar).Should().Be(gallery, Shorten(body));

            // a small image is saved in the uploads folder
            await this.OpenEditUserAsync(userId, admin);
            await this.UploadAvatarAsync(admin, page, Image(20, 20));

            this.Value(avatar).Should().Be($"/uploads/{userId}.webp");
            File.Exists(avatarFile).Should().BeTrue("the avatar is saved in the uploads folder");

            // a file that is not an image is ignored
            await this.OpenEditUserAsync(userId, admin);

            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                page,
                "UploadUpdate",
                files: new Dictionary<string, HtmlForms.FormFile> { ["Upload"] = new("notes.txt", "not an image"u8.ToArray(), "text/plain") });

            OkPage(response, body);

            this.Value(avatar).Should().Be($"/uploads/{userId}.webp", "the avatar stays");

            // a file over the size limit (that is not resized) is refused
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarSize"] = "10" });

            await this.DeleteAvatarAsAdminAsync(admin, userId, page);

            await this.OpenEditUserAsync(userId, admin);
            await this.UploadAvatarAsync(admin, page, Image(20, 20));

            this.Value(avatar).Should().BeOfType<DBNull>("the too big file is not saved");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarSize"] = "50000" });

            File.Delete(avatarFile);

            if (localAvatar != null)
            {
                await File.WriteAllBytesAsync(avatarFile, localAvatar);
            }
        }
    }

    /// <summary>
    /// Deletes the avatar of a user in Admin > Edit user.
    /// </summary>
    private async Task DeleteAvatarAsAdminAsync(HttpClient admin, int userId, string page)
    {
        await this.OpenEditUserAsync(userId, admin);

        var (response, body) = await HtmlForms.SubmitAsync(admin, page, "DeleteAvatar");

        OkPage(response, body);
    }
}
