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

using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

/// <summary>
/// Extension methods to read values of a <see cref="NameValueCollection"/>.
/// </summary>
public static class NameValueCollectionExtensions
{
    /// <param name="collection">
    /// The collection.
    /// </param>
    extension(NameValueCollection collection)
    {
        /// <summary>
        /// Gets the first value of <paramref name="paramName"/> in the collection (comma separated values are split) or default (Null).
        /// </summary>
        /// <param name="paramName">
        /// The parameter Name.
        /// </param>
        /// <returns>
        /// The first value, or <see langword="null"/> if the collection has no value for <paramref name="paramName"/>.
        /// </returns>
        public string GetFirstOrDefault(string paramName)
        {
            return collection.GetValueList(paramName).FirstOrDefault();
        }

        /// <summary>
        /// Gets the value of <paramref name="paramName"/> as an <see cref="IEnumerable"/>, split at the commas.
        /// </summary>
        /// <param name="paramName">
        /// The parameter Name.
        /// </param>
        /// <returns>
        /// The values; an empty sequence if the collection has no value for <paramref name="paramName"/> (never <see langword="null"/>).
        /// </returns>
        public IEnumerable<string> GetValueList(string paramName)
        {
            return collection[paramName] is null
                ? []
                : collection[paramName].Split(',').AsEnumerable();
        }

        /// <summary>
        /// Checks whether the collection has a value for <paramref name="paramName"/>.
        /// </summary>
        /// <param name="paramName">
        /// The parameter name.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if the collection has a (non-null) value for the name.
        /// </returns>
        public bool Exists(string paramName)
        {
            return collection[paramName] is not null;
        }
    }
}