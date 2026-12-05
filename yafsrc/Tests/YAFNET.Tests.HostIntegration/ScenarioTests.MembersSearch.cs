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
/// The search of the members list: by name and number of posts, a negative number of posts is refused, an unknown
/// comparison (sent by the client) is "more or equal", the clear button shows the whole list again.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Members_List_Search()
    {
        await this.RegisterAsync("MemberSearchOne");
        await this.RegisterAsync("MemberSearchTwo");

        this.Scalar("update yaf_User set NumPosts = 5 where Name = 'MemberSearchOne'; select 1");

        using var member = await this.SignInAsync("MemberSearchTwo");

        async Task<string> SearchAsync(Dictionary<string, string> values)
        {
            var (response, body) = await HtmlForms.SubmitAsync(member, "/Members", "Search", values);

            OkPage(response, body);

            return body;
        }

        var found = await SearchAsync(new Dictionary<string, string> { ["Input.UserSearchName"] = "MemberSearch", ["Input.NumPosts"] = "5", ["Input.NumPostValue"] = "1" });

        found.Should().Contain("MemberSearchOne").And.NotContain("/memberSearchTwo", "only the member with 5 posts");

        (await SearchAsync(new Dictionary<string, string> { ["Input.UserSearchName"] = "MemberSearch", ["Input.NumPosts"] = "-1" }))
            .Should().Contain("entered an invalid value for number of posts.");

        // an unknown comparison: more or equal
        found = await SearchAsync(new Dictionary<string, string> { ["Input.UserSearchName"] = "MemberSearch", ["Input.NumPosts"] = "1", ["Input.NumPostValue"] = "9" });

        found.Should().Contain("MemberSearchOne");

        var (reset, _) = await HtmlForms.SubmitAsync(member, "/Members", "Reset", new Dictionary<string, string> { ["Input.UserSearchName"] = "MemberSearch" });

        reset.RequestMessage!.RequestUri!.AbsolutePath.Should().BeEquivalentTo("/Members");
        reset.RequestMessage.Method.Should().Be(HttpMethod.Get, "the list is shown again");
    }
}
