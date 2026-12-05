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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The avatar tab of Admin > Edit user: a file with the name of an image that is no image is refused, with the files
/// saved in the database the avatar is saved in the table of the users.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Avatar_Refuses_A_Broken_Image_And_Saves_Into_The_Table()
    {
        var userId = await this.RegisterAsync("TablePortrait");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarUpload"] = "true" });

        var page = $"/Admin/EditUser/UsersAvatar?userId={userId}";

        // a file with the name of an image that is no image
        await this.OpenEditUserAsync(userId, admin);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            page,
            "UploadUpdate",
            files: new Dictionary<string, HtmlForms.FormFile> { ["Upload"] = new("broken.png", "no image at all"u8.ToArray(), "image/png") });

        OkPage(response, body);

        body.Should().Contain("The file uploaded is not a proper image file.");
        this.Value($"select Avatar from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>();
        this.Value($"select AvatarImage from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>();

        // the broken image is logged as an error (the TearDown expects none)
        this.Scalar("delete from yaf_EventLog where Description like '%Invalid image file.%'; select 1");

        // saved in the table
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseFileTable"] = "true" });

        try
        {
            await this.OpenEditUserAsync(userId, admin);
            await this.UploadAvatarAsync(admin, page, Image(20, 20));

            this.Value($"select AvatarImage from yaf_User where UserID = {userId}").Should().BeOfType<byte[]>("the avatar is saved in the table");
            this.Value($"select AvatarImageType from yaf_User where UserID = {userId}").Should().Be("image/webp");

            // the image is converted (the png was stored as a png with the type webp)
            var stored = (byte[])this.Value($"select AvatarImage from yaf_User where UserID = {userId}");

            System.Text.Encoding.ASCII.GetString(stored, 8, 4).Should().Be("WEBP", "the stored image is a webp image");

            // a gif (it could not be saved in its own format: "not a proper image file")
            byte[] gif =
            [
                0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00, 0x00, 0x00, 0x00, 0xFF, 0xFF,
                0xFF, 0x21, 0xF9, 0x04, 0x01, 0x00, 0x00, 0x00, 0x00, 0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00,
                0x00, 0x02, 0x02, 0x44, 0x01, 0x00, 0x3B
            ];

            await this.OpenEditUserAsync(userId, admin);

            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                page,
                "UploadUpdate",
                files: new Dictionary<string, HtmlForms.FormFile> { ["Upload"] = new("portrait.gif", gif, "image/gif") });

            OkPage(response, body);
            body.Should().NotContain("The file uploaded is not a proper image file.");
            stored = (byte[])this.Value($"select AvatarImage from yaf_User where UserID = {userId}");
            System.Text.Encoding.ASCII.GetString(stored, 8, 4).Should().Be("WEBP", "the gif is saved as a webp image");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.UseFileTable"] = "false" });
        }
    }
}
