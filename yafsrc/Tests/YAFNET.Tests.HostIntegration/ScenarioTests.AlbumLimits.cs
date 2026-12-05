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
/// The images of an album: a file that is not an image, an image that is too big, the name of a file with a path,
/// a long name and the same name twice, the limits of the images and of the albums
/// of the member.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Uploads_Album_Images_Within_The_Limits()
    {
        var userId = await this.RegisterAsync("Albumist");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        // one album with three images for every role and rank (the limits are restored at the end)
        var restore = string.Join(
            ";",
            this.Value("select group_concat('update yaf_Group set UsrAlbums = ' || UsrAlbums || ', UsrAlbumImages = ' || UsrAlbumImages || ' where GroupID = ' || GroupID, ';') from yaf_Group"),
            this.Value("select group_concat('update yaf_Rank set UsrAlbums = ' || UsrAlbums || ', UsrAlbumImages = ' || UsrAlbumImages || ' where RankID = ' || RankID, ';') from yaf_Rank"));

        this.Scalar("update yaf_Group set UsrAlbums = 1, UsrAlbumImages = 3; update yaf_Rank set UsrAlbums = 0, UsrAlbumImages = 0; select 1");

        using var member = await this.SignInAsync("Albumist");

        async Task<string> UploadAsync(string album, string fileName, byte[] content = null, string contentType = "image/png")
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                $"/EditAlbumImages/{album}",
                "Upload",
                new Dictionary<string, string> { ["AlbumTitle"] = "Limits" },
                files: new Dictionary<string, HtmlForms.FormFile> { ["ImageFiles"] = new(fileName, content ?? Png, contentType) });

            OkPage(response, body);

            return body;
        }

        async Task<string> DirectUploadAsync(string page, string url, string fileName)
        {
            var token = await AntiforgeryAsync(member, page);

            using var content = new MultipartFormDataContent();

            foreach (var (key, value) in token)
            {
                content.Add(new StringContent(value), key);
            }

            var image = new ByteArrayContent(Png);

            image.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("image/png");
            content.Add(image, "ImageFiles", fileName);

            using var response = await member.PostAsync(url, content);

            return await response.Content.ReadAsStringAsync();
        }

        var albums = $"select count(*) from yaf_UserAlbum where UserID = {userId}";

        try
        {
            // not an image
            (await UploadAsync("new", "setup.exe", contentType: "application/octet-stream"))
                .Should().Contain(@"exe\u0027 is not an allowed file type for upload.");

            this.Scalar(albums).Should().Be(0, "nothing is saved");

            // too big
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AlbumImagesSizeMax"] = "10" });

            try
            {
                (await UploadAsync("new", "big.png")).Should().Contain("You cannot upload images that big.");
            }
            finally
            {
                await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.AlbumImagesSizeMax"] = "0" });
            }

            this.Scalar(albums).Should().Be(0, "no empty album is left");

            // a name with a path, the same name, a long name
            await UploadAsync("new", @"C:\photos\image.png");

            var albumId = this.Scalar($"select max(AlbumID) from yaf_UserAlbum where UserID = {userId}");

            albumId.Should().BeGreaterThan(0);

            await UploadAsync(albumId.ToString(), "image.png");

            var longName = $"{new string('l', 300)}.png";

            var body = await UploadAsync(albumId.ToString(), longName);

            this.Value($"select group_concat(FileName, '|') from yaf_UserAlbumImage where AlbumID = {albumId}")
                .Should().BeOfType<string>().Which.Split('|').Should().HaveCount(3, Shorten(body))
                .And.Contain(["image.png", "image (2).png"]);

            this.Scalar($"select max(length(FileName)) from yaf_UserAlbumImage where AlbumID = {albumId}")
                .Should().BeLessThanOrEqualTo(255);

            foreach (var name in this.Value($"select group_concat(FileName, '|') from yaf_UserAlbumImage where AlbumID = {albumId}").ToString()!.Split('|'))
            {
                File.Exists(Path.Combine(this.Host.App.Environment.WebRootPath, "uploads", $"{userId}.{albumId}.{name}.yafalbum"))
                    .Should().BeTrue($"the file of {name[..Math.Min(20, name.Length)]} is saved");
            }

            // the limits
            // the full album and a new album have no upload form (a page that was open before)
            (await DirectUploadAsync($"/EditAlbumImages/{albumId}", $"/EditAlbumImages/{albumId}/Upload?albumId={albumId}", "fourth.png"))
                .Should().Contain("You can add no more than 3 images for each album.");

            this.Scalar($"select count(*) from yaf_UserAlbumImage where AlbumID = {albumId}").Should().Be(3);

            // a second album: refused (the page goes to the info page like the new album page)
            await DirectUploadAsync($"/EditAlbumImages/{albumId}", "/EditAlbumImages/new/Upload", "second-album.png");

            this.Scalar(albums).Should().Be(1);
        }
        finally
        {
            this.Scalar($"{restore}; select 1");
        }
    }
}
