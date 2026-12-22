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

using Microsoft.Extensions.Logging;

using System.Text.Json.Nodes;

using YAF.Core.Extensions;
using YAF.Core.Logger;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Interfaces;
using YAF.Types.Models;

/// <summary>
/// <see cref="DbLogger"/> writes the YAF logger extensions (Info, Error, Log, ...) to the event log table.
/// </summary>
[TestFixture]
[NonParallelizable]
public class DbLoggerTests
{
    private TestBoardContext board;

    private ILogger logger;

    private readonly List<DbLoggerProvider> providers = [];

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);

        var provider = this.NewProvider();
        this.logger = provider.CreateLogger("YAF.Tests.Category");

        this.board.BoardSettings.LogInformation = true;
        this.board.BoardSettings.LogWarning = true;
        this.board.BoardSettings.LogError = true;

        this.board.HttpContext.Request.Path = "/Posts/5";
        this.board.HttpContext.Request.Headers.UserAgent = "TestAgent/1.0";
        this.board.HttpContext.TraceIdentifier = "req-1";
    }

    [TearDown]
    public void TearDown()
    {
        this.providers.ForEach(p => ((IDisposable)p).Dispose());
        this.providers.Clear();
        this.board?.Dispose();
    }

    [Test]
    [Description("An entry gets the board of the request, an entry without a request (e.g. a background task) none")]
    public void Board_Of_The_Entry_Test()
    {
        this.board.ControlSettings.BoardID = 3;

        this.logger.Warn("on the board");

        this.board.Resolve<Microsoft.AspNetCore.Http.IHttpContextAccessor>().HttpContext = null;

        this.logger.Warn("in a task");

        this.Entries().Select(e => e.BoardID).Should().Equal(3, null);
    }

    [Test]
    [Description("Info, Warn and Error are written with the request details")]
    public void Info_Warn_Error_Test()
    {
        this.logger.Info("info message");
        this.logger.Warn("warning {0}", 42);
        this.logger.Error(new InvalidOperationException("boom"), "error message");

        var entries = this.Entries();
        entries.Select(e => e.EventType).Should().Equal(EventLogTypes.Information, EventLogTypes.Warning, EventLogTypes.Error);

        Description(entries[0])["Message"].ToString().Should().Be("info message");
        Description(entries[1])["Message"].ToString().Should().Be("warning 42");

        var error = Description(entries[2]);
        error["Message"].ToString().Should().Be("error message");
        error["ExceptionMessage"].ToString().Should().Be("boom");
        error["UserIP"].ToString().Should().Be("203.0.113.10");
        error["Url"].ToString().Should().Contain("forum.example.com/Posts/5");
        error["UserAgent"].ToString().Should().Be("TestAgent/1.0");

        entries.Should().OnlyContain(e => e.Source == "YAF.Tests.Category", "without a source the logger category is used");
    }

    [Test]
    [Description("The stack trace of an error contains the inner exceptions with their messages")]
    public void Inner_Exception_Test()
    {
        Exception exception;

        try
        {
            try
            {
                throw new ArgumentException("the real cause");
            }
            catch (ArgumentException inner)
            {
                throw new InvalidOperationException("wrapper", inner);
            }
        }
        catch (InvalidOperationException ex)
        {
            exception = ex;
        }

        this.logger.Error(exception, "error message");

        var error = Description(this.Entries().Single());
        error["ExceptionMessage"].ToString().Should().Be("wrapper");
        error["ExceptionStackTrace"].ToString().Should()
            .Contain("System.ArgumentException: the real cause")
            .And.Contain(nameof(this.Inner_Exception_Test));
    }

    [Test]
    [Description("The description is saved in the same json format as with Newtonsoft.Json: all values (missing ones as null), texts not escaped")]
    public void Description_Json_Format_Test()
    {
        this.logger.Info("Grüße <b>\"x\"</b>");

        var description = this.Entries().Single().Description;

        description.Should().StartWith("""{"Message":"Grüße <b>\"x\"</b>","UserIP":"203.0.113.10","Url":""")
            .And.EndWith(""","UserAgent":"TestAgent/1.0","ExceptionMessage":null,"ExceptionStackTrace":null,"ExceptionSource":null}""");
    }

    [Test]
    [Description("The trace id of the current trace is saved with the entry (the reference of the error page), without a trace the identifier of the request")]
    public void Trace_Id_Test()
    {
        this.logger.Info("without trace");

        using (var activity = new System.Diagnostics.Activity("request").Start())
        {
            this.logger.Info("with trace");

            var entries = this.Entries();
            entries.Single(e => e.Description.Contains("without trace")).TraceId
                .Should().Be("req-1", "without a trace the identifier of the request is saved");
            entries.Single(e => e.Description.Contains("with trace")).TraceId
                .Should().Be(activity.TraceId.ToHexString());

            DbLogger.CurrentTraceId(null).Should().Be(activity.TraceId.ToHexString());
        }

        DbLogger.CurrentTraceId(null).Should().BeNull("there is no request and no trace");
    }

    [Test]
    [Description("The event log lists only the entries of a trace id, a text that is no trace id does not filter")]
    public void List_By_Trace_Id_Test()
    {
        this.logger.Info("first request");
        this.board.HttpContext.TraceIdentifier = "req-2";
        this.logger.Info("second request");
        this.logger.Warn("second request warning");
        this.Entries();

        // the entries without a user are listed as the guest
        this.board.PageLoad.GuestUserID = this.board.Database.AddUser("Guest");

        var repository = this.board.Current.GetRepository<EventLog>();

        List<string> Messages(string traceId) =>
            repository.ListPaged(TestDatabase.BoardId, 0, 100, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), null, traceId: traceId)
                .Select(e => JsonNode.Parse(e.Description)!["Message"]!.ToString()).ToList();

        Messages(null).Should().HaveCount(3, "all entries are listed");
        Messages("req-2").Should().BeEquivalentTo("second request", "second request warning");
        Messages("req-1").Should().Equal("first request");
        Messages("req").Should().BeEmpty("only the whole trace id matches");
        Messages("x\" OR 1=1 --").Should().HaveCount(3, "a text that is no trace id does not filter");

        repository.CountByType(TestDatabase.BoardId, DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1), "req-2")
            .Values.Sum().Should().Be(2);

        EventLogRepositoryExtensions.IsTraceId("0af7651916cd43dd8448eb211c80319c").Should().BeTrue();
        EventLogRepositoryExtensions.IsTraceId("0HN8:00000001").Should().BeTrue();
        EventLogRepositoryExtensions.IsTraceId("a%b").Should().BeFalse();
        EventLogRepositoryExtensions.IsTraceId(new string('a', 65)).Should().BeFalse();
    }

    [Test]
    [Description("Info, warnings and errors are only written when enabled in the board settings")]
    public void Disabled_Levels_Test()
    {
        this.board.BoardSettings.LogInformation = false;
        this.board.BoardSettings.LogWarning = false;
        this.board.BoardSettings.LogError = false;

        this.logger.Info("info");
        this.logger.Warn("warn");
        this.logger.Error(new InvalidOperationException(), "error");

        this.Entries().Should().BeEmpty();
    }

    [Test]
    [Description("Special events (user deleted, spam) are always written with their user and source")]
    public void Special_Events_Test()
    {
        this.board.BoardSettings.LogInformation = false;

        this.logger.UserDeleted(5, "user deleted");
        this.logger.SpamMessageDetected(6, "spam");
        this.logger.SpamBotDetected(7, "bot");

        var entries = this.Entries();
        entries.Select(e => (e.EventType, e.UserID, e.Source)).Should().Equal(
            (EventLogTypes.UserDeleted, 5, "User Deleted"),
            (EventLogTypes.SpamMessageDetected, 6, "Spam Message Detected"),
            (EventLogTypes.SpamBotDetected, 7, "Bot Detected"));
    }

    [Test]
    [Description("Errors of the exception handler page are logged with the address and path of the failed request")]
    public void Exception_Handler_Path_Test()
    {
        this.board.HttpContext.Request.Host = new Microsoft.AspNetCore.Http.HostString("forum.example.com");
        this.board.HttpContext.Request.QueryString = new Microsoft.AspNetCore.Http.QueryString("?p=2");
        this.board.HttpContext.Features.Set<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerPathFeature>(
            new Microsoft.AspNetCore.Diagnostics.ExceptionHandlerFeature { Path = "/Topics/7" });

        this.logger.Error(new InvalidOperationException("boom"), "error message");

        var entry = this.Entries().Should().ContainSingle().Subject;
        entry.Source.Should().Be("/Topics/7", "the failed page is the source");
        Description(entry)["Url"].ToString().Should().Be("forum.example.com/Topics/7?p=2");
    }

    [Test]
    [Description("An entry is written once, also inside scopes of the logging framework (external scope provider)")]
    public void External_Scope_Provider_Test()
    {
        var provider = this.NewProvider();
        ((ISupportExternalScope)provider).SetScopeProvider(new LoggerExternalScopeProvider());

        var scopedLogger = provider.CreateLogger("YAF.Tests.Category");

        using (scopedLogger.BeginScope("outer"))
        using (scopedLogger.BeginScope("inner"))
        {
            scopedLogger.UserDeleted(5, "user deleted");
        }

        this.Entries().Should().ContainSingle().Which.UserID.Should().Be(5);
    }

    [Test]
    [Description("The provider can be disposed more than once")]
    public void Dispose_Test()
    {
        var provider = this.NewProvider();

        provider.IsDisposed.Should().BeFalse();

        ((IDisposable)provider).Dispose();
        FluentActions.Invoking(() => ((IDisposable)provider).Dispose()).Should().NotThrow();

        provider.IsDisposed.Should().BeTrue();
    }

    [Test]
    [Description("Log with a source object uses its name, a Type its full name")]
    public void Log_Source_Test()
    {
        this.logger.Log(1, "Login Failure: bob", "failed", EventLogTypes.LoginFailure);
        this.logger.Log(1, typeof(DbLoggerTests), "from a type", EventLogTypes.LoginFailure);
        this.logger.Log(1, null, "no source", EventLogTypes.LoginFailure);

        this.Entries().Select(e => e.Source).Should().Equal(
            "Login Failure: bob",
            typeof(DbLoggerTests).FullName.Truncate(47),
            "unknown");
    }

    [Test]
    [Description("Log of an exception with a Type as source uses the full name of the type")]
    public void Log_Exception_Type_Source_Test()
    {
        this.logger.Log(1, typeof(DbLoggerTests), new InvalidOperationException("boom"));
        this.logger.Log(1, "Some Source", new InvalidOperationException("boom"));

        this.Entries().Select(e => e.Source).Should().Equal(
            typeof(DbLoggerTests).FullName.Truncate(47),
            "Some Source");
    }

    [Test]
    [Description("Long sources are truncated to fit the column, new lines in messages are removed")]
    public void Truncate_And_NewLines_Test()
    {
        this.logger.Log("line1\nline2\rline3", EventLogTypes.Information, source: new string('s', 80));

        var entry = this.Entries().Single();
        entry.Source.Length.Should().BeLessThanOrEqualTo(50);
        Description(entry)["Message"].ToString().Should().Be("line1_line2_line3");
    }

    [Test]
    [Description("Debug messages are never written to the database")]
    public void Debug_Not_Stored_Test()
    {
        this.logger.Debug("debug");

        this.Entries().Should().BeEmpty();
    }

    [Test]
    [Description("Plain ILogger calls of other libraries (e.g. the framework) are not written, the level None never")]
    public void Plain_ILogger_Of_Other_Category_Not_Stored_Test()
    {
        var provider = this.NewProvider();
        var frameworkLogger = provider.CreateLogger("Microsoft.AspNetCore.Hosting.Diagnostics");

        frameworkLogger.LogError("framework error");
        this.logger.Log(LogLevel.None, "none");

        this.logger.IsEnabled(LogLevel.None).Should().BeFalse();
        this.logger.IsEnabled(LogLevel.Error).Should().BeTrue();
        this.Entries().Should().BeEmpty();
    }

    [Test]
    [Description("Plain ILogger calls of the forum ([LoggerMessage] methods) are written with the type of their level and the named UserId and Source")]
    public void Plain_ILogger_Of_Forum_Stored_Test()
    {
        this.logger.LogError(new InvalidOperationException("boom"), "Import of {File} failed", "a.xml");
        this.logger.LogWarning("Mail throttled\r\nfake entry");
        this.logger.LogInformation("Topic moved by {UserId} ({Source})", 7, "Moderation");

        var entries = this.Entries();
        entries.Select(e => (e.EventType, e.UserID, e.Source)).Should().Equal(
            (EventLogTypes.Error, null, "YAF.Tests.Category"),
            (EventLogTypes.Warning, null, "YAF.Tests.Category"),
            (EventLogTypes.Information, 7, "Moderation"));

        Description(entries[0])["Message"].ToString().Should().Be("Import of a.xml failed");
        Description(entries[0])["ExceptionMessage"].ToString().Should().Be("boom");
        Description(entries[1])["Message"].ToString().Should().Be("Mail throttled__fake entry", "line breaks can't fake an entry");
    }

    [Test]
    [Description("A [LoggerMessage] method of the forum is written with the type of its level, a {UserId} value is the user of the entry")]
    public void ForumLog_Message_Test()
    {
        this.logger.DigestFailedForUser(new InvalidOperationException("boom"), 5);
        this.logger.BadWordRegexFailed("(a+)+\nfake");

        var entries = this.Entries();
        entries.Select(e => (e.EventType, e.UserID)).Should().Equal((EventLogTypes.Error, 5), (EventLogTypes.Warning, null));
        Description(entries[0])["Message"].ToString().Should().Be("Error In Creating Digest for PageUser 5");
        Description(entries[0])["ExceptionMessage"].ToString().Should().Be("boom");
        Description(entries[1])["Message"].ToString().Should().Be("Couldn't run RegEx for Bad Word Replace value: (a+)+_fake");
    }

    [Test]
    [Description("An entry with a named event log type is written with it, also from another category")]
    public void Named_Event_Type_Test()
    {
        var provider = this.NewProvider();
        var pluginLogger = provider.CreateLogger("MyPlugin.Service");

        pluginLogger.Log(LogLevel.Information, "{EventLogType}: {Message}", EventLogTypes.IpBanSet, "banned");

        this.Entries().Should().ContainSingle().Which.EventType.Should().Be(EventLogTypes.IpBanSet);
    }

    [Test]
    [Description("All event types are enabled except debug and trace in release builds")]
    public void IsLogTypeEnabled_Test()
    {
        var dbLogger = (DbLogger)this.logger;

        dbLogger.IsLogTypeEnabled(EventLogTypes.Error).Should().BeTrue();
        dbLogger.IsLogTypeEnabled(EventLogTypes.SpamBotDetected).Should().BeTrue();
    }

    [Test]
    [Description("The same error within an hour is saved once: with the number of occurrences, the time of the first one and the details and the trace id of the last one; the reference of an earlier occurrence still finds it")]
    public void Repeated_Error_Is_Counted_Test()
    {
        var exception = new InvalidOperationException("boom");

        for (var i = 1; i <= 3; i++)
        {
            this.board.HttpContext.TraceIdentifier = $"req-{i}";
            this.logger.Error(exception, "repeated error");
        }

        // another batch: the entry saved before is counted
        this.Entries();
        this.board.HttpContext.TraceIdentifier = "req-4";
        this.logger.Error(exception, "repeated error");

        // not the same error, information and spam entries are always saved
        this.logger.Error(new InvalidOperationException("other"), "repeated error");
        this.logger.Info("info");
        this.logger.Info("info");

        var entries = this.Entries();

        entries.Should().HaveCount(4);

        var repeated = entries[0];
        repeated.Occurrences.Should().Be(4);
        repeated.FirstEventTime.Should().NotBeNull().And.BeBefore(repeated.EventTime);
        repeated.TraceId.Should().Be("req-4", "the entry has the details of the last occurrence");
        Description(repeated)["TraceIds"]!.AsArray().Select(t => t!.ToString()).Should().Equal("req-1", "req-2", "req-3");

        entries.Skip(1).Should().OnlyContain(e => e.Occurrences == 1 && e.FirstEventTime == null);

        // the reference of the first occurrence (the error page of the first request) finds the entry
        this.board.PageLoad.GuestUserID = this.board.Database.AddUser("Guest");

        var list = this.board.Current.GetRepository<EventLog>().ListPaged(
            TestDatabase.BoardId,
            0,
            100,
            DateTime.UtcNow.AddDays(-1),
            DateTime.UtcNow.AddDays(1),
            null,
            traceId: "req-1");

        list.Should().ContainSingle().Which.Occurrences.Should().Be(4);
    }

    [Test]
    [Description("A repeat after more than an hour or of a deleted entry is saved as a new entry")]
    public void Repeat_After_The_Window_Or_Deleted_Is_A_New_Entry_Test()
    {
        var repository = this.board.Current.GetRepository<EventLog>();
        var repeats = new EventLogRepeats();

        static EventLog Error(DateTime time) =>
            new()
            {
                Type = (int)EventLogTypes.Error,
                BoardID = TestDatabase.BoardId,
                Source = "test",
                EventTime = time,
                Description = """{"Message":"error","ExceptionStackTrace":"stack"}"""
            };

        var now = DateTime.UtcNow;

        repeats.Write(repository, [Error(now.AddHours(-3))]);
        repeats.Write(repository, [Error(now.AddHours(-1).AddMinutes(-1))]);
        repeats.Write(repository, [Error(now.AddHours(-1))]);

        var entries = repository.Get(_ => true).OrderBy(e => e.ID).ToList();
        entries.Select(e => e.Occurrences).Should().Equal(1, 2);

        repository.DeleteById(entries[1].ID);

        repeats.Write(repository, [Error(now)]);

        repository.Get(_ => true).Should().HaveCount(2, "the repeat of a deleted entry is a new entry")
            .And.ContainSingle(e => e.EventTime == now && e.Occurrences == 1);

        EventLogRepeats.Key(new EventLog { Type = (int)EventLogTypes.Error, Description = "plain text" })
            .Should().BeNull("an entry that is no json is always saved");
    }

    private DbLoggerProvider NewProvider()
    {
        var provider = new DbLoggerProvider(this.board.Resolve<IInjectServices>());
        this.providers.Add(provider);

        return provider;
    }

    private List<EventLog> Entries()
    {
        // the entries are written in the background
        this.providers.ForEach(p => p.Flush().Should().BeTrue());

        return [.. this.board.Current.GetRepository<EventLog>().Get(_ => true).OrderBy(e => e.ID)];
    }

    private static JsonObject Description(EventLog entry)
    {
        return JsonNode.Parse(entry.Description)!.AsObject();
    }
}
