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

using System.Text.Encodings.Web;

/// <summary>
/// A JSON encoder that escapes only what JSON requires (quote, backslash and control characters) and
/// writes all other text as it is, like Newtonsoft.Json did. The encoders of System.Text.Json also escape
/// html characters, non-breaking spaces, emoji... (<see cref="JavaScriptEncoder.UnsafeRelaxedJsonEscaping"/> too).
/// </summary>
/// <remarks>
/// Only for JSON that is written to files or the database (language files, event log), never for JSON in html.
/// </remarks>
public sealed class MinimalJsonEncoder : JavaScriptEncoder
{
    /// <summary>
    /// The shared instance of the encoder.
    /// </summary>
    public static readonly MinimalJsonEncoder Instance = new();

    /// <summary>
    /// Prevents a default instance of the <see cref="MinimalJsonEncoder"/> class from being created.
    /// </summary>
    private MinimalJsonEncoder()
    {
    }

    /// <inheritdoc />
    public override int MaxOutputCharactersPerInputCharacter => 6;

    // the abstract members of JavaScriptEncoder work on char pointers, they can only be implemented as unsafe code
#pragma warning disable S6640

    /// <inheritdoc />
    public override unsafe int FindFirstCharacterToEncode(char* text, int textLength)
    {
        for (var i = 0; i < textLength; i++)
        {
            if (this.WillEncode(text[i]))
            {
                return i;
            }
        }

        return -1;
    }

    /// <inheritdoc />
    public override unsafe bool TryEncodeUnicodeScalar(
        int unicodeScalar,
        char* buffer,
        int bufferLength,
        out int numberOfCharactersWritten)
    {
        var encoded = unicodeScalar switch
        {
            '"' => "\\\"",
            '\\' => "\\\\",
            '\n' => "\\n",
            '\r' => "\\r",
            '\t' => "\\t",
            '\b' => "\\b",
            '\f' => "\\f",
            _ when this.WillEncode(unicodeScalar) => $"\\u{unicodeScalar:x4}",
            _ => char.ConvertFromUtf32(unicodeScalar)
        };

        if (encoded.Length > bufferLength)
        {
            numberOfCharactersWritten = 0;
            return false;
        }

        encoded.CopyTo(new Span<char>(buffer, bufferLength));
        numberOfCharactersWritten = encoded.Length;

        return true;
    }

#pragma warning restore S6640

    /// <inheritdoc />
    public override bool WillEncode(int unicodeScalar)
    {
        // like Newtonsoft.Json: also the next line and the line/paragraph separators (they end a line in javascript)
        return unicodeScalar < 0x20 || unicodeScalar is '"' or '\\' or 0x85 or 0x2028 or 0x2029;
    }
}
