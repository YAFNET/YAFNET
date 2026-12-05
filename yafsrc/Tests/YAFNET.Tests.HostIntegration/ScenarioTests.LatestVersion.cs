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
/// The admin dashboard asks GitHub for the releases (the host answers with a newer version): it links the package of
/// the newer version for the database of the forum.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Dashboard_Links_The_Newer_Version()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/Admin");

        OkPage(response, body);

        body.Should().Contain("version-new", "there is a newer version")
            .And.Contain($"href=\"https://example.com/YAF.Sqlite-v{HostApplication.LatestVersion}.zip\"", "the package for SQLite is linked")
            .And.Contain(HostApplication.LatestVersion, "the newer version is named");
    }
}
