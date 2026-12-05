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
/// The profile page shows the featured achievements, the gender, the region of the country and the albums of the
/// user; a gender value that is not in the list (old or imported data) shows no gender.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Profile_Shows_Achievements_Gender_Region_And_Albums()
    {
        var userId = await this.RegisterAsync("ProfileShowcaser");
        var achievementId = this.Scalar("select min(AchievementID) from yaf_Achievement where BoardID = 1");

        this.Scalar(
            $"""
             update yaf_AspNetUsers set Profile_Gender = 1, Profile_Country = 'US', Profile_Region = 'AK' where UserName = 'ProfileShowcaser';
             insert into yaf_UserAchievement (UserID, AchievementID, DateAwarded, Seen, Featured) values ({userId}, {achievementId}, '2026-12-01 10:00:00', 1, 1);
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({userId}, 'Showcase album', '2026-12-01 10:00:00');
             insert into yaf_UserAlbumImage (AlbumID, Caption, FileName, Bytes, ContentType, Uploaded, Downloads)
             values ((select max(AlbumID) from yaf_UserAlbum), 'Shown', 'shown.png', 10, 'image/png', '2026-12-01 10:00:00', 0);
             select 1
             """);

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        try
        {
            var page = $"/UserProfile/{userId}/profileshowcaser";

            var (response, body) = await HtmlForms.GetAsync(admin, page);

            OkPage(response, body);

            body.Should().Contain("id=\"ProfileShowcase\"", "the featured achievement is shown");
            body.Should().Contain("fa-mars", "the gender is shown");
            body.Should().Contain("Alaska", "the region of the country is shown");
            body.Should().Contain("Showcase album", "the album is shown");

            // a gender that is not in the list
            this.Scalar("update yaf_AspNetUsers set Profile_Gender = 7 where UserName = 'ProfileShowcaser'; select 1");

            (response, body) = await HtmlForms.GetAsync(admin, page);

            OkPage(response, body);

            body.Should().NotContain("fa-mars").And.NotContain("fa-venus");

            // the editors of the profile open too (they select the first gender)
            using (var member = await this.SignInAsync("ProfileShowcaser"))
            {
                (response, body) = await HtmlForms.GetAsync(member, "/Profile/EditProfile");

                OkPage(response, body);
            }

            await this.OpenEditUserAsync(userId, admin);

            (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditUser/UsersProfile?userId={userId}");

            OkPage(response, body);
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "false" });

            this.Scalar(
                $"""
                 delete from yaf_UserAlbumImage where AlbumID in (select AlbumID from yaf_UserAlbum where UserID = {userId});
                 delete from yaf_UserAlbum where UserID = {userId};
                 delete from yaf_UserAchievement where UserID = {userId};
                 select 1
                 """);
        }
    }
}
