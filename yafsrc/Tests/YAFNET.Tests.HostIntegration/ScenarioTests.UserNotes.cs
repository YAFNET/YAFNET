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
/// The notes of the moderators about a member: only admins and moderators see and write them.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Moderators_Write_Notes_The_Member_Does_Not_See()
    {
        await this.RegisterAsync("Noted");
        await this.RegisterAsync("Curious");

        var userId = this.UserId("Noted");
        var page = $"/UserProfile/{userId}/Noted";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            page,
            "AddNote",
            new Dictionary<string, string> { ["NewNote"] = "Posted spam twice,\nwatch the links" });

        OkPage(response, body);
        body.Should().Contain("id=\"UserNotes\"").And.Contain("Posted spam twice,");
        this.Scalar($"select count(*) from yaf_UserNote where UserID = {userId}").Should().Be(1);

        // the member and other members do not see the notes
        using var member = await this.SignInAsync("Noted");

        var (_, own) = await HtmlForms.GetAsync(member, page);

        own.Should().NotContain("UserNotes").And.NotContain("Posted spam twice");

        using var other = await this.SignInAsync("Curious");

        var (_, foreign) = await HtmlForms.GetAsync(other, page);

        foreign.Should().NotContain("UserNotes");

        // a member can not add a note (the form is not there, the handler refuses)
        var document = await new HtmlParser().ParseDocumentAsync(foreign);
        var token = document.QuerySelector("input[name=__RequestVerificationToken]")?.GetAttribute("value");

        token.Should().NotBeNull();

        using (var content = new MultipartFormDataContent())
        {
            content.Add(new StringContent(token), "__RequestVerificationToken");
            content.Add(new StringContent("Not allowed"), "NewNote");

            // the address of the form (the page is also shown as /UserProfile, the handlers are only at /user)
            using var refused = await other.PostAsync($"/user/{userId}/Noted/AddNote", content);

            refused.Headers.Location!.OriginalString.Should().StartWith("/Info", "a member is denied");
        }

        this.Scalar("select count(*) from yaf_UserNote where Note = 'Not allowed'").Should().Be(0);

        // the admin deletes the note
        (response, body) = await HtmlForms.SubmitAsync(admin, page, "DeleteNote");

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_UserNote where UserID = {userId}").Should().Be(0);
    }
}
