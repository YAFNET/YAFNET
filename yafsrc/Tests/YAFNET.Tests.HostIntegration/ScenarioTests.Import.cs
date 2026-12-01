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

namespace YAF.Tests.HostIntegration;

using System.Text;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The import dialogs of the admin pages.
/// </summary>
public partial class ScenarioTests
{
    [TestCase("/Admin/BannedEmails/1/Import")]
    [TestCase("/Admin/BannedIps/1/Import")]
    [TestCase("/Admin/BannedNames/1/Import")]
    [TestCase("/Admin/BannedUserAgents/1/Import")]
    [TestCase("/Admin/BBCodes/1/Import")]
    [TestCase("/Admin/ReplaceWords/Import")]
    [TestCase("/Admin/SpamWords/1/Import")]
    [TestCase("/Admin/Users/1/Import")]
    [Description("The import dialog sends no file when none is chosen: it failed with a server error and reloaded the page")]
    public async Task Import_Without_A_File_Asks_For_A_File(string dialog)
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // the script of the dialog sends the form without a file
        var (response, body) = await HtmlForms.SubmitAsync(admin, dialog, form: "form");

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().Contain("Select the file(s) you want to upload.");
    }

    [Test]
    public async Task Admin_Imports_Banned_Ip_Addresses()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var file = Encoding.UTF8.GetBytes("192.0.2.10\n192.0.2.11\n192.0.2.11\n");

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/BannedIps/1/Import",
            form: "form",
            files: new Dictionary<string, HtmlForms.FormFile> { ["file"] = new("ips.txt", file, "text/plain") });

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);

        this.Scalar("select count(*) from yaf_BannedIP where Mask in ('192.0.2.10', '192.0.2.11')")
            .Should().Be(2, $"each address is banned once: {body}");
    }
}
