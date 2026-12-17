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

using System.Text;
using System.Threading.Tasks;

using Autofac;

using ServiceStack.OrmLite;

using YAF.Core.BBCode;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;

using BBCodeModel = YAF.Types.Models.BBCode;

/// <summary>
/// Custom BBCodes with a module class (rendered by a <see cref="BBCodeControl"/>) and their inline scripts and styles.
/// </summary>
[TestFixture]
[NonParallelizable]
public class CustomBBCodeTests
{
    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
            {
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(_ => _ => new ProcessReplaceRules());
                b.RegisterType<BBCodeService>().As<IBBCodeService>();
            },
            useDatabase: true);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A module BBCode is rendered by its module with the inner text and variables, every occurrence")]
    public async Task Module_BBCode_Test()
    {
        this.AddCode("SHOUT", @"\[shout=(?<level>\d)\](?<inner>.*?)\[/shout\]", typeof(ShoutModule), "level");

        var html = await this.Service.FormatMessageWithCustomBBCodeAsync("a [shout=2]hi[/shout] b [shout=3]yo[/shout]", 5, 7);

        html.Should().Be("a <b data-level=\"2\" data-message=\"5\">HI</b> b <b data-level=\"3\" data-message=\"5\">YO</b>");
    }

    [Test]
    [Description("One custom BBCode with an invalid search expression does not break the other BBCodes or the post")]
    public async Task Invalid_Search_Regex_Test()
    {
        this.AddCode("BROKEN", "([", typeof(ShoutModule));
        this.AddCode("SHOUT", @"\[shout\](?<inner>.*?)\[/shout\]", typeof(ShoutModule));

        var html = await this.Service.FormatMessageWithCustomBBCodeAsync("text [shout]hi[/shout]", 1, 1);

        html.Should().Contain("HI").And.StartWith("text ");
    }

    [Test]
    [Description("A custom BBCode whose module class does not exist leaves the text as it is")]
    public async Task Missing_Module_Class_Test()
    {
        this.AddCode("GONE", @"\[gone\](?<inner>.*?)\[/gone\]", moduleClass: "YAF.Does.Not.Exist, YAF.Nowhere");

        var html = await this.Service.FormatMessageWithCustomBBCodeAsync("keep [gone]this[/gone]", 1, 1);

        html.Should().Be("keep [gone]this[/gone]");
    }

    [Test]
    [Description("The type of a module is looked up only for a post that has its code, and once (the lookup by the name was about a fifth of a topic page)")]
    public async Task Module_Type_Lookup_Test()
    {
        this.AddCode("WHISPER", @"\[whisper\](?<inner>.*?)\[/whisper\]", typeof(WhisperModule));

        var moduleTypes = (System.Collections.IDictionary)typeof(YAF.Core.Services.BBCodeService)
            .GetField("ModuleTypes", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .GetValue(null)!;

        (await this.Service.FormatMessageWithCustomBBCodeAsync("no code here", 1, 1)).Should().Be("no code here");
        moduleTypes.Contains(typeof(WhisperModule).AssemblyQualifiedName!).Should().BeFalse();

        (await this.Service.FormatMessageWithCustomBBCodeAsync("a [whisper]HI[/whisper]", 1, 1)).Should().Be("a hi");
        moduleTypes[typeof(WhisperModule).AssemblyQualifiedName!].Should().Be(typeof(WhisperModule));
    }

    [Test]
    [Description("Display scripts, edit scripts (with the editor id) and css of custom BBCodes are registered on the page")]
    public void Inline_Elements_Test()
    {
        using (var connection = this.board.Database.Open())
        {
            connection.Insert(
                new BBCodeModel
                {
                    BoardID = TestDatabase.BoardId,
                    Name = "STYLED",
                    SearchRegex = "x",
                    ExecOrder = 1,
                    DisplayJS = "show();",
                    EditJS = "edit('{editorid}');",
                    DisplayCSS = ".styled { color: red; }"
                });
        }

        this.Service.RegisterCustomBBCodeInlineElements("editor1");

        string.Join("\n", this.board.Current.InlineElements.Items.Select(i => i.Code))
            .Should().Contain("show();").And.Contain("edit('editor1');").And.Contain(".styled");
    }

    [Test]
    [Description("Custom BBCodes are run in their execution order, lowest first (the order of the database was used)")]
    public async Task Exec_Order_Test()
    {
        using (var connection = this.board.Database.Open())
        {
            foreach (var (name, order) in new[] { ("THIRD", 30), ("FIRST", 10), ("SECOND", 20) })
            {
                connection.Insert(
                    new BBCodeModel { BoardID = TestDatabase.BoardId, Name = name, SearchRegex = "x", ExecOrder = order });
            }
        }

        // the synchronous version is tested on purpose
#pragma warning disable S6966
        this.Service.GetCustomBBCodes().Select(b => b.Name).Should().Equal("FIRST", "SECOND", "THIRD");
#pragma warning restore S6966

        this.board.Current.Get<YAF.Types.Interfaces.IDataCache>().Remove(YAF.Types.Constants.Constants.Cache.CustomBBCode);

        (await this.Service.GetCustomBBCodesAsync()).Select(b => b.Name).Should().Equal("FIRST", "SECOND", "THIRD");
    }

    [Test]
    [Description("The synchronous and the asynchronous list of the custom BB codes share one cached list (each one missed the cache of the other)")]
    public async Task Custom_BBCodes_Shared_Cache_Test()
    {
        using (var connection = this.board.Database.Open())
        {
            connection.Insert(new BBCodeModel { BoardID = TestDatabase.BoardId, Name = "FIRST", SearchRegex = "x" });
        }

        var cache = this.board.Current.Get<YAF.Types.Interfaces.IDataCache>();
        cache.Remove(YAF.Types.Constants.Constants.Cache.CustomBBCode);

        var fromAsync = await this.Service.GetCustomBBCodesAsync();

        cache.Get(YAF.Types.Constants.Constants.Cache.CustomBBCode).Should().BeOfType<List<BBCodeModel>>();
#pragma warning disable S6966
        this.Service.GetCustomBBCodes().Should().BeSameAs(fromAsync);
#pragma warning restore S6966

        cache.Remove(YAF.Types.Constants.Constants.Cache.CustomBBCode);

#pragma warning disable S6966
        var fromSync = this.Service.GetCustomBBCodes();
#pragma warning restore S6966
        (await this.Service.GetCustomBBCodesAsync()).Should().BeSameAs(fromSync);
    }

    private IBBCodeService Service => this.board.Resolve<IBBCodeService>();

    private void AddCode(string name, string search, Type module = null, string variables = null, string moduleClass = null)
    {
        using var connection = this.board.Database.Open();

        connection.Insert(
            new BBCodeModel
            {
                BoardID = TestDatabase.BoardId,
                Name = name,
                SearchRegex = search,
                UseModule = true,
                ModuleClass = moduleClass ?? module!.AssemblyQualifiedName,
                Variables = variables,
                ExecOrder = 1
            });
    }

    /// <summary>
    /// A test module: whispers the inner text (only used by one test, its type is not cached before).
    /// </summary>
    public class WhisperModule : BBCodeControl
    {
        public override Task RenderAsync(StringBuilder stringBuilder)
        {
            stringBuilder.Append(this.Parameters["inner"].ToLowerInvariant());

            return Task.CompletedTask;
        }
    }

    /// <summary>
    /// A test module: shouts the inner text.
    /// </summary>
    public class ShoutModule : BBCodeControl
    {
        public override Task RenderAsync(StringBuilder stringBuilder)
        {
            this.Parameters.TryGetValue("level", out var level);

            stringBuilder.Append(
                level.IsSet()
                    ? $"<b data-level=\"{level}\" data-message=\"{this.MessageID}\">{this.Parameters["inner"].ToUpperInvariant()}</b>"
                    : this.Parameters["inner"].ToUpperInvariant());

            return Task.CompletedTask;
        }
    }
}
