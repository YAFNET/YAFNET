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

namespace YAF.Tests.Web;

using System.Threading.Tasks;

using Autofac;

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
using YAF.Types.Objects.Model;
using YAF.Web.TagHelpers;

/// <summary>
/// A signature is rendered the same way in all places: below the posts of a topic (<c>messagePostData</c>), below a
/// message of the <c>message</c> tag (with the signature attribute or the signature of the current message) and in the
/// signature previews (<c>signature</c>): the text is encoded (<c>1 &lt; 2 &gt; 0</c> stays, HTML tags are text, no
/// script), the BB codes are formatted.
/// </summary>
[TestFixture]
[NonParallelizable]
public class SignatureRenderingTests
{
    /// <summary>
    /// A signature with the characters of HTML, an HTML tag, a script and a BB code.
    /// </summary>
    private const string Signature = "1 < 2 > 0 & [b]bold[/b] <b>tag</b> <script>alert(1)</script>";

    private const int AuthorId = 2;

    private static readonly DateTime Posted = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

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
            },
            useDatabase: true);

        this.board.BoardSettings.AllowSignatures = true;
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    public async Task The_Signature_Below_A_Post_Of_A_Topic_Is_Encoded_And_Its_BB_Codes_Formatted()
    {
        var signature = await PostSignatureAsync(
            new MessagePostDataTagHelper
            {
                ShowSignature = true,
                PagedMessage = new PagedMessage
                               {
                                   MessageID = 5,
                                   UserID = AuthorId,
                                   Message = "Hello",
                                   Posted = Posted,
                                   Edited = Posted,
                                   Flags = new MessageFlags { IsBBCode = true, IsHtml = false }.BitValue,
                                   Signature = Signature
                               }
            });

        AssertFormatted(signature);
    }

    [Test]
    public async Task The_Signature_Previews_Look_Like_The_Signature_Below_A_Post()
    {
        var topic = await PostSignatureAsync(
            new MessagePostDataTagHelper
            {
                PagedMessage = new PagedMessage
                               {
                                   MessageID = 5,
                                   UserID = AuthorId,
                                   Message = "Hello",
                                   Posted = Posted,
                                   Edited = Posted,
                                   Flags = new MessageFlags { IsBBCode = true, IsHtml = false }.BitValue,
                                   Signature = Signature
                               }
            });

        // the preview of Edit Signature and of the admin page of a user
        var previewOutput = Output("signature");

        await new SignaturePreviewTagHelper { DisplayUserID = AuthorId, Signature = Signature }.ProcessAsync(
            Context(),
            previewOutput);

        var preview = CardBody(previewOutput.Content.GetContent());

        AssertFormatted(preview);
        preview.Should().Be(topic, "the preview shows the signature like the topic");
    }

    [Test]
    public async Task The_Message_Tag_Renders_The_Signature_Like_The_Topic()
    {
        // with the signature attribute (the text of the message attribute, e.g. the advertisement)
        var withAttribute = await PostSignatureAsync(
            new MessagePostTagHelper { Message = "Hello", Signature = Signature, DisplayUserId = AuthorId });

        // with the signature of the current message (e.g. the deleted message, the last posts of a profile)
        var withCurrentMessage = await PostSignatureAsync(
            new MessagePostTagHelper
            {
                CurrentMessage = new Message
                                 {
                                     ID = 5,
                                     UserID = AuthorId,
                                     MessageText = "Hello",
                                     Posted = DateTime.UtcNow,
                                     Flags = new MessageFlags { IsBBCode = true, IsHtml = false }.BitValue,
                                     Signature = Signature
                                 }
            });

        AssertFormatted(withAttribute);
        AssertFormatted(withCurrentMessage);
        withCurrentMessage.Should().Be(withAttribute);
    }

    [Test]
    public async Task All_Places_Use_The_Signature_Formatting()
    {
        var format = this.board.Resolve<IFormatMessage>();

        var formatted = await format.FormatSignatureAsync(Signature, 0, AuthorId);

        AssertFormatted(formatted);
        formatted.Should().Be(await format.FormatMessageWithAllBBCodesAsync(Signature, 0, AuthorId));

        (await format.FormatSignatureAsync(null, 0, AuthorId)).Should().BeEmpty();
    }

    /// <summary>
    /// Checks a formatted signature: encoded text, the BB code formatted, no HTML of the user.
    /// </summary>
    private static void AssertFormatted(string signature)
    {
        signature.Should().Contain("1 &lt; 2 &gt; 0 &amp;", "the text is shown as typed");
        signature.Should().Contain("&lt;b&gt;tag&lt;/b&gt;", "HTML tags of the user are text");
        signature.Should().Contain("&lt;script&gt;").And.NotContain("<script", "no script of the user");
        signature.Should().NotContain("[b]", "the BB code is formatted").And.Contain("bold");
    }

    /// <summary>
    /// Renders a message tag helper and returns the content of the signature below the message.
    /// </summary>
    private static async Task<string> PostSignatureAsync(MessagePostTagHelper helper)
    {
        var output = Output("message");

        await helper.ProcessAsync(Context(), output);

        var html = output.Content.GetContent();

        const string Marker = "<div class=\"card-message-signature post-signature\">";

        html.Should().Contain(Marker, "the signature is shown below the message");

        return CardBody(html[html.IndexOf(Marker, StringComparison.Ordinal)..]);
    }

    /// <summary>
    /// The content of the (first) card body of the html, without the closing tags of the card.
    /// </summary>
    private static string CardBody(string html)
    {
        const string Body = "<div class=\"card-body\">";

        var start = html.IndexOf(Body, StringComparison.Ordinal);

        start.Should().BeGreaterThanOrEqualTo(0);

        var content = html[(start + Body.Length)..];

        while (content.EndsWith("</div>", StringComparison.Ordinal))
        {
            content = content[..^"</div>".Length];
        }

        return content;
    }

    private static TagHelperContext Context()
    {
        return new TagHelperContext([], new Dictionary<object, object>(), "test");
    }

    private static TagHelperOutput Output(string tagName)
    {
        return new TagHelperOutput(
            tagName,
            [],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));
    }
}
