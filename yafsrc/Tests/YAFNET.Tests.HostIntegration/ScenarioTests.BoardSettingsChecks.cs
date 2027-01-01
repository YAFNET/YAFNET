/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */
namespace YAF.Tests.HostIntegration;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Settings checks: the board needs a name, at least one hour between the digests; nothing is saved.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Board_Settings_Checks()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var name = this.Value("select Name from yaf_Board where BoardID = 1").ToString();

        async Task<string> SaveAsync(Dictionary<string, string> values)
        {
            var (response, body) = await HtmlForms.SubmitAsync(admin, "/Admin/Settings", "Save", values);

            OkPage(response, body);

            return body;
        }

        (await SaveAsync(new Dictionary<string, string> { ["Input.Name"] = "" })).Should().Contain("You must enter a name for the board.");
        (await SaveAsync(new Dictionary<string, string> { ["Input.Name"] = "Renamed", ["Input.DigestSendEveryXHours"] = "0" }))
            .Should().Contain("The hours between digest sending must be at least 1.");

        this.Value("select Name from yaf_Board where BoardID = 1").Should().Be(name, "nothing is saved");

        // values that are not in the lists
        string Saved(string setting) =>
            this.Value($"select coalesce(max(Value), '') from yaf_Registry where BoardID = 1 and Name = '{setting}'").ToString();

        await SaveAsync(
            new Dictionary<string, string>
            {
                ["Input.Theme"] = "no-theme",
                ["Input.Culture"] = "xx-XX",
                ["Input.BoardLogo"] = "../../appsettings.json",
                ["Input.ForumDefaultAccessMask"] = "999999"
            });

        Saved("theme").Should().NotBe("no-theme");
        Saved("culture").Should().NotBe("xx-XX");
        Saved("forumlogo").Should().NotContain("appsettings");
        Saved("forumdefaultaccessmask").Should().NotBe("999999");
    }
}
