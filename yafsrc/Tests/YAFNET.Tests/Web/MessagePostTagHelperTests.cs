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

namespace YAF.Tests.Web;

using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Razor.TagHelpers;

using NSubstitute;

using YAF.Core.BBCode;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;
using YAF.Web.TagHelpers;

/// <summary>
/// The <c>message</c> tag (a reported post, the last posts of a profile, the message to delete): a deleted message shows
/// the note with the reason instead of the text, a message that is not formatted is shown as text, an edited message
/// gets the edit note and the first post of a topic with an answer the link to the answer.
/// </summary>
[TestFixture]
[NonParallelizable]
public class MessagePostTagHelperTests
{
    private const int AuthorId = 2;

    private readonly IUserDisplayName names = Substitute.For<IUserDisplayName>();

    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        var users = Substitute.For<IAspNetUsersHelper>();

        users.IsGuestUser(Arg.Any<int>()).Returns(false);

        this.board = new TestBoardContext(
            b =>
            {
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(_ => _ => new ProcessReplaceRules());
                b.RegisterType<BBCodeService>().As<IBBCodeService>();
                b.RegisterType<FormatMessage>().As<IFormatMessage>();
                b.RegisterType<BadWordReplace>().As<IBadWordReplace>();
                b.RegisterInstance(users).As<IAspNetUsersHelper>();
                b.RegisterInstance(this.names).As<IUserDisplayName>();
                b.RegisterInstance(Substitute.For<IHtmlHelper>()).As<IHtmlHelper>();
                b.RegisterType<DateTimeService>().As<IDateTimeService>();
            },
            useDatabase: true);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    public async Task A_Deleted_Message_Shows_The_Note_With_The_Reason()
    {
        var html = await RenderAsync(
            Message(
                new MessageFlags { IsBBCode = true, IsDeleted = true },
                m =>
                {
                    m.IsModeratorChanged = true;
                    m.DeleteReason = "spam &amp; ads";
                }));

        html.Should().Contain("post-deleted-note").And.Contain("[POSTS.MESSAGEDELETED_MOD]", "deleted by a moderator");
        html.Should().Contain(": spam &amp; ads", "the stored reason is encoded once");
        html.Should().NotContain("Hello", "the text of a deleted message is not shown");

        // deleted by the user without a reason
        html = await RenderAsync(Message(new MessageFlags { IsBBCode = true, IsDeleted = true }, _ => { }));

        html.Should().Contain("[POSTS.MESSAGEDELETED_USER]").And.Contain("[DEFAULT.EDIT_REASON_NA]");
    }

    [Test]
    public async Task A_Message_That_Is_Not_Formatted_Is_Shown_As_Text()
    {
        var html = await RenderAsync(Message(new MessageFlags { NotFormatted = true }, m => m.MessageText = "<b>[b]raw[/b]</b>"));

        html.Should().Be("&lt;b&gt;[b]raw[/b]&lt;/b&gt;", "no BB code is formatted, the text is encoded");
    }

    [Test]
    public async Task An_Edited_Message_Gets_The_Edit_Note_And_The_First_Post_The_Answer_Link()
    {
        var html = await RenderAsync(
            Message(
                new MessageFlags { IsBBCode = true },
                m =>
                {
                    m.Edited = m.Posted.AddHours(1);
                    m.EditReason = "typo";
                    m.EditedBy = AuthorId;
                    m.AnswerMessageId = 9;
                    m.Position = 0;
                }));

        html.Should().StartWith("Hello <strong>world</strong>");
        html.Should().Contain("class=\"post-edited\"").And.Contain("[POSTS.EDITED_BY_USER]").And.Contain("typo");
        html.Should().Contain("post-answer-link").And.Contain("[DEFAULT.GO_TO_ANSWER]");

        // not edited: the answer link, not shown when it is turned off (e.g. a reported post)
        (await RenderAsync(Message(new MessageFlags { IsBBCode = true }, m => m.AnswerMessageId = 9)))
            .Should().Contain("post-answer-link").And.NotContain("post-edited");

        (await RenderAsync(Message(new MessageFlags { IsBBCode = true }, m => m.AnswerMessageId = 9), showAnswerLink: false))
            .Should().NotContain("post-answer-link");

        // an edit within the edit time out is no edit
        (await RenderAsync(Message(new MessageFlags { IsBBCode = true }, m => m.Edited = m.Posted.AddSeconds(1))))
            .Should().NotContain("post-edited");
    }

    [Test]
    public async Task A_Wiki_Post_Shows_The_Name_Of_The_Member_Who_Edited_It()
    {
        this.board.Localization.Add("POSTS", "EDITED_BY_NAME", "by {0}");
        this.names.GetNameById(7).Returns("Bob");

        Message Edited(bool wiki, int editor) =>
            Message(
                new MessageFlags { IsBBCode = true, IsWiki = wiki },
                m =>
                {
                    m.Edited = m.Posted.AddHours(1);
                    m.EditedBy = editor;
                });

        (await RenderAsync(Edited(true, 7))).Should().Contain("by Bob").And.NotContain("EDITED_BY_USER");
        (await RenderAsync(Edited(true, AuthorId))).Should().Contain("[POSTS.EDITED_BY_USER]");
        (await RenderAsync(Edited(false, 7))).Should().Contain("[POSTS.EDITED_BY_USER]");
    }

    private static Message Message(MessageFlags flags, Action<Message> change)
    {
        var posted = DateTime.UtcNow.AddDays(-1);

        var message = new Message
                      {
                          ID = 5,
                          TopicID = 1,
                          UserID = AuthorId,
                          MessageText = "Hello [b]world[/b]",
                          Posted = posted,
                          Edited = posted,
                          Flags = flags.BitValue
                      };

        change(message);

        return message;
    }

    private static async Task<string> RenderAsync(Message message, bool showAnswerLink = true)
    {
        var output = new TagHelperOutput(
            "message",
            [],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        var helper = new MessagePostTagHelper
                     {
                         CurrentMessage = message,
                         ShowAttachments = false,
                         ShowSignature = false,
                         ShowEditMessage = true,
                         ShowAnswerMessageLink = showAnswerLink
                     };

        await helper.ProcessAsync(
            new TagHelperContext([], new Dictionary<object, object>(), "test"),
            output);

        return output.Content.GetContent();
    }
}
