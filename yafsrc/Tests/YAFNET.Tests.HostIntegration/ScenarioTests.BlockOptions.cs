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
/// Profile > Block Options: the options are saved and shown again, an ignored user is removed from the list.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Saves_The_Block_Options()
    {
        var userId = await this.RegisterAsync("BlockSaver");
        var ignoredId = await this.RegisterAsync("IgnoredByBlockSaver");

        this.Scalar($"insert into yaf_IgnoreUser (UserID, IgnoredUserID) values ({userId}, {ignoredId}); select 1");

        using var member = await this.SignInAsync("BlockSaver");

        const string Page = "/Profile/BlockOptions";

        var (response, body) = await HtmlForms.SubmitAsync(
            member,
            Page,
            null,
            new Dictionary<string, string> { ["BlockPMs"] = "true", ["BlockFriendRequests"] = "false", ["BlockEmails"] = "true" },
            button: b => string.Equals(b.GetAttribute("formaction"), Page, StringComparison.OrdinalIgnoreCase));

        OkPage(response, body);
        body.Should().Contain("The block options were saved.");

        this.Scalar($"select BlockFlags from yaf_User where UserID = {userId}").Should().Be(5, "messages and emails are blocked");

        // the ignored user is removed from the list
        body.Should().Contain("IgnoredByBlockSaver");

        (response, body) = await HtmlForms.SubmitAsync(
            member,
            Page,
            "Delete",
            button: b => b.GetAttribute("formaction")?.Contains($"userId={ignoredId}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_IgnoreUser where UserID = {userId}").Should().Be(0, Shorten(body));
    }
}
