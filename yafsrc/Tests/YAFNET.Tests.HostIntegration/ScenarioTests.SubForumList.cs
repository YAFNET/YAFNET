/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The sub forums on the page of a forum: forums with an image or an icon (locked, new posts, no new posts), a link
/// to another website, a forum without access, and a forum someone is viewing.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Sees_The_Sub_Forums_Of_A_Forum()
    {
        await this.RegisterAsync("SubForumReader");
        await this.RegisterAsync("SubForumViewer");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var firstForum = this.Scalar("select min(ForumID) from yaf_Forum");
        var noAccess = this.Scalar("select AccessMaskID from yaf_AccessMask where BoardID = 1 and Name = 'No Access'");
        var registered = this.Scalar("select GroupID from yaf_Group where BoardID = 1 and Name = 'Registered Users'").ToString();

        async Task<long> CreateAsync(string name, Dictionary<string, string> values, long? parentId = null, bool hideFromMembers = false)
        {
            values["Input.Name"] = name;
            values["Input.Description"] = $"The {name}";

            if (parentId.HasValue)
            {
                values["Input.ParentID"] = parentId.Value.ToString();
            }

            if (hideFromMembers)
            {
                var (_, editor) = await HtmlForms.GetAsync(admin, $"/Admin/EditForum/true/{firstForum}");

                foreach (Match access in Regex.Matches(editor, @"<input[^>]*name=""AccessList\[(?<i>\d+)\]\.GroupID""[^>]*>"))
                {
                    if (Regex.Match(access.Value, @"value=""(?<g>\d+)""").Groups["g"].Value == registered)
                    {
                        values[$"AccessList[{access.Groups["i"].Value}].AccessMaskID"] = noAccess.ToString();
                    }
                }
            }

            var (created, createdBody) = await HtmlForms.SubmitAsync(admin, $"/Admin/EditForum/true/{firstForum}", "Save", values);

            OkPage(created, createdBody);

            var id = this.Scalar($"select ForumID from yaf_Forum where Name = '{name}'");

            id.Should().BeGreaterThan(0, Shorten(createdBody));

            return id;
        }

        var parent = await CreateAsync("Sub list parent", []);

        await CreateAsync("Sub locked image", new Dictionary<string, string> { ["Input.ImageURL"] = "forum.png", ["Input.Locked"] = "true" }, parent);
        var newImage = await CreateAsync("Sub new image", new Dictionary<string, string> { ["Input.ImageURL"] = "/images/forum.png" }, parent);
        await CreateAsync("Sub quiet image", new Dictionary<string, string> { ["Input.ImageURL"] = "/images/quiet.png" }, parent);
        await CreateAsync("Sub locked icon", new Dictionary<string, string> { ["Input.Locked"] = "true" }, parent);
        var newIcon = await CreateAsync("Sub new icon", [], parent);
        await CreateAsync("Sub link", new Dictionary<string, string> { ["Input.RemoteURL"] = "https://example.com/sub-link" }, parent);
        var noAccessForum = await CreateAsync("Sub no access", [], parent, hideFromMembers: true);

        this.Scalar($"select count(*) from yaf_ForumAccess where ForumID = {noAccessForum} and GroupID = {registered} and AccessMaskID = {noAccess}")
            .Should().Be(1, "the members have no access to the forum");

        // new posts in two of the sub forums
        await this.PostTopicInForumAsync(HostApplication.AdminName, newImage, "Sub image topic");
        await this.PostTopicInForumAsync(HostApplication.AdminName, newIcon, "Sub icon topic");

        // another member is in the forum with the image
        using (var viewer = await this.SignInAsync("SubForumViewer"))
        {
            var (viewed, viewedBody) = await HtmlForms.GetAsync(viewer, $"/Topics/{newImage}/sub-new-image");

            OkPage(viewed, viewedBody);
        }

        using var member = await this.SignInAsync("SubForumReader");

        var (response, body) = await HtmlForms.GetAsync(member, $"/Topics/{parent}/sub-list-parent");

        OkPage(response, body);

        body.Should().Contain("forum_customimage_locked", "the locked forum shows its image as locked");
        body.Should().Contain("forum_customimage_newposts", "the forum with the new topic shows its image as new");
        body.Should().Contain("forum_customimage_nonewposts", "the forum without posts shows its image");
        body.Should().MatchRegex(
            @"fa-lock fa-stack-1x text-warning""></i></span>[\s\S]{0,600}?Sub locked icon",
            "the locked forum without image has the lock icon (the legend has one too)");
        body.Should().Contain("text-success", "the forum with the new topic without image has the new icon");
        body.Should().Contain("https://example.com/sub-link").And.Contain("fa-external-link-alt", "the link forum opens the other website");
        body.Should().Contain("Sub no access", "the forum without access is listed (not hidden)").And.Contain("No Access", "it says that the member has no access");
        body.Should().NotContain($"/forum/{noAccessForum}/", "the forum without access has no link");
        body.Should().Contain("fa-eye", "someone is viewing a sub forum");

        // the board index links the sub forum to the other website too (not to the page that redirects to it)
        this.Scalar("update yaf_Forum set SortOrder = 0 where Name = 'Sub link'; select 1");
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.SubForumsInForumList"] = "20" });

        try
        {
            (response, body) = await HtmlForms.GetAsync(member, "/");

            OkPage(response, body);
            body.Should().MatchRegex(@"href=""https://example\.com/sub-link""[^>]*>Sub link</a>");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.SubForumsInForumList"] = "5" });
        }
    }
}
