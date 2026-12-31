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
/// The BB code [albumimg] of a post: the image of an album is shown with albums on, not with albums off, an unknown
/// or no whole number shows nothing.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Post_Shows_An_Album_Image()
    {
        var adminId = this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");

        this.Scalar(
            $"""
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({adminId}, 'Album of a post', '2026-12-01 10:00:00');
             insert into yaf_UserAlbumImage (AlbumID, Caption, FileName, Bytes, ContentType, Uploaded, Downloads)
             values ((select max(AlbumID) from yaf_UserAlbum), 'Posted', 'posted.png', 10, 'image/png', '2026-12-01 10:00:00', 0);
             select 1
             """);

        var image = this.Scalar("select max(ImageID) from yaf_UserAlbumImage where Caption = 'Posted'");
        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");

        await this.PostTopicInForumAsync(HostApplication.AdminName, forumId, "Topic with album images");

        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'Topic with album images'");

        this.Scalar(
            $"update yaf_Message set Message = 'Shown [albumimg]{image}[/albumimg] unknown [albumimg]999999[/albumimg] half [albumimg]1.5[/albumimg] end' where TopicID = {topicId}; select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var page = $"/topic/{topicId}/topic-with-album-images";

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        try
        {
            var (response, body) = await HtmlForms.GetAsync(admin, page);

            OkPage(response, body);
            body.Should().Contain($"GetImagePreview?imageId={image}", "the image of the album is shown");
            body.Should().Contain($"GetImage?imageId={image}", "it links the full image");
            body.Should().Contain("title=\"Posted\"", "the caption of the image is shown in the lightbox")
                .And.Contain("data-lightbox-labels=", "the page has the labels of the lightbox");
            body.Should().NotContain("imageId=999999").And.NotContain("imageId=1.5");
            body.Should().NotContain("[albumimg]", "the codes without an image are removed");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableAlbum"] = "false" });
        }

        var (offResponse, offBody) = await HtmlForms.GetAsync(admin, page);

        OkPage(offResponse, offBody);
        offBody.Should().NotContain($"imageId={image}", "without albums the image is not shown");
    }
}
