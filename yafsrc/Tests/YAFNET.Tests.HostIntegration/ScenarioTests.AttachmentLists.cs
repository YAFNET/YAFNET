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

using System.IO;
using System.Net;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The lists of attachments: Admin > Attachments shows images and files and deletes one, Admin > Edit User >
/// Attachments and Profile > Attachments delete the selected attachments of the user (nothing selected: nothing is
/// deleted, the attachment of another user stays).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Attachment_Lists_Show_And_Delete_Attachments()
    {
        var userId = await this.RegisterAsync("Collector");
        var adminId = (int)this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");
        var messageId = await this.PostTopicAsync(HostApplication.AdminName, "Topic with attachments", "See the files");

        int Attach(int user, string fileName, int message = 0)
        {
            this.Scalar(
                $"""
                 insert into yaf_Attachment (MessageID, FileName, Bytes, UserID, ContentType, Downloads, FileData)
                 values ({message}, '{fileName}', 2048, {user}, 'application/octet-stream', 0, X'01020304');
                 select 1
                 """);

            return (int)this.Scalar($"select max(AttachmentID) from yaf_Attachment where FileName = '{fileName}'");
        }

        long Exists(int id) => this.Scalar($"select count(*) from yaf_Attachment where AttachmentID = {id}");

        var photo = Attach(userId, "photo.png");
        var report = Attach(userId, "report.pdf");
        var archive = Attach(userId, "archive.zip");
        var own = Attach(adminId, "own.txt", messageId);
        var ownSecond = Attach(adminId, "second.docx");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        // Admin > Attachments: images and files, delete
        var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/Attachments");

        OkPage(response, body);
        body.Should().Contain("photo.png").And.Contain("fa-file-pdf").And.Contain("fa-file-zipper").And.Contain("2 KB");

        // the file of an attachment that is stored in the file system
        var archiveFile = Path.Combine(
            this.Host.App.Environment.WebRootPath,
            "uploads",
            $"u{userId}-{archive}.archive.zip.yafupload");

        Directory.CreateDirectory(Path.GetDirectoryName(archiveFile)!);
        await File.WriteAllTextAsync(archiveFile, "archive");

        var form = await AntiforgeryAsync(admin, "/Admin/Attachments");

        using (var deleted = await admin.PostAsync($"/Admin/Attachments/1/Delete?id={archive}", new FormUrlEncodedContent(form)))
        {
            deleted.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        Exists(archive).Should().Be(0, "the attachment is deleted");
        File.Exists(archiveFile).Should().BeFalse("the file is deleted with the attachment");

        // Admin > Edit User > Attachments: nothing selected, the selected one (the one of another user stays)
        var tab = $"/Admin/EditUser/UsersAttachments?userId={userId}";

        await this.OpenEditUserAsync(userId, admin);

        (response, body) = await HtmlForms.GetAsync(admin, tab);

        body.Should().Contain("photo.png").And.Contain("report.pdf");

        (response, body) = await HtmlForms.SubmitAsync(admin, tab, "DeleteSelected");

        OkPage(response, body);
        Exists(photo).Should().Be(1);

        await this.OpenEditUserAsync(userId, admin);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            tab,
            "DeleteSelected",
            new Dictionary<string, string>
            {
                ["Attachments[0].ID"] = $"{photo}", ["Attachments[0].Selected"] = "true",
                ["Attachments[1].ID"] = $"{own}", ["Attachments[1].Selected"] = "true"
            });

        OkPage(response, body);
        Exists(photo).Should().Be(0, "the selected attachment is deleted");
        Exists(own).Should().Be(1, "the attachment of another user stays");

        // Profile > Attachments of the admin
        (response, body) = await HtmlForms.GetAsync(admin, "/Profile/Attachments");

        body.Should().Contain("own.txt").And.Contain("second.docx").And.NotContain("report.pdf");

        (response, body) = await HtmlForms.SubmitAsync(admin, "/Profile/Attachments", "DeleteSelected");

        OkPage(response, body);
        Exists(own).Should().Be(1);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Profile/Attachments",
            "DeleteSelected",
            new Dictionary<string, string>
            {
                ["Attachments[0].ID"] = $"{own}", ["Attachments[0].Selected"] = "true",
                ["Attachments[1].ID"] = $"{report}", ["Attachments[1].Selected"] = "true"
            });

        OkPage(response, body);
        body.Should().Contain("1 Attachment(s) deleted!");
        Exists(own).Should().Be(0, "the own attachment is deleted");
        Exists(report).Should().Be(1, "the attachment of another user stays");
        Exists(ownSecond).Should().Be(1);
    }
}
