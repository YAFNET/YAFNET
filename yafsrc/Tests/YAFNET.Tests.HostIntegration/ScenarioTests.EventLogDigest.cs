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

namespace YAF.Tests.HostIntegration;

using MimeKit;

using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Core.Tasks;
using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The daily mail with the errors and warnings of the event log (Admin > Host Settings > Log): the task queues a mail
/// to the administrators with the most frequent errors and warnings of the last day and a link to the event log.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Event_Log_Digest_Mails_The_Errors_And_Warnings_To_The_Administrators()
    {
        const string Subject = "errors and warnings in the event log";

        var settings = BoardContext.Current.BoardSettings;

        string Time(TimeSpan ago) =>
            (DateTime.UtcNow - ago).ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

        Task RunAsync() => new EventLogDigestTask { ServiceLocator = BoardContext.Current.ServiceLocator }.RunOnceAsync();

        List<MimeMessage> Mails() => [.. this.Mails.Sent.Where(m => m.Subject.Contains(Subject, StringComparison.Ordinal))];

        const string Failure = """{"Message":"The digest failure"}""";

        try
        {
            // an error that occurred 3 times, a warning, an information (not in the mail) and an old error
            this.Scalar(
                $"""
                 insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type, Occurrences)
                     values ('{Time(TimeSpan.FromHours(2))}', 1, 'Digest test', '{Failure}', 0, 3);
                 insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type, Occurrences)
                     values ('{Time(TimeSpan.FromHours(3))}', 1, 'Digest test', 'A digest warning', 1, 1);
                 insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type, Occurrences)
                     values ('{Time(TimeSpan.FromHours(2))}', 1, 'Digest test', 'A digest information', 2, 1);
                 insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type, Occurrences)
                     values ('{Time(TimeSpan.FromDays(3))}', 1, 'Digest test', 'An old digest error', 0, 1);
                 select 1
                 """);

            // off by default
            settings.LastEventLogDigestSend = null;

            await RunAsync();

            Mails().Should().BeEmpty("the mail is off by default");

            settings.EventLogDigest = true;

            await RunAsync();

            Mails().Should().NotBeEmpty($"the administrators get the mail: {this.TaskError()}");

            var adminEmail = this.Value($"select Email from yaf_User where Name = '{HostApplication.AdminName}'")?.ToString();

            var mail = Mails().Should().ContainSingle(m => m.To.Mailboxes.Any(a => a.Address == adminEmail)).Subject;

            mail.Subject.Should().StartWith(BoardContext.Current.BoardSettings.Name).And.Contain(": 4 ");
            mail.TextBody.Should().Contain("3× Error · Digest test: The digest failure")
                .And.Contain("1× Warning · Digest test: A digest warning")
                .And.Contain("/Admin/EventLog");
            mail.TextBody.Should().NotContain("A digest information").And.NotContain("An old digest error");
            mail.TextBody.IndexOf("The digest failure", StringComparison.Ordinal).Should()
                .BeLessThan(mail.TextBody.IndexOf("A digest warning", StringComparison.Ordinal), "the most frequent first");
            mail.HtmlBody.Should().Contain("The digest failure");

            // once a day
            var count = Mails().Count;

            await RunAsync();

            Mails().Should().HaveCount(count, "the next mail is sent a day later");
        }
        finally
        {
            settings.EventLogDigest = false;
            settings.LastEventLogDigestSend = null;

            this.Scalar(
                "delete from yaf_EventLog where Source = 'Digest test'; select 1");
        }
    }

    [Test]
    public async Task Event_Log_Digest_Shows_The_Most_Frequent_Entries_And_The_Number_Of_The_Others()
    {
        var settings = BoardContext.Current.BoardSettings;
        var time = DateTime.UtcNow.AddHours(-1).ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);

        for (var i = 1; i <= EventLogDigestTask.MaxEntries + 3; i++)
        {
            this.Scalar(
                $"insert into yaf_EventLog (EventTime, BoardID, Source, Description, Type, Occurrences) values ('{time}', 1, 'Digest test', 'Digest warning {i:00}.', 1, {1000 + i}); select 1");
        }

        try
        {
            settings.LastEventLogDigestSend = null;
            settings.EventLogDigest = true;

            await new EventLogDigestTask { ServiceLocator = BoardContext.Current.ServiceLocator }.RunOnceAsync();

            var mail = this.Mails.Sent.Last(m => m.Subject.Contains("errors and warnings in the event log", StringComparison.Ordinal));

            mail.TextBody.Should().Contain("Digest warning 13.").And.Contain("Digest warning 04.").And.NotContain("Digest warning 03.");
            mail.TextBody.Should().MatchRegex(@"and \d+ more", "3 of this test, and the entries of other tests");
        }
        finally
        {
            settings.EventLogDigest = false;
            settings.LastEventLogDigestSend = null;

            this.Scalar("delete from yaf_EventLog where Source = 'Digest test'; select 1");
        }
    }

    /// <summary>
    /// The last error of the task in the event log (written in the background), or an empty text.
    /// </summary>
    private string TaskError()
    {
        this.Host.App.Services.FlushEventLog(TimeSpan.FromSeconds(10));

        var error = this.Value("select Description from yaf_EventLog where Source like '%EventLogDigestTask%' order by EventLogID desc")?.ToString() ?? string.Empty;

        return error[..Math.Min(error.Length, 3000)];
    }
}
