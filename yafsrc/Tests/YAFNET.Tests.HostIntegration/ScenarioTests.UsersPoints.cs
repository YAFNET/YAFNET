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
/// Admin > Edit User > Points: the points are set, added and removed; without the opened user the page goes back to
/// the user, a post to the users list; a member can't open the page.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Changes_The_Points_Of_A_User()
    {
        var userId = await this.RegisterAsync("PointsCollector");

        var page = $"/Admin/EditUser/UsersPoints?userId={userId}";

        long Points() => this.Scalar($"select Points from yaf_User where UserID = {userId}");

        // the user is not opened
        using (var fresh = await this.SignInAsync(HostApplication.AdminName))
        {
            // a post without the opened user changes nothing
            var token = await AntiforgeryAsync(fresh, "/Admin/Admin");

            token["Input.UserId"] = userId.ToString();
            token["Input.UserPoints"] = "500";

            using var content = new FormUrlEncodedContent(token);
            using var refused = await fresh.PostAsync("/Admin/EditUser/UsersPoints?handler=SetUserPoints", content);

            refused.Headers.Location!.ToString().Should().ContainEquivalentOf("/Admin/Users");

            // the page goes to the user (that opens the user)
            var (notOpened, _) = await HtmlForms.GetAsync(fresh, page);

            notOpened.RequestMessage!.RequestUri!.PathAndQuery.Should().ContainEquivalentOf($"/Admin/EditUser/{userId}");
        }

        Points().Should().NotBe(500);

        using var admin = await this.OpenEditUserAsync(userId);

        async Task SubmitAsync(string handler, string field, string value)
        {
            await this.OpenEditUserAsync(userId, admin);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                page,
                handler,
                new Dictionary<string, string> { [field] = value });

            OkPage(response, body);
        }

        await SubmitAsync("SetUserPoints", "Input.UserPoints", "100");
        Points().Should().Be(100);

        await SubmitAsync("AddPoints", "Input.AddPoints", "25");
        Points().Should().Be(125);

        await SubmitAsync("RemovePoints", "Input.RemovePoints", "50");
        Points().Should().Be(75);

        // a member can't open the page
        using var member = await this.SignInAsync("PointsCollector");

        var (denied, _) = await HtmlForms.GetAsync(member, page);

        denied.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info");
    }
}
