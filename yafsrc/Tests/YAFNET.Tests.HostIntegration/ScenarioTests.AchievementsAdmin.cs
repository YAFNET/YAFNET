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
/// Admin > Achievements: an achievement is deleted with the awards of the members, an unknown achievement changes
/// nothing, the check of all members is refused with the achievements switched off.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Deletes_An_Achievement()
    {
        var userId = await this.RegisterAsync("AwardLoser");

        this.Scalar(
            $"""
             insert into yaf_Achievement (BoardID, Name, Description, Icon, Type, Threshold, Points, Rarity, IsActive)
             values (1, 'Deleted award', 'An award that is deleted', 'star', 1, 999, 5, 1, 1);
             insert into yaf_UserAchievement (UserID, AchievementID, DateAwarded, Seen, Featured)
             values ({userId}, (select max(AchievementID) from yaf_Achievement), '2026-12-01 10:00:00', 0, 1);
             select 1
             """);

        var achievement = this.Scalar("select AchievementID from yaf_Achievement where Name = 'Deleted award'");
        var count = this.Scalar("select count(*) from yaf_Achievement");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/Achievements";

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "Delete",
            button: b => b.GetAttribute("formaction")?.Contains($"achievementId={achievement}") == true);

        OkPage(response, body);
        body.Should().Contain("The achievement Deleted award has been deleted.");
        this.Scalar($"select count(*) from yaf_Achievement where AchievementID = {achievement}").Should().Be(0);
        this.Scalar($"select count(*) from yaf_UserAchievement where AchievementID = {achievement}").Should().Be(0, "the awards are deleted too");

        // an unknown achievement
        using (var content = new FormUrlEncodedContent(await AntiforgeryAsync(admin, Page)))
        {
            using var unknown = await admin.PostAsync($"{Page}/Delete?achievementId=999999", content);

            unknown.Headers.Location!.ToString().Should().EndWithEquivalentOf(Page);
        }

        this.Scalar("select count(*) from yaf_Achievement").Should().Be(count - 1);

        // switched off: the members are not checked
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAchievements"] = "false" });

        try
        {
            (response, body) = await HtmlForms.SubmitAsync(admin, Page, "CheckAll");

            OkPage(response, body);
            body.Should().Contain("The achievements are switched off (Host Settings).");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAchievements"] = "true" });
        }
    }
}
