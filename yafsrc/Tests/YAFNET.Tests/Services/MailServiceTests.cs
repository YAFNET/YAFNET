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

using System.Threading.Tasks;

using Autofac;

using MailKit.Security;

using Microsoft.Extensions.Options;

using MimeKit;

using NSubstitute;

using YAF.Orm;

using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Exceptions;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The smtp sender (<see cref="SmtpMailSender"/>) against a small smtp server, and the mail service: the mails are
/// queued (<see cref="MailService.SendAllAsync"/>), the test mails are sent at once (<see cref="MailService.SendNowAsync"/>).
/// </summary>
[TestFixture]
[NonParallelizable]
public class MailServiceTests
{
    private TestBoardContext board;

    private IMailQueueProcessor processor;

    [SetUp]
    public void SetUp()
    {
        this.processor = Substitute.For<IMailQueueProcessor>();
        this.board = new TestBoardContext(b => b.RegisterInstance(this.processor).As<IMailQueueProcessor>(), useDatabase: true);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [TestCase(null, SecureSocketOptions.Auto)]
    [TestCase("", SecureSocketOptions.Auto)]
    [TestCase("unknown", SecureSocketOptions.Auto)]
    [TestCase("42", SecureSocketOptions.Auto)]
    [TestCase("sslonconnect", SecureSocketOptions.SslOnConnect)]
    [TestCase("StartTls", SecureSocketOptions.StartTls)]
    [TestCase("None", SecureSocketOptions.None)]
    [Description("The encryption of the mail server connection is the configured one, otherwise Auto (SSL on port 465, it only used STARTTLS)")]
    public void Secure_Socket_Options_Test(string security, SecureSocketOptions expected)
    {
        MailService.GetSecureSocketOptions(new MailConfiguration { Host = "mail", Port = 465, Security = security })
            .Should().Be(expected);
    }

    [Test]
    [Description("Every mail gets its result: a refused mail (550) is refused for good, a busy mailbox (450) is tried again later, the other mails are sent in the same connection")]
    public async Task Sender_Reports_Every_Mail_Test()
    {
        using var server = new FakeSmtpServer(refused: ["refused@example.com"], busy: ["busy@example.com"]);

        var results = await SendAsync(
            Sender(server.Port),
            Mail("first@example.com"),
            Mail("refused@example.com"),
            Mail("busy@example.com"),
            Mail("last@example.com"));

        results.Select(r => r.Outcome).Should().Equal(
            MailSendOutcome.Sent,
            MailSendOutcome.Permanent,
            MailSendOutcome.Temporary,
            MailSendOutcome.Sent);

        server.Delivered.Should().Equal("first@example.com", "last@example.com");
        server.Connections.Should().Be(1);
    }

    [Test]
    [Description("A mail server with a login: the right password sends the mails, a wrong one is a temporary error of every mail")]
    public async Task Sender_Logs_In_Test()
    {
        using var server = new FakeSmtpServer(password: "secret");

        (await SendAsync(Sender(server.Port, password: "secret"), Mail("first@example.com")))
            .Select(r => r.Outcome).Should().Equal(MailSendOutcome.Sent);

        (await SendAsync(Sender(server.Port, password: "wrong"), Mail("second@example.com"), Mail("third@example.com")))
            .Should().HaveCount(2).And.OnlyContain(r => r.Outcome == MailSendOutcome.Temporary && r.Error != null);

        server.Delivered.Should().Equal("first@example.com");
    }

    [Test]
    [Description("The connection is lost while a mail is sent: the mail is tried again later, the other mails are not tried")]
    public async Task Sender_Connection_Lost_Test()
    {
        using var server = new FakeSmtpServer(dropAt: 1);

        var results = await SendAsync(
            Sender(server.Port),
            Mail("first@example.com"),
            Mail("second@example.com"),
            Mail("third@example.com"));

        results.Select(r => r.Outcome).Should().Equal(MailSendOutcome.Sent, MailSendOutcome.Temporary);
        server.Delivered.Should().Equal("first@example.com");
    }

    [Test]
    [Description("No mails: no connection; an unknown error is temporary")]
    public async Task Sender_Without_Mails_Test()
    {
        using var server = new FakeSmtpServer();

        (await SendAsync(Sender(server.Port))).Should().BeEmpty();
        server.Connections.Should().Be(0);

        SmtpMailSender.Classify(new NotSupportedException()).Should().Be(MailSendOutcome.Temporary);
    }

    [Test]
    [Description("A mail server that is not reachable: every mail gets the temporary error (they are sent again later)")]
    public async Task Sender_Server_Not_Reachable_Test()
    {
        var results = await SendAsync(
            Sender(FakeSmtpServer.UnusedPort),
            Mail("first@example.com"),
            Mail("second@example.com"));

        results.Should().HaveCount(2).And.OnlyContain(r => r.Outcome == MailSendOutcome.Temporary && r.Error != null);
    }

    [Test]
    [Description("The mail server throttles the sending (hourly limit of the hoster): the other mails are not tried, no new connection for an hour, then the mails are sent again")]
    public async Task Sender_Throttled_Sending_Is_Paused_Test()
    {
        var clock = new ManualTimeProvider();

        using var server = new FakeSmtpServer(throttleAfter: 1);

        var sender = Sender(server.Port, clock);

        var results = await SendAsync(
            sender,
            Mail("first@example.com"),
            Mail("second@example.com"),
            Mail("third@example.com"));

        results.Select(r => r.Outcome).Should().Equal(MailSendOutcome.Sent, MailSendOutcome.Throttled);
        sender.PausedUntil.Should().Be(clock.UtcNow.AddHours(1));

        // paused: no connection, every mail is throttled
        clock.Advance(TimeSpan.FromMinutes(30));

        (await SendAsync(sender, Mail("fourth@example.com"))).Should().ContainSingle()
            .Which.Outcome.Should().Be(MailSendOutcome.Throttled);
        server.Connections.Should().Be(1);

        // the pause is over
        clock.Advance(TimeSpan.FromMinutes(31));
        sender.PausedUntil.Should().BeNull();

        using var nextServer = new FakeSmtpServer();

        var nextSender = Sender(nextServer.Port, clock);

        (await SendAsync(nextSender, Mail("fifth@example.com"))).Should().ContainSingle()
            .Which.Outcome.Should().Be(MailSendOutcome.Sent);
        nextServer.Delivered.Should().Equal("fifth@example.com");
    }

    [Test]
    [Description("A permanent refusal of the sender (e.g. a mail too large) is no throttling: the sending is not paused, the mail is refused for good")]
    public async Task Sender_Refused_Sender_Is_No_Throttling_Test()
    {
        using var server = new FakeSmtpServer(
            throttleAfter: 0,
            throttleResponse: "552 message size exceeds fixed maximum message size limit");

        var sender = Sender(server.Port);

        (await SendAsync(sender, Mail("first@example.com"))).Should().ContainSingle()
            .Which.Outcome.Should().Be(MailSendOutcome.Permanent);
        sender.PausedUntil.Should().BeNull();
    }

    [Test]
    [Description("The test mail is sent at once: when it is refused the error of the mail server is thrown")]
    public async Task SendNow_Refused_Single_Mail_Throws_Test()
    {
        using var server = new FakeSmtpServer(refused: ["refused@example.com"]);

        var service = this.board.Create<MailService>(Sender(server.Port));

        await service.Invoking(s => s.SendNowAsync([Mail("refused@example.com")]))
            .Should().ThrowAsync<MailKit.Net.Smtp.SmtpCommandException>();

        server.Delivered.Should().BeEmpty();
    }

    [Test]
    [Description("The test mail is sent at once: a mail server that is not reachable throws its error, nothing is queued")]
    public async Task SendNow_Server_Not_Reachable_Throws_Test()
    {
        var service = this.board.Create<MailService>(Sender(FakeSmtpServer.UnusedPort));

        await service.Invoking(s => s.SendNowAsync([Mail("first@example.com")])).Should().ThrowAsync<Exception>();

        this.QueuedMails().Should().BeEmpty();
    }

    [Test]
    [Description("The test mail while the mail server throttles the sending: the throttle error is thrown")]
    public async Task SendNow_Throttled_Throws_Test()
    {
        using var server = new FakeSmtpServer(throttleAfter: 0);

        var service = this.board.Create<MailService>(Sender(server.Port));

        await service.Invoking(s => s.SendNowAsync([Mail("first@example.com")]))
            .Should().ThrowAsync<MailThrottledException>();
    }

    [Test]
    [Description("The mails of the forum are saved in the mail queue (complete, without the null entries) and the queue is started")]
    public async Task SendAll_Queues_The_Mails_Test()
    {
        var clock = new ManualTimeProvider();
        var sender = Substitute.For<IMailSender>();

        var service = this.NewService(sender, clock);

        var second = Mail("second@example.com");
        second.Subject = "Grüße – ünïcode";

        await service.SendAllAsync([Mail("first@example.com"), null, second]);

        var queued = this.QueuedMails();

        queued.Select(m => m.ToEmail).Should().Equal("first@example.com", "second@example.com");
        queued.Should().OnlyContain(
            m => m.Status == (int)MailQueueStatus.Pending && m.Tries == 0 && m.LockedUntil == null
                 && m.NextAttempt == clock.UtcNow.UtcDateTime && m.Created == clock.UtcNow.UtcDateTime);
        queued[1].Subject.Should().Be("Grüße – ünïcode");

        var restored = MailQueueMessage.Deserialize(queued[1].Message);

        restored.Subject.Should().Be("Grüße – ünïcode");
        restored.To.Mailboxes.Single().Address.Should().Be("second@example.com");
        restored.TextBody.Trim().Should().Be("text ä");
        restored.MessageId.Should().NotBeNullOrEmpty("a mail sent again is the same mail");

        this.processor.Received(1).Wake();
        await sender.DidNotReceiveWithAnyArgs().SendAsync(default, default);
    }

    [Test]
    [Description("While the mail server throttles the sending the new mails wait for the end of the pause")]
    public async Task SendAll_While_Throttled_Waits_For_The_Pause_Test()
    {
        var clock = new ManualTimeProvider();
        var sender = Substitute.For<IMailSender>();
        sender.PausedUntil.Returns(clock.UtcNow.AddMinutes(40));

        await this.NewService(sender, clock).SendAllAsync([Mail("first@example.com")]);

        this.QueuedMails().Should().ContainSingle().Which.NextAttempt.Should().Be(clock.UtcNow.AddMinutes(40).UtcDateTime);
    }

    private List<MailQueue> QueuedMails()
    {
        using var connection = this.board.Database.Open();

        return [.. connection.Select<MailQueue>().OrderBy(m => m.ID)];
    }

    private MailService NewService(IMailSender sender, TimeProvider clock)
    {
        var service = this.board.Create<MailService>(sender);
        service.TimeProvider = clock;

        return service;
    }

    private static SmtpMailSender Sender(int port, TimeProvider clock = null, string password = null)
    {
        var config = new MailConfiguration
                     {
                         Host = "127.0.0.1", Port = port, UserName = password is null ? null : "forum", Password = password
                     };

        return new SmtpMailSender(Options.Create(config))
               {
                   TimeProvider = clock ?? TimeProvider.System
               };
    }

    private static async Task<List<MailSendResult>> SendAsync(IMailSender sender, params MimeMessage[] messages)
    {
        var results = new SortedDictionary<int, MailSendResult>();

        await sender.SendAsync(
            messages,
            (i, r) =>
            {
                results.Add(i, r);
                return Task.CompletedTask;
            });

        results.Keys.Should().BeEquivalentTo(Enumerable.Range(0, results.Count), "the mails are tried in their order");

        return [.. results.Values];
    }

    private static MimeMessage Mail(string to)
    {
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse("forum@example.com"));
        message.To.Add(MailboxAddress.Parse(to));
        message.Subject = "Digest";
        message.Body = new TextPart("plain") { Text = "text ä" };

        return message;
    }
}
