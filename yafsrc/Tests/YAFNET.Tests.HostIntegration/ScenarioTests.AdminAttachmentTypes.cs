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
/// Admin > Attachments: the icon of each file type, the sizes in bytes and megabytes, the link to the post that shows
/// an attachment and the page size of the list.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Attachments_Show_File_Types_Sizes_And_The_Post()
    {
        var adminId = (int)this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");

        var files = new Dictionary<string, string>
                    {
                        ["sheet.xlsx"] = "fa-file-excel",
                        ["slides.pptx"] = "fa-file-powerpoint",
                        ["song.mp3"] = "fa-file-audio",
                        ["clip.mp4"] = "fa-file-video",
                        ["notes.md"] = "fa-file-lines",
                        ["code.cs"] = "fa-file-code",
                        ["letter.docx"] = "fa-file-word",
                        ["data.bin"] = "fa-file fa-fw"
                    };

        var ids = new List<int>();

        foreach (var (name, index) in files.Keys.Select((name, index) => (name, index)))
        {
            // the first is small, the second big, the others have some KB
            var bytes = index switch
            {
                0 => 500,
                1 => 3 * 1024 * 1024,
                _ => 2048
            };

            this.Scalar(
                $"""
                 insert into yaf_Attachment (MessageID, FileName, Bytes, UserID, ContentType, Downloads, FileData)
                 values (0, 'usage-{name}', {bytes}, {adminId}, 'application/octet-stream', 0, X'01020304');
                 select 1
                 """);

            ids.Add((int)this.Scalar($"select max(AttachmentID) from yaf_Attachment where FileName = 'usage-{name}'"));
        }

        try
        {
            // a post that shows the first attachment
            var messageId = await this.PostTopicAsync(HostApplication.AdminName, "Topic showing a sheet", $"The sheet: [attach]{ids[0]}[/attach]");

            using var admin = await this.SignInAsync(HostApplication.AdminName);

            // the list with all attachments of the test
            var form = await AntiforgeryAsync(admin, "/Admin/Attachments");

            form["Size"] = "100";

            using var content = new FormUrlEncodedContent(form);
            using var response = await admin.PostAsync("/Admin/Attachments", content);

            var body = await response.Content.ReadAsStringAsync();

            OkPage(response, body);

            foreach (var (name, icon) in files)
            {
                body.Should().Contain($"usage-{name}");
                body.Should().Contain(icon, name);
            }

            body.Should().Contain("500 B").And.Contain("3 MB");
            body.Should().Contain("attachment-posts").And.Contain($"/post/{messageId}/", "the link to the post with the attachment");
        }
        finally
        {
            this.Scalar($"delete from yaf_Attachment where AttachmentID in ({string.Join(", ", ids)}); select 1");
        }
    }
}
