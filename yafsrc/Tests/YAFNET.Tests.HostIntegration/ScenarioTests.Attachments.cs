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
/// The [attach] BB code in a post: an image is shown as a preview (with the resize setting as a card with the
/// views, without it as a thumbnail), another file as a download link, the attachment of another user not at all,
/// a user without download access gets a note instead.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Post_Shows_Its_Attachments()
    {
        var authorId = await this.RegisterAsync("Attacher");
        var otherId = await this.RegisterAsync("Bystander");

        var messageId = await this.PostTopicAsync("Attacher", "A topic with attachments", "The files");

        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        var image = this.AddAttachment(messageId, authorId, "photo.png", 2048, 5);
        var file = this.AddAttachment(messageId, authorId, "notes.zip", 5000, 3);
        var foreign = this.AddAttachment(0, otherId, "foreign.zip", 100, 0);

        this.Scalar(
            $"update yaf_Message set Message = 'Image [attach]{image}[/attach] file [attach]{file}[/attach] foreign [attach]{foreign}[/attach] invalid [attach]1.5[/attach]' where MessageID = {messageId}; select 1");

        var path = $"/topic/{topicId}/a-topic-with-attachments";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, html) = await HtmlForms.GetAsync(admin, path);

        OkPage(response, html);

        html.Should().Contain("data-toggle=\"lightbox\"", "the image is a preview that opens the full image")
            .And.Contain("img-user-posted card-img-top");
        html.Should().Contain(">notes.zip</a>", "the other file is a download link");
        html.Should().NotContain("foreign.zip", "the attachment of another user is not shown");

        // without the resize setting the image is a thumbnail
        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableImageAttachmentResize"] = "false" });

        try
        {
            (response, html) = await HtmlForms.GetAsync(admin, path);

            OkPage(response, html);

            html.Should().Contain("img-user-posted img-thumbnail").And.NotContain("data-toggle=\"lightbox\"");
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.EnableImageAttachmentResize"] = "true" });
        }

        // a guest has no download access
        using var guest = this.Host.CreateBrowser();

        (response, html) = await HtmlForms.GetAsync(guest, path);

        OkPage(response, html);

        html.Should().Contain("You have insufficient rights to see the content.").And.NotContain(">notes.zip</a>");
    }

    /// <summary>
    /// Adds an attachment (without data, the post only links it).
    /// </summary>
    private long AddAttachment(long messageId, int userId, string fileName, int bytes, int downloads)
    {
        return this.Scalar(
            $"""
             insert into yaf_Attachment (MessageID, FileName, Bytes, UserID, ContentType, Downloads)
             values ({messageId}, '{fileName}', {bytes}, {userId}, 'application/octet-stream', {downloads});
             select last_insert_rowid()
             """);
    }
}
