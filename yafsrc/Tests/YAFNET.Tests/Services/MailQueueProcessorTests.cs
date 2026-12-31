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

using System.Threading;
using System.Threading.Tasks;

using Autofac;

using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using MimeKit;

using YAF.Orm;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Exceptions;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// <see cref="MailQueueProcessor"/>: sends the mails of the mail queue, tries them again later after a temporary
/// error, pauses when the mail server throttles, keeps the limit per hour and gives up after some days.
/// </summary>
[TestFixture]
[NonParallelizable]
public class MailQueueProcessorTests
{
    private TestBoardContext board;

    private ManualTimeProvider clock;

    private ScriptedSender sender;

    private MailConfiguration config;

    private MailQueueProcessor processor;

    [SetUp]
    public void SetUp()
    {
        this.clock = new ManualTimeProvider();
        this.sender = new ScriptedSender(this.clock);
        this.config = new MailConfiguration();
        this.processor = this.NewProcessor(this.sender);

        this.board = new TestBoardContext(
            b => b.RegisterInstance(this.processor).As<IMailQueueProcessor>(),
            useDatabase: true);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The due mails are sent: they are kept as sent without their content")]
    public async Task Sends_The_Due_Mails_Test()
    {
        this.Queue("first@example.com");
        this.Queue("second@example.com");

        (await this.processor.ProcessAsync()).Should().Be(2);

        this.sender.Attempts.Should().Equal("first@example.com", "second@example.com");
        this.Mails().Should().OnlyContain(
            m => m.Status == (int)MailQueueStatus.Sent && m.Message == null && m.Tries == 1
                 && m.SentOn == this.clock.UtcNow.UtcDateTime && m.LockedUntil == null);

        (await this.processor.ProcessAsync()).Should().Be(0, "a sent mail is not sent again");
    }

    [Test]
    [Description("A mail that is not due yet is not sent")]
    public async Task Mail_Not_Due_Is_Not_Sent_Test()
    {
        this.Queue("later@example.com", nextAttempt: this.clock.UtcNow.AddMinutes(5));

        (await this.processor.ProcessAsync()).Should().Be(0);
        this.sender.Attempts.Should().BeEmpty();
    }

    [Test]
    [Description("A mail refused for good (5xx) fails and is not sent again, the other mails are sent")]
    public async Task Refused_Mail_Fails_Test()
    {
        this.sender.Results["refused@example.com"] = new MailSendResult(MailSendOutcome.Permanent, new Exception("550 unknown user"));

        this.Queue("refused@example.com");
        this.Queue("other@example.com");

        await this.processor.ProcessAsync();

        var refused = this.Mail("refused@example.com");
        refused.Status.Should().Be((int)MailQueueStatus.Failed);
        refused.LastError.Should().Be("550 unknown user");
        refused.Message.Should().NotBeNull("an admin can send it again");
        this.Mail("other@example.com").Status.Should().Be((int)MailQueueStatus.Sent);

        this.clock.Advance(TimeSpan.FromDays(1));
        await this.processor.ProcessAsync();

        this.sender.Attempts.Count(a => a == "refused@example.com").Should().Be(1);
    }

    [Test]
    [Description("A mail that could not be sent now (mail server not reachable) is sent again later: after 1, then 5 minutes, ...")]
    public async Task Temporary_Error_Is_Tried_Again_Later_Test()
    {
        this.sender.Results["first@example.com"] = new MailSendResult(MailSendOutcome.Temporary, new Exception("connection refused"));

        this.Queue("first@example.com");

        await this.processor.ProcessAsync();

        var mail = this.Mail("first@example.com");
        mail.Status.Should().Be((int)MailQueueStatus.Pending);
        mail.Tries.Should().Be(1);
        mail.NextAttempt.Should().Be(this.clock.UtcNow.AddMinutes(1).UtcDateTime);
        mail.LastError.Should().Be("connection refused");
        mail.LockedUntil.Should().BeNull();

        // not before the next attempt
        await this.processor.ProcessAsync();
        this.sender.Attempts.Should().HaveCount(1);

        this.clock.Advance(TimeSpan.FromMinutes(1));
        await this.processor.ProcessAsync();

        this.Mail("first@example.com").NextAttempt.Should().Be(this.clock.UtcNow.AddMinutes(5).UtcDateTime);

        // the mail server is back
        this.sender.Results.Clear();
        this.clock.Advance(TimeSpan.FromMinutes(5));

        (await this.processor.ProcessAsync()).Should().Be(1);
        this.Mail("first@example.com").Status.Should().Be((int)MailQueueStatus.Sent);
        this.Mail("first@example.com").Tries.Should().Be(3);
    }

    [TestCase(1, 1)]
    [TestCase(2, 5)]
    [TestCase(3, 15)]
    [TestCase(4, 30)]
    [TestCase(5, 60)]
    [TestCase(6, 120)]
    [TestCase(7, 240)]
    [TestCase(30, 240)]
    [Description("The time until the next attempt grows with the attempts, at most 4 hours")]
    public void Retry_Delay_Test(int tries, int minutes)
    {
        MailQueueProcessor.RetryDelay(tries).Should().Be(TimeSpan.FromMinutes(minutes));
    }

    [Test]
    [Description("A mail that could not be sent for 3 days fails")]
    public async Task Gives_Up_After_Three_Days_Test()
    {
        this.sender.Results["old@example.com"] = new MailSendResult(MailSendOutcome.Temporary, new Exception("timeout"));

        this.Queue("old@example.com", created: this.clock.UtcNow.AddDays(-3).AddMinutes(-1));
        this.Queue("new@example.com", created: this.clock.UtcNow.AddDays(-2));
        this.sender.Results["new@example.com"] = this.sender.Results["old@example.com"];

        await this.processor.ProcessAsync();

        this.Mail("old@example.com").Status.Should().Be((int)MailQueueStatus.Failed);
        this.Mail("new@example.com").Status.Should().Be((int)MailQueueStatus.Pending);
    }

    [Test]
    [Description("The mail server throttles the sending: the attempt does not count, all waiting mails wait for the end of the pause (also the ones of the next batch and the ones not tried)")]
    public async Task Throttled_Pauses_The_Queue_Test()
    {
        this.sender.ThrottleAfter = 1;

        this.Queue("first@example.com");
        this.Queue("second@example.com");
        this.Queue("third@example.com");
        this.Queue("later@example.com", nextAttempt: this.clock.UtcNow.AddMinutes(10));

        (await this.processor.ProcessAsync()).Should().Be(1);

        var until = this.clock.UtcNow.AddHours(1).UtcDateTime;

        this.Mail("first@example.com").Status.Should().Be((int)MailQueueStatus.Sent);

        foreach (var to in new[] { "second@example.com", "third@example.com", "later@example.com" })
        {
            var mail = this.Mail(to);
            mail.Status.Should().Be((int)MailQueueStatus.Pending, to);
            mail.Tries.Should().Be(0, to);
            mail.NextAttempt.Should().Be(until, to);
            mail.LockedUntil.Should().BeNull(to);
        }

        // a restart: the pause of the sender is gone, the queue keeps it
        var restarted = this.NewProcessor(new ScriptedSender(this.clock));

        this.clock.Advance(TimeSpan.FromMinutes(30));
        (await restarted.ProcessAsync()).Should().Be(0);

        this.clock.Advance(TimeSpan.FromMinutes(31));
        (await restarted.ProcessAsync()).Should().Be(3);
    }

    [Test]
    [Description("The limit per hour of the configuration: the other mails are sent in the next hour")]
    public async Task Max_Mails_Per_Hour_Test()
    {
        this.config.MaxMailsPerHour = 2;

        for (var i = 1; i <= 5; i++)
        {
            this.Queue($"user{i}@example.com");
        }

        (await this.processor.ProcessAsync()).Should().Be(2);

        this.clock.Advance(TimeSpan.FromMinutes(30));
        (await this.processor.ProcessAsync()).Should().Be(0);

        this.clock.Advance(TimeSpan.FromMinutes(31));
        (await this.processor.ProcessAsync()).Should().Be(2);

        this.sender.Attempts.Should().Equal("user1@example.com", "user2@example.com", "user3@example.com", "user4@example.com");
    }

    [Test]
    [Description("More mails than one batch are all sent in one run")]
    public async Task Sends_All_Batches_Test()
    {
        for (var i = 0; i < MailQueueProcessor.BatchSize + 5; i++)
        {
            this.Queue($"user{i}@example.com");
        }

        (await this.processor.ProcessAsync()).Should().Be(MailQueueProcessor.BatchSize + 5);
        this.sender.Batches.Should().Equal(MailQueueProcessor.BatchSize, 5);
    }

    [Test]
    [Description("A mail another sender works on is left out; when that sender stopped (e.g. a restart) the mail is sent after its lock")]
    public async Task Locked_Mail_Is_Left_Out_Until_The_Lock_Ends_Test()
    {
        this.Queue("locked@example.com", lockedUntil: this.clock.UtcNow.AddMinutes(10));

        (await this.processor.ProcessAsync()).Should().Be(0);

        this.clock.Advance(TimeSpan.FromMinutes(11));

        (await this.processor.ProcessAsync()).Should().Be(1);
    }

    [Test]
    [Description("The mails the sender did not try (after a lost connection) are released and sent in the next run")]
    public async Task Mails_Not_Tried_Are_Released_Test()
    {
        this.sender.StopAfter = 1;

        this.Queue("first@example.com");
        this.Queue("second@example.com");

        (await this.processor.ProcessAsync()).Should().Be(1);

        var second = this.Mail("second@example.com");
        second.LockedUntil.Should().BeNull();
        second.Tries.Should().Be(0);

        this.sender.StopAfter = int.MaxValue;

        (await this.processor.ProcessAsync()).Should().Be(1);
    }

    [Test]
    [Description("A saved mail that can not be read fails (it would fail every time)")]
    public async Task Broken_Mail_Fails_Test()
    {
        var id = this.Queue("broken@example.com");

        using (var connection = this.board.Database.Open())
        {
            await connection.UpdateOnlyAsync(() => new MailQueue { Message = string.Empty }, m => m.ID == id);
        }

        this.Queue("other@example.com");

        (await this.processor.ProcessAsync()).Should().Be(1);
        this.Mail("broken@example.com").Status.Should().Be((int)MailQueueStatus.Failed);
    }

    [Test]
    [Description("Send now (mail queue page): a failed mail and a waiting mail get new attempts and are sent at once, a sent mail is not sent again")]
    public async Task Retry_Now_Test()
    {
        this.sender.Results["failed@example.com"] = new MailSendResult(MailSendOutcome.Permanent, new Exception("550"));

        this.Queue("failed@example.com");
        this.Queue("waiting@example.com", nextAttempt: this.clock.UtcNow.AddHours(2));
        this.Queue("sent@example.com");

        await this.processor.ProcessAsync();

        this.sender.Results.Clear();

        var ids = this.Mails().Select(m => m.ID).ToList();
        var repository = this.board.Current.GetRepository<MailQueue>();

        (await repository.RetryNowAsync(ids, this.clock.UtcNow.UtcDateTime)).Should().Be(2);

        this.Mail("failed@example.com").Status.Should().Be((int)MailQueueStatus.Pending);
        this.Mail("failed@example.com").Tries.Should().Be(0);

        (await this.processor.ProcessAsync()).Should().Be(2);
        this.sender.Attempts.Count(a => a == "sent@example.com").Should().Be(1);

        (await repository.RetryNowAsync(null, this.clock.UtcNow.UtcDateTime)).Should().Be(0, "all mails are sent");
    }

    [Test]
    [Description("Send now: the mails are due in the same second (the sender uses whole seconds, with a fraction they waited for the next run of the task on SQL Server and PostgreSQL)")]
    public async Task Retry_Now_Is_Due_In_The_Same_Second_Test()
    {
        this.Queue("waiting@example.com", nextAttempt: this.clock.UtcNow.AddHours(2));

        var second = new DateTime(2026, 12, 24, 12, 0, 5, DateTimeKind.Utc);

        (await this.board.Current.GetRepository<MailQueue>().RetryNowAsync(null, second.AddMilliseconds(700))).Should().Be(1);

        this.Mail("waiting@example.com").NextAttempt.Should().Be(second);
    }

    [Test]
    [Description("The sent mails are deleted after two days, the failed mails after 30 days, the waiting mails stay")]
    public async Task Clean_Up_Test()
    {
        this.Queue("sent-old@example.com");
        this.Queue("sent-new@example.com");
        this.Queue("failed-old@example.com", created: this.clock.UtcNow.AddDays(-31));
        this.Queue("failed-new@example.com", created: this.clock.UtcNow.AddDays(-29));
        this.Queue("waiting@example.com", created: this.clock.UtcNow.AddDays(-40), nextAttempt: this.clock.UtcNow.AddDays(1));

        using (var connection = this.board.Database.Open())
        {
            var now = this.clock.UtcNow.UtcDateTime;

            await connection.UpdateOnlyAsync(
                () => new MailQueue { Status = (int)MailQueueStatus.Sent, SentOn = now.AddDays(-3) },
                m => m.ToEmail == "sent-old@example.com");
            await connection.UpdateOnlyAsync(
                () => new MailQueue { Status = (int)MailQueueStatus.Sent, SentOn = now.AddDays(-1) },
                m => m.ToEmail == "sent-new@example.com");
            await connection.UpdateOnlyAsync(
                () => new MailQueue { Status = (int)MailQueueStatus.Failed },
                m => m.ToEmail.StartsWith("failed"));
        }

        await this.processor.CleanUpAsync();

        this.Mails().Select(m => m.ToEmail).Should().BeEquivalentTo(
            "sent-new@example.com",
            "failed-new@example.com",
            "waiting@example.com");
    }

    [Test]
    [Description("A call while the queue is sent lets the running sender look again: a mail queued meanwhile is not left for the next minute")]
    public async Task Wake_While_Running_Sends_Again_Test()
    {
        this.Queue("first@example.com");

        var inside = false;

        this.sender.OnSend = async () =>
        {
            if (inside)
            {
                return;
            }

            inside = true;

            // a new mail and a second call while the first run sends
            this.Queue("second@example.com");
            (await this.processor.ProcessAsync()).Should().Be(0, "the running sender sends it");
        };

        (await this.processor.ProcessAsync()).Should().Be(2);
    }

    [Test]
    [Description("End to end: the mail server is down, the queued mails survive a restart of the application and are sent when the server is back")]
    public async Task Mails_Survive_A_Restart_Test()
    {
        var downConfig = Options.Create(new MailConfiguration { Host = "127.0.0.1", Port = FakeSmtpServer.UnusedPort });
        var downSender = new SmtpMailSender(downConfig) { TimeProvider = this.clock };
        var downProcessor = new MailQueueProcessor(downSender, downConfig, NullLogger<MailQueueProcessor>.Instance, this.Repository) { TimeProvider = this.clock };

        // queued while the mail server is down
        this.Queue("first@example.com");
        this.Queue("second@example.com");

        await downProcessor.ProcessAsync();

        this.Mails().Should().HaveCount(2).And.OnlyContain(m => m.Status == (int)MailQueueStatus.Pending && m.Tries == 1);

        // the application restarts with the mail server back
        using var server = new FakeSmtpServer();

        var upConfig = Options.Create(new MailConfiguration { Host = "127.0.0.1", Port = server.Port });
        var restarted = new MailQueueProcessor(new SmtpMailSender(upConfig), upConfig, NullLogger<MailQueueProcessor>.Instance, this.Repository) { TimeProvider = this.clock };

        this.clock.Advance(TimeSpan.FromMinutes(1));

        (await restarted.ProcessAsync()).Should().Be(2);
        server.Delivered.Should().Equal("first@example.com", "second@example.com");
    }

    private MailQueueProcessor NewProcessor(IMailSender mailSender)
    {
        return new MailQueueProcessor(mailSender, Options.Create(this.config), NullLogger<MailQueueProcessor>.Instance, this.Repository) { TimeProvider = this.clock };
    }

    private YAF.Types.Interfaces.Data.IRepository<MailQueue> Repository()
    {
        return this.board.Current.GetRepository<MailQueue>();
    }

    [Test]
    public void A_Mail_Without_An_Id_Gets_One()
    {
        var message = Message("someone@example.com");

        message.Headers.Remove(MimeKit.HeaderId.MessageId);

        MailQueueMessage.ToQueue(message, this.clock.UtcNow.UtcDateTime, this.clock.UtcNow.UtcDateTime);

        message.MessageId.Should().NotBeNullOrEmpty("a mail that is sent again has the same id");
    }

    private int Queue(
        string to,
        DateTimeOffset? created = null,
        DateTimeOffset? nextAttempt = null,
        DateTimeOffset? lockedUntil = null)
    {
        var mail = MailQueueMessage.ToQueue(
            Message(to),
            (created ?? this.clock.UtcNow).UtcDateTime,
            (nextAttempt ?? created ?? this.clock.UtcNow).UtcDateTime);

        mail.LockedUntil = lockedUntil?.UtcDateTime;

        using var connection = this.board.Database.Open();

        return (int)connection.Insert(mail, selectIdentity: true);
    }

    private List<MailQueue> Mails()
    {
        using var connection = this.board.Database.Open();

        return [.. connection.Select<MailQueue>().OrderBy(m => m.ID)];
    }

    private MailQueue Mail(string to) => this.Mails().Single(m => m.ToEmail == to);

    private static MimeMessage Message(string to)
    {
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse("forum@example.com"));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = "Notification";
        message.Body = new TextPart("plain") { Text = "text" };

        return message;
    }

    /// <summary>
    /// A sender with a result for every recipient (sent by default).
    /// </summary>
    private sealed class ScriptedSender(ManualTimeProvider clock) : IMailSender
    {
        private DateTimeOffset pausedUntil = DateTimeOffset.MinValue;

        public Dictionary<string, MailSendResult> Results { get; } = [];

        public List<string> Attempts { get; } = [];

        public List<int> Batches { get; } = [];

        /// <summary>
        /// Gets or sets after how many sent mails (of all batches) the sender throttles.
        /// </summary>
        public int ThrottleAfter { get; set; } = int.MaxValue;

        /// <summary>
        /// Gets or sets after how many mails of a batch the connection is lost (the others are not tried).
        /// </summary>
        public int StopAfter { get; set; } = int.MaxValue;

        public Func<Task> OnSend { get; set; }

        public DateTimeOffset? PausedUntil => clock.UtcNow < this.pausedUntil ? this.pausedUntil : null;

        public async Task SendAsync(
            IReadOnlyList<MimeMessage> messages,
            Func<int, MailSendResult, Task> onResult,
            CancellationToken cancellationToken = default)
        {
            this.Batches.Add(messages.Count);

            if (this.OnSend != null)
            {
                await this.OnSend();
            }

            for (var i = 0; i < messages.Count && i < this.StopAfter; i++)
            {
                var to = messages[i].To.Mailboxes.Single().Address;

                if (this.Attempts.Count >= this.ThrottleAfter)
                {
                    this.pausedUntil = clock.UtcNow.AddHours(1);
                    await onResult(i, new MailSendResult(MailSendOutcome.Throttled, new MailThrottledException(this.pausedUntil)));
                    return;
                }

                this.Attempts.Add(to);

                await onResult(i, this.Results.GetValueOrDefault(to, new MailSendResult(MailSendOutcome.Sent)));
            }
        }
    }
}
