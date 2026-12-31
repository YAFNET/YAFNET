/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Tests.Extensions;

using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.Serialization.Formatters.Binary;
using System.Web.UI;
using System.Xml.Linq;
using System.Xml.Serialization;

using Autofac;

using Newtonsoft.Json;

using NSubstitute;

using YAF.Core;
using YAF.Core.BaseModules;
using YAF.Core.Events;
using YAF.Core.Extensions;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Attributes;
using YAF.Types.Constants;
using YAF.Types.EventProxies;
using YAF.Types.Exceptions;
using YAF.Types.Interfaces;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;
using YAF.Types.Objects.Language;
using YAF.Web.Controls;

using SiteMap = YAF.Types.Objects.SiteMap;

/// <summary>
/// The types of YAF.Types whose form other programs depend on (sitemap, StopForumSpam, language and help files),
/// and the attributes and exceptions.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TypesTests
{
    [Test]
    [Description("The sitemap has the elements of sitemaps.org in their order, values that are not set are left out")]
    public void SiteMap_Test()
    {
        var map = new SiteMap();
        map.Add(
            new UrlLocation
            {
                Url = "https://example.com/?a=1&b=2",
                LastModified = "2026-12-27T00:00:00Z",
                ChangeFrequency = UrlLocation.ChangeFrequencies.daily,
                Priority = 0.8D
            });
        map.Add(new UrlLocation { Url = "https://example.com/" });

        var serializer = new XmlSerializer(typeof(SiteMap));
        using var writer = new StringWriter();
        serializer.Serialize(writer, map);

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var root = XDocument.Parse(writer.ToString()).Root;
        root.Name.Should().Be(ns + "urlset");

        var urls = root.Elements(ns + "url").ToList();
        urls[0].Elements().Select(e => e.Name.LocalName).Should().Equal("loc", "lastmod", "changefreq", "priority");
        urls[0].Element(ns + "priority").Value.Should().Be("0.8");
        urls[1].Elements().Select(e => e.Name.LocalName).Should().Equal("loc");

        using var reader = new StringReader(writer.ToString());
        ((SiteMap)serializer.Deserialize(reader)).Locations[0].Url.Should().Be("https://example.com/?a=1&b=2");

        map.Locations = null;
        map.Locations.Should().HaveCount(2, "null is ignored");
    }

    [Test]
    [Description("The answer of StopForumSpam.com, parts that were not checked are missing")]
    public void StopForumSpam_Answer_Test()
    {
        var response = JsonConvert.DeserializeObject<StopForumSpamResponse>(
            """{"success":1,"username":{"frequency":3,"appears":1},"email":{"frequency":0,"appears":0}}""");

        response.Success.Should().BeTrue();
        response.UserName.Appears.Should().BeTrue();
        response.UserName.Frequency.Should().Be(3);
        response.Email.Appears.Should().BeFalse();
        response.IPAddress.Should().BeNull();

        var written = new StopForumSpamResponse
        {
            Success = false,
            UserName = new UserName { Appears = false },
            Email = new Email { Appears = true, Frequency = 2 },
            IPAddress = new IP { Appears = true, Frequency = 4 }
        };

        var read = JsonConvert.DeserializeObject<StopForumSpamResponse>(JsonConvert.SerializeObject(written));

        read.Success.Should().BeFalse();
        read.UserName.Appears.Should().BeFalse();
        read.Email.Appears.Should().BeTrue();
        read.IPAddress.Appears.Should().BeTrue();
        read.IPAddress.Frequency.Should().Be(4);
    }

    [Test]
    [Description("A page of a language file with one text has an object, not a list")]
    public void Language_File_Test()
    {
        var file = JsonConvert.DeserializeObject<LanguageResource>(
            """
            {"Resources":{"@language":"English","@code":"en","page":[
            {"@name":"ONE","Resource":{"@tag":"A","#text":"a"}},
            {"@name":"TWO","Resource":[{"@tag":"B","#text":"b"},{"@tag":"C","#text":"c"}]}]}}
            """);

        file.Resources.Code.Should().Be("en");
        file.Resources.Page[0].Resource.Single().Text.Should().Be("a");
        file.Resources.Page[1].Resource.Select(r => r.Tag).Should().Equal("B", "C");
    }

    [Test]
    [Description("Each page of the help menu has a title and a content in the language file")]
    public void Help_Menu_Test()
    {
        var folder = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);

        while (folder != null && !Directory.Exists(Path.Combine(folder.FullName, "yafsrc")))
        {
            folder = folder.Parent;
        }

        folder.Should().NotBeNull();

        using var reader = new StreamReader(
            Path.Combine(folder.FullName, "yafsrc", "YetAnotherForum.NET", "Resources", "HelpMenuList.xml"));
        var menu = (List<HelpNavigation>)new XmlSerializer(typeof(List<HelpNavigation>)).Deserialize(reader);

        var tags = JsonConvert.DeserializeObject<LanguageResource>(
                File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "languages", "english.json")))
            .Resources.Page.Single(p => p.Name == "HELP_INDEX").Resource.Select(r => r.Tag.ToUpperInvariant()).ToHashSet();

        menu.Should().OnlyContain(c => c.HelpCategory.IsSet());

        var pages = menu.SelectMany(c => c.HelpPages).Select(p => p.HelpPage).ToList();

        pages.Should().NotBeEmpty().And.OnlyHaveUniqueItems();
        pages.SelectMany(p => new[] { $"{p}TITLE", $"{p}CONTENT" }).Except(tags).Should().BeEmpty();
    }

    [Test]
    [Description("The exceptions keep their data if they are serialized (e.g. logged by another app domain)")]
    public void Exceptions_Test()
    {
        var pausedUntil = new DateTime(2026, 12, 27, 10, 30, 0, DateTimeKind.Utc);
        var throttled = Copy(new MailThrottledException(pausedUntil, new InvalidOperationException("421")));

        throttled.PausedUntil.Should().Be(pausedUntil);
        throttled.InnerException.Message.Should().Be("421");

        Copy(new InvalidResponseException("failed", HttpStatusCode.BadGateway)).HttpStatus
            .Should().Be(HttpStatusCode.BadGateway);

        Copy(new NoPostsFoundForTopicException(5, 2, true, false, pausedUntil, pausedUntil, 0, 20, 1)).Message
            .Should().Contain("topicId:5").And.Contain("pageSize:20");
    }

    [Test]
    [Description("The exported services implement the types they are registered for, the modules have a name")]
    public void Attributes_Test()
    {
        var core = typeof(FireEvent<>).Assembly;
        Assembly[] assemblies = [core];

        var services = assemblies.FindClassesWithAttribute<ExportServiceAttribute>().ToList();
        services.Should().NotBeEmpty();

        foreach (var service in services)
        {
            var export = service.GetCustomAttribute<ExportServiceAttribute>();

            (export.RegisterSpecifiedTypes ?? []).Should().OnlyContain(t => t.IsAssignableFrom(service), service.Name);
        }

        new ExportServiceAttribute(ServiceLifetimeScope.Singleton, "name", typeof(string)).Named.Should().Be("name");
        new ExportServiceAttribute(ServiceLifetimeScope.Transient, (object)5, typeof(string)).Keyed.Should().Be(5);

        assemblies.FindClassesWithAttribute<Types.Attributes.Module>().Should().NotBeEmpty()
            .And.OnlyContain(m => m.GetCustomAttribute<Types.Attributes.Module>().ModuleName.Length > 0
                                  && m.GetCustomAttribute<Types.Attributes.Module>().ModuleAuthor.Length > 0
                                  && m.GetCustomAttribute<Types.Attributes.Module>().ModuleVersion > 0);

        typeof(string).Assembly.GetAssemblySortOrder().Should().Be(9999, "an assembly without the attribute is last");
        core.GetAssemblySortOrder().Should().BeLessThan(9999);
    }

    [Test]
    [Description("Services by name and with parameters")]
    public void Service_Locator_Test()
    {
        using var board = new TestBoardContext(
            b =>
            {
                b.RegisterType<Greeting>().AsSelf();
                b.RegisterType<Greeting>().Named<Greeting>("named");
                b.RegisterInstance("text").Named<string>("text");
            });

        var locator = board.Resolve<IServiceLocator>();
        IHaveServiceLocator owner = board.Current;

        IServiceLocationParameter[] parameters =
        [
            new Types.Objects.NamedParameter("name", "Alice"), new Types.Objects.TypedParameter(typeof(int), 3)
        ];

        foreach (var greeting in new[]
                 {
                     locator.Get<Greeting>(parameters), locator.Get<Greeting>("named", parameters),
                     owner.Get<Greeting>(parameters), owner.Get<Greeting>("named", parameters)
                 })
        {
            greeting.Text.Should().Be("Alice 3");
        }

        locator.Get<string>("text").Should().Be("text");
        owner.Get<string>("text").Should().Be("text");

        locator.TryGet<IServiceLocator>(out var found).Should().BeTrue();
        found.Should().NotBeNull();
        locator.TryGet<string>("text", out var text).Should().BeTrue();
        text.Should().Be("text");

        owner.TryGet<IDisposable>(out var missing).Should().BeFalse();
        missing.Should().BeNull();
        owner.TryGet<string>("missing", out var missingText).Should().BeFalse();
        missingText.Should().BeNull();

        locator.Invoking(l => l.Get<Greeting>([new UnknownParameter()])).Should().Throw<NotSupportedException>();
    }

    [Test]
    [Description("A page is found by its name in any case, an unknown page is null")]
    public void Locatable_Page_Test()
    {
        var pages = new[] { "Board", "Topics" }.Select(
            name =>
            {
                var page = Substitute.For<ILocatablePage>();
                page.PageName.Returns(name);
                return page;
            }).ToList();

        pages.GetPage("topics").Should().BeSameAs(pages[1]);
        pages.GetPage("unknown").Should().BeNull();
    }

    [Test]
    [Description("The handlers of a fired event get its data")]
    public void Fire_Event_Test()
    {
        var fire = new FireEvent<NewUserRegisteredEvent>();
        var user = new AspNetUsers { UserName = "Alice" };

        fire.Handle(new NewUserRegisteredEvent(user, 5));

        var received = new List<int>();
        fire.HandleEvent += (_, args) => received.Add(args.EventData.UserId);
        fire.Handle(new NewUserRegisteredEvent(user, 5));

        received.Should().Equal(5);
    }

    [Test]
    [Description("The items of a popup menu: an icon only if there is one, a script or a post back")]
    public void Pop_Menu_Test()
    {
        var menu = new PopMenu { ID = "menu" };
        var page = new System.Web.UI.Page();
        page.Controls.Add(menu);

        menu.AddClientScriptItem("Script", "doThis()", "fas fa-bolt");
        menu.AddPostBackItem("delete", "Delete");
        menu.AddPostBackItem("edit", "Edit", "fas fa-edit");

        using var text = new StringWriter();
        menu.RenderControl(new HtmlTextWriter(text));

        var html = text.ToString();
        html.Split(["<a "], StringSplitOptions.None).Should().HaveCount(4);
        html.Split(["<i "], StringSplitOptions.None).Should().HaveCount(3);
        html.Should().Contain("onclick=\"doThis()\"").And.Contain("__doPostBack('menu','delete')");

        string clicked = null;
        menu.ItemClick += (_, args) => clicked = args.Item;
        menu.RaisePostBackEvent("edit");
        clicked.Should().Be("edit");
    }

    private static T Copy<T>(T exception)
        where T : Exception
    {
        using var stream = new MemoryStream();
        var formatter = new BinaryFormatter();
        formatter.Serialize(stream, exception);
        stream.Position = 0;

        return (T)formatter.Deserialize(stream);
    }

    /// <summary>
    /// A service with constructor parameters.
    /// </summary>
    private sealed class Greeting(string name, int count)
    {
        public string Text => $"{name} {count}";
    }

    /// <summary>
    /// A parameter the service locator does not know.
    /// </summary>
    private sealed class UnknownParameter : IServiceLocationParameter
    {
        public object Value { get; set; }
    }
}
