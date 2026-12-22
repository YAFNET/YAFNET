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

using YAF.Core.Extensions;
using YAF.Types.Constants;

/// <summary>
/// The logger extensions pass the entries with the log level of their event log type and with their exception to the
/// loggers, so that the other loggers of ASP.NET Core (console, Windows event log, ...) get them right.
/// </summary>
[TestFixture]
public class LoggerLevelTests
{
    [Test]
    [Description("Each event log type has the log level of its severity, all other events are information")]
    public void ToLogLevel_Test()
    {
        EventLogTypes.Error.ToLogLevel().Should().Be(LogLevel.Error);
        EventLogTypes.SqlError.ToLogLevel().Should().Be(LogLevel.Error);
        EventLogTypes.Warning.ToLogLevel().Should().Be(LogLevel.Warning);
        EventLogTypes.Information.ToLogLevel().Should().Be(LogLevel.Information);
        EventLogTypes.Debug.ToLogLevel().Should().Be(LogLevel.Debug);
        EventLogTypes.Trace.ToLogLevel().Should().Be(LogLevel.Trace);
        EventLogTypes.LoginFailure.ToLogLevel().Should().Be(LogLevel.Information);
        EventLogTypes.IpBanSet.ToLogLevel().Should().Be(LogLevel.Information);
        EventLogTypes.UserSuspended.ToLogLevel().Should().Be(LogLevel.Information);
    }

    [Test]
    [Description("The Log extensions use the level of the event log type, not always error or information")]
    public void Log_Uses_Level_Of_Event_Type_Test()
    {
        var logger = new RecordingLogger();
        var exception = new InvalidOperationException("boom");

        logger.Log(1, "Login Failure: bob", "failed", EventLogTypes.LoginFailure);
        logger.Log(1, "Passkey", "not added", EventLogTypes.Warning);
        logger.Log("an error");
        logger.Log("info", EventLogTypes.Information);
        logger.Log(1, this, exception, EventLogTypes.Information);
        logger.Log(1, this, exception);

        logger.Entries.Select(e => e.Level).Should().Equal(
            LogLevel.Information,
            LogLevel.Warning,
            LogLevel.Error,
            LogLevel.Information,
            LogLevel.Information,
            LogLevel.Error);
    }

    [Test]
    [Description("The exception is passed to the loggers")]
    public void Exception_Is_Passed_Test()
    {
        var logger = new RecordingLogger();
        var exception = new InvalidOperationException("boom");

        logger.Error(exception, "error");
        logger.Log("with exception", exception: exception);
        logger.Log(1, this, exception);

        logger.Entries.Should().OnlyContain(e => e.Exception == exception);
    }

    /// <summary>
    /// A logger that keeps the level and exception of each entry.
    /// </summary>
    private sealed class RecordingLogger : ILogger
    {
        public List<(LogLevel Level, Exception Exception)> Entries { get; } = [];

        public IDisposable BeginScope<TState>(TState state)
            where TState : notnull
        {
            return null;
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            return true;
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception exception, Func<TState, Exception, string> formatter)
        {
            this.Entries.Add((logLevel, exception));
        }
    }
}
