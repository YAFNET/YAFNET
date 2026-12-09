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
/// Extension methods for sequences and arrays.
/// </summary>
public static class EnumerableExtensions
{
    /// <param name="list"> The sequence. </param>
    /// <typeparam name="T"> The type of the items. </typeparam>
    extension<T>(IEnumerable<T> list)
    {
        /// <summary>
        ///     Runs the action for every item of the sequence.
        /// </summary>
        /// <param name="action"> The action to run for each item. </param>
        public void ForEach(Action<T> action)
        {
            list.ToList().ForEach(action);
        }

        /// <summary>
        ///     Runs the action for every item of the sequence, with a flag that is <see langword="true"/> only for the first item.
        /// </summary>
        /// <param name="action"> The action to run for each item; the second argument tells whether it is the first item. </param>
        public void ForEachFirst(Action<T, bool> action)
        {
            var isFirst = true;

            list.ToList().ForEach(
                item =>
                {
                    action(item, isFirst);
                    isFirst = false;
                });
        }

        /// <summary>
        ///     Runs the action for every item of the sequence, with the zero-based index of the item.
        /// </summary>
        /// <param name="action"> The action to run for each item and its index. </param>
        public void ForEachIndex(Action<T, int> action)
        {
            var i = 0;

            list.ToList().ForEach(item => action(item, i++));
        }

        /// <summary>
        ///     If the <paramref name="list" /> is <see langword="null" /> , an Empty IEnumerable of <typeparamref
        ///      name="T" /> is returned, else <paramref name="list" /> is returned.
        /// </summary>
        /// <returns> The sequence, or an empty sequence if it is <see langword="null" />. </returns>
        public IEnumerable<T> IfNullEmpty()
        {
            return list ?? [];
        }

        /// <summary>
        /// Checks whether the sequence is <see langword="null"/> or has no items.
        /// </summary>
        /// <returns><c>true</c> if the sequence is <see langword="null"/> or empty, <c>false</c> otherwise.</returns>
        public bool NullOrEmpty()
        {
            if (list is null)
            {
                return true;
            }

            return !list.Any();
        }
    }

    /// <param name="array">The array.</param>
    /// <typeparam name="T">The type of the items.</typeparam>
    extension<T>(T[] array)
    {
        /// <summary>
        /// Checks whether the array contains an item that matches the predicate.
        /// </summary>
        /// <param name="match">The predicate.</param>
        /// <returns><c>true</c> if at least one item matches, <c>false</c> otherwise.</returns>
        public bool Exists(Predicate<T> match)
        {
            return Array.Exists(array, match);
        }

        /// <summary>
        /// Finds the first item of the array that matches the predicate.
        /// </summary>
        /// <param name="match">The predicate.</param>
        /// <returns>The first matching item, or the default value of <typeparamref name="T"/> if no item matches.</returns>
        public T Find(Predicate<T> match)
        {
            return Array.Find(array, match);
        }
    }
}