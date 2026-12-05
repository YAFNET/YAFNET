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

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Objects;

/// <summary>
/// The avatar upload with a folder per board (MultiBoardFolders): the path of the uploads folder has a "/" and the check
/// of the path compared it with the path with "\" on Windows, the upload failed.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Avatar_Upload_With_A_Folder_Per_Board()
    {
        var userId = await this.RegisterAsync("BoardFolderPainter");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AvatarUpload"] = "true" });

        var configuration = this.Host.App.Services.GetRequiredService<IOptions<BoardConfiguration>>().Value;

        // the folder of the board (board 1)
        var uploads = Path.Combine(this.Host.App.Environment.WebRootPath, "1", "uploads");
        var avatarFile = Path.Combine(uploads, $"{userId}.webp");

        // the folders of the board (a board folder has its own images)
        Directory.CreateDirectory(uploads);
        Directory.CreateDirectory(Path.Combine(this.Host.App.Environment.WebRootPath, "1", "images", "Avatars"));

        configuration.MultiBoardFolders = true;

        try
        {
            using var member = await this.SignInAsync("BoardFolderPainter");

            await this.UploadAvatarAsync(member, "/Profile/EditAvatar", Image(20, 20));

            this.Value($"select Avatar from yaf_User where UserID = {userId}").Should().Be($"/1/uploads/{userId}.webp", "the avatar is saved by the member");
            File.Exists(avatarFile).Should().BeTrue("the avatar is in the uploads folder of the board");

            File.Delete(avatarFile);
            this.Scalar($"update yaf_User set Avatar = null where UserID = {userId}; select 1");

            await this.OpenEditUserAsync(userId, admin);

            await this.UploadAvatarAsync(admin, $"/Admin/EditUser/UsersAvatar?userId={userId}", Image(20, 20));

            this.Value($"select Avatar from yaf_User where UserID = {userId}").Should().Be($"/1/uploads/{userId}.webp", "the avatar is saved by the admin");
            File.Exists(avatarFile).Should().BeTrue("the avatar of the admin is in the uploads folder of the board");
        }
        finally
        {
            configuration.MultiBoardFolders = false;

            Directory.Delete(Path.Combine(this.Host.App.Environment.WebRootPath, "1"), true);

            // a failed upload is logged (the TearDown expects no error)
            this.Scalar("delete from yaf_EventLog where Description like '%Access denied%'; select 1");
        }
    }
}
