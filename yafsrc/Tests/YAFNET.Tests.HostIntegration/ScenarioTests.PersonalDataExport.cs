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

using System.IO;
using System.IO.Compression;
using System.Text.Json;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The download of the own data (Edit Settings): a ZIP file with data.json and the uploaded files of the member
/// (the avatar, the attachments from the table or the uploads folder, the album images); a missing file is listed
/// without a path.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Downloads_The_Own_Data_With_The_Files()
    {
        var userId = await this.RegisterAsync("DataExporter");
        var messageId = await this.PostTopicAsync("DataExporter", "Topic with export files", "The files of the export");

        var uploads = Path.Combine(this.Host.App.Environment.WebRootPath, "uploads");
        Directory.CreateDirectory(uploads);

        this.Scalar(
            $"""
             update yaf_User set AvatarImage = X'52494646', AvatarImageType = 'image/webp' where UserID = {userId};
             insert into yaf_Attachment (MessageID, FileName, Bytes, UserID, ContentType, Downloads, FileData)
             values ({messageId}, 'in table?.txt', 4, {userId}, 'text/plain', 0, X'01020304');
             insert into yaf_Attachment (MessageID, FileName, Bytes, UserID, ContentType, Downloads, FileData)
             values ({messageId}, 'on disk.txt', 4, {userId}, 'text/plain', 0, null);
             insert into yaf_Attachment (MessageID, FileName, Bytes, UserID, ContentType, Downloads, FileData)
             values ({messageId}, 'missing.txt', 4, {userId}, 'text/plain', 0, null);
             insert into yaf_UserAlbum (UserID, Title, Updated) values ({userId}, 'Export album', '2026-12-01 10:00:00');
             insert into yaf_UserAlbumImage (AlbumID, Caption, FileName, Bytes, ContentType, Uploaded, Downloads)
             values ((select max(AlbumID) from yaf_UserAlbum), 'Exported', 'exported.png', 3, 'image/png', '2026-12-01 10:00:00', 0);
             select 1
             """);

        var albumId = this.Scalar($"select AlbumID from yaf_UserAlbum where UserID = {userId}");
        var attachmentFile = Path.Combine(uploads, $"{messageId}.on disk.txt.yafupload");
        var albumFile = Path.Combine(uploads, $"{userId}.{albumId}.exported.png.yafalbum");

        await File.WriteAllTextAsync(attachmentFile, "disk");
        await File.WriteAllTextAsync(albumFile, "png");

        try
        {
            using var member = await this.SignInAsync("DataExporter");

            var values = await AntiforgeryAsync(member, "/Profile/EditSettings");

            using var content = new FormUrlEncodedContent(values);
            using var response = await member.PostAsync("/Profile/EditSettings/ExportData", content);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentType!.MediaType.Should().Be("application/zip");

            await using var stream = await response.Content.ReadAsStreamAsync();
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);

            string Read(string name)
            {
                var entry = zip.GetEntry(name);

                entry.Should().NotBeNull(name + ": " + string.Join(", ", zip.Entries.Select(e => e.FullName)));

                using var reader = new StreamReader(entry!.Open());

                return reader.ReadToEnd();
            }

            var ids = new Func<string, long>(name => this.Scalar($"select AttachmentID from yaf_Attachment where FileName = '{name}'"));

            Read("files/avatar.webp").Should().Be("RIFF");
            Read($"files/attachments/{ids("in table?.txt")}-in table_.txt").Should().Be("\u0001\u0002\u0003\u0004", "the file of the table, a safe name");
            Read($"files/attachments/{ids("on disk.txt")}-on disk.txt").Should().Be("disk", "the file of the uploads folder");
            zip.Entries.Should().NotContain(e => e.FullName.Contains("missing.txt"), "the missing file is not in the archive");

            var imageId = this.Scalar($"select ImageID from yaf_UserAlbumImage where AlbumID = {albumId}");

            Read($"files/albums/{albumId}/{imageId}-exported.png").Should().Be("png");

            using var data = JsonDocument.Parse(Read("data.json"));

            var missing = data.RootElement.GetProperty("attachments").EnumerateArray()
                .Single(a => a.GetProperty("fileName").GetString() == "missing.txt");

            missing.TryGetProperty("file", out _).Should().BeFalse("the missing file has no path");

            // the avatars of the other types, an old avatar without a type
            foreach (var (type, extension) in new[] { ("'image/png'", "png"), ("'image/gif'", "gif"), ("null", "jpg") })
            {
                this.Scalar($"update yaf_User set AvatarImageType = {type} where UserID = {userId}; select 1");

                using var again = new FormUrlEncodedContent(await AntiforgeryAsync(member, "/Profile/EditSettings"));
                using var export = await member.PostAsync("/Profile/EditSettings/ExportData", again);
                using var archive = new ZipArchive(await export.Content.ReadAsStreamAsync(), ZipArchiveMode.Read);

                archive.GetEntry($"files/avatar.{extension}").Should().NotBeNull(type);
            }
        }
        finally
        {
            File.Delete(attachmentFile);
            File.Delete(albumFile);
            this.Scalar(
                $"""
                 delete from yaf_Attachment where UserID = {userId};
                 delete from yaf_UserAlbumImage where AlbumID = {albumId};
                 delete from yaf_UserAlbum where AlbumID = {albumId};
                 update yaf_User set AvatarImage = null, AvatarImageType = null where UserID = {userId};
                 select 1
                 """);
        }
    }
}
