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
using System.Net;
using YAF.Types.Objects;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.DependencyInjection;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Boards on a forum of its own (the other tests expect one board): a new board with a new admin (different
/// passwords are refused), a new board of the current admin, an unknown board, the name and the culture of a board
/// are changed.
/// </summary>
[TestFixture]
[NonParallelizable]
public class MultiBoardTests : ForumHostTests
{
    [Test]
    public async Task Host_Admin_Creates_And_Edits_Boards()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string NewBoard = "/Admin/EditBoard";

        var newAdmin = new Dictionary<string, string>
        {
            ["Input.Name"] = "The second board",
            ["Input.Description"] = "With its own admin",
            ["Input.Culture"] = "de-DE",
            ["Input.CreateAdminUser"] = "true",
            ["Input.UserName"] = "SecondAdmin",
            ["Input.UserEmail"] = "secondadmin@example.com",
            ["Input.UserPass1"] = HostApplication.Password,
            ["Input.UserPass2"] = "Another-Password-1"
        };

        // different passwords
        var (response, body) = await HtmlForms.SubmitAsync(admin, NewBoard, "Save", newAdmin);

        await PageAsync(response, body);

        this.Scalar("select count(*) from yaf_Board").Should().Be(1, "the board is not created with different passwords");

        // a new board with a new admin
        newAdmin["Input.UserPass2"] = HostApplication.Password;

        (response, body) = await HtmlForms.SubmitAsync(admin, NewBoard, "Save", newAdmin);

        await PageAsync(response, body);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Admin/Boards", $"the board is created: {Text(body)}");

        var second = this.Scalar("select BoardID from yaf_Board where Name = 'The second board'");

        second.Should().BeGreaterThan(1);
        this.Scalar("select count(*) from yaf_AspNetUsers where UserName = 'SecondAdmin' and EmailConfirmed = 1")
            .Should().Be(1, "the admin is created with the confirmed address");
        this.Scalar(
                $"select count(*) from yaf_UserGroup ug join yaf_Group g on g.GroupID = ug.GroupID join yaf_User u on u.UserID = ug.UserID where u.Name = 'SecondAdmin' and g.BoardID = {second} and (g.Flags & 1) = 1")
            .Should().Be(1, "the new admin is an admin of the new board");

        // a new board of the current admin
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            NewBoard,
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "The third board", ["Input.CreateAdminUser"] = "false" });

        await PageAsync(response, body);

        this.Scalar("select count(*) from yaf_Board where Name = 'The third board'").Should().Be(1, $"the board is created: {Text(body)}");

        // an unknown board
        (response, _) = await HtmlForms.GetAsync(admin, "/Admin/EditBoard/9999");

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().StartWith("/Info", "the unknown board is refused");

        // the name and the culture of the second board
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/Admin/EditBoard/{second}",
            "Save",
            new Dictionary<string, string> { ["Input.Name"] = "The renamed board", ["Input.Culture"] = "fr-FR" });

        await PageAsync(response, body);

        this.Scalar($"select count(*) from yaf_Board where BoardID = {second} and Name = 'The renamed board'")
            .Should().Be(1, $"the board is renamed: {Text(body)}");

        (response, body) = await HtmlForms.GetAsync(admin, $"/Admin/EditBoard/{second}");

        await PageAsync(response, body);

        body.Should().MatchRegex("<option[^>]*selected[^>]*value=\"fr-FR\"|<option[^>]*value=\"fr-FR\"[^>]*selected", "the culture of the board is shown");

        // the third board is deleted when its name is typed in
        var third = this.Scalar("select BoardID from yaf_Board where Name = 'The third board'");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Boards",
            "Delete",
            new Dictionary<string, string> { ["confirmName"] = "The wrong board" },
            form: $"form[action*='id={third}']");

        await PageAsync(response, body);

        body.Should().Contain("The typed board name did not match, the board was not deleted.");
        this.Scalar($"select count(*) from yaf_Board where BoardID = {third}").Should().Be(1);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Boards",
            "Delete",
            new Dictionary<string, string> { ["confirmName"] = " The third board " },
            form: $"form[action*='id={third}']");

        await PageAsync(response, body);

        body.Should().Contain("The board The third board was deleted.");
        this.Scalar($"select count(*) from yaf_Board where BoardID = {third}").Should().Be(0);

        // the board of the forum itself is not deleted (it has no delete button, the post is sent directly)
        var token = System.Text.RegularExpressions.Regex
            .Match(body, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"(?<t>[^\"]+)\"").Groups["t"].Value;

        using (var content = new FormUrlEncodedContent(new Dictionary<string, string> { ["__RequestVerificationToken"] = token }))
        {
            using var own = await admin.PostAsync("/Admin/Boards/Delete?id=1&confirmName=Host%20Integration%20Forum", content);

            own.Headers.Location!.ToString().Should().Contain("/Info");
        }

        this.Scalar("select count(*) from yaf_Board where BoardID = 1").Should().Be(1, "the board of the forum is kept");

        this.EventLogErrors().Should().BeEmpty("the boards are created without errors");
    }

    [Test]
    public async Task New_Board_Gets_Its_Folders_And_A_Failed_Admin_Account_Is_Shown()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var configuration = this.Host.App.Services.GetRequiredService<IOptions<BoardConfiguration>>().Value;

        configuration.MultiBoardFolders = true;

        string boardFolder = null;

        try
        {
            // the board of the current admin gets its folders
            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/EditBoard",
                "Save",
                new Dictionary<string, string> { ["Input.Name"] = "The board with folders", ["Input.CreateAdminUser"] = "false" });

            await PageAsync(response, body);

            var board = this.Scalar("select BoardID from yaf_Board where Name = 'The board with folders'");

            board.Should().BeGreaterThan(1, $"the board is created: {Text(body)}");

            boardFolder = Path.Combine(this.Host.App.Environment.WebRootPath, board.ToString());

            foreach (var folder in new[] { "Images/Avatars", "Images/Categories", "Images/Forums", "Images/Medals", "Uploads" })
            {
                Directory.Exists(Path.Combine(boardFolder, folder)).Should().BeTrue($"the folder {folder} of the board is created");
            }

            // the other tests start with one board
            (response, body) = await HtmlForms.SubmitAsync(
                admin,
                "/Admin/Boards",
                "Delete",
                new Dictionary<string, string> { ["confirmName"] = "The board with folders" },
                form: $"form[action*='id={board}']");

            await PageAsync(response, body);

            this.Scalar($"select count(*) from yaf_Board where BoardID = {board}").Should().Be(0);
        }
        finally
        {
            configuration.MultiBoardFolders = false;

            if (boardFolder is not null && Directory.Exists(boardFolder))
            {
                Directory.Delete(boardFolder, true);
            }
        }

        // the name of the new admin is taken: the board is not created
        var (failed, failedBody) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/EditBoard",
            "Save",
            new Dictionary<string, string>
            {
                ["Input.Name"] = "The board without admin",
                ["Input.CreateAdminUser"] = "true",
                ["Input.UserName"] = HostApplication.AdminName,
                ["Input.UserEmail"] = "taken@example.com",
                ["Input.UserPass1"] = HostApplication.Password,
                ["Input.UserPass2"] = HostApplication.Password
            });

        await PageAsync(failed, failedBody);

        failedBody.Should().Contain("Create User Failed:");
        this.Scalar("select count(*) from yaf_Board where Name = 'The board without admin'").Should().Be(0);
    }

    private static Task PageAsync(HttpResponseMessage response, string body)
    {
        response.StatusCode.Should().Be(HttpStatusCode.OK, Text(body));

        return Task.CompletedTask;
    }

    private static string Text(string body) => body[..Math.Min(1500, body.Length)];
}
