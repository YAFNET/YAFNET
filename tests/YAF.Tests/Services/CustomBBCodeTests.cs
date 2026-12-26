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

using System.Web.UI;

using Autofac;

using YAF.Orm;

using YAF.Core.BBCode;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;

using BBCodeModel = YAF.Types.Models.BBCode;

/// <summary>
/// Custom BBCodes with a module class (rendered by a <see cref="BBCodeControl"/>).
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
                b.RegisterType<YAF.Core.BBCode.BBCode>().As<IBBCode>();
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
    public void Module_BBCode_Test()
    {
        this.AddCode("SHOUT", @"\[shout=(?<level>\d)\](?<inner>.*?)\[/shout\]", typeof(ShoutModule), "level");

        var html = this.Format("a [shout=2]hi[/shout] b [shout=3]yo[/shout]", 5);

        html.Should().Be("a <b data-level=\"2\" data-message=\"5\">HI</b> b <b data-level=\"3\" data-message=\"5\">YO</b>");
    }

    [Test]
    [Description("One custom BBCode with an invalid search expression does not break the other BBCodes or the post")]
    public void Invalid_Search_Regex_Test()
    {
        this.AddCode("BROKEN", "([", typeof(ShoutModule));
        this.AddCode("SHOUT", @"\[shout\](?<inner>.*?)\[/shout\]", typeof(ShoutModule));

        // first the control, the expressions are cached
        RenderControl("text [shout]hi[/shout]", 1).Should().Be("text HI");

        var html = this.Format("text [shout]hi[/shout]", 1);

        html.Should().Contain("HI").And.StartWith("text ");
    }

    [Test]
    [Description("A custom BBCode whose module class does not exist leaves the text as it is")]
    public void Missing_Module_Class_Test()
    {
        this.AddCode("GONE", @"\[gone\](?<inner>.*?)\[/gone\]", moduleClass: "YAF.Does.Not.Exist, YAF.Nowhere");

        var html = this.Format("keep [gone]this[/gone]", 1);

        html.Should().Be("keep [gone]this[/gone]");
    }

    [TestCase("inner;level")]
    [TestCase("level;level")]
    [TestCase(" level ; ")]
    [Description("The variables of a module can contain \"inner\", a duplicate name, spaces or an empty name (the page failed)")]
    public void Module_Variables_With_Inner_Test(string variables)
    {
        this.AddCode("SHOUT", @"\[shout=(?<level>\d)\](?<inner>.*?)\[/shout\]", typeof(ShoutModule), variables);

        this.Format("[shout=2]hi[/shout]", 5).Should().Be("<b data-level=\"2\" data-message=\"5\">HI</b>");
        RenderControl("[shout=2]hi[/shout]", 5).Should().Be("<b data-level=\"2\" data-message=\"5\">HI</b>");
    }

    [Test]
    [Description("A post with a BBCode whose module class does not exist (e.g. a removed extension) is still shown")]
    public void Missing_Module_Class_In_A_Post_Test()
    {
        this.AddCode("GONE", @"\[gone\](?<inner>.*?)\[/gone\]", moduleClass: "YAF.Does.Not.Exist, YAF.Nowhere");
        this.AddCode("SHOUT", @"\[shout\](?<inner>.*?)\[/shout\]", typeof(ShoutModule));

        RenderControl("keep [gone]this[/gone] [shout]hi[/shout]", 1).Should().Be("keep [gone]this[/gone] HI");
    }

    /// <summary>
    /// Renders the message like the controls of the posts and signatures.
    /// </summary>
    private static string RenderControl(string message, int messageId)
    {
        using var text = new System.IO.StringWriter();
        using var writer = new HtmlTextWriter(text);

        new TestMessage().Run(writer, message, messageId);

        return text.ToString();
    }

    private string Format(string message, int messageId)
    {
        return this.board.Resolve<IBBCode>().FormatMessageWithCustomBBCode(
            message,
            new MessageFlags { IsBBCode = true },
            7,
            messageId);
    }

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
    /// A control that shows a message.
    /// </summary>
    private sealed class TestMessage : YAF.Web.Controls.MessageBase
    {
        public void Run(HtmlTextWriter writer, string message, int messageId)
        {
            this.RenderModulesInBBCode(writer, message, new MessageFlags { IsBBCode = true }, 7, messageId);
        }
    }

    /// <summary>
    /// A test module: shouts the inner text.
    /// </summary>
    public class ShoutModule : BBCodeControl
    {
        protected override void Render(HtmlTextWriter writer)
        {
            this.Parameters.TryGetValue("level", out var level);

            writer.Write(
                level.IsSet()
                    ? $"<b data-level=\"{level}\" data-message=\"{this.MessageID}\">{this.Parameters["inner"].ToUpperInvariant()}</b>"
                    : this.Parameters["inner"].ToUpperInvariant());
        }
    }
}