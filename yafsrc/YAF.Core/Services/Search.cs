/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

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
using YAF.Types.Constants;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The YAF Search Functions
/// </summary>
/// <seealso cref="ISearch" />
/// <seealso cref="YAF.Types.Interfaces.IHaveServiceLocator" />
public class Search : ISearch, IHaveServiceLocator, IDisposable
{
    /// <summary>
    /// How long a writer waits for the lock of the index that another writer holds (milliseconds).
    /// </summary>
    private const long WriteLockTimeout = 10000;

    /// <summary>
    /// the Search Version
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
    private readonly static string SearchIndexFolder = Path.Combine(
        AppDomain.CurrentDomain.GetData("DataDirectory").ToString(),
        "search_index");

    /// <summary>
    /// The standardAnalyzer.
    /// </summary>
    private readonly StandardAnalyzer standardAnalyzer;

    /// <summary>
    /// The indexWriter.
    /// </summary>
    private IndexWriter indexWriter;

    /// <summary>
    /// The searcher manager.
    /// </summary>
    private SearcherManager searcherManager;

    /// <summary>
    /// Initializes a new instance of the <see cref="Services.Search" /> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public Search(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;

        this.standardAnalyzer = new StandardAnalyzer(MatchVersion);
    }

    /// <summary>
    /// Gets the ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; }

    /// <summary>
    /// Gets the writer.
    /// </summary>
    private IndexWriter Writer
    {
        get
        {
            if (this.indexWriter is { IsClosed: false })
            {
                return this.indexWriter;
            }

            // the lock file is never deleted: it is the lock of a writer that is still open (another request or the search
            // index task), the native lock of a writer that was not closed ends with its process
            var writer = new IndexWriter(FSDirectory.Open(SearchIndexFolder), this.CreateWriterConfig());

            Thread.MemoryBarrier();
            this.indexWriter = writer;

            return this.indexWriter;
        }
    }

    /// <summary>
    /// Gets a value indicating whether the search index exists and can be opened (a damaged index has to be created
    /// again like a missing one).
    /// </summary>
    public bool IndexExists
    {
        get
        {
            try
            {
                using var directory = FSDirectory.Open(SearchIndexFolder);
                using var reader = DirectoryReader.Open(directory);

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }

    /// <summary>
    /// The configuration of a writer: it waits for the lock of another writer.
    /// </summary>
    /// <returns>The configuration.</returns>
    private IndexWriterConfig CreateWriterConfig()
    {
        return new IndexWriterConfig(MatchVersion, this.standardAnalyzer) { WriteLockTimeout = WriteLockTimeout };
    }

    /// <summary>
    /// Optimizes the Search Index
    /// </summary>
    public void Optimize()
    {
        try
        {
            var writer = this.indexWriter;

            if (writer == null || writer.IsClosed)
            {
                return;
            }

            writer.Flush(true, true);
            writer.Commit();
            this.Dispose();
        }
        catch (Exception ex)
        {
            // e.g. the disk is full
            this.Get<ILoggerService>().Log(null, this, ex);

            this.Dispose();
        }
    }

    /// <summary>
    /// Clears the search Index. A damaged index is created again.
    /// </summary>
    /// <returns>
    /// Returns if clearing was successful
    /// </returns>
    public bool ClearSearchIndex()
    {
        try
        {
            if (!this.IndexExists)
            {
                this.CreateIndex();
            }

            this.Writer.DeleteAll();
            this.Writer.Commit();
        }
        catch (Exception ex)
        {
            this.Get<ILoggerService>().Log(null, this, ex);

            return false;
        }
        finally
        {
            this.Dispose();
        }

        return true;
    }

    /// <summary>
    /// Creates an empty index. The files with the list of the segments of a damaged index are deleted before: a new
    /// index can't be created if one of them can't be read (the other files are deleted with the new index).
    /// </summary>
    private void CreateIndex()
    {
        using var directory = FSDirectory.Open(SearchIndexFolder);

        using (var writeLock = directory.MakeLock(IndexWriter.WRITE_LOCK_NAME))
        {
            if (!writeLock.Obtain(WriteLockTimeout))
            {
                throw new LockObtainFailedException($"Index locked for write: {writeLock}");
            }

            directory.ListAll().Where(file => file.StartsWith("segments", StringComparison.Ordinal))
                .ForEach(file => directory.DeleteFile(file));
        }

        var config = this.CreateWriterConfig();
        config.OpenMode = OpenMode.CREATE;

        using var writer = new IndexWriter(directory, config);

        writer.Commit();
    }

    /// <summary>
    /// Delete Search Index Record by Message Id.
    /// </summary>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    public void DeleteSearchIndexRecordByMessageId(int messageId)
    {
        // remove older index entry
        var searchQuery = new TermQuery(new Term("MessageId", messageId.ToString()));

        this.Writer.DeleteDocuments(searchQuery);

        this.Optimize();
    }

    /// <summary>
    /// Delete Search Index Record by Topic Id.
    /// </summary>
    /// <param name="topicId">
    /// The topic Id.
    /// </param>
    public void DeleteSearchIndexRecordByTopicId(int topicId)
    {
        // remove older index entry
        var searchQuery = new TermQuery(new Term("TopicId", topicId.ToString()));

        this.Writer.DeleteDocuments(searchQuery);

        this.Optimize();
    }

    /// <summary>
    /// Adds the search index
    /// </summary>
    /// <param name="messageList">
    /// The message list.
    /// </param>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    public Task AddSearchIndexAsync(IEnumerable<SearchMessage> messageList)
    {
        try
        {
            messageList.ForEach(message => this.UpdateSearchIndexItemAsync(message).ConfigureAwait(true));

            // an error (e.g. the disk is full) is thrown: the search index task does the update again
            this.indexWriter?.Commit();
        }
        finally
        {
            this.Dispose();
        }

        return Task.CompletedTask;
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

        // the same fields for a new and an updated item (an update lost the tags of the topic)
        return
        [
            new StringField("MessageId", message.MessageId.ToString(), Field.Store.YES),
            new TextField("Message", text ?? string.Empty, Field.Store.YES),
            new StoredField("Flags", message.Flags.ToString()),
            new StoredField("Posted", message.Posted ?? string.Empty),
            new StringField("UserId", message.UserId.ToString(), Field.Store.YES),
            new StringField("TopicId", message.TopicId.ToString(), Field.Store.YES),
            new TextField("Topic", message.Topic ?? string.Empty, Field.Store.YES),
            new TextField("TopicTags", message.TopicTags ?? string.Empty, Field.Store.YES),
            new StringField("ForumName", message.ForumName ?? string.Empty, Field.Store.YES),
            new StringField("ForumId", message.ForumId.ToString(), Field.Store.YES),
            new TextField("Author", name, Field.Store.YES),
            new TextField("AuthorDisplay", userDisplayName, Field.Store.YES),
            new StoredField("AuthorStyle", userStyle),
            new TextField("Description", description, Field.Store.YES)
        ];
    }

    /// <summary>
    /// The add search index item.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    public void AddSearchIndexItem(SearchMessage message)
    {
        try
        {
            var doc = this.CreateDocument(message);

            try
            {
                this.Writer.AddDocument(doc);
            }
            catch (OutOfMemoryException)
            {
                this.DisposeWriter();
                this.Writer.AddDocument(doc);
            }
        }
        finally
        {
            this.Optimize();
        }
    }

    /// <summary>
    /// Updates the Search Index Item or if not found adds it.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="dispose">
    /// Dispose IndexWriter after updating?
    /// </param>
    public void UpdateSearchIndexItem(SearchMessage message, bool dispose = false)
    {
        try
        {
            var doc = this.CreateDocument(message);

            try
            {
                this.Writer.UpdateDocument(
                    new Term("MessageId", message.MessageId.Value.ToString()),
                    doc,
                    this.standardAnalyzer);
            }
            catch (Exception)
            {
                this.DisposeWriter();
                this.Writer.UpdateDocument(
                    new Term("MessageId", message.MessageId.Value.ToString()),
                    doc,
                    this.standardAnalyzer);
            }
        }
        finally
        {
            if (dispose)
            {
                this.Optimize();
            }
        }
    }

    /// <summary>
    /// Only Get Number of Search Results (Hits)
    /// </summary>
    /// <param name="input">
    /// The input.
    /// </param>
    /// <returns>
    /// The <see cref="int"/>.
    /// </returns>
    public int CountHits(string input)
    {
        var searcher = this.GetSearcher();

        if (searcher == null)
        {
            return 0;
        }

        var parser = new QueryParser(MatchVersion, "Message", this.standardAnalyzer);
        var query = ParseQuery(input, parser);

        return searcher.Search(query, null, 1000).TotalHits;
    }

    /// <summary>
    /// Searches for similar words
    /// </summary>
    /// <param name="filter">
    /// The filter.
    /// </param>
    /// <param name="input">
    /// The input.
    /// </param>
    /// <param name="fieldName">
    /// Name of the field.
    /// </param>
    /// <returns>
    /// Returns the list of search results.
    /// </returns>
    public List<SearchMessage> SearchSimilar(string filter, string input, string fieldName = "")
    {
        return input.IsNotSet()
                   ? []
                   : this.SearchSimilarIndex(filter, input, fieldName);
    }

    /// <summary>
    /// Searches the paged.
    /// </summary>
    /// <param name="totalHits">The total hits.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="input">The input.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <param name="fieldName">Name of the field.</param>
    /// <returns>
    /// Returns the search results
    /// </returns>
    public List<SearchMessage> SearchPaged(
        out int totalHits,
        int forumId,
        string input,
        int pageIndex,
        int pageSize,
        string fieldName = "")
    {
        if (input.IsSet())
        {
            try
            {
                return this.SearchIndex(out totalHits, forumId, input, fieldName, pageIndex, pageSize);
            }
            catch (Exception exception)
            {
                this.Get<ILoggerService>().Error(exception, "Search Error");
            }
        }

        totalHits = 0;
        return [];
    }

    /// <summary>
    /// Searches the default.
    /// </summary>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="input">The input.</param>
    /// <param name="fieldName">Name of the field.</param>
    /// <returns>
    /// Returns the search results
    /// </returns>
    public List<SearchMessage> SearchDefault(int forumId, string input, string fieldName = "")
    {
        return input.IsNotSet()
                   ? []
                   : this.SearchIndex(out _, forumId, input, fieldName);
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
    /// Releases unmanaged and - optionally - managed resources.
    /// </summary>
    /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
         this.DisposeWriter();

        this.searcherManager?.Dispose();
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
    /// <param name="excluded">The parts of the content in which nothing is marked.</param>
    /// <returns>
    /// Returns the highlighted text.
    /// </returns>
    private static string GetHighlight(
        Highlighter highlighter,
        Analyzer analyzer,
        string field,
        string fieldContent,
        List<(int Start, int End)> excluded)
    {
        var stream = new SearchHighlightFilter(
            MatchVersion,
            analyzer.GetTokenStream(field, new StringReader(fieldContent)),
            excluded);

        // null if nothing is found in the field
        return highlighter.GetBestFragment(stream, fieldContent) ?? string.Empty;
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
    /// The update search index item async.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="dispose">
    /// The dispose.
    /// </param>
    /// <returns>
    /// The <see cref="Task"/>.
    /// </returns>
    private Task UpdateSearchIndexItemAsync(SearchMessage message, bool dispose = false)
    {
        try
        {
            // the same document as a single add or update (without the hidden content of the post)
            var doc = this.CreateDocument(message);

            try
            {
                this.Writer.UpdateDocument(
                    new Term("MessageId", message.MessageId.Value.ToString()),
                    doc,
                    this.standardAnalyzer);
            }
            catch (Exception ex)
            {
                this.Get<ILoggerService>().Log(null, this, ex);
                this.DisposeWriter();
                this.Writer.UpdateDocument(
                    new Term("MessageId", message.MessageId.Value.ToString()),
                    doc,
                    this.standardAnalyzer);
            }
        }
        finally
        {
            if (dispose)
            {
                this.Optimize();
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>
    /// The get searcher.
    /// </summary>
    /// <returns>
    /// The <see cref="IndexSearcher"/>.
    /// </returns>
    private IndexSearcher GetSearcher()
    {
        if (!DirectoryReader.IndexExists(FSDirectory.Open(SearchIndexFolder)))
        {
            return null;
        }

        // the manager of the previous search (its searcher was released), it keeps the index files open
        this.searcherManager?.Dispose();

        this.searcherManager = null;

        try
        {
            // the writer is disposed after the index was optimized (e.g. a search after a new post with the same instance)
            this.searcherManager = this.indexWriter is { IsClosed: false }
                                       ? new SearcherManager(this.indexWriter, false, null)
                                       : new SearcherManager(FSDirectory.Open(SearchIndexFolder), null);
        }
        catch (IOException ex)
        {
            // the index is damaged: nothing is found until the search index task creates it again
            this.Get<ILoggerService>().Log(null, this, ex);

            return null;
        }

        this.searcherManager.MaybeRefreshBlocking();

        return this.searcherManager.Acquire();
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
        var forumId = doc.Get("ForumId").ToType<int>();

        if (!userAccessList.Any() || !userAccessList.Exists(v => v.ForumID == forumId && v.ReadAccess > 0))
        {
            return null;
        }

        // posts that wait for approval (e.g. spam) or are deleted only for the moderators of the forum
        if (IsHiddenPost(doc) && !userAccessList.Exists(v => v.ForumID == forumId && v.ModeratorAccess > 0))
        {
            return null;
        }

        // the results are shown as html (also by javascript): the texts are encoded
        return new SearchMessage
                   {
                       Topic = HttpUtility.HtmlEncode(doc.Get("Topic")),
                       TopicId = doc.Get("TopicId").ToType<int>(),
                       TopicUrl = this.Get<LinkBuilder>().GetTopicLink(doc.Get("TopicId").ToType<int>(), doc.Get("Topic")),
                       Posted = doc.Get("Posted"),
                       UserId = doc.Get("UserId").ToType<int>(),
                       UserName = HttpUtility.HtmlEncode(doc.Get("Author")),
                       UserDisplayName = HttpUtility.HtmlEncode(doc.Get("AuthorDisplay")),
                       ForumName = doc.Get("ForumName"),
                       ForumUrl = this.Get<LinkBuilder>().GetForumLink(
                           doc.Get("ForumId").ToType<int>(),
                           doc.Get("ForumName")),
                       UserStyle = doc.Get("AuthorStyle")
                   };
    }

    /// <summary>
    /// Maps the search document to data.
    /// </summary>
    /// <param name="highlighter">The highlighter.</param>
    /// <param name="analyzer">The analyzer.</param>
    /// <param name="doc">The document.</param>
    /// <param name="userAccessList">The user access list.</param>
    /// <returns>
    /// Returns the Search Message
    /// </returns>
    private SearchMessage MapSearchDocumentToData(
        Highlighter highlighter,
        Analyzer analyzer,
        Document doc,
        List<VAccess> userAccessList)
    {
        var forumId = doc.Get("ForumId").ToType<int>();

        if (!userAccessList.Any() || !userAccessList.Exists(v => v.ForumID == forumId && v.ReadAccess > 0))
        {
            return null;
        }

        // posts that wait for approval (e.g. spam) or are deleted only for the moderators of the forum
        if (IsHiddenPost(doc) && !userAccessList.Exists(v => v.ForumID == forumId && v.ModeratorAccess > 0))
        {
            return null;
        }

        var flags = doc.Get("Flags").ToType<int>();
        var messageFlags = new MessageFlags(flags);

        var message = doc.Get("Message");

        try
        {
            message = GetHighlight(
                highlighter,
                analyzer,
                "Message",
                message,
                SearchHighlightRanges.Get(message, messageFlags.IsHtml));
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

        var formattedMessage = this.Get<IFormatMessage>().Format(
            doc.Get("MessageId").ToType<int>(),
            message,
            messageFlags);

        formattedMessage = this.Get<IBBCode>().FormatMessageWithCustomBBCode(
            formattedMessage,
            messageFlags,
            doc.Get("UserId").ToType<int>(),
            doc.Get("MessageId").ToType<int>());

        message = ReplaceHighlightMarkers(formattedMessage);

        string topic;

        // the results are shown as html by javascript: the texts are encoded (the highlight adds its own html)
        var encodedTopic = HttpUtility.HtmlEncode(doc.Get("Topic"));

        try
        {
            topic = ReplaceHighlightMarkers(GetHighlight(highlighter, analyzer, "Topic", encodedTopic, []));
        }
        catch (Exception)
        {
            topic = encodedTopic;
        }

        string posted;

        // the time is stored in the invariant culture (not the one of the user, e.g. German could not read it)
        if (DateTime.TryParse(
                doc.Get("Posted"),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out var postedDateTime))
        {
            posted = this.Get<BoardSettings>().ShowRelativeTime
                         ? postedDateTime.ToRelativeTime()
                         : this.Get<IDateTimeService>().Format(DateTimeFormat.BothTopic, postedDateTime);
        }
        else
        {
            posted = doc.Get("Posted");
        }

        return new SearchMessage
                   {
                       MessageId = doc.Get("MessageId").ToType<int>(),
                       Message = message,
                       Flags = flags,
                       Posted = posted,
                       UserName = HttpUtility.HtmlEncode(doc.Get("Author")),
                       UserId = doc.Get("UserId").ToType<int>(),
                       TopicId = doc.Get("TopicId").ToType<int>(),
                       Topic = topic.IsSet() ? topic : encodedTopic,
                       TopicTags = HttpUtility.HtmlEncode(doc.Get("TopicTags")),
                       ForumId = doc.Get("ForumId").ToType<int>(),
                       Description = HttpUtility.HtmlEncode(doc.Get("Description")),
                       TopicUrl =
                           this.Get<LinkBuilder>().GetTopicLink(
                               doc.Get("TopicId").ToType<int>(),
                              doc.Get("Topic")),
                       MessageUrl =
                           this.Get<LinkBuilder>().GetLink(
                               ForumPages.Posts,
                               new
                                   {
                                       m = doc.Get("MessageId").ToType<int>(),
                                       name = doc.Get("Topic")
                                   }),
                       ForumUrl =
                           this.Get<LinkBuilder>().GetForumLink(
                               doc.Get("ForumId").ToType<int>(),
                               doc.Get("ForumName")),
                       UserDisplayName = HttpUtility.HtmlEncode(doc.Get("AuthorDisplay")),
                       ForumName = HttpUtility.HtmlEncode(doc.Get("ForumName")),
                       UserStyle = doc.Get("AuthorStyle")
                   };
    }

    /// <summary>
    /// Maps the search to data list.
    /// </summary>
    /// <param name="searcher">The searcher.</param>
    /// <param name="hits">The hits.</param>
    /// <param name="userAccessList">The user access list.</param>
    /// <returns>
    /// Returns the search list
    /// </returns>
    private List<SearchMessage> MapSearchToDataList(
        IndexSearcher searcher,
        IEnumerable<ScoreDoc> hits,
        List<VAccess> userAccessList)
    {
        var results = hits.Select(hit => this.MapSearchDocumentToData(searcher.Doc(hit.Doc), userAccessList))
            .ToList();

        return [.. results.Where(item => item != null).GroupBy(x => x.Topic).Select(y => y.FirstOrDefault())];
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
    /// <param name="totalVisible">The number of the results the user can see.</param>
    /// <returns>
    /// Returns the search list
    /// </returns>
    private List<SearchMessage> MapSearchToDataList(
        Highlighter highlighter,
        Analyzer analyzer,
        IndexSearcher searcher,
        IEnumerable<ScoreDoc> hits,
        int pageIndex,
        int pageSize,
        List<VAccess> userAccessList,
        out int totalVisible)
    {
        var skip = pageSize * pageIndex;

        // the documents the user can see, the posts are only formatted for the shown page (all hits were formatted)
        var visible = hits.Select(hit => searcher.Doc(hit.Doc)).Where(doc => IsVisible(doc, userAccessList))
            .OrderByDescending(doc => doc.Get("MessageId").ToType<int>()).ToList();

        totalVisible = visible.Count;

        return
        [
            .. visible.Skip(skip).Take(pageSize)
                .Select(doc => this.MapSearchDocumentToData(highlighter, analyzer, doc, userAccessList))
                .Where(item => item != null)
        ];
    }

    /// <summary>
    /// Checks if the user can see the post of the document: the forum is readable, posts that wait for approval
    /// (e.g. spam) or are deleted only for the moderators of the forum.
    /// </summary>
    /// <param name="doc">The document.</param>
    /// <param name="userAccessList">The user access list.</param>
    /// <returns>Returns if the post can be shown.</returns>
    private static bool IsVisible(Document doc, List<VAccess> userAccessList)
    {
        var forumId = doc.Get("ForumId").ToType<int>();

        if (!userAccessList.Exists(v => v.ForumID == forumId && v.ReadAccess > 0))
        {
            return false;
        }

        return !IsHiddenPost(doc) || userAccessList.Exists(v => v.ForumID == forumId && v.ModeratorAccess > 0);
    }

    /// <summary>
    /// Checks if the post of a document waits for approval or is deleted.
    /// </summary>
    /// <param name="doc">The document.</param>
    /// <returns>Returns if the post is only shown to moderators.</returns>
    private static bool IsHiddenPost(Document doc)
    {
        // documents of older versions have no flags
        var flagsValue = doc.Get("Flags");

        if (flagsValue.IsNotSet())
        {
            return false;
        }

        var flags = new MessageFlags(flagsValue.ToType<int>());

        return !flags.IsApproved || flags.IsDeleted;
    }

    /// <summary>
    /// Searches the index.
    /// </summary>
    /// <param name="totalHits">The total hits.</param>
    /// <param name="forumId">The forum identifier.</param>
    /// <param name="searchQuery">The search query.</param>
    /// <param name="searchField">The search field.</param>
    /// <param name="pageIndex">Index of the page.</param>
    /// <param name="pageSize">Size of the page.</param>
    /// <returns>
    /// Returns the Search results
    /// </returns>
    private List<SearchMessage> SearchIndex(
        out int totalHits,
        int forumId,
        string searchQuery,
        string searchField = "",
        int pageIndex = 0,
        int pageSize = 1000)
    {
        if (searchQuery.Replace("*", string.Empty).Replace("?", string.Empty).IsNotSet())
        {
            totalHits = 0;
            return [];
        }

        // Insert forum access here
        var userAccessList = this.GetRepository<VAccess>().Get(v => v.UserID == BoardContext.Current.PageUserID);

        // filter forum
        if (forumId > 0)
        {
            userAccessList = userAccessList.FindAll(v => v.ForumID == forumId);
        }

        var searcher = this.GetSearcher();

        if (searcher == null)
        {
            totalHits = 0;
            return [];
        }

        var hitsLimit = this.Get<BoardSettings>().ReturnSearchMax;

        if (hitsLimit == 0)
        {
            hitsLimit = pageSize;
        }

        var analyzer = new StandardAnalyzer(MatchVersion);

        var formatter = new SimpleHTMLFormatter(HighlightStart.ToString(), HighlightEnd.ToString());

        // the whole text: a part of a post would cut its BB codes
        var fragmenter = new NullFragmenter();

        QueryScorer scorer;

        // search by single field
        if (searchField.IsSet())
        {
            var parser = new QueryParser(MatchVersion, searchField, analyzer);
            var query = ParseQuery(searchQuery, parser);
            scorer = new QueryScorer(query);

            var hits = searcher.Search(query, hitsLimit).ScoreDocs;

            var highlighter = new Highlighter(formatter, scorer) { TextFragmenter = fragmenter, MaxDocCharsToAnalyze = int.MaxValue };

            // the number of the results the user can see (the hits of hidden forums and posts were counted)
            var results = this.MapSearchToDataList(
                highlighter,
                analyzer,
                searcher,
                hits,
                pageIndex,
                pageSize,
                userAccessList,
                out totalHits);

            analyzer.Dispose();

            this.searcherManager.Release(searcher);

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

            // sort by date (the message id as number, as text "9" came before "10" and the newest posts were
            // cut off with more hits than "Return Search Max")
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
                if (userAccessList.Any())
                {
                    userAccessList.Where(a => a.ReadAccess == 0).ForEach(
                        access => fil.Add(
                            new FilterClause(
                                new TermsFilter(new Term("ForumId", access.ForumID.ToString())),
                                Occur.MUST_NOT)));
                }
            }

            var hits = searcher.Search(query, fil.Any() ? fil : null, hitsLimit, sort).ScoreDocs;

            var highlighter = new Highlighter(formatter, scorer) { TextFragmenter = fragmenter, MaxDocCharsToAnalyze = int.MaxValue };

            // the number of the results the user can see (the hits of hidden forums and posts were counted)
            var results = this.MapSearchToDataList(
                highlighter,
                analyzer,
                searcher,
                hits,
                pageIndex,
                pageSize,
                userAccessList,
                out totalHits);

            this.searcherManager.Release(searcher);

            return results;
        }
    }

    /// <summary>
    /// Searches for similar words
    /// </summary>
    /// <param name="filter">
    /// The filter.
    /// </param>
    /// <param name="searchQuery">
    /// The search query.
    /// </param>
    /// <param name="searchField">
    /// The search field.
    /// </param>
    /// <returns>
    /// Returns the Search results
    /// </returns>
    private List<SearchMessage> SearchSimilarIndex(
        string filter,
        string searchQuery,
        string searchField)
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

        var booleanFilter = new BooleanFilter
                                {
                                    new(new TermsFilter(new Term("TopicId", filter)), Occur.MUST_NOT)
                                };

        var hitsLimit = this.Get<BoardSettings>().ReturnSearchMax;

        // the input is a plain topic title, not query syntax: build the (OR) query from the analyzed
        // words directly. The QueryParser would throw a ParseException for special characters (e.g. the
        // ':' in a time) and always throws an internal IOException ("read past eof") on every topic view
        var query = new QueryBuilder(this.standardAnalyzer).CreateBooleanQuery(searchField, searchQuery);

        if (query == null)
        {
            // only stop words
            this.searcherManager.Release(searcher);
            return [];
        }

        var hits = filter.IsSet()
                       ? searcher.Search(query, booleanFilter, hitsLimit).ScoreDocs
                       : searcher.Search(query, hitsLimit).ScoreDocs;

        var results = this.MapSearchToDataList(searcher, hits, userAccessList);

        this.searcherManager.Release(searcher);

        return results;
    }

    /// <summary>
    /// The dispose writer.
    /// </summary>
    private void DisposeWriter()
    {
        this.indexWriter?.Dispose();
    }

    /// <summary>
    /// Parses the message id (indexed as text) as number for the sort.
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
}