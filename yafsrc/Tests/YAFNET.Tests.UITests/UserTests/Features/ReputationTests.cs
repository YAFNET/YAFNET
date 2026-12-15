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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using YAF.Tests.UITests.Infrastructure;

namespace YAF.Tests.UITests.UserTests.Features;

/// <summary>
/// The user Reputation tests.
/// </summary>
[Description("The user Reputation tests.")]
public class ReputationTests(ComposeScenario scenario) : DatabaseTestBase(scenario)
{
    /// <summary>
    /// Add +1 Reputation from TestUser2 to TestUser Test.
    /// </summary>
    [Test]
    [Description("Add +1 Reputation from TestUser2 to TestUser Test.")]
    public async Task AddReputationToTestUserTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await Assert.MultipleAsync(async () =>
                    {
                        // Log user in first!
                        Assert.That(
                            await page.LoginUserAsync(
                                this.TestSettings,
                                this.TestSettings.TestUserName,
                                this.TestSettings.TestUserPassword), Is.True,
                            "Login failed");

                        // Do actual test

                        // First Creating a new test topic with the test user
                        Assert.That(
                            await page.CreateNewTestTopicAsync(this.TestSettings), Is.True,
                            "Topic Creating failed");
                    });

                    var newTestTopicUrl = page.Url;

                    // Now Login with Test User 2
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.TestUserName2,
                            this.TestSettings.TestUser2Password), Is.True,
                        "Login with test user 2 failed");

                    // Go To New Test Topic Url
                    await page.GotoAsync(newTestTopicUrl);

                    Assert.That(
                        await page.Locator("//button[contains(@class,'AddReputation_')]").IsVisibleAsync(), Is.True,
                        "Reputation is deactivated  in yaf or the user has already voted within the last 24 hours, or the user doesn't have enough points to be allowed to vote");

                    await page.SubmitAndWaitAsync(page.Locator("//button[contains(@class,'AddReputation_')]"));

                    var pageSource = await page.ContentAsync();

                    Assert.That(pageSource, Does.Contain("You have successfully given +1"), "Voting failed");
                });
    }

    /// <summary>
    /// Add -1 Reputation from TestUser2 to TestUser Test
    /// </summary>
    [Test]
    [Description("Add -1 Reputation from TestUser2 to TestUser Test")]
    public async Task RemoveReputationFromTestUserTest()
    {
        await this.Fixture.Context.GotoPageAsync(
            this.TestSettings.TestForumUrl,
            async page =>
                {
                    await Assert.MultipleAsync(async () =>
                    {
                        // Log user in first!
                        Assert.That(
                            await page.LoginUserAsync(
                                this.TestSettings,
                                this.TestSettings.TestUserName2,
                                this.TestSettings.TestUser2Password), Is.True,
                            "Login failed");

                        // Do actual test

                        // First Creating a new test topic with the test user
                        Assert.That(
                            await page.CreateNewTestTopicAsync(this.TestSettings), Is.True,
                            "Topic Creating failed");
                    });

                    var newTestTopicUrl = page.Url;

                    // If its new installation update points first so negative reputation can be set
                    if (this.TestSettings.NewInstall)
                    {
                        Assert.That(
                            await page.LoginUserAsync(
                                this.TestSettings,
                                this.TestSettings.AdminUserName,
                                this.TestSettings.AdminPassword), Is.True,
                            "Login failed");

                        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Admin" }).ClickAsync();
                        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Users and Roles" }).ClickAsync();
                        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Users", Exact = true }).ClickAsync();
                        // the list is paged (newest first), search the user
                        await page.OpenUserFilterAsync();
                        await page.Locator("//input[contains(@id,'_Name')]").FillAsync(this.TestSettings.TestUserName);
                        await page.RunAndWaitForNextPageAsync(
                            () => page.Locator("//input[contains(@id,'_Name')]").PressAsync("Enter"));

                        await page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = this.TestSettings.TestUserName, Exact = true }).First.ClickAsync();
                        await page.GetByRole(AriaRole.Tab, new PageGetByRoleOptions { Name = "User Reputation" }).ClickAsync();
                        await page.GetByRole(AriaRole.Spinbutton, new PageGetByRoleOptions { Name = "Set Points:" }).FillAsync("400");
                        // each field has its own form, the second "GO" adds the points of the empty field "Add Points"
                        await page.SubmitAndWaitAsync(page.Locator("button[formaction*='SetUserPoints']"));
                    }

                    // Now Login with TestUser
                    Assert.That(
                        await page.LoginUserAsync(
                            this.TestSettings,
                            this.TestSettings.TestUserName,
                            this.TestSettings.TestUserPassword), Is.True,
                        "Login with TestUser  failed");

                    // Go To New Test Topic Url
                    await page.GotoAsync(newTestTopicUrl);

                    Assert.That(
                        await page.Locator("//button[contains(@class,'RemoveReputation_')]").IsVisibleAsync(), Is.True,
                        "Reputation is deactivated (Or negative Reputation) in yaf or the user has already voted within the last 24 hours, or the user doesn't have enough points to be allowed to vote");

                    await page.SubmitAndWaitAsync(page.Locator("//button[contains(@class,'RemoveReputation_')]"));

                    var pageSource = await page.ContentAsync();

                    Assert.That(pageSource, Does.Contain("You have successfully removed 1 Reputation"), "Voting failed");
                });
    }
}