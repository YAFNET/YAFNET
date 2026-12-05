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

namespace YAF.Tests.Services;

using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using OEmbed.Core;
using OEmbed.Core.Interfaces;

using ServiceStack.OrmLite;

using YAF.Core.BBCode;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;
using YAF.Web.BBCodes;

using BBCodeModel = YAF.Types.Models.BBCode;

/// <summary>
/// The [media] BB code: only a valid url is embedded, an url the providers don't know stays empty, the frame gets the
/// title of the media for the screen readers.
/// </summary>
[TestFixture]
[NonParallelizable]
public class MediaBBCodeModuleTests
{
    private const string MediaRegex = @"\[media\](?<inner>.+?)\[\/media\]";

    private TestBoardContext board;

    private IOEmbed embed;

    private int author;

    [SetUp]
    public void SetUp()
    {
        this.embed = Substitute.For<IOEmbed>();

        this.board = new TestBoardContext(
            b =>
            {
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(_ => _ => new ProcessReplaceRules());
                b.RegisterType<BBCodeService>().As<IBBCodeService>();
                b.RegisterInstance(this.embed).As<IOEmbed>();
            },
            useDatabase: true);

        this.author = this.board.Database.AddUser("MediaAuthor");
        this.board.LoginAs(this.author);

        using var connection = this.board.Database.Open();

        connection.Insert(
            new BBCodeModel
            {
                BoardID = TestDatabase.BoardId,
                Name = "MEDIA",
                SearchRegex = MediaRegex,
                UseModule = true,
                ModuleClass = typeof(MediaBBCodeModule).AssemblyQualifiedName,
                ExecOrder = 1
            });
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [TestCase("no url")]
    [TestCase("/relative/video")]
    [Description("Only an absolute url is sent to the providers")]
    public async Task Invalid_Url_Is_Not_Embedded_Test(string url)
    {
        var html = await this.FormatAsync($"before [media]{url}[/media] after");

        html.Should().NotContain("data-oembed-url");
        await this.embed.DidNotReceiveWithAnyArgs().EmbedAsync(default, default);
    }

    [Test]
    [Description("An url no provider knows is not embedded")]
    public async Task Unknown_Media_Is_Not_Embedded_Test()
    {
        this.embed.EmbedAsync(Arg.Any<string>(), Arg.Any<string>()).Returns(Task.FromResult<Response>(null));

        var html = await this.FormatAsync("[media]https://example.com/unknown[/media]");

        html.Should().NotContain("data-oembed-url");
        await this.embed.Received(1).EmbedAsync("https://example.com/unknown", Arg.Any<string>());
    }

    [Test]
    [Description("A frame without a title gets the (encoded) title of the media, a frame with a title keeps it")]
    public async Task Frame_Gets_A_Title_Test()
    {
        this.embed.EmbedAsync("https://example.com/video", Arg.Any<string>()).Returns(
            new Response { Type = "video", Title = "Tom & \"Jerry\"", Html = "<iframe src=\"https://example.com/embed\"></iframe>" });
        this.embed.EmbedAsync("https://example.com/titled", Arg.Any<string>()).Returns(
            new Response { Type = "rich", Html = "<iframe title=\"Own title\" src=\"https://example.com/embed2\"></iframe>" });
        this.embed.EmbedAsync("https://example.com/provider", Arg.Any<string>()).Returns(
            new Response { Type = "video", ProviderName = "Provider", Html = "<IFRAME src=\"https://example.com/embed3\"></IFRAME>" });

        var html = await this.FormatAsync(
            "[media]https://example.com/video[/media] [media]https://example.com/titled[/media] [media]https://example.com/provider[/media]");

        html.Should().Contain("<div data-oembed-url=\"https://example.com/video\" class=\"ratio ratio-16x9\">");
        html.Should().Contain("<iframe title=\"Tom &amp; &quot;Jerry&quot;\" src=\"https://example.com/embed\"></iframe>");
        html.Should().Contain("<iframe title=\"Own title\" src=\"https://example.com/embed2\"></iframe>");
        html.Should().NotContain("<iframe title=\"https://example.com/titled\"", "the own title is kept");
        html.Should().Contain("<iframe title=\"Provider\" src=\"https://example.com/embed3\">", "the provider name without a title");
    }

    [Test]
    [Description("A response that can not be rendered (unknown type, no html) does not break the post")]
    public async Task Unrenderable_Response_Test()
    {
        this.embed.EmbedAsync(Arg.Any<string>(), Arg.Any<string>()).Returns(new Response { Type = "strange" });

        var html = await this.FormatAsync("before [media]https://example.com/strange[/media] after");

        html.Should().StartWith("before ").And.EndWith(" after");
    }

    private Task<string> FormatAsync(string message)
    {
        return this.board.Resolve<IBBCodeService>().FormatMessageWithCustomBBCodeAsync(message, 1, this.author);
    }
}
