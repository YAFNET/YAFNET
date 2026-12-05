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
/// A deleted user takes the files of the album images along.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Deleted_User_Takes_The_Album_Files_Along()
    {
        var userId = await this.RegisterAsync("AlbumLeaver");

        this.Scalar(
            $"""
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({userId}, 'Leaving album', '2026-12-01 10:00:00');
             insert into yaf_UserAlbumImage (AlbumID, Caption, FileName, Bytes, ContentType, Uploaded, Downloads)
             values ((select max(AlbumID) from yaf_UserAlbum), 'Left', 'left.png', 3, 'image/png', '2026-12-01 10:00:00', 0);
             select 1
             """);

        var albumId = this.Scalar($"select AlbumID from yaf_UserAlbum where UserID = {userId}");
        var uploads = Path.Combine(this.Host.App.Environment.WebRootPath, "uploads");

        Directory.CreateDirectory(uploads);

        var albumFile = Path.Combine(uploads, $"{userId}.{albumId}.left.png.yafalbum");

        await File.WriteAllTextAsync(albumFile, "png");

        try
        {
            using var admin = await this.SignInAsync(HostApplication.AdminName);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Users",
                "Delete",
                new Dictionary<string, string> { ["id"] = userId.ToString() });

            OkPage(response, body);

            this.Scalar($"select count(*) from yaf_User where UserID = {userId}").Should().Be(0, Shorten(body));

            File.Exists(albumFile).Should().BeFalse("the file of the album image is deleted with the user");
        }
        finally
        {
            File.Delete(albumFile);
        }
    }
}
