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

using System.IO;
using System.IO.Compression;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Backup: the settings of the nightly backup are saved for all boards (a too large number keeps the number
/// of kept backups), a backup is made now, downloaded as a zip file with the database and deleted; an unknown file
/// is neither downloaded nor deleted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Host_Admin_Makes_Downloads_And_Deletes_A_Backup()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/Backup";
        const string Setting = "select Value from yaf_Registry where lower(Name) = lower('{0}') and BoardID is null";

        var folder = Path.Combine(this.Host.App.Environment.ContentRootPath, "App_Data", "Backups");

        try
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Save",
                new Dictionary<string, string> { ["Enabled"] = "false", ["Keep"] = "3" });

            OkPage(response, body);

            this.Value(string.Format(Setting, "DatabaseBackupKeep")).Should().Be("3", $"the setting is saved: {Shorten(body)}");

            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Save",
                new Dictionary<string, string> { ["Enabled"] = "false", ["Keep"] = "99999999999" });

            OkPage(response, body);

            this.Value(string.Format(Setting, "DatabaseBackupKeep")).Should().Be("3", "a too large number keeps the setting");

            // a backup now
            (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Backup");

            OkPage(response, body);

            var backups = Directory.Exists(folder) ? Directory.GetFiles(folder, "yaf-backup-*.zip") : [];

            backups.Should().ContainSingle($"the backup is made: {Shorten(body)}");

            var name = Path.GetFileName(backups[0]);

            body.Should().Contain(name, "the backup is listed");

            // the download
            (response, _) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Download",
                button: b => b.GetAttribute("formaction")?.Contains(name, StringComparison.OrdinalIgnoreCase) == true);

            response.Content.Headers.ContentType!.MediaType.Should().Be("application/zip");

            await using (var zipStream = await response.Content.ReadAsStreamAsync())
            {
                using var zip = new ZipArchive(zipStream, ZipArchiveMode.Read);

                zip.Entries.Should().NotBeEmpty("the backup has the database");
            }

            // an unknown file is neither downloaded nor deleted
            using (var unknown = await admin.PostAsync(
                       $"{Page}?handler=Download&name=..%2Fyafnet.db",
                       new FormUrlEncodedContent(await AntiforgeryAsync(admin, Page))))
            {
                unknown.Content.Headers.ContentType?.MediaType.Should().NotBe("application/zip", "only a backup is downloaded");
            }

            // the delete
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Delete",
                button: b => b.GetAttribute("formaction")?.Contains(name, StringComparison.OrdinalIgnoreCase) == true);

            OkPage(response, body);

            File.Exists(backups[0]).Should().BeFalse($"the backup is deleted: {Shorten(body)}");

            // the nightly backup is turned on: the task makes a backup
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Save",
                new Dictionary<string, string> { ["Enabled"] = "true", ["Keep"] = "3" });

            OkPage(response, body);

            this.Value(string.Format(Setting, "DatabaseBackupEnabled")).Should().Be("1", "the nightly backup is turned on");
        }
        finally
        {
            await HtmlForms.SubmitAsync(
                admin,
                Page,
                "Save",
                new Dictionary<string, string> { ["Enabled"] = "false", ["Keep"] = "0" });
        }
    }

    /// <summary>
    /// The antiforgery token of the form of a page.
    /// </summary>
    private async static Task<Dictionary<string, string>> AntiforgeryAsync(HttpClient browser, string page)
    {
        var (_, body) = await HtmlForms.GetAsync(browser, page);

        var token = System.Text.RegularExpressions.Regex
            .Match(body, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value;

        return new Dictionary<string, string> { ["__RequestVerificationToken"] = token };
    }
}
