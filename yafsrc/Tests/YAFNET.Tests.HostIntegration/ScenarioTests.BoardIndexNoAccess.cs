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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The board index lists a forum without read access ("no access"): its image shows no new posts (like the icon of
/// a forum without image), the member can't see the activity in the forum.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Board_Index_Shows_No_New_Posts_Of_A_Forum_Without_Access()
    {
        await this.RegisterAsync("NoAccessIndexReader");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");
        var noAccess = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'No Access'").ToString();
        var closedGroups = new[]
            {
                this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Guests'").ToString(),
                this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Registered Users'").ToString()
            };

        var values = new Dictionary<string, string>
        {
            ["Input.Name"] = "Closed image forum",
            ["Input.Description"] = "The closed image forum",
            ["Input.ImageURL"] = "closed-image.png"
        };

        var (_, editor) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/true/{firstForum}");

        foreach (Match access in Regex.Matches(editor, @"<input[^>]*name=""AccessList\[(?<i>\d+)\]\.GroupID""[^>]*>"))
        {
            if (closedGroups.Contains(Regex.Match(access.Value, @"value=""(?<g>\d+)""").Groups["g"].Value))
            {
                values[$"AccessList[{access.Groups["i"].Value}].AccessMaskID"] = noAccess;
            }
        }

        var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

        OkPage(created, createdBody);

        var closedForum = this.Scalar("select ForumID from yaf_Forum where Name = 'Closed image forum'");

        closedForum.Should().BeGreaterThan(0, Shorten(createdBody));

        // a new post in the forum
        var (posted, postedBody) = await HtmlForms.SubmitAsync(
            admin,
            $"/PostTopic/{closedForum}",
            "PostReply",
            new Dictionary<string, string> { ["Input.TopicSubject"] = "New in the closed forum", ["Input.Editor"] = "Secret news" });

        OkPage(posted, postedBody);

        using var member = await this.SignInAsync("NoAccessIndexReader");

        var (response, body) = await HtmlForms.GetAsync(member, "/");

        OkPage(response, body);

        var image = Regex.Match(body, @"<img[^>]*closed-image\.png[^>]*>").Value;

        image.Should().NotBeEmpty("the forum without access is listed with its image");
        image.Should().NotContain("forum_customimage_newposts", "the member can't see the new posts of the forum");
        body.Should().NotContain("New in the closed forum", "the last post of the forum is not shown");
    }
}
