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

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;

using YAF.Core.Extensions;
using YAF.Core.Logger;

/// <summary>
/// <see cref="OpenTelemetryExtensions.AddYafOpenTelemetry"/>: off without an endpoint, with one the traces, metrics
/// and log entries are sent with OTLP; the metrics of the forum (<see cref="ForumTelemetry"/>).
/// </summary>
[TestFixture]
[NonParallelizable]
public class OpenTelemetryTests
{
    [Test]
    [Description("Without an endpoint OpenTelemetry is not added (no tracer, no exporter)")]
    public void Off_Without_An_Endpoint_Test()
    {
        var services = new ServiceCollection();

        services.AddYafOpenTelemetry(Configuration([])).Should().BeFalse();

        using var provider = services.BuildServiceProvider();

        provider.GetService<TracerProvider>().Should().BeNull();
        provider.GetService<MeterProvider>().Should().BeNull();
    }

    [Test]
    [Description("The standard variable OTEL_EXPORTER_OTLP_ENDPOINT switches it on too")]
    public void On_With_The_Standard_Variable_Test()
    {
        var services = new ServiceCollection();
        services.AddLogging();

        services.AddYafOpenTelemetry(Configuration(new() { ["OTEL_EXPORTER_OTLP_ENDPOINT"] = "http://localhost:1" }))
            .Should().BeTrue();

        using var provider = services.BuildServiceProvider();

        provider.GetService<TracerProvider>().Should().NotBeNull();
    }

    [Test]
    [Description("With an endpoint the traces (of the background tasks), the metrics (of the forum) and the log entries are sent to the collector")]
    public async Task Sends_Traces_Metrics_And_Logs_Test()
    {
        var port = FreePort();
        var received = new ConcurrentDictionary<string, string>();

        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://localhost:{port}/");
        listener.Start();

        var receiving = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;

                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
                {
                    return;
                }

                using var body = new MemoryStream();
                await context.Request.InputStream.CopyToAsync(body);

                // the texts of the protobuf messages are UTF-8
                received.AddOrUpdate(
                    context.Request.Url!.AbsolutePath,
                    _ => Encoding.UTF8.GetString(body.ToArray()),
                    (_, old) => old + Encoding.UTF8.GetString(body.ToArray()));

                context.Response.StatusCode = 200;
                context.Response.ContentType = "application/x-protobuf";
                context.Response.Close();
            }
        });

        var services = new ServiceCollection();
        services.AddLogging();

        services.AddYafOpenTelemetry(
            Configuration(
                new()
                {
                    ["OpenTelemetry:Endpoint"] = $"http://localhost:{port}",
                    ["OpenTelemetry:Protocol"] = "HttpProtobuf",
                    ["OpenTelemetry:ServiceName"] = "Test Forum"
                })).Should().BeTrue();

        // disposing the providers sends what they have
        await using (var provider = services.BuildServiceProvider())
        {
            provider.GetRequiredService<TracerProvider>();
            provider.GetRequiredService<MeterProvider>();

            ForumTelemetry.StartTask("test-otel")?.Stop();
            ForumTelemetry.Mail("sent");

            provider.GetRequiredService<ILogger<OpenTelemetryTests>>().LogWarning("an OpenTelemetry test entry");
        }

        var watch = Stopwatch.StartNew();

        while (received.Count < 3 && watch.Elapsed < TimeSpan.FromSeconds(10))
        {
            await Task.Delay(50);
        }

        listener.Stop();
        await receiving;

        received.Keys.Should().BeEquivalentTo("/v1/traces", "/v1/metrics", "/v1/logs");
        received["/v1/traces"].Should().Contain("Task test-otel").And.Contain("Test Forum").And.Contain(ForumTelemetry.Name);
        received["/v1/metrics"].Should().Contain("yaf.mail.sent");
        received["/v1/logs"].Should().Contain("an OpenTelemetry test entry");
    }

    [Test]
    [Description("The forum counts its event log entries by type, the dropped entries and the mails by outcome")]
    public void Forum_Metrics_Test()
    {
        var measurements = new ConcurrentQueue<(string Name, long Value, string Tag)>();

        using var listener = new MeterListener();

        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == ForumTelemetry.Name)
            {
                meterListener.EnableMeasurementEvents(instrument);
            }
        };

        listener.SetMeasurementEventCallback<long>(
            (instrument, value, tags, _) =>
                measurements.Enqueue((instrument.Name, value, tags.Length > 0 ? tags[0].Value?.ToString() : null)));

        listener.Start();

        ForumTelemetry.EventLogEntry("Error");
        ForumTelemetry.EventLogEntryDropped();
        ForumTelemetry.Mail("refused");

        measurements.Should().BeEquivalentTo(
            [("yaf.eventlog.entries", 1L, "Error"), ("yaf.eventlog.dropped", 1L, (string)null), ("yaf.mail.sent", 1L, "refused")]);
    }

    private static IConfiguration Configuration(Dictionary<string, string> values)
    {
        return new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    }

    private static int FreePort()
    {
        var tcp = new TcpListener(IPAddress.Loopback, 0);
        tcp.Start();

        var port = ((IPEndPoint)tcp.LocalEndpoint).Port;
        tcp.Stop();

        return port;
    }
}
