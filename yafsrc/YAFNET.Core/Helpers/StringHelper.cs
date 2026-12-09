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

/// <summary>
/// String extension methods.
/// </summary>
public static class StringHelper
{
    /// <summary>
    /// Gets the abbreviation of a name (e.g. for the generated avatar): the first letters of the first two words,
    /// the upper case letters of a single word (2 or 3), or the first three letters, in upper case and without
    /// diacritics.
    /// </summary>
    /// <param name="data">The name.</param>
    /// <returns>The abbreviation, <c>?</c> if the name has no letters that can be written in ASCII.</returns>
    public static string GetAbbreviation(this string data)
    {
        var trimmedData = (data ?? string.Empty).Unidecode().Trim();

        // e.g. a name of emoji only
        if (trimmedData.Length == 0)
        {
            return "?";
        }

        if (trimmedData.Contains(' '))
        {
            // several spaces between the words are ignored
            var splitted = trimmedData.Split(" ", System.StringSplitOptions.RemoveEmptyEntries);
            return $"{splitted[0].ToUpper()[0]}{splitted[1].ToUpper()[0]}";
        }

        var pascalCase = trimmedData;

        pascalCase = trimmedData.ToUpper()[0] + pascalCase[1..];

        var upperCaseOnly = string.Concat(pascalCase.Where(char.IsUpper));

        if (upperCaseOnly.Length is > 1 and <= 3)
        {
            return upperCaseOnly.ToUpper();
        }

        return trimmedData.Length <= 3 ? trimmedData.ToUpper() : trimmedData[..3].ToUpper();
    }
}