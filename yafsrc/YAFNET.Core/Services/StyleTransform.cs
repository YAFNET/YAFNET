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

namespace YAF.Core.Services;

using System;

/// <summary>
/// Transforms the styles of users and groups.
/// </summary>
public class StyleTransform : IStyleTransform
{
    /// <summary>
    /// Decodes a style: a style with parts in the format <c>name!css/name!css</c> is replaced by the color
    /// declaration of its last part, any other style is returned as it is.
    /// </summary>
    /// <param name="style">The style string.</param>
    /// <returns>
    /// The decoded style, an empty string if <paramref name="style"/> is empty.
    /// </returns>
    public string Decode(string style)
    {
        if (style.IsNotSet())
        {
            return string.Empty;
        }

        var styleRow = style.Trim().Split('/');

        styleRow.Select(s => s.Split('!')).Where(x => x.Length > 1).ForEach(
            pair => style = GetColorOnly(pair[1]));

        return style;
    }

    /// <summary>
    /// Gets the color declaration of a css style.
    /// </summary>
    /// <param name="styleString">
    /// The css style (declarations separated by <c>;</c>).
    /// </param>
    /// <returns>
    /// The first declaration that contains <c>color</c>, or <see langword="null"/> if there is none.
    /// </returns>
    private static string GetColorOnly(string styleString)
    {
        var styleArray = styleString.Split(';');

        return Array.Find(styleArray, t => t.ToLower().Contains("color"));
    }
}