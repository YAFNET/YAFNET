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

using System.Globalization;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

using NSubstitute;

using YAF.Types.Interfaces;
using YAF.Web.TagHelpers;

/// <summary>
/// The style sheet links of a page: a right-to-left language loads the mirrored file if there is one.
/// </summary>
[TestFixture]
public class StyleSheetTagHelperTests
{
    private IWebHostEnvironment environment;

    private StaticFileOptions staticFiles;

    private IFileVersionProvider versions;

    [SetUp]
    public void SetUp()
    {
        this.environment = Substitute.For<IWebHostEnvironment>();

        var files = Files("/css/forum.rtl.min.css");

        this.environment.WebRootFileProvider.Returns(files);

        this.staticFiles = new StaticFileOptions();

        this.versions = Substitute.For<IFileVersionProvider>();
        this.versions.AddFileVersionToPath(Arg.Any<PathString>(), Arg.Any<string>()).Returns(c => $"{c.Arg<string>()}?v=rtl");
    }

    [TestCase("he-IL", "/css/forum.min.css", "/css/forum.rtl.min.css")]
    [TestCase("ar-SA", "/css/forum.min.css?v=ltr", "/css/forum.rtl.min.css?v=rtl")]
    [TestCase("fa-IR", "/css/forum.min.css?theme=1", "/css/forum.rtl.min.css?theme=1")]
    [TestCase("en-US", "/css/forum.min.css?v=ltr", "/css/forum.min.css?v=ltr")]
    [TestCase("he-IL", "/css/other.min.css?v=ltr", "/css/other.min.css?v=ltr")]
    [TestCase("he-IL", "/css/forum.rtl.min.css", "/css/forum.rtl.min.css")]
    [TestCase("he-IL", "/css/forum.css", "/css/forum.css")]
    [TestCase("he-IL", "https://example.com/css/forum.min.css", "https://example.com/css/forum.min.css")]
    [TestCase("he-IL", "//example.com/css/forum.min.css", "//example.com/css/forum.min.css")]
    [TestCase("he-IL", "", "")]
    public void The_Address_Of_The_Style_Sheet(string culture, string address, string expected)
    {
        this.Render(culture, address).Should().Be(expected);
        this.Render(culture, new HtmlString(address)).Should().Be(expected, "the other tag helpers write encoded html");
    }

    [Test]
    public void An_Application_In_A_Folder()
    {
        this.Render("he-IL", "/forum/css/forum.min.css?v=ltr", "/forum").Should().Be("/forum/css/forum.rtl.min.css?v=rtl");
    }

    [Test]
    public void The_Embedded_Files_Of_The_Package_Are_Found()
    {
        this.staticFiles.FileProvider = Files("/css/embedded.rtl.min.css");

        this.Render("he-IL", "/css/embedded.min.css").Should().Be("/css/embedded.rtl.min.css");
    }

    [TestCase("rtl", "/css/forum.rtl.min.css")]
    [TestCase("ltr", "/css/forum.min.css")]
    public void The_Error_Page_Sets_The_Direction(string direction, string expected)
    {
        // the language can not be read
        this.Render(null, "/css/forum.min.css", direction: direction).Should().Be(expected);
    }

    private static IFileProvider Files(string existing)
    {
        var files = Substitute.For<IFileProvider>();
        var found = Substitute.For<IFileInfo>();

        found.Exists.Returns(true);

        files.GetFileInfo(Arg.Any<string>()).Returns(c =>
            {
                var name = c.Arg<string>();

                return name == existing ? found : new NotFoundFileInfo(name);
            });

        return files;
    }

    private string Render(string culture, object address, string pathBase = "", string direction = null)
    {
        var localization = Substitute.For<ILocalization>();

        localization.Culture.Returns(_ => culture is null
                                              ? throw new InvalidOperationException("no database")
                                              : CultureInfo.GetCultureInfo(culture));

        var services = Substitute.For<IServiceLocator>();

        services.Get<ILocalization>().Returns(localization);
        services.GetService(typeof(ILocalization)).Returns(localization);

        var httpContext = new DefaultHttpContext { Request = { PathBase = pathBase } };

        var helper = new StyleSheetTagHelper(services, this.environment, Options.Create(this.staticFiles), this.versions)
                     {
                         PageDirection = direction, ViewContext = new ViewContext { HttpContext = httpContext }
                     };

        var output = new TagHelperOutput(
            "link",
            [new TagHelperAttribute("rel", "stylesheet"), new TagHelperAttribute("href", address)],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        helper.Process(new TagHelperContext([], new Dictionary<object, object>(), "id"), output);

        return output.Attributes["href"].Value.ToString();
    }
}
