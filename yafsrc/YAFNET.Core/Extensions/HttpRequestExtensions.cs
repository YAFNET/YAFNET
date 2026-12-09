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

using System;

namespace YAF.Core.Extensions;

/// <summary>
///     Extensions for the <see cref="HttpRequest"/>.
/// </summary>
public static class HttpRequestExtensions
{
    /// <param name="request">The request.</param>
    extension(HttpRequest request)
    {
        /// <summary>
        /// Gets a query string value, or the route value of the name when the query string has no such value,
        /// converted to the type.
        /// </summary>
        /// <typeparam name="T">The type of the value.</typeparam>
        /// <param name="queryName">Name of the query string parameter or route value.</param>
        /// <returns>The value, or the default of the type when it is missing or invalid.</returns>
        public T GetQueryOrRouteValue<T>(string queryName)
        {
            ArgumentNullException.ThrowIfNull(request);

            // Check if query string exist
            object value;

            if (request.Query.ContainsKey(queryName))
            {
                value = request.Query[queryName].FirstOrDefault();
            }
            else if (!request.RouteValues.TryGetValue(queryName, out value))
            {
                // Check if route value exist
                return default;
            }

            try
            {
                return value.ToType<T>();
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
            {
                // invalid values (e.g. ?f=abc) are treated as missing
                return default;
            }
        }

        /// <summary>
        /// Gets the base url of the request (scheme, host and port when it is not the default port).
        /// </summary>
        /// <returns>The base url, e.g. <c>https://example.com/</c>.</returns>
        public string BaseUrl()
        {
            return GetBaseUri(request).AbsoluteUri;
        }

        /// <summary>
        /// Gets the authority of the request (host and port when it is not the default port).
        /// </summary>
        /// <returns>The authority, e.g. <c>example.com:8080</c>.</returns>
        public string BaseAuthority()
        {
            return GetBaseUri(request).Authority;
        }
    }

    /// <summary>
    /// Gets the base URI for the request.
    /// </summary>
    /// <param name="req">The request.</param>
    /// <returns>The base URI (without the default port), or <see langword="null"/> without a request.</returns>
    private static Uri GetBaseUri(HttpRequest req)
    {
        if (req == null)
        {
            return null;
        }

        var uriBuilder = new UriBuilder(req.Scheme, req.Host.Host, req.Host.Port ?? -1);

        if (uriBuilder.Uri.IsDefaultPort)
        {
            uriBuilder.Port = -1;
        }

        return uriBuilder.Uri;
    }
}