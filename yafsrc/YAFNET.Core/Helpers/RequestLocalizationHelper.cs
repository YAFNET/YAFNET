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

namespace YAF.Core.Helpers;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;

/// <summary>
/// The request cultures of the forum.
/// </summary>
public static class RequestLocalizationHelper
{
    /// <summary>
    /// The cultures of the forum languages.
    /// </summary>
    private static readonly string[] Cultures =
    [
        "ar", "zh-CN", "zh-TW", "cs", "da", "nl", "en-US", "et", "fi", "fr", "de-DE", "he", "it", "lt", "no", "fa",
        "pl", "pt", "ro", "ru", "sk", "es", "sv", "tr", "vi"
    ];

    /// <summary>
    /// Sets the cultures of the forum languages and en-US as default culture.
    /// </summary>
    /// <param name="options">The request localization options.</param>
    /// <returns>The options.</returns>
    public static RequestLocalizationOptions SetForumCultures(RequestLocalizationOptions options)
    {
        var supportedCultures = Cultures.Select(culture => new CultureInfo(culture)).ToList();

        options.DefaultRequestCulture = new RequestCulture("en-US");
        options.SupportedCultures = supportedCultures;
        options.SupportedUICultures = supportedCultures;

        return options;
    }
}
