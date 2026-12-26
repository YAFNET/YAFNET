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

namespace YAF.Tests.TestInfrastructure;

using System.Threading.Tasks;

using YAF.Types.Interfaces.Services;
using YAF.Types.Objects;

/// <summary>
/// An in-memory <see cref="ISearch"/> that records index changes instead of writing a Lucene index.
/// </summary>
public class FakeSearch : ISearch
{
    /// <summary>
    /// Gets the indexed messages by message ID.
    /// </summary>
    public Dictionary<int, SearchMessage> Indexed { get; } = new();

    /// <summary>
    /// Gets the message IDs removed with <see cref="DeleteSearchIndexRecordByMessageId"/>.
    /// </summary>
    public List<int> DeletedMessageIds { get; } = [];

    /// <summary>
    /// Gets the topic IDs removed with <see cref="DeleteSearchIndexRecordByTopicId"/>.
    /// </summary>
    public List<int> DeletedTopicIds { get; } = [];

    /// <summary>
    /// Gets the messages every search finds.
    /// </summary>
    public List<SearchMessage> Results { get; } = [];

    /// <summary>
    /// Gets or sets a value indicating whether there is a search index.
    /// </summary>
    public bool IndexExists { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the index can be written.
    /// </summary>
    public bool IsWritable { get; set; } = true;

    /// <summary>
    /// Gets or sets the number of attempts to write the index.
    /// </summary>
    public int Writes { get; set; }

    /// <summary>
    /// Gets the arguments of the last paged search.
    /// </summary>
    public (int ForumId, string Input, int PageIndex, int PageSize, bool GroupByTopic) LastSearch { get; private set; }

    public void Optimize()
    {
    }

    public bool ClearSearchIndex()
    {
        if (!this.IsWritable)
        {
            return false;
        }

        this.Indexed.Clear();
        this.IndexExists = true;

        return true;
    }

    public void DeleteSearchIndexRecordByMessageId(int messageId)
    {
        this.DeletedMessageIds.Add(messageId);
        this.Indexed.Remove(messageId);
    }

    public void DeleteSearchIndexRecordByTopicId(int topicId)
    {
        this.DeletedTopicIds.Add(topicId);

        foreach (var id in this.Indexed.Where(i => i.Value.TopicId == topicId).Select(i => i.Key).ToList())
        {
            this.Indexed.Remove(id);
        }
    }

    public Task<bool> AddSearchIndexAsync(IEnumerable<SearchMessage> messageList)
    {
        this.Writes++;

        if (this.IsWritable)
        {
            messageList.ForEach(this.AddSearchIndexItem);
        }

        return Task.FromResult(this.IsWritable);
    }

    public void AddSearchIndexItem(SearchMessage message)
    {
        this.Indexed[message.MessageId] = message;
    }

    public void UpdateSearchIndexItem(SearchMessage message, bool dispose = false)
    {
        this.AddSearchIndexItem(message);
    }

    public int CountHits(string input)
    {
        return this.Indexed.Values.Count(m => m.Message?.Contains(input, StringComparison.OrdinalIgnoreCase) == true);
    }

    public List<SearchMessage> SearchSimilar(string filter, string input, string fieldName = "")
    {
        return [.. this.Results];
    }

    public Task<Tuple<List<SearchMessage>, int>> SearchPagedAsync(
        int forumId,
        string input,
        int pageIndex,
        int pageSize,
        string fieldName = "",
        bool groupByTopic = false)
    {
        this.LastSearch = (forumId, input, pageIndex, pageSize, groupByTopic);

        return Task.FromResult(Tuple.Create(this.Results.ToList(), this.Results.Count));
    }

    public Task<Tuple<List<SearchMessage>, int>> SearchDefaultAsync(int forumId, string input, string fieldName = "")
    {
        return Task.FromResult(Tuple.Create(new List<SearchMessage>(), 0));
    }
}
