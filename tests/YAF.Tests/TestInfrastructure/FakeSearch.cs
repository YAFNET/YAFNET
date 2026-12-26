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
    /// Gets or sets the error of every change of the index (e.g. the folder is not writable).
    /// </summary>
    public Exception Error { get; set; }

    /// <summary>
    /// Gets or sets the number of attempts to write the index.
    /// </summary>
    public int Writes { get; set; }

    public void Optimize()
    {
    }

    /// <summary>
    /// Gets or sets a value indicating whether there is a search index.
    /// </summary>
    public bool IndexExists { get; set; } = true;

    public bool ClearSearchIndex()
    {
        if (this.Error != null)
        {
            return false;
        }

        this.Indexed.Clear();
        this.IndexExists = true;

        return true;
    }

    public void DeleteSearchIndexRecordByMessageId(int messageId)
    {
        this.ThrowError();
        this.DeletedMessageIds.Add(messageId);
        this.Indexed.Remove(messageId);
    }

    public void DeleteSearchIndexRecordByTopicId(int topicId)
    {
        this.ThrowError();
        this.DeletedTopicIds.Add(topicId);

        foreach (var id in this.Indexed.Where(i => i.Value.TopicId == topicId).Select(i => i.Key).ToList())
        {
            this.Indexed.Remove(id);
        }
    }

    public Task AddSearchIndexAsync(IEnumerable<SearchMessage> messageList)
    {
        messageList.ForEach(this.AddSearchIndexItem);
        return Task.CompletedTask;
    }

    public void AddSearchIndexItem(SearchMessage message)
    {
        this.ThrowError();
        this.Indexed[message.MessageId ?? 0] = message;
    }

    private void ThrowError()
    {
        this.Writes++;

        if (this.Error != null)
        {
            throw this.Error;
        }
    }

    public void UpdateSearchIndexItem(SearchMessage message, bool dispose = false)
    {
        this.AddSearchIndexItem(message);
    }

    public int CountHits(string input)
    {
        return this.Indexed.Values.Count(m => m.Message?.IndexOf(input, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    public List<SearchMessage> SearchSimilar(string filter, string input, string fieldName = "")
    {
        return [];
    }

    public List<SearchMessage> SearchPaged(
        out int totalHits,
        int forumId,
        string input,
        int pageIndex,
        int pageSize,
        string fieldName = "")
    {
        totalHits = 0;
        return [];
    }

    public List<SearchMessage> SearchDefault(int forumId, string input, string fieldName = "")
    {
        return [];
    }
}
