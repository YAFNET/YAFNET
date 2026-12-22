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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Core.Extensions;

using System;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

using YAF.Core.Logger;

/// <summary>
/// Sends the traces, the metrics and the log entries of the forum to an OpenTelemetry collector (OTLP), e.g. Grafana,
/// Jaeger, Seq, Honeycomb, Azure Monitor or the .NET Aspire dashboard. Off unless an endpoint is configured.
/// </summary>
/// <remarks>
/// The configuration (appsettings.json, or environment variables such as <c>OpenTelemetry__Endpoint</c>):
/// <code>
/// "OpenTelemetry": {
///   "Endpoint": "http://localhost:4317",
///   "Protocol": "Grpc",                  // or "HttpProtobuf" (e.g. port 4318)
///   "ServiceName": "YetAnotherForum.NET"
/// }
/// </code>
/// The standard variables of OpenTelemetry work too: <c>OTEL_EXPORTER_OTLP_ENDPOINT</c> (switches it on),
/// <c>OTEL_EXPORTER_OTLP_PROTOCOL</c>, <c>OTEL_EXPORTER_OTLP_HEADERS</c> (e.g. an API key), <c>OTEL_SERVICE_NAME</c>
/// and <c>OTEL_RESOURCE_ATTRIBUTES</c>.
/// </remarks>
public static class OpenTelemetryExtensions
{
    /// <summary>
    /// The name of the configuration section.
    /// </summary>
    public const string SectionName = "OpenTelemetry";

    /// <summary>
    /// The default name of the service.
    /// </summary>
    public const string DefaultServiceName = "YetAnotherForum.NET";

    /// <param name="services">The services.</param>
    extension(IServiceCollection services)
    {
        /// <summary>
        /// Adds OpenTelemetry if an endpoint is configured (<c>OpenTelemetry:Endpoint</c> or
        /// <c>OTEL_EXPORTER_OTLP_ENDPOINT</c>): the traces of the requests, of the http client and of the background
        /// tasks, the metrics of ASP.NET Core, the http client, the runtime and the forum (<see cref="ForumTelemetry"/>)
        /// and the log entries, all sent with OTLP.
        /// </summary>
        /// <param name="configuration">The configuration.</param>
        /// <returns><see langword="true"/> if OpenTelemetry was added.</returns>
        public bool AddYafOpenTelemetry(IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            var section = configuration.GetSection(SectionName);
            var endpoint = section["Endpoint"];

            if (string.IsNullOrWhiteSpace(endpoint) && string.IsNullOrWhiteSpace(configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            {
                return false;
            }

            var serviceName = section["ServiceName"] is { Length: > 0 } name
                                  ? name
                                  : configuration["OTEL_SERVICE_NAME"] ?? DefaultServiceName;

            var builder = services.AddOpenTelemetry()
                .ConfigureResource(
                    resource => resource.AddService(
                        serviceName,
                        serviceVersion: typeof(ForumTelemetry).Assembly.GetName().Version?.ToString()))
                .WithTracing(
                    tracing => tracing.AddSource(ForumTelemetry.Name)
                        .AddAspNetCoreInstrumentation(options => options.RecordException = true)
                        .AddHttpClientInstrumentation())
                .WithMetrics(
                    metrics => metrics.AddMeter(ForumTelemetry.Name)
                        .AddAspNetCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddRuntimeInstrumentation())
                .WithLogging(logging => { }, options => options.IncludeScopes = true);

            if (string.IsNullOrWhiteSpace(endpoint))
            {
                // the OTEL_EXPORTER_OTLP_* variables
                builder.UseOtlpExporter();
            }
            else
            {
                var protocol = Enum.TryParse<OtlpExportProtocol>(section["Protocol"], true, out var value)
                                   ? value
                                   : OtlpExportProtocol.Grpc;

                builder.UseOtlpExporter(protocol, new Uri(endpoint));
            }

            return true;
        }
    }
}
