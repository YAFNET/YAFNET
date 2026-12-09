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

using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Extension methods to convert enum values.
/// </summary>
public static class EnumExtensions
{
    /// <summary>
    /// Gets all values of an enum type.
    /// </summary>
    /// <typeparam name="T">
    /// The enum type.
    /// </typeparam>
    /// <returns>
    /// All values of <typeparamref name="T"/>.
    /// </returns>
    public static IEnumerable<T> GetAllItems<T>() where T : struct
    {
        return Enum.GetValues(typeof(T)).Cast<T>();
    }

    /// <summary>
    /// Converts an integer to the enum value with that number.
    /// </summary>
    /// <param name="value">
    /// The value.
    /// </param>
    /// <typeparam name="T">
    /// The enum type; any other type throws an <see cref="ArgumentNullException"/>.
    /// </typeparam>
    /// <returns>
    /// The enum value.
    /// </returns>
    public static T ToEnum<T>(this int value)
    {
        var enumType = typeof(T);
        if (enumType.BaseType != typeof(Enum))
        {
            throw new ArgumentNullException(nameof(value), "ToEnum does not support non-enum types");
        }

        return (T)Enum.Parse(enumType, value.ToString());
    }

    /// <param name="value">
    /// The value.
    /// </param>
    extension(string value)
    {
        /// <summary>
        /// Converts the name (or number) of an enum value to the enum value (case-sensitive).
        /// </summary>
        /// <typeparam name="T">
        /// The enum type; any other type throws an <see cref="ArgumentNullException"/>.
        /// </typeparam>
        /// <returns>
        /// The enum value.
        /// </returns>
        public T ToEnum<T>()
        {
            var enumType = typeof(T);
            if (enumType.BaseType != typeof(Enum))
            {
                throw new ArgumentNullException(nameof(value), "ToEnum does not support non-enum types");
            }

            return (T)Enum.Parse(enumType, value);
        }

        /// <summary>
        /// Converts the name (or number) of an enum value to the enum value.
        /// </summary>
        /// <param name="ignoreCase">
        /// <see langword="true"/> to ignore the case of the name.
        /// </param>
        /// <typeparam name="T">
        /// The enum type; any other type throws an <see cref="ArgumentNullException"/>.
        /// </typeparam>
        /// <returns>
        /// The enum value.
        /// </returns>
        public T ToEnum<T>(bool ignoreCase)
        {
            var enumType = typeof(T);
            if (enumType.BaseType != typeof(Enum))
            {
                throw new ArgumentNullException(nameof(value), "ToEnum does not support non-enum types");
            }

            return (T)Enum.Parse(enumType, value, ignoreCase);
        }
    }

    /// <summary>
    /// Gets the number of the enum value, without a cast.
    /// </summary>
    /// <param name="value">
    /// The value.
    /// </param>
    /// <returns>
    /// The value as integer.
    /// </returns>
    public static int ToInt(this Enum value)
    {
        return value.ToType<int>();
    }
}