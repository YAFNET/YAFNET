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

using Autofac;

using NSubstitute;

using OEmbed.Core;
using OEmbed.Core.Interfaces;

using ServiceStack.OrmLite;

using YAF.Core.BBCode;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;
using YAF.Web.BBCodes;

using BBCodeModel = YAF.Types.Models.BBCode;

/// <summary>
/// The [media] BB code: the media of a provider is embedded, a response that can not be shown is left out.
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
                b.RegisterType<YAF.Core.BBCode.BBCode>().As<IBBCode>();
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

    [Test]
    [Description("The media of a provider is embedded, an url no provider knows is not")]
    public void Media_Is_Embedded_Test()
    {
        this.embed.Embed("https://example.com/video", Arg.Any<string>()).Returns(
            new Response { Type = "video", Html = "<iframe src=\"https://example.com/embed\"></iframe>" });

        var html = this.Format("[media]https://example.com/video[/media] [media]https://example.com/unknown[/media]");

        html.Should().Contain("<div data-oembed-url=\"https://example.com/video\" class=\"ratio ratio-16x9\"><iframe src=\"https://example.com/embed\"></iframe></div>");
        html.Should().NotContain("data-oembed-url=\"https://example.com/unknown\"");
    }

    [Test]
    [Description("A response that can not be rendered (unknown type, no html) does not break the post")]
    public void Unrenderable_Response_Test()
    {
        this.embed.Embed(Arg.Any<string>(), Arg.Any<string>()).Returns(new Response { Type = "strange" });

        var html = this.Format("before [media]https://example.com/strange[/media] after");

        html.Should().StartWith("before ").And.EndWith(" after");
        html.Should().NotContain("data-oembed-url");
    }

    private string Format(string message)
    {
        return this.board.Resolve<IBBCode>().FormatMessageWithCustomBBCode(
            message,
            new MessageFlags { IsBBCode = true },
            this.author,
            1);
    }
}
