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

using Microsoft.Extensions.DependencyInjection;

using YAF.Core.Extensions;
using YAF.Tests.HostIntegration.TestInfrastructure;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The things the databases do differently: the maintenance of Admin > ReIndex, texts, dates, numbers with bits,
/// the search in texts and the pages of a list. The test runs on SQLite, and on the servers with the switch of
/// <see cref="HostDatabase"/>.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Database_Page_Maintains_The_Database()
    {
        const string Page = "/Admin/ReIndex";
        const string Failed = "Something went wrong with this operation.";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var form = await AntiforgeryAsync(admin, Page);

        async Task<string> PostAsync(string handler, string mode = "FULL")
        {
            using var post = await admin.PostAsync(
                $"{Page}?handler={handler}",
                new FormUrlEncodedContent(new Dictionary<string, string>(form) { ["RecoveryMode"] = mode }));

            post.StatusCode.Should().Be(HttpStatusCode.OK, handler);

            return await post.Content.ReadAsStringAsync();
        }

        var body = await PostAsync("GetStats");

        body.Should().NotContain("Failure:");

        if (HostDatabase.Kind == HostDatabaseKind.SqlServer)
        {
            body.Should().Contain(" : ", "the fragmentation of the indexes is shown");
        }

        (await PostAsync("ReIndex")).Should().NotContain(Failed);
        (await PostAsync("Shrink")).Should().NotContain(Failed);

        foreach (var mode in new[] { "SIMPLE", "FULL" })
        {
            body = await PostAsync("RecoveryMode", mode);

            body.Should().NotContain(Failed);

            if (HostDatabase.Kind == HostDatabaseKind.SqlServer)
            {
                this.Value("select recovery_model_desc from sys.databases where name = db_name()").Should().Be(mode);
            }
            else
            {
                body.Should().Contain("Not Supported by");
            }
        }
    }

    [Test]
    public async Task Database_Keeps_Texts_And_Dates()
    {
        var userId = await this.RegisterAsync("DatabaseTexts");

        using var scope = this.Host.App.Services.CreateScope();

        var drafts = scope.ServiceProvider.GetRequiredService<IRepository<Draft>>();

        var emoji = char.ConvertFromUtf32(0x1F600);
        var updated = new DateTime(2026, 7, 14, 23, 30, 15, DateTimeKind.Utc);
        var text = string.Concat(Enumerable.Repeat($"Ünï 'quote' \\ {emoji} % \r\n", 5000));

        var id = drafts.Insert(new Draft { UserID = userId, Subject = $"Smile {emoji} ñ", MessageText = text, Updated = updated });

        var draft = drafts.GetById(id);

        draft.Subject.Should().Be($"Smile {emoji} ñ");
        draft.MessageText.Should().Be(text, "a text of more than 8000 characters is complete");
        draft.Updated.Should().Be(updated, "the time is not converted to the time zone of the server");
        draft.ForumID.Should().BeNull();
        draft.Description.Should().BeNull();

        drafts.Count(d => d.UserID == userId && d.MessageText.Contains(emoji)).Should().Be(1);
        drafts.Count(d => d.UserID == userId && d.Updated == updated).Should().Be(1, "the same date is found");
        drafts.Count(d => d.UserID == userId && d.Updated < updated.AddSeconds(1) && d.Updated > updated.AddSeconds(-1)).Should().Be(1);

        drafts.UpdateOnly(() => new Draft { Subject = "", MessageText = null, Updated = updated.AddDays(1) }, d => d.ID == id);

        draft = drafts.GetById(id);

        draft.Subject.Should().BeEmpty("an empty text is no null");
        draft.MessageText.Should().BeNull();
        draft.Updated.Should().Be(updated.AddDays(1));

        drafts.DeleteById(id).Should().BeTrue();
    }

    [Test]
    public void Database_Finds_Texts_And_Pages()
    {
        using var scope = this.Host.App.Services.CreateScope();

        var names = scope.ServiceProvider.GetRequiredService<IRepository<BannedName>>();

        string[] masks = ["db 100% sure", "db 100 sure", "db a_b", "db axb", "db [x]", "db x", @"db c\d", "db cd", "db O'Neil", "db MiXeD"];

        foreach (var mask in masks)
        {
            names.Insert(new BannedName { BoardID = 1, Mask = mask, Since = DateTime.UtcNow });
        }

        try
        {
            string[] Find(string text) => [.. names.Get(n => n.Mask.Contains(text) && n.Mask.StartsWith("db ")).Select(n => n.Mask).Order(StringComparer.Ordinal)];

            // the wildcards of the database are normal characters
            Find("100%").Should().Equal("db 100% sure");
            Find("a_b").Should().Equal("db a_b");
            Find("[x]").Should().Equal("db [x]");
            Find(@"c\d").Should().Equal(@"db c\d");
            Find("O'N").Should().Equal("db O'Neil");

            // upper and lower case are the same
            Find("mixed").Should().Equal("db MiXeD");
            Find("MIXED").Should().Equal("db MiXeD");
            names.Count(n => n.Mask.EndsWith("NEIL")).Should().Be(1);

            // the pages have every row once
            var pages = Enumerable.Range(0, 4).Select(page => names.GetPaged(n => n.Mask.StartsWith("db "), page, 3)).ToList();

            pages.Select(p => p.Count).Should().Equal(3, 3, 3, 1);
            pages.SelectMany(p => p).Select(n => n.Mask).Should().BeEquivalentTo(masks);
        }
        finally
        {
            names.Delete(n => n.Mask.StartsWith("db ")).Should().Be(masks.Length);
        }
    }
}
