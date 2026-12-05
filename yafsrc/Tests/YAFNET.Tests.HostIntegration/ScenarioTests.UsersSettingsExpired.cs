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

using Microsoft.Extensions.DependencyInjection;

using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;

/// <summary>
/// Admin > Edit User > Settings without the opened editor (the cached user expired) goes back to the editor, a user
/// that was deleted in the meantime is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_User_Settings_After_The_Editor_Expired()
    {
        var userId = await this.RegisterAsync("SettingsExpired");
        var adminId = this.UserId(HostApplication.AdminName);
        var page = $"/Admin/EditUser/UsersSettings?userId={userId}";
        var cacheKey = string.Format(Constants.Cache.EditUser, $"{userId}-{adminId}");
        var cache = this.Host.App.Services.GetRequiredService<IDataCache>();

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the tab without the editor
        using (var tab = await admin.GetAsync(page))
        {
            tab.StatusCode.Should().Be(HttpStatusCode.Redirect);
            tab.Headers.Location!.OriginalString.Should().BeEquivalentTo($"/Admin/EditUser/{userId}", "the editor is opened first");
        }

        // saved after the cached user expired
        await this.OpenEditUserAsync(userId, admin);

        var form = await AntiforgeryAsync(admin, page);

        form["Input.UserId"] = userId.ToString();

        cache.Remove(cacheKey);

        using (var expired = await admin.PostAsync($"{page}&handler=Save", new FormUrlEncodedContent(form)))
        {
            expired.StatusCode.Should().Be(HttpStatusCode.Redirect);
            expired.Headers.Location!.OriginalString.Should().BeEquivalentTo($"/Admin/EditUser/{userId}", "back to the editor");
        }

        // deleted in the meantime
        await this.OpenEditUserAsync(userId, admin);

        form = await AntiforgeryAsync(admin, page);

        form["Input.UserId"] = userId.ToString();

        this.Scalar($"update yaf_User set UserID = UserID + 100000 where UserID = {userId}; select 1");

        try
        {
            using var deleted = await admin.PostAsync($"{page}&handler=Save", new FormUrlEncodedContent(form));

            deleted.StatusCode.Should().Be(HttpStatusCode.Redirect);
            deleted.Headers.Location!.OriginalString.Should().StartWith("/Info", "the user does not exist");
        }
        finally
        {
            this.Scalar($"update yaf_User set UserID = UserID - 100000 where UserID = {userId + 100000}; select 1");
            cache.Remove(cacheKey);
        }
    }
}
