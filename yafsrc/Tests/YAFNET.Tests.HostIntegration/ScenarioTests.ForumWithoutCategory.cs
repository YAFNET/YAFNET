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
/// Admin > Edit Forum on a board without categories, it was an error page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task New_Forum_Without_A_Category_Is_Refused()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // another board has the categories for the time of the test
        this.Scalar("update yaf_Category set BoardID = 99; select 1");

        try
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/EditForum/False",
                "Save",
                new Dictionary<string, string> { ["Input.Name"] = "No category", ["Input.Description"] = "No category" });

            OkPage(response, body);

            body.Should().Contain("value=\"No category\"");
            this.Scalar("select count(*) from yaf_Forum where Name = 'No category'").Should().Be(0);
        }
        finally
        {
            this.Scalar("update yaf_Category set BoardID = 1; select 1");
        }
    }
}
