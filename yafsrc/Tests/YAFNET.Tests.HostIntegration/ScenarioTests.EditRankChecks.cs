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
/// Admin > Edit Rank checks: the name is needed and unique in the board, the start rank keeps its flag, an unknown
/// rank is refused.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Edit_Rank_Checks()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var startRank = this.Scalar("select min(RankID) from yaf_Rank where BoardID = 1 and (Flags & 1) = 1");
        var startName = this.Value($"select Name from yaf_Rank where RankID = {startRank}").ToString();
        var otherName = this.Value($"select min(Name) from yaf_Rank where BoardID = 1 and RankID <> {startRank}").ToString();
        var page = $"/Admin/EditRank/{startRank}";

        async Task<string> SaveAsync(Dictionary<string, string> values)
        {
            var (response, body) = await HtmlForms.SubmitAsync(admin, page, "Save", values);

            OkPage(response, body);

            return body;
        }

        (await SaveAsync(new Dictionary<string, string> { ["Input.Name"] = "   " })).Should().Contain("You must define a rank name.");
        (await SaveAsync(new Dictionary<string, string> { ["Input.Name"] = otherName })).Should().Contain("A rank with such a name already exists.");
        (await SaveAsync(new Dictionary<string, string> { ["Input.IsStart"] = "false" })).Should().Contain("The new users get the start rank");

        this.Value($"select Name from yaf_Rank where RankID = {startRank}").Should().Be(startName, "nothing is saved");
        this.Scalar($"select Flags & 1 from yaf_Rank where RankID = {startRank}").Should().Be(1);

        var (unknown, _) = await HtmlForms.GetAsync(admin, "/Admin/EditRank/999999");

        unknown.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");
    }
}
