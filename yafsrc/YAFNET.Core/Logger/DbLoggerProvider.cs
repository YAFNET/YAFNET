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

namespace YAF.Core.Logger;

using System;
using System.Collections.Generic;

using Autofac;

using Microsoft.Extensions.Logging;

using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Creates the <see cref="DbLogger"/> instances that write into the event log table of the forum; the entries are
/// written in the background by the <see cref="Writer"/>.
/// </summary>
public class DbLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    /// <summary>
    /// The scope provider.
    /// </summary>
    private IExternalScopeProvider scopeProvider;

    /// <summary>
    /// The settings change token, disposed with the provider.
    /// </summary>
    protected IDisposable SettingsChangeToken;

    /// <summary>
    /// Sets the scope provider.
    /// </summary>
    /// <param name="scopeProvider">The provider.</param>
    void ISupportExternalScope.SetScopeProvider(IExternalScopeProvider scopeProvider)
    {
        this.scopeProvider = scopeProvider;
    }

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// </summary>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Writes the queued entries and disposes the settings change token.
    /// </summary>
    /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (this.IsDisposed)
        {
            return;
        }

        this.IsDisposed = true;

        // the queued entries are written before the application stops
        this.Writer.Dispose();

        this.SettingsChangeToken?.Dispose();
        this.SettingsChangeToken = null;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DbLoggerProvider"/> class.
    /// </summary>
    /// <param name="injectServices">
    /// The service that injects the properties of the created loggers.
    /// </param>
    public DbLoggerProvider(IInjectServices injectServices)
        : this(injectServices, null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="DbLoggerProvider"/> class.
    /// </summary>
    /// <param name="injectServices">
    /// The service that injects the properties of the created loggers.
    /// </param>
    /// <param name="writeBatch">
    /// Writes a batch of entries into the database, <see langword="null"/> for the event log table of the forum.
    /// </param>
    public DbLoggerProvider(IInjectServices injectServices, Action<IReadOnlyList<EventLog>> writeBatch)
    {
        this.InjectServices = injectServices;
        this.Writer = new EventLogWriter(writeBatch ?? this.WriteBatch);
    }

    /// <summary>
    /// Gets the writer that writes the entries in the background.
    /// </summary>
    public EventLogWriter Writer { get; }

    /// <summary>
    /// Waits until the queued entries are written (e.g. a test that reads the event log).
    /// </summary>
    /// <returns><see langword="true"/> if all entries are written within 10 seconds.</returns>
    public bool Flush()
    {
        return this.Writer.Flush(TimeSpan.FromSeconds(10));
    }

    /// <summary>
    /// Gets or sets the service that injects the properties of the created loggers.
    /// </summary>
    public IInjectServices InjectServices { get; set; }

    /// <summary>
    /// Creates a new <see cref="T:Microsoft.Extensions.Logging.ILogger" /> instance.
    /// </summary>
    /// <param name="categoryName">The category name for messages produced by the logger.</param>
    /// <returns>The instance of <see cref="T:Microsoft.Extensions.Logging.ILogger" /> that was created.</returns>
    public ILogger CreateLogger(string categoryName)
    {
        var logger = new DbLogger(this, categoryName);
        this.InjectServices.Inject(logger);

        return logger;
    }

    /// <summary>
    /// Gets the scope provider; a new one is created if none was set.
    /// </summary>
    /// <value>The scope provider.</value>
    internal IExternalScopeProvider ScopeProvider => this.scopeProvider ??= new LoggerExternalScopeProvider();

    /// <summary>
    /// Gets the repeated errors that were saved last (a repeat is counted instead of saved again).
    /// </summary>
    private EventLogRepeats Repeats { get; } = new();

    /// <summary>
    /// Writes a batch of entries into the event log table, with a repository of the application (not of the request
    /// that wrote the entry: it can have ended); a repeated error is counted (see <see cref="EventLogRepeats"/>).
    /// </summary>
    /// <param name="batch">The entries.</param>
    private void WriteBatch(IReadOnlyList<EventLog> batch)
    {
        this.Repeats.Write(GlobalContainer.AutoFacContainer.Resolve<IRepository<EventLog>>(), batch);
    }

    /// <summary>
    /// Gets or sets a value indicating whether this instance is disposed.
    /// </summary>
    /// <value><c>true</c> if this instance is disposed; otherwise, <c>false</c>.</value>
    public bool IsDisposed { get; protected set; }
}