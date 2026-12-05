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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Edit User > Attachments pages the attachments of the edited user (the pager counted the attachments of
/// the admin), the links go to the pages of the tab of the user.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Edit_User_Attachments_Are_Paged()
    {
        var userId = await this.RegisterAsync("PagedCollector");
        var adminId = this.Scalar($"select UserID from yaf_User where Name = '{HostApplication.AdminName}'");

        var sql = new System.Text.StringBuilder();

        for (var i = 1; i <= 30; i++)
        {
            sql.AppendLine(
                $"insert into yaf_Attachment (MessageID, FileName, Bytes, UserID, ContentType, Downloads, FileData) values (0, 'paged{i:00}.txt', 10, {userId}, 'text/plain', 0, X'01');");
        }

        sql.AppendLine("select 1");

        this.Scalar(sql.ToString());

        try
        {
            this.Scalar($"select count(*) from yaf_Attachment where UserID = {adminId}").Should().Be(0, "the admin has no attachments");

            using var admin = await this.SignInAsync(HostApplication.AdminName);

            await this.OpenEditUserAsync(userId, admin);

            var (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditUser/UsersAttachments?userId={userId}&p=5");

            OkPage(response, body);

            var document = await new HtmlParser().ParseDocumentAsync(body);

            var pager = document.QuerySelector("ul.pagination");

            pager.Should().NotBeNull("the 30 attachments of the user are shown on 6 pages");
            pager!.TextContent.Should().Contain("6");

            var links = pager.QuerySelectorAll("a.page-link").Select(a => a.GetAttribute("href")).ToList();

            links.Should().NotBeEmpty();
            links.Should().AllSatisfy(l => l.Should().Contain($"/{userId}"));
            pager.QuerySelector("a[title] i.fa-angle-double-left").Should().NotBeNull("the link to the first page");
        }
        finally
        {
            this.Scalar($"delete from yaf_Attachment where UserID = {userId}; select 1");
        }
    }
}
