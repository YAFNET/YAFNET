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

using System.ComponentModel;
using System.Linq;

/// <summary>
///     Extension methods to check and convert objects.
/// </summary>
public static class ObjectExtensions
{
    /// <summary>
    /// Tests if a value (e.g. a database field) is <see langword="null"/>, <see cref="DBNull"/> or a value whose text is empty or white space.
    /// </summary>
    /// <param name="value">
    /// The value.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the value is <see langword="null"/>, <see cref="DBNull"/> or empty.
    /// </returns>
    public static bool IsNullOrEmptyField(this object value)
    {
        return value is null || value == DBNull.Value || value.ToString().IsNotSet();
    }

    /// <summary>
    /// Gets the first attribute of the type <typeparamref name="TAttribute"/> that is declared on the type (inherited attributes are not searched).
    /// </summary>
    /// <typeparam name="TAttribute">The type of the attribute.</typeparam>
    /// <param name="objectType">The object type.</param>
    /// <returns>
    /// The attribute, or <see langword="null"/> if the type has none.
    /// </returns>
    public static TAttribute GetAttribute<TAttribute>(this Type objectType) where TAttribute : Attribute
    {
         return objectType.GetCustomAttributes(typeof(TAttribute), false).OfType<TAttribute>().FirstOrDefault();
    }

    /// <summary>
    /// Checks whether the instance implements (or is of) the type <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">
    /// The interface or type.
    /// </typeparam>
    /// <param name="instance">
    /// The instance.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="instance"/> is a <typeparamref name="T"/>; <see langword="false"/> if not or if it is <see langword="null"/>.
    /// </returns>
    public static bool HasInterface<T>(this object instance)
    {
        return instance is T;
    }

    /// <summary>
    /// Checks if source is in the list provided.
    /// </summary>
    /// <typeparam name="T">
    /// The type of the values.
    /// </typeparam>
    /// <param name="source">
    /// The value to look for.
    /// </param>
    /// <param name="list">
    /// The values to compare with.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if <paramref name="list"/> contains <paramref name="source"/>.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="list"/>
    ///     is
    ///     <c>null</c>
    ///     .
    /// </exception>
    public static bool IsIn<T>(this T source, params T[] list)
    {
        return list.Contains(source);
    }

    /// <param name="instance">
    /// The value to convert.
    /// </param>
    extension(object instance)
    {
        /// <summary>
        /// Converts an object to <typeparamref name="T"/> with <see cref="Convert.ChangeType(object, Type, IFormatProvider)"/>
        /// (a <see cref="Nullable{T}"/> to its underlying type); a class that is not <see cref="IConvertible"/> is cast.
        /// </summary>
        /// <typeparam name="T">
        /// The type to convert to.
        /// </typeparam>
        /// <param name="provider">The culture of the conversion, the current culture when null.</param>
        /// <returns>
        /// The converted value; the default of <typeparamref name="T"/> for <see langword="null"/>, <see cref="DBNull"/> or an empty string.
        /// </returns>
        public T ToType<T>(IFormatProvider provider = null)
        {
            if (instance is null)
            {
                return default;
            }

            if (Equals(instance, default(T)))
            {
                return default;
            }

            if (Equals(instance, DBNull.Value))
            {
                return default;
            }

            var instanceType = instance.GetType();

            if (instanceType == typeof(string))
            {
                if ((instance as string).IsNotSet())
                {
                    return default;
                }
            }
            else if (instanceType.IsClass && instance is not IConvertible)
            {
                // just cast since it's a class....
                return (T)instance;
            }

            var conversionType = typeof(T);

            if (conversionType.IsGenericType && conversionType.GetGenericTypeDefinition() == typeof(Nullable<>))
            {
                conversionType = new NullableConverter(conversionType).UnderlyingType;
            }

            return (T)Convert.ChangeType(instance, conversionType, provider);
        }

        /// <summary>
        /// Converts an object to <typeparamref name="T"/> like <c>ToType</c>, but returns <paramref name="defaultValue"/> if the conversion fails.
        /// </summary>
        /// <param name="defaultValue">
        /// The value to return if the value can't be converted.
        /// </param>
        /// <typeparam name="T">
        /// The type to convert to.
        /// </typeparam>
        /// <returns>
        /// The converted value, or <paramref name="defaultValue"/> if the conversion failed.
        /// </returns>
        public T ToTypeOrDefault<T>(T defaultValue)
        {
            try
            {
                return ToType<T>(instance);
            }
            catch (ArgumentNullException)
            {
                // ignore
            }
            catch (FormatException)
            {
                // ignore
            }
            catch (InvalidCastException)
            {
                // ignore
            }
            catch (OverflowException)
            {
                // ignore
            }

            return defaultValue;
        }
    }
}