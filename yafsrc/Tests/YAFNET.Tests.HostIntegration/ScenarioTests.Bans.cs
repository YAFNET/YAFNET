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

using System.Net;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The ban lists of the admin (IPs, names, e-mails, user agents): search, export, the edit dialog, the test of a
/// value against the bans (an IP mask has a * per part, the other masks are regular expressions) and the delete of a
/// ban.
/// </summary>
public partial class ScenarioTests
{
    [TestCase("BannedIps", "yaf_BannedIP", "Mask", "10.20.*.*", "10.20.30.40", "10.99.1.1")]
    [TestCase("BannedNames", "yaf_BannedName", "Mask", "spammer", "SPAMMER", "friend")]
    [TestCase("BannedEmails", "yaf_BannedEmail", "Mask", @"@spam\.test$", "someone@spam.test", "someone@example.com")]
    [TestCase("BannedUserAgents", "yaf_BannedUserAgent", "UserAgent", "EvilBot", "EvilBot", "Mozilla/5.0")]
    public async Task Admin_Manages_A_Ban_List(string page, string table, string column, string mask, string match, string noMatch)
    {
        var since = table == "yaf_BannedUserAgent" ? string.Empty : ", Since, Reason";
        var sinceValues = table == "yaf_BannedUserAgent" ? string.Empty : ", '2026-12-01 10:00:00Z', 'a test ban'";

        var id = this.Scalar(
            $"insert into {table} (BoardID, {column}{since}) values (1, '{mask}'{sinceValues}); select last_insert_rowid()");

        var path = $"/Admin/{page}";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.GetAsync(admin, path);

        OkPage(response, body);

        body.Should().Contain(WebUtility.HtmlEncode(mask), "the ban is listed");

        // search
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            path,
            "Search",
            new Dictionary<string, string> { ["SearchInput"] = mask[..3] });

        OkPage(response, body);

        body.Should().Contain(WebUtility.HtmlEncode(mask), "the search finds the ban");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            path,
            "Search",
            new Dictionary<string, string> { ["SearchInput"] = "nothing-like-this" });

        OkPage(response, body);

        // the export is a text file with the bans
        (response, body) = await HtmlForms.SubmitAsync(admin, path, "Export");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        body.Should().Contain(mask, "the export has the ban");

        // the edit dialog of the ban
        (_, body) = await HtmlForms.GetAsync(admin, path);

        var editUrl = Regex.Match(body, $"""data-url="(?<url>[^"]*Edit[^"]*id={id})""").Groups["url"].Value;

        editUrl.Should().NotBeEmpty("the ban has an edit button");

        (response, var dialog) = await HtmlForms.GetAsync(admin, WebUtility.HtmlDecode(editUrl));

        OkPage(response, dialog);

        dialog.Should().Contain(WebUtility.HtmlEncode(mask), "the dialog shows the ban");

        // the test of a value
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            path,
            "Test",
            new Dictionary<string, string> { ["TestInput"] = match },
            form: ".ban-test");

        OkPage(response, body);

        body.Should().Contain("alert alert-danger mt-3 mb-0 ban-test-result", $"{match} is banned");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            path,
            "Test",
            new Dictionary<string, string> { ["TestInput"] = noMatch },
            form: ".ban-test");

        OkPage(response, body);

        body.Should().Contain("alert alert-success mt-3 mb-0 ban-test-result", $"{noMatch} is not banned");

        // the delete of the ban
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            path,
            "Delete",
            button: b => b.GetAttribute("formaction")?.Contains($"id={id}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);

        this.Scalar($"select count(*) from {table} where ID = {id}").Should().Be(0, $"the ban is deleted: {Shorten(body)}");
    }
}
