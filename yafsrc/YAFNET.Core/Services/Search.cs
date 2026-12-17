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

using Microsoft.AspNetCore.Hosting;

namespace YAF.Core.Services;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web;

using Lucene.Net.Analysis;
using Lucene.Net.Analysis.Standard;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Queries;
using Lucene.Net.QueryParsers.Classic;
using Lucene.Net.Search;
using Lucene.Net.Search.Highlight;
using Lucene.Net.Store;
using Lucene.Net.Util;

using Microsoft.Extensions.Logging;

using YAF.Configuration;
using YAF.Core.Context;
using YAF.Types.Constants;
using YAF.Types.Exceptions;
using YAF.Types.Extensions;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The full text search of the posts, a Lucene index in the search index folder. The results only contain the
/// posts the current user can see.
/// </summary>
/// <seealso cref="ISearch" />
/// <seealso cref="YAF.Types.Interfaces.IHaveServiceLocator" />
public class Search : ISearch, IHaveServiceLocator, IDisposable
{
    /// <summary>
    /// The Lucene version of the analyzer and the query parser.
    /// </summary>
    private const LuceneVersion MatchVersion = LuceneVersion.LUCENE_48;

    /// <summary>
    /// Marks the start of a match (private use character). The message is html encoded and its BB codes are
    /// replaced after the highlighting, the markers pass through that and are replaced by the mark tags at the end.
    /// </summary>
    private const char HighlightStart = '';

    /// <summary>
    /// Marks the end of a match (private use character).
    /// </summary>
    private const char HighlightEnd = '';

    /// <summary>
    /// The search index folder.
    /// </summary>
    private readonly string searchIndexFolder;

    /// <summary>
    /// The analyzer of the index and the queries.
    /// </summary>
    private readonly StandardAnalyzer standardAnalyzer;

    /// <summary>
    /// How long a writer waits for the lock of the index that another writer holds.
    /// </summary>
    private const long WriteLockTimeoutMilliseconds = 10000;

    /// <summary>
    /// The queues of the changes, one per index folder: the changes of all requests are written by its worker.
    /// </summary>
    private readonly static ConcurrentDictionary<string, SearchIndexQueue> Queues = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The searchers of the index folders, shared by all requests: a new reader of the index was opened for every
    /// search (e.g. the similar topics of every topic page).
    /// </summary>
    private readonly static ConcurrentDictionary<string, SharedSearcher> Searchers = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The time after which a shared searcher checks the index for changes that were not written by this
    /// application (milliseconds).
    /// </summary>
    private const long SearcherCheckInterval = 5000;

    /// <summary>
    /// The analyzer of the index writers (an analyzer can be used by several threads).
    /// </summary>
    private readonly static StandardAnalyzer WriterAnalyzer = new(MatchVersion);

    /// <summary>
    /// The queue of the changes of the index folder.
    /// </summary>
    private readonly SearchIndexQueue queue;

    /// <summary>
    /// The last change of this instance, a search waits for it (it finds what the same request has written).
    /// </summary>
    private Task<bool> lastWrite = Task.FromResult(true);

    /// <summary>
    /// The searcher manager of the last search.
    /// </summary>
    private SearcherManager searcherManager;

    /// <summary>
    /// The fields that the similar topics read of every hit, to check if it is shown.
    /// </summary>
    private static readonly HashSet<string> SimilarCheckFields = ["Topic", "ForumId", "Flags"];

    /// <summary>
    /// Initializes a new instance of the <see cref="Services.Search" /> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public Search(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;

        this.standardAnalyzer = new StandardAnalyzer(MatchVersion);

        this.searchIndexFolder = Path.Combine(this.Get<IWebHostEnvironment>().WebRootPath, "Search_Data");

        this.queue = Queues.GetOrAdd(
            Path.GetFullPath(this.searchIndexFolder),
            folder => new SearchIndexQueue(() => OpenWriter(folder)));
    }

    /// <summary>
    /// Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <summary>
    /// Opens a writer of the index (a stale write lock is removed if the lock can't be obtained).
    /// </summary>
    /// <param name="folder">The search index folder.</param>
    /// <returns>The writer.</returns>
    /// <exception cref="SearchIndexNotWritableException">The search index folder is not writable.</exception>
    private static IndexWriter OpenWriter(string folder)
    {
        // without write access Lucene only reports a "Lock obtain timed out" error
        EnsureSearchIndexFolderIsWritable(folder);

        // the lock file is not deleted: it is the lock of a writer that is still open (the worker of another process,
        // e.g. while the application pool is recycled), the native lock of a writer that was not closed ends with
        // its process

        try
        {
            return new IndexWriter(FSDirectory.Open(folder), CreateWriterConfig());
        }
        catch (LockObtainFailedException)
        {
            var directoryInfo = new DirectoryInfo(folder);
            var directory = FSDirectory.Open(directoryInfo, new SimpleFSLockFactory(directoryInfo));
            IndexWriter.Unlock(directory);

            return new IndexWriter(FSDirectory.Open(folder), CreateWriterConfig());
        }
    }

    /// <summary>
    /// The configuration of a writer: the worker opens a writer for a moment, it waits for the lock of another one
    /// (e.g. of another process) instead of failing at once.
    /// </summary>
    /// <returns>The configuration.</returns>
    private static IndexWriterConfig CreateWriterConfig()
    {
        return new IndexWriterConfig(MatchVersion, WriterAnalyzer) { WriteLockTimeout = WriteLockTimeoutMilliseconds };
    }

    /// <summary>
    /// Waits until the changes that are queued now are written to the indexes (when the application stops).
    /// </summary>
    /// <param name="timeout">How long to wait at most.</param>
    /// <returns><see langword="true"/> if all changes are written.</returns>
    public static bool WaitForPendingWrites(TimeSpan timeout)
    {
        return Task.WaitAll([.. Queues.Values.Select(queue => queue.WhenWritten())], timeout);
    }

    /// <summary>
    /// Waits until the changes that are queued now (of all requests) are written to the index.
    /// </summary>
    public void Optimize()
    {
        this.queue.WhenWritten().GetAwaiter().GetResult();
    }

    /// <summary>
    /// Deletes all documents of the search index, waits until it is done.
    /// </summary>
    /// <returns>
    /// <see langword="true"/> if the index was cleared; <see langword="false"/> if it failed (e.g. the folder is not writable).
    /// </returns>
    public bool ClearSearchIndex()
    {
        return this.Enqueue(writer => writer.DeleteAll()).GetAwaiter().GetResult();
    }

    /// <summary>
    /// Deletes the document of a message from the search index (in the background).
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    public void DeleteSearchIndexRecordByMessageId(int messageId)
    {
        var searchQuery = new TermQuery(new Term("MessageId", messageId.ToString()));

        this.Enqueue(writer => writer.DeleteDocuments(searchQuery));
    }

    /// <summary>
    /// Deletes the documents of all messages of a topic from the search index (in the background).
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    public void DeleteSearchIndexRecordByTopicId(int topicId)
    {
        var searchQuery = new TermQuery(new Term("TopicId", topicId.ToString()));

        this.Enqueue(writer => writer.DeleteDocuments(searchQuery));
    }

    /// <summary>
    /// Adds or updates the documents of messages in the search index.
    /// </summary>
    /// <param name="messageList">
    ///     The messages.
    /// </param>
    /// <returns>
    /// A task that completes when the messages are written and committed.
    /// </returns>
    public Task AddSearchIndexAsync(IEnumerable<SearchMessage> messageList)
    {
        // the documents are created by the worker, one at a time (the caller waits, its services stay available)
        return this.Enqueue(
            writer =>
            {
                foreach (var message in messageList)
                {
                    writer.UpdateDocument(new Term("MessageId", message.MessageId.ToString()), this.CreateDocument(message));
                }
            });
    }

    /// <summary>
    /// Adds the document of a message to the search index. The request doesn't wait for the index: the document is
    /// written and committed in the background, together with the other changes that are waiting.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    public void AddSearchIndexItem(SearchMessage message)
    {
        var doc = this.CreateDocument(message);

        this.Enqueue(writer => writer.AddDocument(doc));
    }

    /// <summary>
    /// Updates the document of a message in the search index, or adds it if it is not found. The request doesn't
    /// wait for the index: the document is written and committed in the background.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="dispose">
    /// Not used: every change is committed by the background worker (<see cref="Optimize"/> waits for it).
    /// </param>
    public void UpdateSearchIndexItem(SearchMessage message, bool dispose = false)
    {
        var doc = this.CreateDocument(message);
        var term = new Term("MessageId", message.MessageId.ToString());

        this.Enqueue(writer => writer.UpdateDocument(term, doc));
    }

    /// <summary>
    /// Gets the number of messages that match a query (at most 1000), without checking the access of the user.
    /// </summary>
    /// <param name="input">
    /// The query (searched in the message text).
    /// </param>
    /// <returns>
    /// The number of hits, 0 if there is no index.
    /// </returns>
    public int CountHits(string input)
    {
        var searcher = this.GetSearcher();

        if (searcher == null)
        {
            return 0;
        }

        try
        {
            var parser = new QueryParser(MatchVersion, "Message", this.standardAnalyzer);
            var query = ParseQuery(input, parser);

            return searcher.Search(query, 1000).TotalHits;
        }
        finally
        {
            this.searcherManager.Release(searcher);
        }
    }

    /// <summary>
    /// Searches the messages that contain any of the words of a text (e.g. the similar topics of a topic title).
    /// </summary>
    /// <param name="filter">
    /// The id of the topic whose messages are excluded; empty for none.
    /// </param>
    /// <param name="input">
    /// The text (not query syntax).
    /// </param>
    /// <param name="fieldName">
    /// Name of the field.
    /// </param>
    /// <returns>
    /// The messages the current user can see (at most the maximum of search results of the board).
    /// </returns>
    public List<SearchMessage> SearchSimilar(string filter, string input, string fieldName = "")
    {
        return this.SearchSimilar(filter, input, fieldName, int.MaxValue);
    }

    /// <summary>
    /// Searches for similar words (the similar topics), at most a number of topics: the search stops when it has
    /// them.
    /// </summary>
    /// <param name="filter">
    /// The id of the topic whose messages are excluded; empty for none.
    /// </param>
    /// <param name="input">
    /// The text (not query syntax).
    /// </param>
    /// <param name="fieldName">
    /// Name of the field.
    /// </param>
    /// <param name="maxResults">
    /// The maximum number of results.
    /// </param>
    /// <returns>
    /// The messages the current user can see.
    /// </returns>
    public List<SearchMessage> SearchSimilar(string filter, string input, string fieldName, int maxResults)
    {
        return input.IsNotSet() || maxResults <= 0
                   ? []
                   : this.SearchSimilarIndex(filter, input, fieldName, maxResults);
    }

    /// <summary>
    /// Searches the messages and returns a page of the results. An error is logged and returns no results.
    /// </summary>
    /// <param name="forumId">The id of the forum to search in; 0 for all forums.</param>
    /// <param name="input">The query.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <param name="fieldName">Name of the field.</param>
    /// <param name="groupByTopic">Only return the latest matching post of each topic.</param>
    /// <returns>
    /// The messages of the page and the number of hits the current user can see.
    /// </returns>
    public async Task<Tuple<List<SearchMessage>, int>> SearchPagedAsync(
        int forumId,
        string input,
        int pageIndex,
        int pageSize,
        string fieldName = "",
        bool groupByTopic = false)
    {
        if (!input.IsSet())
        {
            return new Tuple<List<SearchMessage>, int>([], 0);
        }

        try
        {
            return await this.SearchIndexAsync(forumId, input, fieldName, pageIndex, pageSize, groupByTopic);
        }
        catch (Exception exception)
        {
            this.Get<ILogger<Search>>().Error(exception, "Search Error");
        }

        return new Tuple<List<SearchMessage>, int>([], 0);
    }

    /// <summary>
    /// Searches the messages (the first 1000 results).
    /// </summary>
    /// <param name="forumId">The id of the forum to search in; 0 for all forums.</param>
    /// <param name="input">The query.</param>
    /// <param name="fieldName">Name of the field.</param>
    /// <returns>
    /// The messages and the number of hits the current user can see.
    /// </returns>
    public async Task<Tuple<List<SearchMessage>, int>> SearchDefaultAsync(int forumId, string input, string fieldName = "")
    {
        return input.IsNotSet()
                   ? new Tuple<List<SearchMessage>, int>([], 0)
                   : await this.SearchIndexAsync(forumId, input, fieldName);
    }

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// </summary>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Releases the instance: the searchers of the index are shared, they stay open (see <see cref="CloseSearchers"/>).
    /// The changes of the instance are still written by the background worker.
    /// </summary>
    /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        this.searcherManager = null;
    }

    /// <summary>
    /// Closes the shared searchers of all index folders (when the application stops; a search afterwards opens the
    /// index again). Searches that are running keep their searcher until they are done.
    /// </summary>
    public static void CloseSearchers()
    {
        foreach (var (folder, shared) in Searchers)
        {
            CloseSearcher(folder, shared);
        }
    }

    /// <summary>
    /// Closes the shared searcher of an index folder.
    /// </summary>
    /// <param name="folder">The index folder.</param>
    /// <param name="shared">The searcher.</param>
    private static void CloseSearcher(string folder, SharedSearcher shared)
    {
        if (!Searchers.TryRemove(new KeyValuePair<string, SharedSearcher>(folder, shared)))
        {
            return;
        }

        try
        {
            shared.Manager.Dispose();
        }
        catch (Exception)
        {
            // the index files may be gone already
        }
    }

    /// <summary>
    /// Creates the index document for a message.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>Returns the document</returns>
    private Document CreateDocument(SearchMessage message)
    {
        // hidden content (hide, hide-reply, hide-thanks, group-hide...) is only shown to some users, it is not
        // indexed: otherwise every user could find posts by it and see it in the highlighted part of the result
        var text = this.Get<IFormatMessage>().RemoveHiddenBBCodeContent(message.Message ?? string.Empty);

        var name = message.UserName ?? message.UserDisplayName ?? string.Empty;
        var userDisplayName = message.UserDisplayName ?? string.Empty;
        var userStyle = message.UserStyle ?? string.Empty;
        var description = message.Description ?? message.Topic ?? string.Empty;

        return
        [
            new StringField("MessageId", message.MessageId.ToString(), Field.Store.YES),
            new TextField("Message", text ?? string.Empty, Field.Store.YES),
            new StoredField("Flags", message.Flags.ToString()),
            new StoredField("Posted", message.Posted ?? string.Empty),
            new StringField("UserId", message.UserId.ToString(), Field.Store.YES),
            new StringField("TopicId", message.TopicId.ToString(), Field.Store.YES),
            new TextField("Topic", message.Topic ?? string.Empty, Field.Store.YES),
            new StringField("ForumName", message.ForumName ?? string.Empty, Field.Store.YES),
            new StringField("ForumId", message.ForumId.ToString(), Field.Store.YES),
            new TextField("Author", name, Field.Store.YES),
            new TextField("AuthorDisplay", userDisplayName, Field.Store.YES),
            new StoredField("AuthorStyle", userStyle),
            new TextField("Description", description, Field.Store.YES),
            new TextField("TopicTags", message.TopicTags ?? string.Empty, Field.Store.YES)
        ];
    }

    /// <summary>
    /// Parses the query.
    /// </summary>
    /// <param name="searchQuery">The search query.</param>
    /// <param name="parser">The parser.</param>
    /// <returns>Returns the query</returns>
    private static Query ParseQuery(string searchQuery, QueryParserBase parser)
    {
        Query query;

        try
        {
            query = parser.Parse(searchQuery.Trim());
        }
        catch (ParseException)
        {
            query = parser.Parse(QueryParserBase.Escape(searchQuery.Trim()));
        }

        return query;
    }

    /// <summary>
    /// Gets the highlighted text.
    /// </summary>
    /// <param name="highlighter">The highlighter.</param>
    /// <param name="analyzer">The analyzer.</param>
    /// <param name="field">The field.</param>
    /// <param name="fieldContent">Content of the field.</param>
    /// <returns>
    /// Returns the highlighted text.
    /// </returns>
    private static string GetHighlight(
        Highlighter highlighter,
        Analyzer analyzer,
        string field,
        string fieldContent)
    {
        var stream = analyzer.GetTokenStream(field, new StringReader(fieldContent));
        return highlighter.GetBestFragments(stream, fieldContent, 20, ".");
    }

    /// <summary>
    /// Replaces the highlight markers with mark tags. Markers inside a html tag (a match in the url
    /// of a link or image) are removed, a mark tag there would break the html.
    /// </summary>
    /// <param name="html">The html with the highlight markers.</param>
    /// <returns>
    /// Returns the html with the mark tags.
    /// </returns>
    private static string ReplaceHighlightMarkers(string html)
    {
        var result = new StringBuilder(html.Length);
        var insideTag = false;

        foreach (var character in html)
        {
            insideTag = character == '<' || insideTag && character != '>';

            switch (character)
            {
                case HighlightStart:
                    result.Append(insideTag ? string.Empty : "<mark>");
                    break;
                case HighlightEnd:
                    result.Append(insideTag ? string.Empty : "</mark>");
                    break;
                default:
                    result.Append(character);
                    break;
            }
        }

        return result.ToString();
    }

    /// <summary>
    /// Maps the search to data list.
    /// </summary>
    /// <param name="searcher">The searcher.</param>
    /// <param name="hits">The hits.</param>
    /// <param name="userAccessList">The user access list.</param>
    /// <param name="maxResults">The maximum number of results.</param>
    /// <returns>
    /// Returns the search list
    /// </returns>
    private List<SearchMessage> MapSearchToDataList(
        IndexSearcher searcher,
        IEnumerable<ScoreDoc> hits,
        List<VAccess> userAccessList,
        int maxResults)
    {
        // the hits are posts, the result has the first post of each topic: a post of a topic that is already in the
        // result is skipped before its links are built (the similar topics of every topic page read up to
        // ReturnSearchMax hits, 1000, and built two links for each)
        var results = new List<SearchMessage>();
        var topics = new HashSet<string>();

        foreach (var docId in hits.Select(hit => hit.Doc))
        {
            // the fields of the check only, not the text of the post
            var fields = searcher.Doc(docId, SimilarCheckFields);

            if (!CanSeeDocument(fields, userAccessList) || !topics.Add(HttpUtility.HtmlEncode(fields.Get("Topic"))))
            {
                continue;
            }

            results.Add(this.MapSearchDocumentToData(searcher.Doc(docId), userAccessList));

            if (results.Count >= maxResults)
            {
                break;
            }
        }

        return results;
    }

    /// <summary>
    /// Maps the search document to data.
    /// </summary>
    /// <param name="doc">The document.</param>
    /// <param name="userAccessList">The user access list.</param>
    /// <returns>
    /// Returns the Search Message
    /// </returns>
    private SearchMessage MapSearchDocumentToData(Document doc, List<VAccess> userAccessList)
    {
        if (!CanSeeDocument(doc, userAccessList))
        {
            return null;
        }

        // the results are shown with javascript (innerHTML), the texts of the users are html encoded
        return new SearchMessage
                   {
                       Topic = HttpUtility.HtmlEncode(doc.Get("Topic")),
                       TopicId = doc.Get("TopicId").ToType<int>(),
                       TopicUrl = this.Get<ILinkBuilder>().GetTopicLink(doc.Get("TopicId").ToType<int>(), doc.Get("Topic")),
                       Posted = doc.Get("Posted"),
                       UserId = doc.Get("UserId").ToType<int>(),
                       UserName = HttpUtility.HtmlEncode(doc.Get("Author")),
                       UserDisplayName = HttpUtility.HtmlEncode(doc.Get("AuthorDisplay")),
                       ForumName = doc.Get("ForumName"),
                       ForumUrl = this.Get<ILinkBuilder>().GetForumLink(
                           doc.Get("ForumId").ToType<int>(),
                           doc.Get("ForumName")),
                       UserStyle = doc.Get("AuthorStyle")
                   };
    }

    /// <summary>
    /// Checks if the user can see the search document: read access to the forum,
    /// posts that are not approved (yet) or deleted only for moderators of the forum.
    /// </summary>
    /// <param name="doc">The document.</param>
    /// <param name="userAccessList">The user access list.</param>
    /// <returns>Returns if the user can see the document.</returns>
    private static bool CanSeeDocument(Document doc, List<VAccess> userAccessList)
    {
        var forumId = doc.Get("ForumId").ToType<int>();

        if (userAccessList.Count == 0 || !userAccessList.Exists(v => v.ForumID == forumId && v.ReadAccess > 0))
        {
            return false;
        }

        // documents of older versions have no flags
        var flagsValue = doc.Get("Flags");

        if (flagsValue.IsNotSet())
        {
            return true;
        }

        var flags = new MessageFlags(flagsValue.ToType<int>());

        return flags.IsApproved && !flags.IsDeleted
               || userAccessList.Exists(v => v.ForumID == forumId && v.ModeratorAccess > 0);
    }

    /// <summary>
    /// Creates a new searcher manager of the index folder and acquires a searcher (release it with the searcher
    /// manager), after the changes of this instance are written.
    /// </summary>
    /// <returns>
    /// The searcher, or <see langword="null"/> if there is no index.
    /// </returns>
    private IndexSearcher GetSearcher()
    {
        // a request finds what it has written itself (e.g. the post it has just saved)
        this.lastWrite.GetAwaiter().GetResult();

        for (var attempt = 0; attempt < 2; attempt++)
        {
            // read before the refresh: a batch that is written during the refresh is read by the next search
            var commits = this.queue.Commits;

            if (!Searchers.TryGetValue(this.searchIndexFolder, out var shared))
            {
                if (!DirectoryReader.IndexExists(FSDirectory.Open(this.searchIndexFolder)))
                {
                    return null;
                }

                lock (Searchers)
                {
                    shared = Searchers.GetOrAdd(
                        this.searchIndexFolder,
                        folder => new SharedSearcher(new SearcherManager(FSDirectory.Open(folder), null), commits));
                }
            }

            try
            {
                shared.Refresh(commits);

                this.searcherManager = shared.Manager;

                return shared.Manager.Acquire();
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
                // the index was removed or the searcher closed: open it again
                CloseSearcher(this.searchIndexFolder, shared);
            }
        }

        return null;
    }

    /// <summary>
    /// Maps the search document to data.
    /// </summary>
    /// <param name="highlighter">The highlighter.</param>
    /// <param name="analyzer">The analyzer.</param>
    /// <param name="doc">The document (one the user can see).</param>
    /// <returns>
    /// Returns the Search Message
    /// </returns>
    private async Task<SearchMessage> MapSearchDocumentToDataAsync(
        Highlighter highlighter,
        Analyzer analyzer,
        Document doc)
    {
        var flags = doc.Get("Flags").ToType<int>();

        var message = doc.Get("Message");

        try
        {
            message = GetHighlight(highlighter, analyzer, "Message", message);
        }
        catch (Exception)
        {
            // Ignore
            message = doc.Get("Message");
        }
        finally
        {
            if (message.IsNotSet())
            {
                message = doc.Get("Message");
            }
        }

        var formattedMessage = await this.Get<IFormatMessage>().FormatMessageWithAllBBCodesAsync(
            message, doc.Get("MessageId").ToType<int>(),
            doc.Get("UserId").ToType<int>(),
            messageFlags: new MessageFlags(doc.Get("Flags").ToType<int>()));

        message = ReplaceHighlightMarkers(formattedMessage);

        // the results are shown with javascript (innerHTML), the texts of the users are html encoded
        // (before the highlighting, the <mark> tags of the highlighter stay html)
        var encodedTopic = HttpUtility.HtmlEncode(doc.Get("Topic"));

        string topic;

        try
        {
            topic = ReplaceHighlightMarkers(GetHighlight(highlighter, analyzer, "Topic", encodedTopic));
        }
        catch (Exception)
        {
            topic = encodedTopic;
        }

        string posted;
        string postedTime = null;

        // the time is stored in the invariant culture (not the one of the browser, e.g. German could not read it)
        if (DateTime.TryParse(
                doc.Get("Posted"),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var postedDateTime))
        {
            posted = this.Get<BoardSettings>().ShowRelativeTime
                         ? postedDateTime.ToRelativeTime()
                         : this.Get<IDateTimeService>().Format(DateTimeFormat.BothTopic, postedDateTime);

            postedTime = postedDateTime.ToIsoUtc();
        }
        else
        {
            posted = doc.Get("Posted");
        }

        return new SearchMessage {
            MessageId = doc.Get("MessageId").ToType<int>(),
            Message = message,
            Flags = flags,
            Posted = posted,
            PostedTime = postedTime,
            UserName = HttpUtility.HtmlEncode(doc.Get("Author")),
            UserId = doc.Get("UserId").ToType<int>(),
            TopicId = doc.Get("TopicId").ToType<int>(),
            Topic = topic.IsSet() ? topic : encodedTopic,
            TopicTags = HttpUtility.HtmlEncode(doc.Get("TopicTags")),
            ForumId = doc.Get("ForumId").ToType<int>(),
            Description = HttpUtility.HtmlEncode(doc.Get("Description")),
            TopicUrl = this.Get<ILinkBuilder>().GetTopicLink(
                doc.Get("TopicId").ToType<int>(),
                doc.Get("Topic")),
            MessageUrl = this.Get<ILinkBuilder>().GetMessageLink(doc.Get("Topic"),
                doc.Get("MessageId").ToType<int>()),
            ForumUrl = this.Get<ILinkBuilder>().GetForumLink(
                doc.Get("ForumId").ToType<int>(),
                doc.Get("ForumName")),
            UserDisplayName = HttpUtility.HtmlEncode(doc.Get("AuthorDisplay")),
            ForumName = HttpUtility.HtmlEncode(doc.Get("ForumName")),
            UserStyle = this.UserStyle(doc.Get("AuthorStyle")),
            UserUrl = this.UserUrl(doc)
        };
    }

    /// <summary>
    /// The (html encoded) style of the name of the author, like the user links of the board.
    /// </summary>
    /// <param name="style">The stored style of the author.</param>
    /// <returns>The style for the style attribute, or an empty string.</returns>
    private string UserStyle(string style)
    {
        return style.IsSet() && this.Get<BoardSettings>().UseStyledNicks
                   ? HttpUtility.HtmlEncode(this.Get<IStyleTransform>().Decode(style))
                   : string.Empty;
    }

    /// <summary>
    /// The link to the profile of the author of a result (none for a guest).
    /// </summary>
    /// <param name="doc">The document of the result.</param>
    /// <returns>The profile link, or an empty string.</returns>
    private string UserUrl(Document doc)
    {
        var userId = doc.Get("UserId").ToType<int>();

        if (userId <= 0 || userId == BoardContext.Current.GuestUserID)
        {
            return string.Empty;
        }

        var name = this.Get<BoardSettings>().EnableDisplayName ? doc.Get("AuthorDisplay") : doc.Get("Author");

        return this.Get<ILinkBuilder>().GetUserProfileLink(userId, name);
    }

    /// <summary>
    /// Maps the search to data list.
    /// </summary>
    /// <param name="highlighter">The highlighter.</param>
    /// <param name="analyzer">The analyzer.</param>
    /// <param name="searcher">The searcher.</param>
    /// <param name="hits">The hits.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <param name="userAccessList">The user access list.</param>
    /// <param name="groupByTopic">Only return the latest matching post of each topic.</param>
    /// <returns>
    /// Returns the search list of the page and the number of hits the user can see
    /// </returns>
    private async Task<Tuple<List<SearchMessage>, int>> MapSearchToDataListAsync(
        Highlighter highlighter,
        Analyzer analyzer,
        IndexSearcher searcher,
        IEnumerable<ScoreDoc> hits,
        int pageIndex,
        int pageSize,
        List<VAccess> userAccessList,
        bool groupByTopic)
    {
        // only the hits the user can see are counted (and paged), only the page is formatted
        var visible = hits.Select(hit => searcher.Doc(hit.Doc)).Where(doc => CanSeeDocument(doc, userAccessList))
            .OrderByDescending(doc => doc.Get("MessageId").ToType<int>()).ToList();

        if (groupByTopic)
        {
            // the hits are sorted newest first, the latest post of each topic stays
            visible = [.. visible.DistinctBy(doc => doc.Get("TopicId"))];
        }

        var results = new List<SearchMessage>();

        foreach (var doc in visible.Skip(pageSize * pageIndex).Take(pageSize))
        {
            results.Add(await this.MapSearchDocumentToDataAsync(highlighter, analyzer, doc));
        }

        return new Tuple<List<SearchMessage>, int>(results, visible.Count);
    }

    /// <summary>
    /// Searches the index.
    /// </summary>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="searchQuery">The search query.</param>
    /// <param name="searchField">The search field.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <param name="groupByTopic">Only return the latest matching post of each topic.</param>
    /// <returns>
    /// Returns the Search results
    /// </returns>
    private async Task<Tuple<List<SearchMessage>, int>> SearchIndexAsync(
        int forumId,
        string searchQuery,
        string searchField = "",
        int pageIndex = 0,
        int pageSize = 1000,
        bool groupByTopic = false)
    {
        if (searchQuery.Replace("*", string.Empty).Replace("?", string.Empty).IsNotSet())
        {
            return new Tuple<List<SearchMessage>, int>([], 0);
        }

        // Insert forum access here
        var userAccessList = await this.GetRepository<VAccess>().GetAsync(v => v.UserID == BoardContext.Current.PageUserID);

        // filter forum
        if (forumId > 0)
        {
            userAccessList = userAccessList.FindAll(v => v.ForumID == forumId);
        }

        var searcher = this.GetSearcher();

        if (searcher == null)
        {
            return new Tuple<List<SearchMessage>, int>([], 0);
        }

        try
        {
            var hitsLimit = this.Get<BoardSettings>().ReturnSearchMax;

            if (hitsLimit == 0)
            {
                hitsLimit = pageSize;
            }

            var analyzer = new StandardAnalyzer(MatchVersion);

            var formatter = new SimpleHTMLFormatter(HighlightStart.ToString(), HighlightEnd.ToString());
            var fragmenter = new SimpleFragmenter(hitsLimit);

            QueryScorer scorer;

            // search by single field
            if (searchField.IsSet())
            {
                var parser = new QueryParser(MatchVersion, searchField, analyzer);
                var query = ParseQuery(searchQuery, parser);
                scorer = new QueryScorer(query);

                var hits = searcher.Search(query, hitsLimit).ScoreDocs;

                var highlighter = new Highlighter(formatter, scorer) { TextFragmenter = fragmenter };

                var results = await this.MapSearchToDataListAsync(
                    highlighter,
                    analyzer,
                    searcher,
                    hits,
                    pageIndex,
                    pageSize,
                    userAccessList,
                    groupByTopic);

                analyzer.Dispose();

                return results;
            }
            else
            {
                var parser = new MultiFieldQueryParser(
                    MatchVersion,
                    [
                        "Message", "Topic",
                            this.Get<BoardSettings>().EnableDisplayName ? "AuthorDisplay" : "Author", "TopicTags"
                    ],
                    analyzer);

                var query = ParseQuery(searchQuery, parser);
                scorer = new QueryScorer(query);

                // sort by date
                var sort = new Sort(new SortField("MessageId", StringInt32Parser.Instance, true));

                var fil = new BooleanFilter();

                // search this forum
                if (forumId > 0)
                {
                    fil.Add(new FilterClause(new TermsFilter(new Term("ForumId", forumId.ToString())), Occur.SHOULD));
                }
                else
                {
                    // filter user access
                    if (userAccessList.HasItems())
                    {
                        userAccessList.Where(a => a.ReadAccess == 0).ForEach(
                            access => fil.Add(
                                new FilterClause(
                                    new TermsFilter(new Term("ForumId", access.ForumID.ToString())),
                                    Occur.MUST_NOT)));
                    }
                }

                var hits = searcher.Search(query, fil.Any() ? fil : null, hitsLimit, sort).ScoreDocs;

                var highlighter = new Highlighter(formatter, scorer) { TextFragmenter = fragmenter };

                var results = await this.MapSearchToDataListAsync(
                    highlighter,
                    analyzer,
                    searcher,
                    hits,
                    pageIndex,
                    pageSize,
                    userAccessList,
                    groupByTopic);

                return results;
            }
        }
        finally
        {
            this.searcherManager.Release(searcher);
        }
    }

    /// <summary>
    /// Searches the messages that contain any of the words of a text.
    /// </summary>
    /// <param name="filter">
    /// The id of the topic whose messages are excluded; empty for none.
    /// </param>
    /// <param name="searchQuery">
    /// The text (not query syntax).
    /// </param>
    /// <param name="searchField">
    /// The search field.
    /// </param>
    /// <param name="maxResults">
    /// The maximum number of results.
    /// </param>
    /// <returns>
    /// The messages the current user can see.
    /// </returns>
    private List<SearchMessage> SearchSimilarIndex(
        string filter,
        string searchQuery,
        string searchField,
        int maxResults)
    {
        if (searchQuery.Replace("*", string.Empty).Replace("?", string.Empty).IsNotSet())
        {
            return [];
        }

        // Insert forum access here
        var userAccessList = this.GetRepository<VAccess>().Get(v => v.UserID == BoardContext.Current.PageUserID);

        var searcher = this.GetSearcher();

        if (searcher == null)
        {
            return [];
        }

        try
        {
            var booleanFilter = new BooleanFilter
                                    {
                                        new FilterClause(new TermsFilter(new Term("TopicId", filter)), Occur.MUST_NOT)
                                    };

            var hitsLimit = this.Get<BoardSettings>().ReturnSearchMax;

            // the input is a plain topic title, not query syntax: build the (OR) query from the analyzed
            // words directly. The QueryParser would throw a ParseException for special characters (e.g. the
            // ':' in a time) and always throws an internal IOException ("read past eof") on every topic view
            var query = new QueryBuilder(this.standardAnalyzer).CreateBooleanQuery(searchField, searchQuery);

            if (query == null)
            {
                // only stop words
                return [];
            }

            var hits = filter.IsSet()
                           ? searcher.Search(query, booleanFilter, hitsLimit).ScoreDocs
                           : searcher.Search(query, hitsLimit).ScoreDocs;

            return this.MapSearchToDataList(searcher, hits, userAccessList, maxResults);
        }
        finally
        {
            this.searcherManager.Release(searcher);
        }
    }

    /// <summary>
    /// Queues a change of the index, an error is logged.
    /// </summary>
    /// <param name="write">Writes the change.</param>
    /// <returns>A task that completes when the change is committed (<see langword="true"/>) or failed.</returns>
    private Task<bool> Enqueue(Action<IndexWriter> write)
    {
        // the logger of the request, the worker writes after the request has ended
        var logger = this.Get<ILogger<Search>>();

        var task = this.queue.Enqueue(
            write,
            ex =>
            {
                if (ex is SearchIndexNotWritableException)
                {
                    logger.Error(ex, ex.Message);
                }
                else
                {
                    logger.Log(null, this, ex);
                }
            });

        this.lastWrite = task;

        return task;
    }

    /// <summary>
    /// Creates the search index folder if needed and checks that files can be created in it.
    /// </summary>
    /// <exception cref="SearchIndexNotWritableException">
    /// The folder can't be created or written by the user the forum runs as.
    /// </exception>
    private static void EnsureSearchIndexFolderIsWritable(string searchIndexFolder)
    {
        try
        {
            System.IO.Directory.CreateDirectory(searchIndexFolder);

            // the index writer creates the write lock and the index files in the folder
            var testFile = Path.Combine(searchIndexFolder, $"write-test-{Guid.NewGuid():N}.tmp");

            using (new FileStream(testFile, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose))
            {
                // the file is only created to check the write access, it is deleted when it is closed
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            throw new SearchIndexNotWritableException(
                $"The search index folder \"{searchIndexFolder}\" cannot be written by the user \"{Environment.UserName}\" the forum runs as ({ex.Message}). Grant this user write access to the folder (and to its parent folder, if the folder does not exist yet). Until then new and changed posts are not added to the search index.",
                ex);
        }
    }

    /// <summary>
    /// Parses <see cref="int"/> values that are indexed as plain strings (e.g. via <see cref="StringField"/>).
    /// Replaces the obsolete <see cref="FieldCache.DEFAULT_INT32_PARSER"/>.
    /// </summary>
    private sealed class StringInt32Parser : FieldCache.IInt32Parser
    {
        /// <summary>
        /// The singleton instance (required so the field cache can be reused).
        /// </summary>
        public readonly static StringInt32Parser Instance = new();

        /// <summary>
        /// Parses the term to an <see cref="int"/>.
        /// </summary>
        /// <param name="term">The term.</param>
        /// <returns>Returns the parsed value.</returns>
        public int ParseInt32(BytesRef term)
        {
            return int.Parse(term.Utf8ToString(), System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Gets the terms enumerator.
        /// </summary>
        /// <param name="terms">The terms.</param>
        /// <returns>Returns the terms enumerator.</returns>
        public TermsEnum GetTermsEnum(Terms terms)
        {
            return terms.GetEnumerator();
        }
    }

    /// <summary>
    /// The searcher of an index folder that all requests share. It is refreshed when the queue of the folder has
    /// written a batch, and every few seconds for changes of others (reading the generation of the index costs
    /// about as much as a search).
    /// </summary>
    /// <param name="manager">The searcher manager.</param>
    /// <param name="commits">The number of batches the queue had written when the searcher was opened.</param>
    private sealed class SharedSearcher(SearcherManager manager, long commits)
    {
        /// <summary>
        /// The number of batches of the queue that the searcher reads.
        /// </summary>
        private long commits = commits;

        /// <summary>
        /// The time of the last refresh (<see cref="Environment.TickCount64"/>).
        /// </summary>
        private long refreshed = Environment.TickCount64;

        /// <summary>
        /// Gets the searcher manager.
        /// </summary>
        public SearcherManager Manager { get; } = manager;

        /// <summary>
        /// Refreshes the searcher if the queue has written since the last refresh, or after the check interval.
        /// </summary>
        /// <param name="queueCommits">The number of batches the queue has written.</param>
        public void Refresh(long queueCommits)
        {
            var now = Environment.TickCount64;

            if (queueCommits == Interlocked.Read(ref this.commits)
                && now - Interlocked.Read(ref this.refreshed) < SearcherCheckInterval)
            {
                return;
            }

            this.Manager.MaybeRefreshBlocking();

            Interlocked.Exchange(ref this.commits, queueCommits);
            Interlocked.Exchange(ref this.refreshed, now);
        }
    }
}