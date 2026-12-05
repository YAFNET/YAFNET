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

using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Edit Album Images: the album of another member can't be opened, renamed, deleted or changed, an empty own album
/// is deleted, an album id that is no number opens a new album, an upload without a file asks for a file, without
/// albums the page is denied.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Cannot_Change_The_Album_Of_Another_Member()
    {
        var memberId = await this.RegisterAsync("AlbumStranger");
        var adminId = this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");

        this.Scalar(
            $"""
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({adminId}, 'Not yours', '2026-12-01 10:00:00');
             insert into yaf_UserAlbumImage (AlbumID, Caption, FileName, Bytes, ContentType, Uploaded, Downloads)
             values ((select max(AlbumID) from yaf_UserAlbum), 'Kept', 'kept.png', 10, 'image/png', '2026-12-01 10:00:00', 0);
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({memberId}, 'Empty', '2026-12-01 10:00:00');
             select 1
             """);

        var album = this.Scalar($"select AlbumID from yaf_UserAlbum where Title = 'Not yours'");
        var image = this.Scalar($"select ImageID from yaf_UserAlbumImage where AlbumID = {album}");
        var empty = this.Scalar($"select AlbumID from yaf_UserAlbum where UserID = {memberId}");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        try
        {
            using var member = await this.SignInAsync("AlbumStranger");

            // the album of the admin
            var (response, _) = await HtmlForms.GetAsync(member, $"/EditAlbumImages/{album}");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the album of another member can't be edited");

            var form = await AntiforgeryAsync(member, "/EditAlbumImages/new");

            async Task<HttpResponseMessage> PostAsync(string url, Dictionary<string, string> values = null)
            {
                var content = new Dictionary<string, string>(form);

                values?.ToList().ForEach(v => content[v.Key] = v.Value);

                return await member.PostAsync(url, new FormUrlEncodedContent(content));
            }

            foreach (var url in new[]
                     {
                         $"/EditAlbumImages/{album}/UpdateTitle?albumId={album}", $"/EditAlbumImages/{album}/Upload?albumId={album}"
                     })
            {
                using var denied = await PostAsync(url, new Dictionary<string, string> { ["AlbumTitle"] = "Taken over" });

                denied.StatusCode.Should().Be(HttpStatusCode.Redirect, url);
                denied.Headers.Location!.ToString().Should().StartWith("/Info", url);
            }

            using (await PostAsync($"/EditAlbumImages/{album}?albumId={album}"))
            {
            }

            using (await PostAsync($"/EditAlbumImages/{album}/DeleteImage?albumId={album}&imageId={image}"))
            {
            }

            this.Value($"select Title from yaf_UserAlbum where AlbumID = {album}").Should().Be("Not yours", "the album is not renamed or deleted");
            this.Scalar($"select count(*) from yaf_UserAlbumImage where AlbumID = {album}").Should().Be(1, "the image is not deleted");

            // the own empty album is deleted when it is opened
            (response, _) = await HtmlForms.GetAsync(member, $"/EditAlbumImages/{empty}");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWithEquivalentOf($"/Albums/{memberId}");
            this.Scalar($"select count(*) from yaf_UserAlbum where AlbumID = {empty}").Should().Be(0, "the empty album is deleted");

            // an album id that is no number: a new album
            var (opened, openedBody) = await HtmlForms.GetAsync(member, "/EditAlbumImages/abc");

            OkPage(opened, openedBody);
            openedBody.Should().Contain("Create New Album");

            // an upload without a file
            var (uploaded, uploadedBody) = await HtmlForms.SubmitAsync(member, "/EditAlbumImages/new", "Upload");

            OkPage(uploaded, uploadedBody);
            uploadedBody.Should().Contain("Select an image to upload.");
            this.Scalar($"select count(*) from yaf_UserAlbum where UserID = {memberId}").Should().Be(0, "no album is created");

            // without albums
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "false" });

            (response, _) = await HtmlForms.GetAsync(member, "/EditAlbumImages/new");

            response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the albums are turned off");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "false" });

            this.Scalar($"delete from yaf_UserAlbumImage where AlbumID = {album}; delete from yaf_UserAlbum where AlbumID = {album}; select 1");
        }
    }
}
