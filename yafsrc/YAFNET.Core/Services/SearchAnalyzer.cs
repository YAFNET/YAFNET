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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Core.Services;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

using Lucene.Net.Analysis;
using Lucene.Net.Analysis.Ar;
using Lucene.Net.Analysis.Bg;
using Lucene.Net.Analysis.Cz;
using Lucene.Net.Analysis.Da;
using Lucene.Net.Analysis.De;
using Lucene.Net.Analysis.En;
using Lucene.Net.Analysis.Es;
using Lucene.Net.Analysis.Fa;
using Lucene.Net.Analysis.Fi;
using Lucene.Net.Analysis.Fr;
using Lucene.Net.Analysis.It;
using Lucene.Net.Analysis.Nl;
using Lucene.Net.Analysis.No;
using Lucene.Net.Analysis.Pt;
using Lucene.Net.Analysis.Ro;
using Lucene.Net.Analysis.Ru;
using Lucene.Net.Analysis.Standard;
using Lucene.Net.Analysis.Sv;
using Lucene.Net.Analysis.Tr;
using Lucene.Net.Util;

/// <summary>
/// The analyzer of the search index: the fields have the words as they are written, the text and the title of a post
/// also have a field with the stems of the words in the language of the board (e.g. Message_de), so other forms of a
/// word are found. The language is part of the field name, the boards of an index can have different languages.
/// </summary>
internal sealed class SearchAnalyzer : AnalyzerWrapper
{
    /// <summary>
    /// The version of the index documents, all posts are indexed again when it changes.
    /// </summary>
    private const int FormatVersion = 1;

    /// <summary>
    /// The Lucene version of the analyzers.
    /// </summary>
    private const LuceneVersion MatchVersion = LuceneVersion.LUCENE_48;

    /// <summary>
    /// The languages with an analyzer (two letter ISO codes).
    /// </summary>
    private readonly static Dictionary<string, Func<Analyzer>> Languages = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ar"] = () => new ArabicAnalyzer(MatchVersion),
        ["bg"] = () => new BulgarianAnalyzer(MatchVersion),
        ["cs"] = () => new CzechAnalyzer(MatchVersion),
        ["da"] = () => new DanishAnalyzer(MatchVersion),
        ["de"] = () => new GermanAnalyzer(MatchVersion),
        ["en"] = () => new EnglishAnalyzer(MatchVersion),
        ["es"] = () => new SpanishAnalyzer(MatchVersion),
        ["fa"] = () => new PersianAnalyzer(MatchVersion),
        ["fi"] = () => new FinnishAnalyzer(MatchVersion),
        ["fr"] = () => new FrenchAnalyzer(MatchVersion),
        ["it"] = () => new ItalianAnalyzer(MatchVersion),
        ["nb"] = () => new NorwegianAnalyzer(MatchVersion),
        ["nl"] = () => new DutchAnalyzer(MatchVersion),
        ["nn"] = () => new NorwegianAnalyzer(MatchVersion),
        ["no"] = () => new NorwegianAnalyzer(MatchVersion),
        ["pt"] = () => new PortugueseAnalyzer(MatchVersion),
        ["ro"] = () => new RomanianAnalyzer(MatchVersion),
        ["ru"] = () => new RussianAnalyzer(MatchVersion),
        ["sv"] = () => new SwedishAnalyzer(MatchVersion),
        ["tr"] = () => new TurkishAnalyzer(MatchVersion)
    };

    /// <summary>
    /// The fields that also have a field with the stems of the words.
    /// </summary>
    private readonly static HashSet<string> StemmedFields = ["Message", "Topic"];

    /// <summary>
    /// The analyzers of the languages, created when they are used.
    /// </summary>
    private readonly ConcurrentDictionary<string, Analyzer> analyzers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The analyzer of the fields with the words as they are written.
    /// </summary>
    private readonly StandardAnalyzer standardAnalyzer = new(MatchVersion);

    /// <summary>
    /// Initializes a new instance of the <see cref="SearchAnalyzer"/> class.
    /// </summary>
    private SearchAnalyzer()
        : base(PER_FIELD_REUSE_STRATEGY)
    {
    }

    /// <summary>
    /// Gets the analyzer, shared by the writers and the searches of all requests.
    /// </summary>
    public static SearchAnalyzer Instance { get; } = new();

    /// <summary>
    /// Gets the language of a culture.
    /// </summary>
    /// <param name="culture">The culture (e.g. de-DE).</param>
    /// <returns>The language (e.g. de), null if there is no analyzer for it.</returns>
    public static string GetLanguage(string culture)
    {
        var language = culture?.Split('-')[0].ToLowerInvariant();

        return language != null && Languages.ContainsKey(language) ? language : null;
    }

    /// <summary>
    /// Gets the format of the index documents of a board.
    /// </summary>
    /// <param name="culture">The culture of the board.</param>
    /// <returns>The version and the language.</returns>
    public static string GetFormat(string culture)
    {
        return $"{FormatVersion}:{GetLanguage(culture)}";
    }

    /// <summary>
    /// Gets the field with the stems of the words of a field.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <param name="language">The language of the board, see <see cref="GetLanguage"/>.</param>
    /// <returns>The name of the field, null if the field has none.</returns>
    public static string GetStemField(string field, string language)
    {
        return language != null && field != null && StemmedFields.Contains(field) ? $"{field}_{language}" : null;
    }

    /// <inheritdoc />
    protected override Analyzer GetWrappedAnalyzer(string fieldName)
    {
        var separator = fieldName.LastIndexOf('_');

        return separator > 0 && Languages.TryGetValue(fieldName[(separator + 1)..], out var create)
                   ? this.analyzers.GetOrAdd(fieldName[(separator + 1)..], _ => create())
                   : this.standardAnalyzer;
    }
}
