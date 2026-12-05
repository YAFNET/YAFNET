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

namespace YAF.Tests.HostIntegration.TestInfrastructure;

using OEmbed.Core;
using OEmbed.Core.Interfaces;

/// <summary>
/// The oEmbed service of the host: the tests have no internet, a test sets the response of the providers.
/// </summary>
public class FakeOEmbed : IOEmbed
{
    /// <summary>
    /// Gets or sets the response for an url (null: no provider knows the url).
    /// </summary>
    public Func<string, Response> Respond { get; set; }

    /// <inheritdoc />
    public bool CanEmbed(string url) => this.Respond?.Invoke(url) is not null;

    /// <inheritdoc />
    public bool CanEmbed(Uri uri) => this.CanEmbed(uri.ToString());

    /// <inheritdoc />
    public Task<Response> EmbedAsync(string url, string hostUrl = null) => Task.FromResult(this.Respond?.Invoke(url));
}
