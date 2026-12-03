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
/// The admin sets the auto-lock of a forum on the edit forum page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Sets_The_Auto_Lock_Of_A_Forum()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/false/{forumId}",
            "Save",
            new Dictionary<string, string> { ["Input.AutoLockDays"] = "30", ["Input.AutoLockSolvedDays"] = "7" });

        OkPage(response, body);

        this.Scalar($"select AutoLockDays from yaf_Forum where ForumID = {forumId}").Should().Be(30, Shorten(body));
        this.Scalar($"select AutoLockSolvedDays from yaf_Forum where ForumID = {forumId}").Should().Be(7);

        // the page shows the values, 0 switches it off
        (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/false/{forumId}");

        OkPage(response, body);
        body.Should().Contain("Lock topics after days without a post");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditForum/false/{forumId}",
            "Save",
            new Dictionary<string, string> { ["Input.AutoLockDays"] = "0", ["Input.AutoLockSolvedDays"] = "" });

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Forum where ForumID = {forumId} and AutoLockDays is null and AutoLockSolvedDays is null")
            .Should().Be(1);
    }
}
