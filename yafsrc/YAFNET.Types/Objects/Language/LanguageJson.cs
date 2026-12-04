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

namespace YAF.Types.Objects.Language;

using System.IO;
using System.Text.Json;

using YAF.Types.Extensions;

/// <summary>
/// Reads and writes the language files (wwwroot/languages/*.json).
/// </summary>
/// <remarks>
/// A saved file is written in the same format as before with Newtonsoft.Json (indented with two spaces,
/// the line breaks of the system, texts unescaped), so a save only changes the texts that were edited.
/// </remarks>
public static class LanguageJson
{
    /// <summary>
    /// Gets the options for the language files.
    /// </summary>
    public static JsonSerializerOptions Options { get; } = new()
    {
        WriteIndented = true,
        NewLine = Environment.NewLine,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        Encoder = MinimalJsonEncoder.Instance
    };

    /// <summary>
    /// Reads a language file.
    /// </summary>
    /// <param name="fileName">The path of the file.</param>
    /// <returns>The language resource.</returns>
    public static LanguageResource Load(string fileName)
    {
        using var stream = File.OpenRead(fileName);

        return JsonSerializer.Deserialize<LanguageResource>(stream, Options);
    }

    /// <summary>
    /// Writes a language file (UTF-8 without BOM).
    /// </summary>
    /// <param name="fileName">The path of the file.</param>
    /// <param name="languageResource">The language resource.</param>
    public static void Save(string fileName, LanguageResource languageResource)
    {
        File.WriteAllText(fileName, Serialize(languageResource));
    }

    /// <summary>
    /// Gets the JSON of a language file.
    /// </summary>
    /// <param name="languageResource">The language resource.</param>
    /// <returns>The JSON.</returns>
    public static string Serialize(LanguageResource languageResource)
    {
        return JsonSerializer.Serialize(languageResource, Options);
    }
}
