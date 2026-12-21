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

using System.IO;
using System.Xml.Linq;

using Autofac;

using NSubstitute;

using OEmbed.Core;
using OEmbed.Core.Interfaces;

using ServiceStack.OrmLite;

using YAF.Core.BBCode;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;

using BBCodeModel = YAF.Types.Models.BBCode;

/// <summary>
/// Nested BB codes: a value that is written into an html attribute never ends the attribute, with the BB code
/// extensions of the forum and with the extensions of an admin.
/// </summary>
[TestFixture]
[NonParallelizable]
public class BBCodeAttributeTests
{
    private const string Marker = "zzmark";

    /// <summary>
    /// The BB codes, {0} is the place of the text (or of a nested BB code).
    /// </summary>
    private readonly static string[] Codes =
    [
        "{0}", "[url]{0}[/url]", "[url]http://a.example/{0}[/url]", "[url={0}]t[/url]", "[url=http://a.example]{0}[/url]",
        "[email]{0}[/email]", "[email={0}]t[/email]", "[email=a@b.example]{0}[/email]",
        "[img]{0}[/img]", "[img]http://a.example/b.jpg{0}[/img]", "[img={0}]d[/img]", "[img=http://a.example/b.jpg]{0}[/img]",
        "[audio]{0}[/audio]", "[audio]http://a.example/{0}[/audio]", "[facebook]{0}[/facebook]",
        "[facebook]https://www.facebook.com/{0}[/facebook]", "[dailymotion]http://dailymotion.com/video/{0}[/dailymotion]",
        "[youtube]{0}youtube.com/watch?v=12345678901[/youtube]", "[vimeo]{0}vimeo.com/123{0}[/vimeo]",
        "[instagram]{0}.instagram.com/p/12345678901[/instagram]", "[twitter]https://twitter.com/{0}/status/1{0}[/twitter]",
        "[media]{0}[/media]", "[spoiler]{0}[/spoiler]", "[quote={0}]t[/quote]", "[quote]{0}[/quote]", "[code={0}]t[/code]",
        "[code]{0}[/code]", "[noparse]{0}[/noparse]", "[font={0}]t[/font]", "[color={0}]t[/color]", "[size={0}]t[/size]",
        "[note={0}]t[/note]", "[b]{0}[/b]", "[list]\r\n[*]{0}\r\n[/list]", "[custom={0}]t[/custom]", "[custom=a]{0}[/custom]"
    ];

    private readonly static string[] Texts =
    [
        $"x on{Marker}=1 y", $"x\n\ron{Marker}=1 y=", $"https://www.youtube.com/on{Marker}=1//", $"\" on{Marker}=1 '",
        $"http://dailymotion.com/video/x on{Marker}=1 y", $"http://a.example/ https://b.example/on{Marker}=1//",
        $"<img src=x on{Marker}=1>", $"&lt;img src=x on{Marker}=1&gt;"
    ];

    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        var rules = new ProcessReplaceRules();
        var embed = Substitute.For<IOEmbed>();
        var response = new Response { Type = "video", Html = "<iframe src=\"https://embed.example/1\"></iframe>" };

        embed.Embed(Arg.Any<string>(), Arg.Any<string>()).Returns(response);

        this.board = new TestBoardContext(
            b =>
            {
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(_ => _ => rules);
                b.RegisterType<YAF.Core.BBCode.BBCode>().As<IBBCode>();
                b.RegisterType<FormatMessage>().As<IFormatMessage>();
                b.RegisterType<BadWordReplace>().As<IBadWordReplace>();
                b.RegisterInstance(embed).As<IOEmbed>();
            },
            useDatabase: true);

        this.board.LoginAs(this.board.Database.AddUser("Reader"));
        this.board.BoardSettings.UseNoFollowLinks = false;
        this.board.BoardSettings.BlankLinks = false;

        using var connection = this.board.Database.Open();

        // the BB code extensions of the forum, without the ones that only show data of the database
        foreach (var element in XDocument.Load(ExtensionsFile()).Root!.Elements()
                     .Where(e => (string)e.Element("Name") is not ("USERLINK" or "ATTACH" or "ALBUMIMG")))
        {
            connection.Insert(
                new BBCodeModel
                {
                    BoardID = TestDatabase.BoardId,
                    Name = (string)element.Element("Name"),
                    SearchRegex = (string)element.Element("SearchRegex"),
                    ReplaceRegex = (string)element.Element("ReplaceRegex"),
                    Variables = (string)element.Element("Variables"),
                    UseModule = (bool)element.Element("UseModule"),
                    ModuleClass = (string)element.Element("ModuleClass"),
                    ExecOrder = (int)element.Element("ExecOrder")
                });
        }

        // extensions of an admin (and of older versions) that accept any text
        AddCode(connection, "CUSTOM", @"\[custom=(?<value>[^\]]*)\](?<inner>.+?)\[/custom\]", "<div data-value=\"${value}\" title='${inner}'>${inner}</div>", "value", 200);
        AddCode(connection, "OLDAUDIO", @"\[oldaudio\](?<inner>.+?)\[/oldaudio\]", "<audio controls><source src=\"${inner}\" type=\"audio/mpeg\"></audio>", null, 201);
        AddCode(
            connection,
            "OLDVIDEO",
            @"\[oldvideo\]http://video.example/(?<id>[^_]*)\[/oldvideo\]",
            "<div data-oembed-url=\"http://video.example/${id}\" class=\"ratio\"><iframe src=\"http://video.example/${id}\"></iframe></div>",
            "id",
            100);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [TestCase("[audio][email=x\n\ronzzmark=1 y=]listen[/email][/audio]")]
    [TestCase("[oldaudio][email=x\n\ronzzmark=1 y=]listen[/email][/oldaudio]")]
    [TestCase("[audio][dailymotion]http://dailymotion.com/video/x onzzmark=1 y[/dailymotion][/audio]")]
    [TestCase("[oldaudio][oldvideo]http://video.example/x onzzmark=1 y[/oldvideo][/oldaudio]")]
    [TestCase("[url]http://a.example/[media]https://www.youtube.com/onzzmark=1//[/media][/url]")]
    [TestCase("[oldaudio][media]https://www.youtube.com/onzzmark=1//[/media][/oldaudio]")]
    [TestCase("[spoiler]a [url]http://a.example/[/spoiler] onzzmark=1 [/url]")]
    [Description("The html of a nested BB code does not end the attribute it is written into")]
    public void Nested_Code_In_Attribute_Test(string message)
    {
        BrokenAttributes(this.Format(message)).Should().BeEmpty();
    }

    [Test]
    [Description("No BB code inside of another BB code adds an attribute to the html")]
    public void All_Nested_Codes_Test()
    {
        var failed = new List<string>();

        foreach (var text in Texts)
        {
            foreach (var outer in Codes.Append("[oldaudio]{0}[/oldaudio]"))
            {
                foreach (var inner in Codes.Append("[oldvideo]http://video.example/{0}[/oldvideo]"))
                {
                    var message = outer.Replace("{0}", inner.Replace("{0}", text));
                    var broken = BrokenAttributes(this.Format(message));

                    if (broken.Count > 0)
                    {
                        failed.Add(message);
                    }
                }
            }
        }

        failed.Should().BeEmpty();
    }

    [Test]
    [Description("The usual values of the media codes are still embedded, brackets in an url are kept")]
    public void Valid_Values_Test()
    {
        (this.Format("[audio]https://a.example/song.mp3?a=1&b=2[/audio]")).Should()
            .Contain("<source src=\"https://a.example/song.mp3?a=1&amp;b=2\" type=\"audio/mpeg\">");
        (this.Format("[audio]/files/my song.mp3[/audio]")).Should()
            .Contain("<source src=\"/files/my song.mp3\"");
        (this.Format("[dailymotion]http://www.dailymotion.com/video/x8abc_title[/dailymotion]")).Should()
            .Contain("src=\"https://dailymotion.com/embed/video/x8abc?forcedQuality=hd720\"");
        (this.Format("[facebook]https://www.facebook.com/page/posts/1[/facebook]")).Should()
            .Contain("data-oembed-url=\"https://www.facebook.com/page/posts/1\"");
        (this.Format("[url]https://a.example/?id[]=1[/url]")).Should()
            .Contain("href=\"https://a.example/?id&#91;&#93;=1\"").And.Contain(">https://a.example/?id[]=1&nbsp;");
        (this.Format("[email=john@example.com]John[/email]")).Should()
            .Contain("<a href=\"mailto:john@example.com\">John");
    }

    private string Format(string message)
    {
        var flags = new MessageFlags { IsBBCode = true, IsHtml = false };
        var html = this.board.Resolve<IFormatMessage>().Format(1, message, flags, false, DateTime.UtcNow);

        return this.board.Resolve<IBBCode>().FormatMessageWithCustomBBCode(html, flags, 2, 1);
    }

    private static void AddCode(System.Data.IDbConnection connection, string name, string search, string replace, string variables, int order)
    {
        connection.Insert(
            new BBCodeModel
            {
                BoardID = TestDatabase.BoardId,
                Name = name,
                SearchRegex = search,
                ReplaceRegex = replace,
                Variables = variables,
                UseModule = false,
                ExecOrder = order
            });
    }

    private static string ExtensionsFile()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (folder != null)
        {
            var path = Path.Combine(folder.FullName, "yafsrc", "YetAnotherForum.NET", "install", "BBCodeExtensions.xml");

            if (File.Exists(path))
            {
                return path;
            }

            folder = folder.Parent;
        }

        throw new FileNotFoundException("BBCodeExtensions.xml");
    }

    /// <summary>
    /// Reads the tags like a browser and returns the attributes whose name comes from the text of the message.
    /// </summary>
    private static List<string> BrokenAttributes(string html)
    {
        var broken = new List<string>();
        var i = 0;

        while ((i = html.IndexOf('<', i)) >= 0)
        {
            i++;

            if (i >= html.Length || !(char.IsLetter(html[i]) || html[i] == '/'))
            {
                continue;
            }

            while (i < html.Length && html[i] != '>' && !char.IsWhiteSpace(html[i]))
            {
                i++;
            }

            while (i < html.Length && html[i] != '>')
            {
                if (char.IsWhiteSpace(html[i]) || html[i] == '/')
                {
                    i++;
                    continue;
                }

                var start = i++;

                while (i < html.Length && html[i] != '=' && html[i] != '>' && html[i] != '/' && !char.IsWhiteSpace(html[i]))
                {
                    i++;
                }

                var name = html.Substring(start, i - start);

                if (name.Contains(Marker))
                {
                    broken.Add(name);
                }

                while (i < html.Length && char.IsWhiteSpace(html[i]))
                {
                    i++;
                }

                if (i >= html.Length || html[i] != '=')
                {
                    continue;
                }

                i++;

                while (i < html.Length && char.IsWhiteSpace(html[i]))
                {
                    i++;
                }

                if (i < html.Length && html[i] is '"' or '\'')
                {
                    var end = html.IndexOf(html[i], i + 1);
                    i = end < 0 ? html.Length : end + 1;
                    continue;
                }

                while (i < html.Length && html[i] != '>' && !char.IsWhiteSpace(html[i]))
                {
                    i++;
                }
            }
        }

        return broken;
    }
}
