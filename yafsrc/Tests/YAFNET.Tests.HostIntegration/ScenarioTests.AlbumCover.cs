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
/// The page of an album: the owner sets and removes the cover, the image of another album can't be the cover,
/// another member can't change the cover, an unknown user, an album of another user and an empty album are invalid.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Owner_Sets_The_Cover_Of_An_Album()
    {
        var ownerId = await this.RegisterAsync("AlbumCoverOwner");
        var otherId = await this.RegisterAsync("AlbumCoverOther");

        this.Scalar(
            $"""
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({ownerId}, 'Cover album', '2026-12-01 10:00:00');
             insert into yaf_UserAlbumImage (AlbumID, Caption, FileName, Bytes, ContentType, Uploaded, Downloads)
             values ((select max(AlbumID) from yaf_UserAlbum), 'First', 'first.png', 10, 'image/png', '2026-12-01 10:00:00', 0);
             insert into yaf_UserAlbumImage (AlbumID, Caption, FileName, Bytes, ContentType, Uploaded, Downloads)
             values ((select max(AlbumID) from yaf_UserAlbum), 'Second', 'second.png', 10, 'image/png', '2026-12-01 10:00:00', 0);
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({ownerId}, 'Empty cover album', '2026-12-01 10:00:00');
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({otherId}, 'Other cover album', '2026-12-01 10:00:00');
             insert into yaf_UserAlbumImage (AlbumID, Caption, FileName, Bytes, ContentType, Uploaded, Downloads)
             values ((select max(AlbumID) from yaf_UserAlbum), 'Foreign', 'foreign.png', 10, 'image/png', '2026-12-01 10:00:00', 0);
             select 1
             """);

        var album = this.Scalar("select AlbumID from yaf_UserAlbum where Title = 'Cover album'");
        var empty = this.Scalar("select AlbumID from yaf_UserAlbum where Title = 'Empty cover album'");
        var otherAlbum = this.Scalar("select AlbumID from yaf_UserAlbum where Title = 'Other cover album'");
        var first = this.Scalar($"select ImageID from yaf_UserAlbumImage where AlbumID = {album} and Caption = 'First'");
        var foreign = this.Scalar($"select ImageID from yaf_UserAlbumImage where AlbumID = {otherAlbum}");

        long? Cover() => this.Value($"select CoverImageID from yaf_UserAlbum where AlbumID = {album}") is { } v and not DBNull ? Convert.ToInt64(v) : null;

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        try
        {
            using var owner = await this.SignInAsync("AlbumCoverOwner");

            var page = $"/Album/{ownerId}/{album}";

            var (response, body) = await HtmlForms.SubmitAsync(
                owner,
                page,
                "SetCover",
                button: b => b.GetAttribute("formaction")?.Contains($"id={first}") == true);

            OkPage(response, body);
            Cover().Should().Be(first, Shorten(body));

            (response, body) = await HtmlForms.SubmitAsync(owner, page, "RemoveCover");

            OkPage(response, body);
            Cover().Should().BeNull();

            // the image of another album
            using (var raw = new FormUrlEncodedContent(await AntiforgeryAsync(owner, page)))
            {
                using var refused = await owner.PostAsync($"{page}/1/SetCover?id={foreign}", raw);

                refused.Headers.Location!.ToString().Should().Contain("/Info");
            }

            Cover().Should().BeNull("the image of another album is no cover");

            // another member
            using var other = await this.SignInAsync("AlbumCoverOther");

            using (var raw = new FormUrlEncodedContent(await AntiforgeryAsync(other, page)))
            {
                using var refused = await other.PostAsync($"{page}/1/SetCover?id={first}", raw);

                refused.Headers.Location!.ToString().Should().Contain("/Info");
            }

            Cover().Should().BeNull("another member can't change the cover");

            // invalid addresses: an unknown user, the album of another user, an empty album
            foreach (var invalid in new[] { $"/Album/999999/{album}", $"/Album/{otherId}/{album}", $"/Album/{ownerId}/{empty}" })
            {
                (response, _) = await HtmlForms.GetAsync(owner, invalid);

                response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", invalid);
            }
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "false" });
        }
    }
}
