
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

using System;
using System.Collections.Generic;
using System.Reflection;

using YAF.Types.Attributes;

/// <summary>
///     Lists the values of enumerations.
/// </summary>
public static class EnumHelper
{
    /// <summary>
    /// Converts an enumeration to a dictionary of its values and names.
    /// </summary>
    /// <typeparam name="T">
    /// The enumeration type (based on <see cref="int"/>).
    /// </typeparam>
    /// <returns>
    /// The values with their names, or the text of their <see cref="StringValueAttribute"/> if they have one.
    /// </returns>
    /// <exception cref="ArgumentException"><typeparamref name="T"/> is not an enumeration.</exception>
    public static IDictionary<int, string> EnumToDictionary<T>()
    {
        return InternalToDictionary<T, int>();
    }

    /// <summary>
    /// Converts an enumeration to a list of its values.
    /// </summary>
    /// <typeparam name="T">
    /// The enumeration type (based on <see cref="int"/>).
    /// </typeparam>
    /// <returns>
    /// The values of the enumeration.
    /// </returns>
    /// <exception cref="ArgumentException"><typeparamref name="T"/> is not an enumeration.</exception>
    public static List<T> EnumToList<T>()
    {
        var enumType = typeof(T);

        // Can't use type constraints on value types, so have to do check like this
        if (enumType.BaseType != typeof(Enum))
        {
            throw new ArgumentException("EnumToList does not support non-enum types");
        }

        var enumValArray = Enum.GetValues(enumType);

        return [.. enumValArray.Cast<int>().Select(val => (T)Enum.Parse(enumType, val.ToString(CultureInfo.InvariantCulture)))];
    }

    /// <summary>
    /// Converts an enumeration to a dictionary of its values and names.
    /// </summary>
    /// <typeparam name="TEnum">
    /// The enumeration type.
    /// </typeparam>
    /// <typeparam name="TValue">
    /// The underlying type of the enumeration.
    /// </typeparam>
    /// <returns>
    /// The values with their names, or the text of their <see cref="StringValueAttribute"/> if they have one.
    /// </returns>
    private static IDictionary<TValue, string> InternalToDictionary<TEnum, TValue>()
    {
        var enumType = typeof(TEnum);

        if (enumType.BaseType != typeof(Enum))
        {
            throw new ArgumentException("Enum To Dictionary conversion does not support non-enum types");
        }

        var list = new Dictionary<TValue, string>();

        enumType.GetFields(BindingFlags.Static | BindingFlags.GetField | BindingFlags.Public).ForEach(field =>
            {
                var value = (TValue)field.GetValue(null);
                var display = Enum.GetName(enumType, value);

                // Return the first if there was a match.
                if (field.GetCustomAttributes(typeof(StringValueAttribute), false) is StringValueAttribute[]
                        {
                            Length: > 0
                        } attribs)
                {
                    display = attribs[0].StringValue;
                }

                // add the value...
                list.Add(value, display);
            });

        return list;
    }
}