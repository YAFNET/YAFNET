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

namespace YAF.Tests.Services;

using System.IO;
using System.Reflection;
using System.Text;
using System.Web;
using System.Web.Hosting;
using System.Web.SessionState;

using Autofac;

using NSubstitute;

using YAF.Core.Extensions;
using YAF.Core.Handlers;
using YAF.Core.Helpers;
using YAF.Core.Services;
using YAF.Orm;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;
using YAF.Types.Objects.Model;

using Album = YAF.Core.Services.Album;
using Attachments = YAF.Core.Services.Attachments;

/// <summary>
/// The resource.ashx: user card, bb codes, mentions, avatars, attachments and album images
/// </summary>
[TestFixture]
[NonParallelizable]
public class ResourceHandlerTests
{
    private static readonly byte[] Image = [1, 2, 3, 200];

    private readonly IPermissions permissions = Substitute.For<IPermissions>();

    private readonly IAspNetUsersHelper users = Substitute.For<IAspNetUsersHelper>();

    private readonly IUserIgnored ignored = Substitute.For<IUserIgnored>();

    private TestBoardContext board;

    private int alice;

    [SetUp]
    public void SetUp()
    {
        var localization = Substitute.For<IHaveLocalization>();
        localization.Localization.Returns(new FakeLocalization());

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterInstance(this.permissions).As<IPermissions>();
                b.RegisterInstance(this.users).As<IAspNetUsersHelper>();
                b.RegisterInstance(this.ignored).As<IUserIgnored>();
                b.RegisterInstance(localization).As<IHaveLocalization>();
                b.RegisterType<Avatars>().As<IAvatars>();
                b.RegisterType<DateTimeService>().As<IDateTimeService>();
                b.RegisterType<Resources>().As<IResources>();
                b.RegisterType<Attachments>().As<IAttachment>();
                b.RegisterType<Album>().As<IAlbum>();
            },
            useDatabase: true);

        this.permissions.Check(ViewPermissions.Everyone).ReturnsForAnyArgs(true);

        this.alice = this.board.Database.AddUser("Alice Miller", u => u.ProviderUserKey = "abcdef01");
        this.board.LoginAs(this.alice);
        this.board.PageLoad.DownloadAccess = true;
        this.board.Resolve<ISession>().LastVisit = DateTime.UtcNow;

        // the mime types of the installation
        var folder = Directory.CreateDirectory(Path.Combine(this.board.WebRoot, "Resources")).FullName;
        File.Copy(
            Path.Combine(TestContext.CurrentContext.TestDirectory, "Resources", "mimeTypes.json"),
            Path.Combine(folder, "mimeTypes.json"));

        SetApplication(this.board.HttpContext);
        ResetMimeTypes();
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
        ResetMimeTypes();
    }

    [Test]
    [Description("Without a session of the forum there is no resource")]
    public void No_Session_Test()
    {
        this.board.HttpContext.Session.Clear();

        this.Get($"avatar={this.alice}").Text.Should().Contain("Please do not link directly");
    }

    [Test]
    [Description("The avatar with the letters of the name, it can be cached")]
    public void Text_Avatar_Test()
    {
        var response = this.Get($"avatar={this.alice}");

        response.Text.Should().Contain("AM</text>").And.Contain("fill=\"#abcdef\"");
        response.Headers["Content-Type"].Should().StartWith("image/svg+xml");
        response.Headers["Cache-Control"].Should().Contain("public");

        var guest = this.board.Database.AddUser("Guest", u => u.Flags = new UserFlags { IsGuest = true }.BitValue);
        this.Get($"avatar={guest}").Text.Should().Contain("#0c7333");

        var other = this.board.Database.AddUser("<&");
        this.Get($"avatar={other}").Text.Should().Contain("&lt;&amp;</text>");

        this.Get("avatar=x").Text.Should().StartWith("Error");
        this.Get("avatar=9999").Text.Should().StartWith("Error");
    }

    [TestCase("image/gif", "image/gif")]
    [TestCase("text/html", "image/jpeg")]
    [TestCase("image/svg+xml", "image/jpeg")]
    [TestCase(null, "image/jpeg")]
    [Description("An uploaded avatar is only sent as image")]
    public void Uploaded_Avatar_Test(string type, string expected)
    {
        var user = this.board.Database.AddUser(
            "Bob",
            u =>
            {
                u.AvatarImage = Image;
                u.AvatarImageType = type;
            });

        var response = this.Get($"u={user}");

        response.Bytes.Should().Equal(Image);
        response.Headers["Content-Type"].Should().StartWith(expected);

        this.Get($"u={this.alice}").Status.Should().Be(404);
        this.Get("u=9999").Bytes.Should().BeEmpty();
    }

    [Test]
    [Description("The list of the custom bb codes for the editor")]
    public void BBCode_List_Test()
    {
        using (var db = this.board.Database.Open())
        {
            foreach (var name in new[] { "SPOILER", "ATTACH", "ALBUMIMG" })
            {
                db.Insert(new YAF.Types.Models.BBCode { BoardID = 1, Name = name, SearchRegex = "x", UseToolbar = true, ExecOrder = 1 });
            }
        }

        this.Get("bbcodelist=json").Text.Should().Be("[{\"name\":\"SPOILER\",\"useToolbar\":true}]");
    }

    [Test]
    [Description("The users for a mention: only for members, from three letters, not guests, ignored and not approved users")]
    public void Mention_Users_Test()
    {
        var ignoredUser = this.board.Database.AddUser("Alicia Ignored");
        this.board.Database.AddUser("Alice <b>");
        this.board.Database.AddUser("Alice New", u => u.Flags = 0);
        this.ignored.IsIgnored(ignoredUser).Returns(true);

        var text = this.Get("users=Ali").Text;

        text.Should().Contain("Alice Miller").And.Contain("Alice &lt;b&gt;").And.NotContain("Ignored").And.NotContain("New");
        this.Get("users=Al").Text.Should().Be("[]");

        this.board.BoardSettings.EnableDisplayName = true;
        this.Get("users=Alice M").Text.Should().Contain("Alice Miller").And.NotContain("&lt;b&gt;");

        this.board.User.IsGuest = true;
        this.Get("users=Alice").Text.Should().Be("[]");
    }

    [Test]
    [Description("The card of a user: all values are encoded, only web addresses are a home page")]
    public void User_Info_Test()
    {
        this.board.BoardSettings.EnableUserReputation = true;

        var user = this.board.Current.GetRepository<User>().GetById(this.alice);
        user.Points = 5;
        var identity = new AspNetUsers
        {
            Profile_RealName = "<i>Alice",
            Profile_Interests = "a & b",
            Profile_Country = "DE",
            Profile_Region = "BY",
            Profile_Homepage = "javascript:alert(1)"
        };

        this.users.GetBoardUser(this.alice).ReturnsForAnyArgs(
            c => c.Arg<int>() == this.alice ? Tuple.Create(user, identity, new Rank { Name = "<b>Rank" }, new VAccess()) : null);
        this.board.Cache.Set(Constants.Cache.UsersOnlineStatus, new List<ActiveUser> { new() { UserID = this.alice } });

        var text = this.Get($"userinfo={this.alice}").Text;

        text.Should().StartWith("{").And.EndWith("}").And.Contain("\"Alice Miller\"").And.Contain("&lt;i&gt;Alice")
            .And.Contain("a &amp; b").And.Contain("&lt;b&gt;Rank").And.Contain("\"+5\"").And.Contain("[COUNTRY.DE], [REGION.RGN_DE_BY]")
            .And.NotContain("javascript");

        identity.Profile_Homepage = "https://example.com/?a=1&b=2";
        identity.Profile_Country = null;
        identity.Profile_Location = "Rome";
        text = this.Get($"userinfo={this.alice}").Text;
        text.Should().Contain("https://example.com/?a=1&amp;b=2").And.Contain("Rome");

        this.Get("userinfo=9999").Text.Should().StartWith("Error");

        this.permissions.Check(ViewPermissions.Everyone).ReturnsForAnyArgs(false);
        this.Get($"userinfo={this.alice}").Text.Should().BeEmpty();
    }

    [TestCase("i")]
    [TestCase("p")]
    [TestCase("a")]
    [Description("An attachment of the database, only with the download access")]
    public void Attachment_Test(string key)
    {
        var id = this.AddAttachment("a b.png", "image/png");

        var response = this.Get($"{key}={id}");

        response.Bytes.Should().Equal(Image);
        response.Headers["Content-Type"].Should().StartWith("image/png");

        this.board.Current.GetRepository<Attachment>().GetById(id).Downloads.Should().Be(key == "p" ? 0 : 1);

        if (key == "a")
        {
            response.Headers["Content-Disposition"].Should().Be("attachment; filename=a%20b.png");
        }
        else
        {
            response.Headers["Cache-Control"].Should().Contain("private");
        }

        this.Get($"{key}=9999").Text.Should().StartWith("You have insufficient rights");

        this.board.PageLoad.DownloadAccess = false;
        this.Get($"{key}={id}").Text.Should().StartWith("You have insufficient rights");
    }

    [Test]
    [Description("Files that are no images are downloaded and never shown, a wrong type is refused")]
    public void Attachment_Types_Test()
    {
        this.Get($"i={this.AddAttachment("a.txt", "text/plain")}").Headers["Content-Disposition"].Should().StartWith("attachment");
        this.Get($"i={this.AddAttachment("a.png", "text/html")}").Text.Should().StartWith("You have insufficient rights");
        this.Get($"a={this.AddAttachment("a.png", "text/html")}").Text.Should().StartWith("You have insufficient rights");

        var id = this.AddAttachment("a.png", "image/png");
        this.Get($"i={id}&editor=true");
        this.board.Current.GetRepository<Attachment>().GetById(id).Downloads.Should().Be(0, "the editor is no download");
    }

    [TestCase("i")]
    [TestCase("p")]
    [Description("The browser sends the ETag of its copy back: the image is not sent again")]
    public void Not_Modified_Test(string key)
    {
        var id = this.AddAttachment("a.png", "image/png");

        var etag = this.Get($"{key}={id}").Headers["ETag"];
        etag.Should().NotBeEmpty();

        var second = this.Get($"{key}={id}", etag);
        second.Status.Should().Be(304);
        second.Bytes.Should().BeEmpty();
        second.Headers["Cache-Control"].Should().Contain("private", "the access was checked for this user only");

        this.Get($"{key}={id}&v=2", etag).Bytes.Should().Equal(Image, "a new version is asked for");
        this.Get($"{key}={id}", "\"other\"").Bytes.Should().Equal(Image);
        this.Get($"{key}={id}", $"W/{etag}").Status.Should().Be(304, "a proxy has compressed the answer");

        // another user of the same browser
        this.board.LoginAs(this.board.Database.AddUser("Bob"));
        var other = this.Get($"{key}={id}", etag);
        other.Status.Should().NotBe(304);
        other.Text.Should().StartWith("You have insufficient rights");
    }

    [TestCase("imgprv=9999", 404)]
    [TestCase("image=9999", 404)]
    [TestCase("cover=9999&album=1", 404)]
    [TestCase("cover=0&album=9999", 404)]
    [TestCase("imgprv=x", 200)]
    [TestCase("image=x", 200)]
    [TestCase("cover=x&album=1", 200)]
    [TestCase("cover=1&album=x", 200)]
    [TestCase("p=x", 200)]
    [Description("Unknown and wrong images of an album")]
    public void Album_Errors_Test(string query, int status)
    {
        var response = this.Get(query);
        response.Status.Should().Be(status);
        response.Text.Contains("Error: Resource").Should().Be(status == 200);

        if (query.StartsWith("p"))
        {
            return;
        }

        this.permissions.Check(ViewPermissions.Everyone).ReturnsForAnyArgs(false);
        this.Get(query).Status.Should().Be(403);
    }

    [TestCase("OPTIONS", 200)]
    [TestCase("GET", 405)]
    [TestCase("POST", 403)]
    [Description("The upload handler refuses requests that do not come from the upload script")]
    public void Uploader_Method_Test(string method, int status)
    {
        Run(new ResponseWorker(string.Empty, null, method), c => new FileUploader().ProcessRequest(c)).Status.Should().Be(status);
    }

    [TestCase(false, 403)]
    [TestCase(true, 200)]
    [Description("The upload needs the upload access")]
    public void Uploader_Access_Test(bool access, int status)
    {
        this.board.PageLoad.UploadAccess = access;

        var response = Run(
            new ResponseWorker(string.Empty, null, "POST") { Ajax = true },
            c => new FileUploader().ProcessRequest(c));

        response.Status.Should().Be(status);
        response.Text.Should().Be(access ? "[]" : string.Empty);
    }

    private static void ResetMimeTypes()
    {
        // the list is kept for the whole process, other tests use an own one
        typeof(YAF.Core.Utilities.MimeTypes).GetField("mimeTypes", BindingFlags.Static | BindingFlags.NonPublic)
            .SetValue(null, null);
    }

    private static void SetApplication(HttpContext context)
    {
        // CompleteRequest needs an application with a step manager
        var application = new HttpApplication();
        var manager = typeof(HttpApplication).GetNestedType("ApplicationStepManager", BindingFlags.NonPublic);

        typeof(HttpApplication).GetField("_stepManager", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(
                application,
                Activator.CreateInstance(
                    manager,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null,
                    [application],
                    null));

        context.ApplicationInstance = application;
    }

    private static ResponseWorker Run(ResponseWorker worker, Action<HttpContext> run)
    {
        var context = new HttpContext(worker);

        SessionStateUtility.AddHttpSessionStateToContext(
            context,
            SessionStateUtility.GetHttpSessionStateFromContext(HttpContext.Current));

        run(context);

        if (worker.Status == 0)
        {
            context.Response.Flush();
        }

        return worker;
    }

    private ResponseWorker Get(string query, string etag = null)
    {
        return Run(new ResponseWorker(query, etag, "GET"), c => new ResourceHandler().ProcessRequest(c));
    }

    private int AddAttachment(string name, string type)
    {
        using var db = this.board.Database.Open();

        return (int)db.Insert(
            new Attachment { UserID = this.alice, FileName = name, ContentType = type, FileData = Image, Bytes = Image.Length },
            true);
    }

    /// <summary>
    /// A request whose response is kept
    /// </summary>
    private sealed class ResponseWorker(string query, string etag, string method)
        : SimpleWorkerRequest("/", Path.GetTempPath(), "resource.ashx", query, TextWriter.Null)
    {
        private readonly MemoryStream body = new();

        public bool Ajax { get; set; }

        public int Status { get; private set; }

        public byte[] Bytes => this.body.ToArray();

        public string Text => Encoding.UTF8.GetString(this.Bytes);

        public Dictionary<string, string> Headers { get; } = new(StringComparer.OrdinalIgnoreCase);

        public override string GetHttpVerbName()
        {
            return method;
        }

        public override string GetKnownRequestHeader(int index)
        {
            return index == HeaderIfNoneMatch ? etag : base.GetKnownRequestHeader(index);
        }

        public override string[][] GetUnknownRequestHeaders()
        {
            return this.Ajax ? [["X-Requested-With", "XMLHttpRequest"]] : null;
        }

        public override void SendStatus(int statusCode, string statusDescription)
        {
            this.Status = statusCode;
        }

        public override void SendKnownResponseHeader(int index, string value)
        {
            this.Headers[GetKnownResponseHeaderName(index)] = value;
        }

        public override void SendUnknownResponseHeader(string name, string value)
        {
            this.Headers[name] = value;
        }

        public override void SendResponseFromMemory(byte[] data, int length)
        {
            this.body.Write(data, 0, length);
        }
    }
}
