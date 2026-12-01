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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.HostIntegration;

using System.IO;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Albums, replies and quotes, the message history, the page access of an admin and the bulk actions of the users list.
/// </summary>
public partial class ScenarioTests
{
    /// <summary>
    /// A PNG image of 1x1 pixel.
    /// </summary>
    private static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    /// <summary>
    /// The names of the uploaded album images (the uploads folder is in the web root of the repository).
    /// </summary>
    private readonly List<string> uploadedImages = [];

    [TearDown]
    public void DeleteUploadedImages()
    {
        // a failing test leaves its files
        this.uploadedImages.SelectMany(this.AlbumFiles).ToList().ForEach(File.Delete);
        this.uploadedImages.Clear();
    }

    [Test]
    public async Task Admin_Creates_An_Album_And_Deletes_It()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var adminId = this.UserId(HostApplication.AdminName);

        // the albums are turned off in a new forum
        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/HostSettings",
            "Save",
            new Dictionary<string, string> { ["Input.EnableAlbum"] = "true" });

        OkPage(response, body);

        var fileName = $"beach-{Guid.NewGuid():N}.png";

        this.uploadedImages.Add(fileName);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/EditAlbumImages/new",
            "Upload",
            new Dictionary<string, string> { ["AlbumTitle"] = "Holidays" },
            files: new Dictionary<string, HtmlForms.FormFile>
            {
                ["ImageFiles"] = new(fileName, Png, "image/png")
            });

        OkPage(response, body);

        var albumId = this.Scalar($"select max(AlbumID) from yaf_UserAlbum where UserID = {adminId}");
        var imageId = this.Scalar($"select max(ImageID) from yaf_UserAlbumImage where AlbumID = {albumId}");

        albumId.Should().BeGreaterThan(0, Shorten(body));
        imageId.Should().BeGreaterThan(0, Shorten(body));
        this.AlbumFiles(fileName).Should().ContainSingle("the image is saved in the uploads");

        foreach (var page in new[] { $"/Albums/{adminId}", $"/Album/{adminId}/{albumId}", $"/EditAlbumImages/{albumId}" })
        {
            var (albumPage, albumBody) = await HtmlForms.GetAsync(admin, page);

            OkPage(albumPage, albumBody);
        }

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/EditAlbumImages/{albumId}",
            "UpdateTitle",
            new Dictionary<string, string> { ["AlbumTitle"] = "Summer holidays" });

        OkPage(response, body);

        this.Value($"select Title from yaf_UserAlbum where AlbumID = {albumId}").Should().Be("Summer holidays");

        (response, body) = await HtmlForms.SubmitAsync(admin, $"/EditAlbumImages/{albumId}", "DeleteImage");

        OkPage(response, body);

        // an album without images is deleted
        this.Scalar($"select count(*) from yaf_UserAlbumImage where ImageID = {imageId}").Should().Be(0);
        this.Scalar($"select count(*) from yaf_UserAlbum where AlbumID = {albumId}").Should().Be(0, "the empty album is deleted");
        this.AlbumFiles(fileName).Should().BeEmpty("the file of the image is deleted");

        // a second album, deleted with its images by the delete button (the default handler of the page)
        var secondFile = $"mountain-{Guid.NewGuid():N}.png";

        this.uploadedImages.Add(secondFile);

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/EditAlbumImages/new",
            "Upload",
            new Dictionary<string, string> { ["AlbumTitle"] = "Mountains" },
            files: new Dictionary<string, HtmlForms.FormFile> { ["ImageFiles"] = new(secondFile, Png, "image/png") });

        OkPage(response, body);

        var secondAlbumId = this.Scalar($"select max(AlbumID) from yaf_UserAlbum where UserID = {adminId}");

        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            $"/EditAlbumImages/{secondAlbumId}",
            button: b => b.GetAttribute("formaction") == $"/EditAlbumImages/{secondAlbumId}?albumId={secondAlbumId}");

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_UserAlbum where AlbumID = {secondAlbumId}").Should().Be(0, "the album is deleted");
        this.AlbumFiles(secondFile).Should().BeEmpty("the files of the album are deleted");
    }

    [Test]
    public async Task Member_Replies_Quotes_And_Sees_The_Message_History()
    {
        await this.RegisterAsync("Opener");
        await this.RegisterAsync("Replier");
        await this.RegisterAsync("Quoter");

        var messageId = await this.PostTopicAsync("Opener", "A topic with replies", "The original text");

        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");
        var forumId = this.Scalar($"select ForumID from yaf_Topic where TopicID = {topicId}");

        using var replier = await this.SignInAsync("Replier");

        var (response, body) = await HtmlForms.SubmitAsync(
            replier,
            $"/PostMessage?t={topicId}&f={forumId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "A plain reply" });

        OkPage(response, body);

        // the quote is in the editor of the page (another user, a user waits 30 seconds between two posts)
        using var quoter = await this.SignInAsync("Quoter");

        (response, body) = await HtmlForms.SubmitAsync(
            quoter,
            $"/PostMessage?t={topicId}&f={forumId}&q={messageId}",
            "PostReply");

        OkPage(response, body);

        this.Scalar($"select count(*) from yaf_Message where TopicID = {topicId} and (Flags & 8) = 0").Should().Be(3, Shorten(body));
        this.Value($"select Message from yaf_Message where TopicID = {topicId} order by MessageID desc limit 1")
            .Should().BeOfType<string>().Which.Should().Contain("[quote", "the reply quotes the first post");

        using var opener = await this.SignInAsync("Opener");

        (response, body) = await HtmlForms.SubmitAsync(
            opener,
            $"/EditMessage/{messageId}",
            "PostReply",
            new Dictionary<string, string> { ["Input.Editor"] = "The changed text", ["Input.ReasonEditor"] = "better" });

        OkPage(response, body);

        // the two versions compared
        (response, body) = await HtmlForms.SubmitAsync(
            opener,
            $"/MessageHistory?m={messageId}",
            "ShowDiff",
            new Dictionary<string, string>
            {
                ["RevisionsList[0].Selected"] = "true", ["RevisionsList[1].Selected"] = "true"
            });

        OkPage(response, body);

        body.Should().Contain("original", $"the history shows the text before the edit: {Shorten(body)}");

        // an admin restores the first version
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        (response, body) = await HtmlForms.SubmitAsync(admin, $"/MessageHistory?m={messageId}", "Restore");

        OkPage(response, body);

        this.Value($"select Message from yaf_Message where MessageID = {messageId}").Should().Be("The original text", Shorten(body));
    }

    [Test]
    public async Task Admin_Grants_And_Revokes_The_Pages_Of_Another_Admin()
    {
        var helperId = await this.RegisterAsync("Helper");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.SubmitAsync(
            admin,
            "/Admin/Users",
            "BulkAddRole",
            new Dictionary<string, string> { ["SelectedUsers"] = helperId.ToString(), ["BulkRole"] = this.AdministratorsGroupId() });

        OkPage(response, body);

        using var list = await admin.GetAsync("/Admin/PageAccessList");

        (await list.Content.ReadAsStringAsync()).Should().Contain($"/Admin/PageAccessEdit/{helperId}", "the new admin is listed");

        (response, body) = await HtmlForms.SubmitAsync(admin, $"/Admin/PageAccessEdit/{helperId}", "GrantAll");

        OkPage(response, body);

        using var helper = await this.SignInAsync("Helper");

        using (var granted = await helper.GetAsync("/Admin/Users"))
        {
            granted.StatusCode.Should().Be(HttpStatusCode.OK, "the admin may open the granted page");
        }

        (response, body) = await HtmlForms.SubmitAsync(admin, $"/Admin/PageAccessEdit/{helperId}", "RevokeAll");

        OkPage(response, body);

        (response, body) = await HtmlForms.SubmitAsync(admin, $"/Admin/PageAccessEdit/{helperId}", "Save");

        OkPage(response, body);

        using var revoked = await helper.GetAsync("/Admin/Users");

        revoked.StatusCode.Should().NotBe(HttpStatusCode.OK, "the page access is revoked");
    }

    [Test]
    public async Task Admin_Uses_The_Bulk_Actions_Of_The_Users()
    {
        var userId = await this.RegisterAsync("Bulky");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task BulkAsync(string handler, Dictionary<string, string> values = null)
        {
            values ??= [];
            values["SelectedUsers"] = userId.ToString();

            var (response, body) = await HtmlForms.SubmitAsync(admin, "/Admin/Users", handler, values);

            OkPage(response, body);
        }

        await BulkAsync(
            "BulkSuspend",
            new Dictionary<string, string> { ["BulkSuspendCount"] = "3", ["BulkSuspendReason"] = "Bulk test" });

        this.Value($"select Suspended from yaf_User where UserID = {userId}").Should().NotBeOfType<DBNull>();

        await BulkAsync("BulkUnsuspend");

        this.Value($"select Suspended from yaf_User where UserID = {userId}").Should().BeOfType<DBNull>();

        // an account that is not approved yet
        this.Scalar($"update yaf_User set Flags = Flags & ~2 where UserID = {userId}");

        await BulkAsync("BulkApprove");

        this.Scalar($"select Flags & 2 from yaf_User where UserID = {userId}").Should().Be(2, "the account is approved");

        var memberOfAdministrators =
            $"select count(*) from yaf_UserGroup where UserID = {userId} and GroupID = {this.AdministratorsGroupId()}";

        await BulkAsync("BulkAddRole", new Dictionary<string, string> { ["BulkRole"] = this.AdministratorsGroupId() });

        this.Scalar(memberOfAdministrators).Should().Be(1, "the role is added");

        await BulkAsync("BulkRemoveRole", new Dictionary<string, string> { ["BulkRole"] = this.AdministratorsGroupId() });

        this.Scalar(memberOfAdministrators).Should().Be(0, "the role is removed");

        await BulkAsync("BulkDelete");

        this.UserId("Bulky").Should().Be(0, "the user is deleted");
    }

    /// <summary>
    /// The id of the role Administrators (the bulk actions send the id).
    /// </summary>
    private string AdministratorsGroupId()
    {
        return this.Scalar("select GroupID from yaf_Group where Name = 'Administrators' and BoardID = 1").ToString();
    }

    /// <summary>
    /// The files of the uploads folder for an album image.
    /// </summary>
    private List<string> AlbumFiles(string fileName)
    {
        var uploads = Path.Combine(this.Host.App.Environment.WebRootPath, "uploads");

        return Directory.Exists(uploads)
            ? [.. Directory.EnumerateFiles(uploads, $"*{Path.GetFileNameWithoutExtension(fileName)}*", SearchOption.AllDirectories)]
            : [];
    }
}
