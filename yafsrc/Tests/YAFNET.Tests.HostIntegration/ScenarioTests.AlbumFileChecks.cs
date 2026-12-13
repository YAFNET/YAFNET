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
/// The upload of album images: a text file and an empty file are refused with a message.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Album_Upload_Refuses_Text_And_Empty_Files()
    {
        var userId = await this.RegisterAsync("AlbumFiles");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        var restore = string.Join(
            ";",
            this.Value("select group_concat('update yaf_Group set UsrAlbums = ' || UsrAlbums || ', UsrAlbumImages = ' || UsrAlbumImages || ' where GroupID = ' || GroupID, ';') from yaf_Group"),
            this.Value("select group_concat('update yaf_Rank set UsrAlbums = ' || UsrAlbums || ', UsrAlbumImages = ' || UsrAlbumImages || ' where RankID = ' || RankID, ';') from yaf_Rank"));

        this.Scalar("update yaf_Group set UsrAlbums = 1, UsrAlbumImages = 3; update yaf_Rank set UsrAlbums = 0, UsrAlbumImages = 0; select 1");

        using var member = await this.SignInAsync("AlbumFiles");

        async Task<string> UploadAsync(string fileName, byte[] content, string contentType)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/EditAlbumImages/new",
                "Upload",
                new Dictionary<string, string> { ["AlbumTitle"] = "Files" },
                files: new Dictionary<string, HtmlForms.FormFile> { ["ImageFiles"] = new(fileName, content, contentType) });

            OkPage(response, body);

            return body;
        }

        try
        {
            // the page was shown again without a message
            (await UploadAsync("notes.txt", "just some text"u8.ToArray(), "text/plain"))
                .Should().Contain(@"txt\u0027 is not an allowed file type for upload.");

            (await UploadAsync("empty.png", [], "image/png")).Should().Contain("The file uploaded is not a proper image file.");

            (await UploadAsync("fake.png", "just some text"u8.ToArray(), "text/plain"))
                .Should().Contain("The file uploaded is not a proper image file.", "a text file with the name of an image");

            this.Scalar($"select count(*) from yaf_UserAlbum where UserID = {userId}").Should().Be(0, "nothing is saved");
        }
        finally
        {
            this.Scalar($"{restore}; select 1");
        }
    }
}
