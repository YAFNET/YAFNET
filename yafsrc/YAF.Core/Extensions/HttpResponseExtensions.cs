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

namespace YAF.Core.Extensions;

using System.Web;

/// <summary>
/// The extensions of the http response
/// </summary>
public static class HttpResponseExtensions
{
    /// <summary>
    /// Sends the answer with its ETag, only the browser of the user can keep it (no proxy, no cdn, not the server).
    /// </summary>
    /// <param name="response">The response.</param>
    /// <param name="etag">The ETag, in quotation marks.</param>
    public static void SetPrivateETag(this HttpResponse response, string etag)
    {
        // it is sent as "private", with HttpCacheability.Private the ETag is not sent
        response.Cache.SetCacheability(HttpCacheability.ServerAndPrivate);
        response.Cache.SetNoServerCaching();
        response.Cache.SetETag(etag);
    }
}
