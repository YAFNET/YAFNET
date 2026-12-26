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

namespace YAF.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using YAF.Types.Constants;
using YAF.Types.Objects;

/// <summary>
/// The full text search (a Lucene.NET index of the messages).
/// </summary>
public interface ISearch
{
    /// <summary>
    /// Waits until the queued changes of the search index are written. The changes are written and committed by a
    /// background worker, a request doesn't wait for them.
    /// </summary>
    void Optimize();

    /// <summary>
    /// Clears the search Index (a damaged index is created again).
    /// </summary>
    /// <returns><c>true</c> if the index was cleared, <c>false</c> if it could not be written.</returns>
    bool ClearSearchIndex();

    /// <summary>
    /// Deletes the document of a message from the search index (in the background).
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    void DeleteSearchIndexRecordByMessageId(int messageId);

    /// <summary>
    /// Deletes the documents of the messages of a topic from the search index (in the background).
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    void DeleteSearchIndexRecordByTopicId(int topicId);

    /// <summary>
    /// Adds the messages to the search index.
    /// </summary>
    /// <param name="messageList">
    ///     The message list.
    /// </param>
    /// <returns>
    /// A task that completes when the messages are written and committed (<see langword="true"/>), or when it failed
    /// (<see langword="false"/>, the error is logged).
    /// </returns>
    Task<bool> AddSearchIndexAsync(IEnumerable<SearchMessage> messageList);

    /// <summary>
    /// Adds a message to the search index (in the background).
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    void AddSearchIndexItem(SearchMessage message);

    /// <summary>
    /// Updates the document of a message in the search index, or adds it if it is not found (in the background).
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="dispose">
    /// Not used: every change is committed by the background worker (<see cref="Optimize"/> waits for it).
    /// </param>
    void UpdateSearchIndexItem(SearchMessage message, bool dispose = false);

    /// <summary>
    /// Gets only the number of search results (hits) in the message texts, without the forum access check.
    /// </summary>
    /// <param name="input">
    /// The search query.
    /// </param>
    /// <returns>
    /// The number of hits (at most 1000), or 0 when there is no index.
    /// </returns>
    int CountHits(string input);

    /// <summary>
    /// Searches the messages with words of the text (e.g. the similar topics of a topic title), in the forums the
    /// current user can read.
    /// </summary>
    /// <param name="filter">
    /// The id of the topic to leave out.
    /// </param>
    /// <param name="input">
    /// The text (no query syntax).
    /// </param>
    /// <param name="fieldName">
    /// Name of the field.
    /// </param>
    /// <returns>
    /// Returns the list of search results.
    /// </returns>
    List<SearchMessage> SearchSimilar(string filter, string input, string fieldName = "");

    /// <summary>
    /// Searches for similar words (the similar topics), at most a number of topics: the search stops when it has
    /// them. Implemented with <see cref="SearchSimilar(string, string, string)"/> unless an implementation has
    /// its own.
    /// </summary>
    /// <param name="filter">
    /// The id of the topic to leave out.
    /// </param>
    /// <param name="input">
    /// The text (no query syntax).
    /// </param>
    /// <param name="fieldName">
    /// Name of the field.
    /// </param>
    /// <param name="maxResults">
    /// The maximum number of results.
    /// </param>
    /// <returns>
    /// Returns the list of search results.
    /// </returns>
    List<SearchMessage> SearchSimilar(string filter, string input, string fieldName, int maxResults) =>
        [.. this.SearchSimilar(filter, input, fieldName).Take(maxResults)];

    /// <summary>
    /// Searches the messages in the forums the current user can read and returns one page of the results.
    /// </summary>
    /// <param name="forumId">The forum to search in, or 0 for all forums.</param>
    /// <param name="input">The search query.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <param name="fieldName">The index field to search in, or an empty string for the message, the topic, the author
    /// and the tags.</param>
    /// <param name="groupByTopic">Only return the latest matching post of each topic.</param>
    /// <returns>
    /// The messages of the page and the total number of results; no results when the search failed.
    /// </returns>
    Task<Tuple<List<SearchMessage>, int>> SearchPagedAsync(
        int forumId,
        string input,
        int pageIndex,
        int pageSize,
        string fieldName = "",
        bool groupByTopic = false);

    /// <summary>
    /// Searches the messages in the forums the current user can read.
    /// </summary>
    /// <param name="forumId">The forum to search in, or 0 for all forums.</param>
    /// <param name="input">The search query.</param>
    /// <param name="fieldName">The index field to search in, or an empty string for the message, the topic, the author
    /// and the tags.</param>
    /// <returns>
    /// The messages and the total number of results.
    /// </returns>
    Task<Tuple<List<SearchMessage>, int>> SearchDefaultAsync(int forumId, string input, string fieldName = "");

    /// <summary>
    /// Searches the messages and returns a page of the results, in the order of the search. If nothing is found,
    /// misspelled words can be corrected (<see cref="SearchGridDataSet.Corrections"/>). Implemented with
    /// <see cref="SearchPagedAsync"/> (newest first, without corrections) unless an implementation has its own.
    /// </summary>
    /// <param name="searchTopic">The search.</param>
    /// <returns>
    /// The messages of the page and the number of hits the current user can see.
    /// </returns>
    async Task<SearchGridDataSet> SearchAsync(SearchTopic searchTopic)
    {
        var (messages, total) = await this.SearchPagedAsync(
            searchTopic.ForumId,
            searchTopic.SearchTerm,
            searchTopic.Page,
            searchTopic.PageSize,
            groupByTopic: searchTopic.SearchType == SearchResultType.Topics);

        return new SearchGridDataSet
               {
                   PageNumber = searchTopic.Page,
                   TotalRecords = total,
                   PageSize = searchTopic.PageSize,
                   SearchResults = messages
               };
    }

    /// <summary>
    /// Gets a value indicating whether the search index exists and can be opened (it is created again from all posts if not).
    /// </summary>
    bool IndexExists => true;
}