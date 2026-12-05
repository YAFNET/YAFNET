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
/// Admin > Edit Achievement: the checks of the form (name, icon, what is counted, the second goal, the goals, the
/// points), a default achievement keeps the texts of the language files when they are not changed, an unknown
/// achievement is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Edit_Achievement_Checks()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var id = this.Scalar("select min(AchievementID) from yaf_Achievement where BoardID = 1 and TextKey is not null");
        var page = $"/Admin/EditAchievement?achievementId={id}";
        var before = this.Scalar($"select Points from yaf_Achievement where AchievementID = {id}");

        async Task<string> SaveAsync(Dictionary<string, string> values)
        {
            var (response, body) = await HtmlForms.SubmitAsync(admin, page, "Save", values);

            OkPage(response, body);

            return body;
        }

        var refused = new (Dictionary<string, string> Values, string Message)[]
            {
                (new() { ["Input.Name"] = "  " }, "Please enter a name."),
                (new() { ["Input.Icon"] = "no-icon" }, "Please select an icon."),
                (new() { ["Input.Type"] = "999" }, "Please select what is counted."),
                (new() { ["Input.HasExtraGoal"] = "true", ["Input.ExtraType"] = "999" }, "Please select what is counted."),
                (new() { ["Input.Threshold"] = "0" }, "The goal has to be between 1 and 1,000,000."),
                (new() { ["Input.HasExtraGoal"] = "true", ["Input.ExtraType"] = "2", ["Input.Type"] = "2" }, "The second goal has to count something else."),
                (new() { ["Input.HasExtraGoal"] = "true", ["Input.ExtraType"] = "2", ["Input.Type"] = "1", ["Input.ExtraThreshold"] = "2000000" }, "The goal has to be between 1 and 1,000,000."),
                (new() { ["Input.Points"] = "-1" }, "The points have to be between 0 and 1,000,000."),
                (new() { ["Input.Rarity"] = "999" }, "Please select a rarity.")
            };

        foreach (var (values, message) in refused)
        {
            (await SaveAsync(values)).Should().Contain(message, string.Join(", ", values));
        }

        this.Scalar($"select Points from yaf_Achievement where AchievementID = {id}").Should().Be(before, "nothing is saved");

        try
        {
            // the unchanged texts of the language files stay in the language files
            await SaveAsync(new Dictionary<string, string> { ["Input.Points"] = "77" });

            this.Scalar($"select Points from yaf_Achievement where AchievementID = {id}").Should().Be(77);
            this.Value($"select Name from yaf_Achievement where AchievementID = {id}").Should().BeOfType<DBNull>("the default name is kept");
            this.Value($"select Description from yaf_Achievement where AchievementID = {id}").Should().BeOfType<DBNull>();
        }
        finally
        {
            this.Scalar($"update yaf_Achievement set Points = {before} where AchievementID = {id}; select 1");
        }

        // an unknown achievement
        var (unknown, _) = await HtmlForms.GetAsync(admin, "/Admin/EditAchievement?achievementId=999999");

        unknown.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");
    }
}
