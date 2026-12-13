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

using System.IO;
using System.Text.Encodings.Web;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

using NSubstitute;

using YAF.Web.TagHelpers;

/// <summary>
/// The select with the icons of the choices script: the options (in groups, disabled, selected by the current
/// values, with the encoded label of the script), the select of a model value (name, id, multiple, the css class of
/// an error) and the select list from the view data.
/// </summary>
[TestFixture]
public class ChoicesTagHelperTests
{
    private readonly EmptyModelMetadataProvider metadataProvider = new();

    private IHtmlGenerator generator;

    [SetUp]
    public void SetUp()
    {
        this.generator = Substitute.For<IHtmlGenerator>();
    }

    [Test]
    public void Without_A_Model_Value_Only_The_Options_Are_Written()
    {
        var group = new SelectListGroup { Name = "Closed", Disabled = true };

        var helper = new ChoicesTagHelper(this.generator, this.metadataProvider)
                     {
                         Name = "forum",
                         IconItem = "comments",
                         Items =
                         [
                             new SelectListItem("General", "1", true),
                             new SelectListItem("<b>Bold</b> \"forum\"", "2") { Disabled = true },
                             new SelectListItem("Old", "3") { Group = group },
                             new SelectListItem("Older", "4") { Group = group }
                         ]
                     };

        var context = Context(new TagHelperAttribute("name", "forum"));
        var output = Output();

        helper.Init(context);
        helper.Process(context, output);

        context.Items[typeof(ChoicesTagHelper)].Should().BeNull("the options have no current values");
        output.Attributes["name"].Value.ToString().Should().Be("forum", "the name is copied");

        var html = output.PostContent.GetContent();

        html.Should().Contain("selected=\"selected\" value=\"1\"").And.Contain("disabled=\"disabled\" value=\"2\"");
        html.Should().Contain("&lt;b&gt;Bold&lt;/b&gt;", "the text is encoded");
        html.Should().Contain("<optgroup disabled=\"disabled\" label=\"Closed\">");
        html.IndexOf("value=\"3\"", StringComparison.Ordinal).Should().BeLessThan(html.IndexOf("value=\"4\"", StringComparison.Ordinal));
        html.Should().Contain("fa-comments", "the label of the script has the icon");
    }

    [Test]
    public void Without_Options_Nothing_Is_Written()
    {
        var helper = new ChoicesTagHelper(this.generator, this.metadataProvider);

        var context = Context();
        var output = Output();

        helper.Init(context);
        helper.Process(context, output);

        output.PostContent.GetContent().Should().BeEmpty();
        helper.GenerateGroupsAndOptions(null, []).Should().Be(HtmlString.Empty);
    }

    [Test]
    public void The_Select_Of_A_List_Allows_Multiple_Values_And_Shows_The_Error()
    {
        var viewContext = this.ViewContext();

        viewContext.ViewData.ModelState.AddModelError("Tags", "Wrong");

        var explorer = this.metadataProvider.GetModelExplorerForType(typeof(List<string>), new List<string> { "b" });

        this.generator.GetCurrentValues(viewContext, explorer, "Tags", true).Returns(new HashSet<string> { "b" });

        var helper = new ChoicesTagHelper(this.generator, this.metadataProvider)
                     {
                         ViewContext = viewContext,
                         For = new ModelExpression("Tags", explorer),
                         Items = [new SelectListItem("A", "a"), new SelectListItem("B", "b", false)]
                     };

        var context = Context();
        var output = Output();

        helper.Init(context);
        helper.Process(context, output);

        context.Items[typeof(ChoicesTagHelper)].Should().NotBeNull("the options get the current values");

        output.Attributes["name"].Value.ToString().Should().Be("Tags");
        output.Attributes["id"].Value.ToString().Should().Be("Tags");
        output.Attributes["multiple"].Value.ToString().Should().Be("multiple");
        output.Attributes["class"].Value.ToString().Should().Contain(HtmlHelper.ValidationInputCssClassName);

        var html = output.PostContent.GetContent();

        html.Should().Contain("selected=\"selected\" value=\"b\"", "the current value is selected");
        html.Should().NotContain("selected=\"selected\" value=\"a\"");
    }

    [Test]
    public void GenerateSelect_Writes_The_Option_Label_And_Reads_The_List_From_The_View_Data()
    {
        var viewContext = this.ViewContext();

        viewContext.ViewData["Colors"] = new List<SelectListItem> { new("Red", "red") };
        viewContext.ViewData["NoList"] = 5;

        this.generator.GetCurrentValues(viewContext, null, "Colors", false).Returns(new HashSet<string> { "red" });

        var helper = new ChoicesTagHelper(this.generator, this.metadataProvider);

        var tagBuilder = helper.GenerateSelect(viewContext, null, "Choose", "Colors", null, false, new { @class = "form-select" });

        var html = Html(tagBuilder);

        html.Should().StartWith("<select class=\"form-select\" id=\"Colors\" name=\"Colors\"><option");
        html.Should().Contain("value=\"\">Choose</option>");
        html.Should().Contain("selected=\"selected\" value=\"red\"");

        // a name given as attribute, none at all, a list missing or of the wrong type
        Html(helper.GenerateSelect(viewContext, null, null, string.Empty, [], null, false, new Dictionary<string, object> { ["name"] = "own" }))
            .Should().Contain("name=\"own\"");

        FluentActions.Invoking(() => helper.GenerateSelect(viewContext, null, null, string.Empty, [], null, false, null))
            .Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => helper.GenerateSelect(viewContext, null, null, string.Empty, [], null, false, new { title = "x" }))
            .Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => helper.GenerateSelect(viewContext, null, null, "Missing", null, null, false, null))
            .Should().Throw<InvalidOperationException>();
        FluentActions.Invoking(() => helper.GenerateSelect(viewContext, null, null, "NoList", null, null, false, null))
            .Should().Throw<InvalidOperationException>();
    }

    [Test]
    [Description("A select in a partial view with a field prefix: the name and id get the prefix (an indexer without a dot), the same field again is read from the cache of the request, an own id stays")]
    public void GenerateSelect_Adds_The_Field_Prefix_To_The_Name_And_Id()
    {
        var viewContext = this.ViewContext();

        viewContext.ViewData.TemplateInfo.HtmlFieldPrefix = "Input";

        var helper = new ChoicesTagHelper(this.generator, this.metadataProvider);

        SelectListItem[] items = [new("A", "a")];

        TagBuilder Select(string expression, object attributes = null) =>
            helper.GenerateSelect(viewContext, null, null, expression, items, null, false, attributes);

        var first = Select("Tags");

        first.Attributes["name"].Should().Be("Input.Tags");
        first.Attributes["id"].Should().Be("Input_Tags");

        // the same field again (the name and the id of the last field are cached)
        var again = Select("Tags");

        again.Attributes["name"].Should().Be("Input.Tags");
        again.Attributes["id"].Should().Be("Input_Tags");

        Select("[0]").Attributes["name"].Should().Be("Input[0]", "an indexer is added without a dot");

        var ownId = Select("Size", new { id = "page-size" });

        ownId.Attributes["id"].Should().Be("page-size", "an own id is kept");
        ownId.Attributes["name"].Should().Be("Input.Size");

        Select(string.Empty).Attributes["name"].Should().Be("Input", "without an expression the prefix is the name");
    }

    private static TagHelperContext Context(params TagHelperAttribute[] attributes) =>
        new("select", [.. attributes], new Dictionary<object, object>(), "test");

    private static TagHelperOutput Output() =>
        new("select", [], (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

    private static string Html(IHtmlContent content)
    {
        using var writer = new StringWriter();

        content.WriteTo(writer, HtmlEncoder.Default);

        return writer.ToString();
    }

    private ViewContext ViewContext() =>
        new()
        {
            HttpContext = new DefaultHttpContext(),
            ViewData = new ViewDataDictionary(this.metadataProvider, new ModelStateDictionary())
        };
}
