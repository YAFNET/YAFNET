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

namespace YAF.Tests.Services;

using System.Threading.Tasks;

using Autofac;

using YAF.Core.BBCode;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Extensions;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;

/// <summary>
/// Posts with cached replace rules (one rule engine per flag combination, like in the forum):
/// nothing of the first post may be kept for the other posts.
/// </summary>
[TestFixture]
[NonParallelizable]
public class CachedReplaceRulesTests
{
    private const string Image = "[img]http://example.com/a.png[/img]";

    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        var engines = new Dictionary<int, IProcessReplaceRules>();

        this.board = new TestBoardContext(
            b =>
            {
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(
                    _ => flags =>
                    {
                        var key = flags.ToIntOfBits();

                        if (!engines.TryGetValue(key, out var engine))
                        {
                            var value = engine = new ProcessReplaceRules();
                            engines.Add(key, value);
                        }

                        return engine;
                    });
                b.RegisterType<BBCodeService>().As<IBBCodeService>();
                b.RegisterType<FormatMessage>().As<IFormatMessage>();
                b.RegisterType<BadWordReplace>().As<IBadWordReplace>();
            },
            useDatabase: true);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The images of every post open in the lightbox and are a gallery of their own")]
    public async Task Gallery_Of_The_Post_Test()
    {
        (await this.FormatAsync(11, Image)).Should().Contain("data-gallery=\"gallery-11\"");
        (await this.FormatAsync(12, Image)).Should().Contain("data-gallery=\"gallery-12\"").And.NotContain("gallery-11");
        (await this.FormatAsync(13, "[img=http://example.com/a.png]A picture[/img]")).Should()
            .Contain("data-gallery=\"gallery-13\"");
    }

    [Test]
    [Description("The script of the lightbox only opens links with data-toggle=lightbox")]
    public async Task Lightbox_Test()
    {
        (await this.FormatAsync(11, Image)).Should().Contain("data-toggle=\"lightbox\"");
        (await this.FormatAsync(11, "[img=http://example.com/a.png]A picture[/img]")).Should()
            .Contain("data-toggle=\"lightbox\"");
    }

    [Test]
    [Description("A text without a post (e.g. a preview or a signature) that is shown first does not remove the gallery of the posts")]
    public async Task Text_Without_Post_First_Test()
    {
        var service = this.board.Resolve<IBBCodeService>();

        (await this.FormatAsync(0, Image)).Should().Contain("<img").And.NotContain("data-gallery");
        (await service.MakeHtmlAsync(Image, true, false)).Should().NotContain("data-gallery");

        (await this.FormatAsync(11, Image)).Should().Contain("data-gallery=\"gallery-11\"");

        // and the other way round
        (await this.FormatAsync(0, Image)).Should().NotContain("data-gallery");
        (await service.MakeHtmlAsync(Image, true, false)).Should().NotContain("data-gallery");
    }

    private Task<string> FormatAsync(int messageId, string message)
    {
        return this.board.Resolve<IFormatMessage>()
            .FormatMessageWithAllBBCodesAsync(message, messageId, 2, false, DateTime.UtcNow);
    }
}
