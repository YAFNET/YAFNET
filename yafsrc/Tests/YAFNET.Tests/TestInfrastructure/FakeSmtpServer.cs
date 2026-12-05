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

namespace YAF.Tests.TestInfrastructure;

using System.Collections.Concurrent;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// A small smtp server: it refuses some recipients for good (550) or for now (450), and refuses the sender after
/// a number of mails (the throttling of a hoster). It accepts any number of connections.
/// </summary>
public sealed class FakeSmtpServer : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);

    private readonly HashSet<string> refused;

    private readonly HashSet<string> busy;

    private readonly int throttleAfter;

    private readonly string throttleResponse;

    private readonly ConcurrentQueue<string> delivered = new();

    private int connections;

    public FakeSmtpServer(
        IEnumerable<string> refused = null,
        IEnumerable<string> busy = null,
        int throttleAfter = int.MaxValue,
        string throttleResponse = "421 You have exceeded your session messaging limits, closing session")
    {
        this.refused = new HashSet<string>(refused ?? [], StringComparer.OrdinalIgnoreCase);
        this.busy = new HashSet<string>(busy ?? [], StringComparer.OrdinalIgnoreCase);
        this.throttleAfter = throttleAfter;
        this.throttleResponse = throttleResponse;
        this.listener.Start();
        _ = Task.Run(this.AcceptAsync);
    }

    /// <summary>
    /// Gets a port nothing listens on (a mail server that is not reachable).
    /// </summary>
    public static int UnusedPort
    {
        get
        {
            var probe = new TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            var port = ((IPEndPoint)probe.LocalEndpoint).Port;
            probe.Stop();

            return port;
        }
    }

    public int Port => ((IPEndPoint)this.listener.LocalEndpoint).Port;

    /// <summary>
    /// Gets the recipients of the delivered mails, in their order.
    /// </summary>
    public IReadOnlyList<string> Delivered => [.. this.delivered];

    /// <summary>
    /// Gets the number of connections.
    /// </summary>
    public int Connections => Volatile.Read(ref this.connections);

    public void Dispose()
    {
        this.listener.Stop();
    }

    private async Task AcceptAsync()
    {
        while (true)
        {
            TcpClient client;

            try
            {
                client = await this.listener.AcceptTcpClientAsync();
            }
            catch (Exception)
            {
                // stopped
                return;
            }

            Interlocked.Increment(ref this.connections);

            _ = Task.Run(() => this.ServeAsync(client));
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        using var _ = client;
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII);
        await using var writer = new StreamWriter(stream, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };

        await writer.WriteLineAsync("220 localhost");

        string recipient = null;

        try
        {
            while (await reader.ReadLineAsync() is { } line)
            {
                var command = line.ToUpperInvariant();

                if (command.StartsWith("EHLO") || command.StartsWith("HELO"))
                {
                    await writer.WriteLineAsync("250 localhost");
                }
                else if (command.StartsWith("MAIL") && this.delivered.Count >= this.throttleAfter)
                {
                    await writer.WriteLineAsync(this.throttleResponse);

                    if (this.throttleResponse.StartsWith("421"))
                    {
                        break;
                    }
                }
                else if (command.StartsWith("RCPT TO:"))
                {
                    var address = line[8..].Trim('<', '>', ' ');

                    if (this.refused.Contains(address))
                    {
                        await writer.WriteLineAsync("550 unknown user");
                    }
                    else if (this.busy.Contains(address))
                    {
                        await writer.WriteLineAsync("450 mailbox busy, try again later");
                    }
                    else
                    {
                        recipient = address;
                        await writer.WriteLineAsync("250 ok");
                    }
                }
                else if (command == "DATA")
                {
                    await writer.WriteLineAsync("354 go ahead");

                    while (await reader.ReadLineAsync() is { } data && data != ".")
                    {
                        // the content of the mail is not needed
                    }

                    this.delivered.Enqueue(recipient);
                    await writer.WriteLineAsync("250 ok");
                }
                else if (command == "QUIT")
                {
                    await writer.WriteLineAsync("221 bye");
                    break;
                }
                else
                {
                    // MAIL FROM, RSET, NOOP
                    recipient = command.StartsWith("MAIL") || command == "RSET" ? null : recipient;
                    await writer.WriteLineAsync("250 ok");
                }
            }
        }
        catch (IOException)
        {
            // the client closed the connection
        }
    }
}

/// <summary>
/// A clock the test moves forward.
/// </summary>
public sealed class ManualTimeProvider : TimeProvider
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 11, 20, 10, 0, 0, TimeSpan.Zero);

    public override DateTimeOffset GetUtcNow() => this.UtcNow;

    public void Advance(TimeSpan time) => this.UtcNow = this.UtcNow.Add(time);
}
