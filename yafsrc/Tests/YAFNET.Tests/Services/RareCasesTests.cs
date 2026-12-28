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

using System.Collections;
using System.IO;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Rewrite;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using NSubstitute;

using YAF.Core.BBCode;
using YAF.Core.BBCode.ReplaceRules;
using YAF.Core.Events;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Logger;
using YAF.Core.Membership;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Core.Tasks;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.EventProxies;
using YAF.Types.Extensions;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;
using YAF.Types.Objects;
using YAF.Types.Objects.Language;

/// <summary>
/// Cases of the services and helpers that are rare in a forum: skipped hours, invalid salts, repeated log entries, ...
/// </summary>
[TestFixture]
[NonParallelizable]
public class RareCasesTests
{
    private TestBoardContext board;

    private TestDatabase db;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.db = this.board.Database;
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A time that the change to daylight saving time skips is the hour after it")]
    public void Skipped_Hour_Test()
    {
        var berlin = TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin");

        // 02:30 does not exist on 2026-03-29, the clocks go from 02:00 to 03:00
        DateTimeHelper.UserTimeToUtc(new DateTime(2026, 3, 29, 2, 30, 0, DateTimeKind.Unspecified), berlin)
            .Should().Be(new DateTime(2026, 3, 29, 1, 30, 0, DateTimeKind.Utc));

        DateTimeHelper.UserTimeToUtc(new DateTime(2026, 3, 29, 3, 30, 0, DateTimeKind.Unspecified), berlin)
            .Should().Be(new DateTime(2026, 3, 29, 1, 30, 0, DateTimeKind.Utc));
    }

    [Test]
    [Description("An IPv4 address in the IPv6 notation is the same proxy, no address is no proxy")]
    public void Trusted_Proxy_Test()
    {
        ForwardedHeadersHelper.IsTrustedProxy(null).Should().BeFalse();
        ForwardedHeadersHelper.IsTrustedProxy(IPAddress.Parse("::ffff:10.1.2.3")).Should().BeTrue();
        ForwardedHeadersHelper.IsTrustedProxy(IPAddress.Parse("::ffff:203.0.113.10")).Should().BeFalse();
    }

    [Test]
    [Description("A legacy password with an invalid salt is refused, also a login without a password")]
    public void Invalid_Legacy_Password_Test()
    {
        var hasher = new SQLPasswordHasher();

        hasher.VerifyHashedPassword(null, "AAAA|1|no base64 !", "secret").Should()
            .Be(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed);
        hasher.VerifyHashedPassword(null, "secret|0|", null).Should()
            .Be(Microsoft.AspNetCore.Identity.PasswordVerificationResult.Failed);
        hasher.VerifyHashedPassword(null, "secret|0|", "secret").Should()
            .Be(Microsoft.AspNetCore.Identity.PasswordVerificationResult.SuccessRehashNeeded);
    }

    [TestCase("", ".*", false)]
    [TestCase("name", "", false)]
    [TestCase("name", "(broken", false)]
    [TestCase("name", " ^NAME$ ", true)]
    [Description("An empty value or mask and a mask that is no valid expression ban nobody")]
    public void Ban_Match_Test(string input, string mask, bool expected)
    {
        ValidationHelper.IsBanMatch(input, mask).Should().Be(expected);
    }

    [Test]
    [Description("The category urls are rewritten to the lower case page with a slash when the application uses such urls")]
    public void Lowercase_Category_Rules_Test()
    {
        var options = CategoryRouteHelper.AddCategoryRules(
            new RewriteOptions(),
            "Community",
            new RouteOptions { LowercaseUrls = true, AppendTrailingSlash = true });

        string Rewrite(string path)
        {
            var context = new RewriteContext { HttpContext = new DefaultHttpContext() };
            context.HttpContext.Request.Path = path;

            foreach (var rule in options.Rules)
            {
                rule.ApplyRule(context);

                if (context.Result == RuleResult.SkipRemainingRules)
                {
                    break;
                }
            }

            return $"{context.HttpContext.Request.Path}{context.HttpContext.Request.QueryString}";
        }

        Rewrite("/Community/category/3/general").Should().Be("/community/index/?c=3");
        Rewrite("/other/category/3/general").Should().Be("/other/category/3/general");
    }

    [Test]
    [Description("The robots.txt is served for its path only")]
    public async Task Robots_Txt_Is_Mapped_Test()
    {
        var webRoot = Directory.CreateTempSubdirectory("yaf-robots-").FullName;

        try
        {
            var environment = Substitute.For<IWebHostEnvironment>();
            environment.WebRootPath.Returns(webRoot);
            environment.EnvironmentName.Returns("Production");

            var services = new ServiceCollection();
            services.AddSingleton(this.board.Create<BoardInfo>(environment));
            services.AddSingleton(new BoardFolders());

            await using var provider = services.BuildServiceProvider();

            var app = new ApplicationBuilder(provider);
            app.UseRobotsTxt(environment);
            app.Run(context => context.Response.WriteAsync("page"));

            var pipeline = app.Build();

            async Task<string> GetAsync(string path)
            {
                var context = new DefaultHttpContext { RequestServices = provider };
                context.Request.Path = path;
                context.Response.Body = new MemoryStream();

                await pipeline(context);

                return Encoding.UTF8.GetString(((MemoryStream)context.Response.Body).ToArray());
            }

            (await GetAsync("/robots.txt")).Should().StartWith("User-Agent: *");
            (await GetAsync("/index")).Should().Be("page");
        }
        finally
        {
            Directory.Delete(webRoot, true);
        }
    }

    [Test]
    [Description("The description of a module class")]
    public void Module_Attribute_Test()
    {
        var module = new YAF.Types.Attributes.ModuleAttribute("Name", "Author", 3);

        (module.ModuleName, module.ModuleAuthor, module.ModuleVersion).Should().Be(("Name", "Author", 3));
    }

    [Test]
    [Description("The header of a language file is found when the start of the file ends between its name and its value")]
    public void Language_Header_At_The_End_Of_The_Buffer_Test()
    {
        const int Buffer = 16 * 1024;
        const string Start = "{\"Resources\":{\"@x\":\"";
        const string Middle = "\",\"@language\":";

        var file = Path.GetTempFileName();

        try
        {
            var filling = new string('x', Buffer - Start.Length - Middle.Length);

            File.WriteAllText(file, $"{Start}{filling}{Middle}\"English\",\"@code\":\"en\",\"page\":[]}}}}");

            LanguageJson.LoadHeader(file).Should().Be(("English", "en"));
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Test]
    [Description("The named values of a log entry are listed, the text of the entry is its message")]
    public void Forum_Log_Entry_Test()
    {
        var entry = new ForumLogEntry("message", EventLogTypes.Warning, 5, "source");

        var names = new List<string>();

        foreach (KeyValuePair<string, object> value in (IEnumerable)entry)
        {
            names.Add(value.Key);
        }

        names.Should().Equal("Message", "EventLogType", "UserId", "Source", "{OriginalFormat}");
        entry.ToString().Should().Be("message");
        FluentActions.Invoking(() => entry[5]).Should().Throw<ArgumentOutOfRangeException>();
    }

    [Test]
    [Description("The report of an entry with another json text than an object, an exception without a stack trace")]
    public void Issue_Report_Test()
    {
        static string Report(string description) => EventLogIssueReport.Create(
            EventLogTypes.Error,
            "s",
            DateTime.UtcNow,
            1,
            null,
            description,
            "4",
            "SQLite");

        Report("[1,2]").Should().Contain("[1,2]");
        Report("""{"Message":"m","ExceptionMessage":"the reason"}""").Should().Contain("the reason");
    }

    [Test]
    [Description("The same error several times in one batch is saved once with the number, the first time and the trace ids")]
    public void Repeats_In_A_Batch_Test()
    {
        var repeats = new EventLogRepeats();
        var time = DateTime.UtcNow.AddMinutes(-10);

        repeats.Write(this.Log, [Entry("a", time, "t1"), Entry("b", time, "t2"), Entry("a", time.AddMinutes(1), "t3")]);

        var saved = this.Log.Get(e => e.Source == "a").Should().ContainSingle().Subject;

        saved.Occurrences.Should().Be(2);
        saved.EventTime.Should().BeCloseTo(time.AddMinutes(1), TimeSpan.FromSeconds(1));
        saved.TraceId.Should().Be("t3");
        saved.Description.Should().Contain("t1");

        this.Log.Get(e => e.Source == "b").Should().ContainSingle().Which.Occurrences.Should().Be(1);
    }

    [Test]
    [Description("The ban of a bot by its IP address is logged when the forum logs the bans")]
    public void Ban_Is_Logged_Test()
    {
        this.board.BoardSettings.LogBannedIP = true;

        var logger = Substitute.For<ILogger<BanUser>>();
        logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);

        this.board.Create<BanUser>(logger).Handle(new BanUserEvent(1, "bot", "bot@spam.example", "203.0.113.10"));

        logger.ReceivedCalls().Should().Contain(c => c.GetMethodInfo().Name == nameof(ILogger.Log));
    }

    [Test]
    [Description("A variable of a BB code can be encoded or decoded, an unknown handling keeps it")]
    public void Variable_Handling_Test()
    {
        static string Replace(string handling)
        {
            var blocks = Substitute.For<IReplaceBlocks>();
            var text = "[x]&lt;[/x]";

            new VariableRegexReplaceRule(
                    new Regex(@"\[x\](?<value>.*?)\[/x\]", RegexOptions.None, TimeSpan.FromSeconds(1)),
                    "(${value})",
                    [$"value{handling}"])
                .Replace(ref text, blocks);

            return text;
        }

        Replace(string.Empty).Should().Be("(&lt;)");
        Replace(":decode").Should().Be("(<)");
        Replace(":encode").Should().Be("(&amp;lt;)");
        Replace(":other").Should().Be("(&lt;)");
    }

    [Test]
    [Description("The hourly task locks the topics that are due")]
    public async Task Auto_Lock_Task_Test()
    {
        var forum = this.db.AddForum(configure: f => f.AutoLockDays = 30);
        var user = this.db.AddUser("Author");
        var topic = this.db.AddTopic(forum, user, configure: t => t.LastPosted = t.Posted = DateTime.UtcNow.AddDays(-40));

        var task = new AutoLockTopicsTask();
        this.board.Resolve<IInjectServices>().Inject(task);

        await task.RunOnceAsync();

        (await this.Repository<Topic>().GetByIdAsync(topic)).TopicFlags.IsLocked.Should().BeTrue();
    }

    [Test]
    [Description("The sub forums of a forum that is moved into another one stay without a parent")]
    public async Task Move_Forum_With_Sub_Forums_Test()
    {
        var old = this.db.AddForum("Old");
        var target = this.db.AddForum("Target");
        var sub = this.db.AddForum("Sub", configure: f => f.ParentID = old);
        var topic = this.db.AddTopic(old, this.db.AddUser("Author"));

        await this.Repository<Forum>().MoveAsync(old, target);

        (await this.Repository<Forum>().GetByIdAsync(sub)).ParentID.Should().BeNull();
        (await this.Repository<Topic>().GetByIdAsync(topic)).ForumID.Should().Be(target);
        (await this.Repository<Forum>().GetByIdAsync(old)).Should().BeNull();
    }

    [Test]
    [Description("The read times of a topic and a forum that were not read yet are added")]
    public void Set_Last_Read_Test()
    {
        var user = this.db.AddUser("Reader");
        var time = DateTime.UtcNow.AddDays(-3);

        foreach (var _ in Enumerable.Range(1, 2))
        {
            this.Repository<ForumReadTracking>().SetLastRead(user, 5, time);
            this.Repository<TopicReadTracking>().SetLastRead(user, 7, time);
        }

        this.Repository<ForumReadTracking>().Get(x => x.UserID == user).Should().ContainSingle();
        this.Repository<TopicReadTracking>().Get(x => x.UserID == user).Should().ContainSingle();
    }

    [Test]
    [Description("A repeated error keeps the last trace ids only, an entry that is no json object is always saved")]
    public void Repeats_Keep_The_Last_Trace_Ids_Test()
    {
        var time = DateTime.UtcNow.AddMinutes(-10);

        new EventLogRepeats().Write(
            this.Log,
            [.. Enumerable.Range(1, EventLogRepeats.MaxTraceIds + 5).Select(i => Entry("a", time.AddSeconds(i), $"trace-{i}-"))]);

        this.Log.Get(e => e.Source == "a").Should().ContainSingle().Which.Description
            .Should().NotContain("trace-5-").And.Contain("trace-6-");

        EventLogRepeats.Key(new EventLog { Type = (int)EventLogTypes.Error, Source = "a", Description = "[1]" }).Should().BeNull();
    }

    [Test]
    [Description("When too many entries are remembered the old ones are forgotten, all of them if none is old")]
    public void Repeats_Forget_Entries_Test()
    {
        var repeats = new EventLogRepeats();
        var time = DateTime.UtcNow.AddHours(-5);

        repeats.Write(this.Log, [Entry("old", time)]);
        repeats.Write(this.Log, [.. Enumerable.Range(1, EventLogRepeats.MaxRemembered - 1).Select(i => Entry($"s{i}", time.AddHours(2)))]);

        // only the old entry is forgotten, the others are still counted
        repeats.Write(this.Log, [Entry("new", time.AddHours(2.2))]);
        repeats.Write(this.Log, [Entry("s5", time.AddHours(2.3))]);

        this.Log.Get(e => e.Source == "s5").Should().ContainSingle().Which.Occurrences.Should().Be(2);

        // nothing is old: all are forgotten, the next one is saved again
        repeats.Write(this.Log, [Entry("one more", time.AddHours(2.4))]);
        repeats.Write(this.Log, [Entry("s5", time.AddHours(2.5))]);

        this.Log.Count(e => e.Source == "s5").Should().Be(2);
    }

    [TestCase(LogLevel.Critical, EventLogTypes.Error)]
    [TestCase(LogLevel.Warning, EventLogTypes.Warning)]
    [TestCase(LogLevel.Information, EventLogTypes.Information)]
    [TestCase(LogLevel.Debug, EventLogTypes.Debug)]
    [TestCase(LogLevel.Trace, EventLogTypes.Trace)]
    [Description("The type of an event log entry by the level of the logger")]
    public void Event_Log_Type_Test(LogLevel level, EventLogTypes expected)
    {
        DbLogger.ToEventLogType(level).Should().Be(expected);
    }

    [Test]
    [Description("A class that fails to start its tasks (e.g. of a plugin) is logged, the tasks of the others are started")]
    public void Failing_Start_Of_Tasks_Test()
    {
        var failing = Substitute.For<IStartTasks>();
        failing.When(s => s.Start(Arg.Any<ITaskModuleManager>())).Do(_ => throw new InvalidOperationException("broken plugin"));
        var working = Substitute.For<IStartTasks>();

        using var context = new TestBoardContext(
            b =>
            {
                b.RegisterInstance(failing).As<IStartTasks>();
                b.RegisterInstance(working).As<IStartTasks>().PreserveExistingDefaults();
            });

        var manager = Substitute.For<ITaskModuleManager>();
        var logger = Substitute.For<ILogger<BackgroundTaskService>>();
        logger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);

        using var service = new BackgroundTaskService(
            context.Resolve<IServiceLocator>(),
            manager,
            Substitute.For<Microsoft.Extensions.Hosting.IHostApplicationLifetime>(),
            logger);

        service.StartTasks();

        working.Received(1).Start(manager);
        logger.ReceivedCalls().Count(c => c.GetMethodInfo().Name == nameof(ILogger.Log)).Should().Be(1);
    }

    private IRepository<EventLog> Log => this.Repository<EventLog>();

    private IRepository<T> Repository<T>()
        where T : class, IEntity
    {
        return this.board.Current.GetRepository<T>();
    }

    private static EventLog Entry(string source, DateTime time, string traceId = null)
    {
        return new EventLog
                   {
                       Type = (int)EventLogTypes.Error,
                       Source = source,
                       Description = """{"Message":"failed"}""",
                       EventTime = time,
                       TraceId = traceId,
                       Occurrences = 1
                   };
    }
}
