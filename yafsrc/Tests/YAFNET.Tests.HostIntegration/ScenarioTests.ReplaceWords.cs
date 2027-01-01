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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Admin > Replace Words: the list, the export, the dialogs (add, edit), the save of the dialog (a new word, an invalid
/// regular expression, a word that exists, html in the replacement) and the delete.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Manages_The_Replace_Words()
    {
        using var admin = await this.SignInAsync(HostApplication.AdminName);

        const string Page = "/Admin/ReplaceWords";

        // the dialog sends JSON
        Task<(HttpResponseMessage Response, string Body)> SaveAsync(string dialog, string badWord, string goodWord) =>
            HtmlForms.SubmitDialogAsync(
                admin,
                dialog,
                new Dictionary<string, string> { ["BadWord"] = badWord, ["GoodWord"] = goodWord });

        var (response, body) = await SaveAsync($"{Page}/Add", " darn ", "<b>gosh</b>");

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);

        var id = this.Scalar("select ID from yaf_Replace_Words where BadWord = 'darn'");

        id.Should().BeGreaterThan(0, $"the word is saved without the spaces: {body}");
        this.Value($"select GoodWord from yaf_Replace_Words where ID = {id}").Should().Be("gosh", "the html is removed");

        (response, body) = await SaveAsync($"{Page}/Add", "darn", "other");

        body.Should().Contain("The bad word already exists!");

        (response, body) = await SaveAsync($"{Page}/Add", "(unclosed", "other");

        body.Should().Contain("The Regular expression statement you have entered is invalid.");
        this.Scalar("select count(*) from yaf_Replace_Words where BadWord = '(unclosed'").Should().Be(0);

        // the list and the edit dialog
        (response, body) = await HtmlForms.GetAsync(admin, Page);

        OkPage(response, body);
        body.Should().Contain("darn").And.Contain("gosh");

        (response, body) = await SaveAsync($"{Page}/Edit?id={id}", "darned", "gosh");

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        this.Value($"select BadWord from yaf_Replace_Words where ID = {id}").Should().Be("darned", body);

        // without a good word the bad word is removed
        await SaveAsync($"{Page}/Edit?id={id}", "darned", null);

        (_, body) = await HtmlForms.SubmitAsync(admin, Page, "Test", new Dictionary<string, string> { ["TestInput"] = "a darned word" });

        body.Should().Contain("replace-test-text\">a  word<");

        await SaveAsync($"{Page}/Edit?id={id}", "darned", "gosh");

        // the export
        (response, body) = await HtmlForms.SubmitAsync(admin, Page, "Export");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/xml");
        body.Should().Contain("<BadWord>darned</BadWord>").And.Contain("<GoodWord>gosh</GoodWord>");

        // the delete
        (response, body) = await HtmlForms.SubmitAsync(
            admin,
            Page,
            "Delete",
            button: b => b.GetAttribute("formaction")?.Contains($"id={id}", StringComparison.OrdinalIgnoreCase) == true);

        OkPage(response, body);
        this.Scalar($"select count(*) from yaf_Replace_Words where ID = {id}").Should().Be(0, Shorten(body));
    }
}
