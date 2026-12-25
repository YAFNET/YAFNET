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

namespace YAF.Tests.Controllers;

using System.IO;
using System.Text.Json;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Html;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;

using NSubstitute;

using YAF.Core.Controllers;
using YAF.Core.Pwa;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Objects;

/// <summary>
/// The service worker, the offline page and the web manifest of the progressive web app.
/// </summary>
[TestFixture]
[NonParallelizable]
public class PwaControllerTests
{
    private string webRoot;

    private TestBoardContext board;

    private PwaOptions options;

    [SetUp]
    public void SetUp()
    {
        this.webRoot = Path.Combine(Path.GetTempPath(), $"yaf-pwa-{Guid.NewGuid():N}");
        Directory.CreateDirectory(Path.Combine(this.webRoot, "js"));

        File.WriteAllText(
            Path.Combine(this.webRoot, "js", "serviceWorker.min.js"),
            "const version = '{version}'; const routes = [{routes}]; const offline = '{offlineRoute}';");

        this.options = new PwaOptions { CacheId = "v2", RoutesToPreCache = "/, /forum/topics ," };

        this.board = new TestBoardContext();
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();

        try
        {
            Directory.Delete(this.webRoot, true);
        }
        catch (IOException)
        {
            // ignore
        }
    }

    [Test]
    [Description("The service worker is the custom script with the cache id, the routes and the offline page filled in")]
    public async Task Service_Worker_Test()
    {
        var controller = this.CreateController();

        var result = (ContentResult)await controller.ServiceWorkerAsync();

        result.Content.Should().Be(
            "const version = 'v2'; const routes = [\"/\",\"/forum/topics\"]; const offline = '/offline.html';");

        result.ContentType.Should().Be("application/javascript; charset=utf-8");
        controller.Response.Headers.CacheControl.ToString().Should().Be("max-age=2592000");
    }

    [Test]
    [Description("The offline page is the embedded html page")]
    public async Task Offline_Page_Test()
    {
        var controller = this.CreateController();

        var result = (ContentResult)await controller.OfflineAsync();

        result.Content.Should().Contain("<html");
        result.ContentType.Should().Be("text/html; charset=utf-8");
    }

    [Test]
    [Description("The web manifest has the name and description of the board, members that are not in the file are not added")]
    public void Web_Manifest_Test()
    {
        this.WriteManifest("{ \"name\": \"old\", \"short_name\": \"Forum\", \"start_url\": \"/\" }");

        this.board.BoardSettings.Name = "My \"Forum\"";
        this.board.BoardSettings.Description = "About <everything>";

        var controller = this.CreateController();

        var result = (ContentResult)controller.WebManifest();

        using var json = JsonDocument.Parse(result.Content);
        json.RootElement.GetProperty("name").GetString().Should().Be("My \"Forum\"");
        json.RootElement.GetProperty("description").GetString().Should().Be("About <everything>");
        json.RootElement.GetProperty("short_name").GetString().Should().Be("Forum");
        json.RootElement.TryGetProperty("lang", out _).Should().BeFalse("it is not in the file");

        result.ContentType.Should().Be("application/manifest+json; charset=utf-8");
        controller.Response.Headers.CacheControl.ToString().Should().Be("max-age=2592000");
    }

    [Test]
    [Description("The web manifest of the forum keeps all its members: the purpose of the (maskable) icons, the screenshots, the shortcuts and members without a property")]
    public void Web_Manifest_Keeps_All_Members_Test()
    {
        var forumManifest = Path.Combine(
            TestContext.CurrentContext.TestDirectory,
            "..", "..", "..", "..", "..", "YetAnotherForum.NET", "wwwroot", "manifest.json");

        var json = File.ReadAllText(forumManifest).Replace("\"scope\"", "\"id\": \"/?app=yaf\", \"scope\"");
        this.WriteManifest(json);

        this.board.BoardSettings.Name = "My Forum";

        var result = (ContentResult)this.CreateController().WebManifest();

        using var expected = JsonDocument.Parse(json);
        using var actual = JsonDocument.Parse(result.Content);

        actual.RootElement.GetProperty("id").GetString().Should().Be("/?app=yaf");
        actual.RootElement.GetProperty("icons").EnumerateArray().Select(i => i.GetProperty("purpose").GetString())
            .Should().Equal("any", "maskable", "any", "maskable");

        foreach (var member in new[] { "icons", "screenshots", "shortcuts", "scope", "display", "orientation", "categories" })
        {
            JsonElement.DeepEquals(actual.RootElement.GetProperty(member), expected.RootElement.GetProperty(member))
                .Should().BeTrue(member);
        }
    }

    [Test]
    [Description("An application without a manifest.json gets the manifest of the forum")]
    public void Default_Web_Manifest_Test()
    {
        var result = (ContentResult)this.CreateController().WebManifest();

        using var json = JsonDocument.Parse(result.Content);
        json.RootElement.GetProperty("short_name").GetString().Should().Be("YAF.NET");
        json.RootElement.GetProperty("icons").GetArrayLength().Should().Be(4);
    }

    [Test]
    [Description("The board name of one request does not change the manifest that is kept in memory")]
    public void Web_Manifest_Is_Not_Changed_Test()
    {
        var provider = new WebManifestProvider(this.CreateEnvironment());

        provider.GetManifest()["name"] = "changed";

        ((string)provider.GetManifest()["name"]).Should().Be("YetAnotherForum.NET");
    }

    [Test]
    [Description("Without the script there is no service worker")]
    public async Task No_Service_Worker_Test()
    {
        File.Delete(Path.Combine(this.webRoot, "js", "serviceWorker.min.js"));

        (await this.CreateController().ServiceWorkerAsync()).Should().BeOfType<NotFoundResult>();
    }

    [Test]
    [Description("The head links the manifest, the icons and the start screens, the body registers the service worker")]
    public void Page_Tags_Test()
    {
        this.WriteManifest("{ \"theme_color\": \"\\\"><b>\" }");

        var head = this.Render("head", false);

        head.Should().Contain("<link rel=\"manifest\" href=\"/manifest.webmanifest\" />");
        head.Should().Contain("content=\"&quot;&gt;&lt;b&gt;\"").And.NotContain("<b>");
        head.Split("apple-touch-startup-image").Should().HaveCount(41);
        head.Should().Contain(
            "href=\"/assets/apple-splash-2556-1179.webp?v=1\" media=\"(device-width: 393px) and (device-height: 852px) and (-webkit-device-pixel-ratio: 3) and (orientation: landscape)\"");

        head.Should().Contain("href=\"/assets/favicon.ico?v=1\"", "a new board logo creates new icons");
        head.Should().Contain("href=\"/assets/apple-icon-180.webp?v=1\"");

        this.Render("body", false).Should().Contain("navigator.serviceWorker.register('/serviceworker')");
        this.Render("div", false).Should().BeEmpty();
    }

    [TestCase("head")]
    [TestCase("body")]
    [Description("A host application that manages the accounts gets no tags")]
    public void No_Page_Tags_For_Host_Test(string tag)
    {
        this.Render(tag, true).Should().BeEmpty();
    }

    private string Render(string tag, bool hostManagesAccounts)
    {
        var versions = Substitute.For<IFileVersionProvider>();
        versions.AddFileVersionToPath(Arg.Any<PathString>(), Arg.Any<string>()).Returns(c => $"{c.Arg<string>()}?v=1");

        var component = new PwaTagHelperComponent(
            Options.Create(new BoardConfiguration { HostManagesAccounts = hostManagesAccounts }),
            new WebManifestProvider(this.CreateEnvironment()),
            versions);

        var output = new TagHelperOutput(
            tag,
            [],
            (_, _) => Task.FromResult<TagHelperContent>(new DefaultTagHelperContent()));

        component.Process(new TagHelperContext(tag, [], new Dictionary<object, object>(), "id"), output);

        using var writer = new StringWriter();
        ((IHtmlContent)output.PostContent).WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);

        return writer.ToString();
    }

    private void WriteManifest(string json)
    {
        File.WriteAllText(Path.Combine(this.webRoot, "manifest.json"), json);
    }

    private IWebHostEnvironment CreateEnvironment()
    {
        var environment = Substitute.For<IWebHostEnvironment>();
        environment.WebRootFileProvider.Returns(new PhysicalFileProvider(this.webRoot));

        return environment;
    }

    private PwaController CreateController()
    {
        var environment = this.CreateEnvironment();

        return new PwaController(this.options, new WebManifestProvider(environment), environment)
        {
            ControllerContext = new ControllerContext { HttpContext = this.board.HttpContext }
        };
    }
}
