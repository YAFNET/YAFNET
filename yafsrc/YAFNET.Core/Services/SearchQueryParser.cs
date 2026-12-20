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

using System.Collections.Generic;
using System.Linq;

using Lucene.Net.Index;
using Lucene.Net.QueryParsers.Classic;
using Lucene.Net.Search;
using Lucene.Net.Util;

/// <summary>
/// Parses a search: a word is searched as it is written and by its stem in the language of the board, a "quoted phrase"
/// only as it is written.
/// </summary>
internal sealed class SearchQueryParser : MultiFieldQueryParser
{
    /// <summary>
    /// The weight of the same stem compared to the same word.
    /// </summary>
    private const float StemBoost = 0.5f;

    /// <summary>
    /// The weight of a match in the title.
    /// </summary>
    private const float TitleBoost = 2f;

    /// <summary>
    /// The language of the board.
    /// </summary>
    private readonly string language;

    /// <summary>
    /// Initializes a new instance of the <see cref="SearchQueryParser"/> class.
    /// </summary>
    /// <param name="fields">The fields that are searched without a field in the search.</param>
    /// <param name="language">The language of the board, null for none.</param>
    public SearchQueryParser(string[] fields, string language)
        : base(LuceneVersion.LUCENE_48, fields, SearchAnalyzer.Instance, fields.ToDictionary(field => field, GetBoost))
    {
        this.language = language;
    }

    /// <summary>
    /// Gets the words that were searched in the text or the title of the posts (as they are in the index).
    /// </summary>
    public HashSet<string> Words { get; } = [];

    /// <inheritdoc />
    protected override Query GetFieldQuery(string field, string queryText, bool quoted)
    {
        var query = base.GetFieldQuery(field, queryText, quoted);

        this.AddWords(query);

        if (quoted)
        {
            return query;
        }

        var result = new BooleanQuery(true);

        if (query != null)
        {
            result.Add(query, Occur.SHOULD);
        }

        foreach (var name in field == null ? this.m_fields : [field])
        {
            var stemField = SearchAnalyzer.GetStemField(name, this.language);

            if (stemField == null || base.GetFieldQuery(stemField, queryText, false) is not { } stemQuery)
            {
                continue;
            }

            stemQuery.Boost = StemBoost * GetBoost(name);
            result.Add(stemQuery, Occur.SHOULD);
        }

        return result.Clauses.Count switch
        {
            0 => null,
            1 => result.Clauses[0].Query,
            _ => result
        };
    }

    /// <summary>
    /// Gets the weight of a field, a match in the title counts more.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <returns>The weight.</returns>
    private static float GetBoost(string field)
    {
        return field == "Topic" ? TitleBoost : 1f;
    }

    /// <summary>
    /// Adds the words of a query of the text or the title.
    /// </summary>
    /// <param name="query">The query.</param>
    private void AddWords(Query query)
    {
        if (query == null)
        {
            return;
        }

        var terms = new HashSet<Term>();
        query.ExtractTerms(terms);

        this.Words.UnionWith(terms.Where(term => term.Field is "Message" or "Topic").Select(term => term.Text));
    }
}