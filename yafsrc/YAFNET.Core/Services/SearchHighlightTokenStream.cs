/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Core.Services;

using System.Collections.Generic;
using System.IO;
using System.Linq;

using Lucene.Net.Analysis;
using Lucene.Net.Analysis.TokenAttributes;

/// <summary>
/// The words of a text as they are written together with their stems (at the same positions), so the highlighting marks
/// the words that were found by their stem too.
/// </summary>
internal sealed class SearchHighlightTokenStream : TokenStream
{
    private readonly ICharTermAttribute term;

    private readonly IOffsetAttribute offset;

    private readonly IPositionIncrementAttribute positionIncrement;

    private readonly List<Token> tokens;

    private int index;

    private int position = -1;

    /// <summary>
    /// Initializes a new instance of the <see cref="SearchHighlightTokenStream"/> class.
    /// </summary>
    /// <param name="analyzer">The analyzer.</param>
    /// <param name="fields">The fields whose words are used.</param>
    /// <param name="text">The text.</param>
    /// <param name="excluded">The parts of the text whose words are left out.</param>
    public SearchHighlightTokenStream(
        Analyzer analyzer,
        IEnumerable<string> fields,
        string text,
        List<(int Start, int End)> excluded)
    {
        this.term = this.AddAttribute<ICharTermAttribute>();
        this.offset = this.AddAttribute<IOffsetAttribute>();
        this.positionIncrement = this.AddAttribute<IPositionIncrementAttribute>();

        this.tokens =
        [
            .. fields.SelectMany(field => ReadTokens(analyzer, field, text)).Distinct()
                .Where(token => !excluded.Exists(range => token.Start < range.End && token.End > range.Start))
                .OrderBy(token => token.Position).ThenBy(token => token.Start)
        ];
    }

    /// <inheritdoc />
    public override bool IncrementToken()
    {
        if (this.index >= this.tokens.Count)
        {
            return false;
        }

        this.ClearAttributes();

        var token = this.tokens[this.index++];

        this.term.SetEmpty().Append(token.Text);
        this.offset.SetOffset(token.Start, token.End);
        this.positionIncrement.PositionIncrement = token.Position - this.position;
        this.position = token.Position;

        return true;
    }

    /// <inheritdoc />
    public override void Reset()
    {
        base.Reset();

        this.index = 0;
        this.position = -1;
    }

    /// <summary>
    /// Reads the words of a field.
    /// </summary>
    /// <param name="analyzer">The analyzer.</param>
    /// <param name="field">The field.</param>
    /// <param name="text">The text.</param>
    /// <returns>The words.</returns>
    private static List<Token> ReadTokens(Analyzer analyzer, string field, string text)
    {
        var result = new List<Token>();

        using var stream = analyzer.GetTokenStream(field, new StringReader(text));

        var termAttribute = stream.AddAttribute<ICharTermAttribute>();
        var offsetAttribute = stream.AddAttribute<IOffsetAttribute>();
        var positionAttribute = stream.AddAttribute<IPositionIncrementAttribute>();
        var current = -1;

        stream.Reset();

        while (stream.IncrementToken())
        {
            current += positionAttribute.PositionIncrement;
            result.Add(new Token(termAttribute.ToString(), offsetAttribute.StartOffset, offsetAttribute.EndOffset, current));
        }

        stream.End();

        return result;
    }

    /// <summary>
    /// A word of the text.
    /// </summary>
    /// <param name="Text">The word or its stem.</param>
    /// <param name="Start">The start in the text.</param>
    /// <param name="End">The end in the text.</param>
    /// <param name="Position">The position (the number of the word).</param>
    private sealed record Token(string Text, int Start, int End, int Position);
}
