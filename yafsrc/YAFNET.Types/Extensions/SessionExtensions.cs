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

namespace YAF.Types.Extensions;

using System.Text.Json;

using Microsoft.AspNetCore.Http;

/// <summary>
/// Extension methods to store objects as JSON in the session.
/// </summary>
public static class SessionExtensions
{
    /// <summary>
    /// The options for the session values (public fields are stored too, as before with Newtonsoft.Json).
    /// </summary>
    private static readonly JsonSerializerOptions JsonOptions = new() { IncludeFields = true };

    /// <param name="session">
    /// The session.
    /// </param>
    extension(ISession session)
    {
        /// <summary>
        /// Gets a value that was stored as JSON with <c>SetData</c>.
        /// </summary>
        /// <param name="key">
        /// The key.
        /// </param>
        /// <typeparam name="T">
        /// The type of the value.
        /// </typeparam>
        /// <returns>
        /// The value, or the default of <typeparamref name="T"/> if the session has no value for the key.
        /// </returns>
        public T GetData<T>(string key)
        {
            var value = session.GetString(key);

            return value.IsNotSet() ? default : JsonSerializer.Deserialize<T>(value, JsonOptions);
        }

        /// <summary>
        /// Stores the value as JSON in the session (public fields included).
        /// </summary>
        /// <param name="key">
        /// The key.
        /// </param>
        /// <param name="value">
        /// The value.
        /// </param>
        /// <typeparam name="T">
        /// The type of the value.
        /// </typeparam>
        public void SetData<T>(string key, T value)
        {
            session.SetString(key, JsonSerializer.Serialize(value, JsonOptions));
        }
    }
}