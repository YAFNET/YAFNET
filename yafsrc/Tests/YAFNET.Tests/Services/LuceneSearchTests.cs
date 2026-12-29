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

namespace YAF.Tests.Services;

using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;

using Autofac;

using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Logging;

using Lucene.Net.Analysis.Standard;
using Lucene.Net.Documents;
using Lucene.Net.Index;
using Lucene.Net.Util;

using NSubstitute;

using YAF.Core.BBCode;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Exceptions;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;
using YAF.Types.Objects;

/// <summary>
/// The real Lucene <see cref="Search"/> service against an index in a temp web root, with forum
/// access read from the access views of the in-memory database.
/// </summary>
[TestFixture]
[NonParallelizable]
public class LuceneSearchTests
{
    private string webRoot;

    private IWebHostEnvironment environment;

    private TestBoardContext board;

    private ILogger<Search> searchLogger;

    private int alice;

    private int eve;

    private int forumA;

    private int forumB;

    private int hiddenForum;

    [SetUp]
    public void SetUp()
    {
        this.webRoot = Path.Combine(Path.GetTempPath(), $"yaf-search-{Guid.NewGuid():N}");
        Directory.CreateDirectory(this.webRoot);

        this.environment = Substitute.For<IWebHostEnvironment>();
        this.environment.WebRootPath.Returns(Path.Combine(this.webRoot, "wwwroot"));
        this.environment.ContentRootPath.Returns(this.webRoot);

        this.searchLogger = Substitute.For<ILogger<Search>>();
        this.searchLogger.IsEnabled(Arg.Any<LogLevel>()).Returns(true);

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterInstance(this.environment).As<IWebHostEnvironment>();
                b.RegisterInstance(this.searchLogger).As<ILogger<Search>>();

                // the real formatting, it html encodes the message after the highlighting
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(_ => _ => new ProcessReplaceRules());
                b.RegisterType<BBCodeService>().As<IBBCodeService>();
                b.RegisterType<FormatMessage>().As<IFormatMessage>();
                b.RegisterType<BadWordReplace>().As<IBadWordReplace>();
                b.RegisterInstance(Substitute.For<IDateTimeService>()).As<IDateTimeService>();
            },
            useDatabase: true);

        this.board.BoardSettings.ShowRelativeTime = false;
        this.board.BoardSettings.ReturnSearchMax = 100;

        var db = this.board.Database;

        this.alice = db.AddUser("Alice");
        this.eve = db.AddUser("Eve");

        var category = db.AddCategory();
        this.forumA = db.AddForum("Forum A", category);
        this.forumB = db.AddForum("Forum B", category);
        this.hiddenForum = db.AddForum("Staff", category);

        this.board.GrantAccess(this.alice, this.forumA);
        this.board.GrantAccess(this.alice, this.forumB);
        this.board.LoginAs(this.alice);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();

        // the searchers of the index are shared, they keep the files open
        Search.WaitForPendingWrites(TimeSpan.FromSeconds(10));
        Search.CloseSearchers();

        try
        {
            Directory.Delete(this.webRoot, true);
        }
        catch (IOException)
        {
            // index files may still be mapped, the temp folder is cleaned up eventually
        }
    }

    [Test]
    [Description("A posted message can be found by its text, with the match highlighted")]
    public async Task Add_And_Search_Test()
    {
        this.Index(1, 10, this.forumA, "Lucene rocks", "the quick brown fox");

        var (results, total) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        total.Should().Be(1);
        var hit = results.Single();
        hit.MessageId.Should().Be(1);
        hit.TopicId.Should().Be(10);
        hit.ForumId.Should().Be(this.forumA);
        hit.Message.Should().Contain("<mark>fox</mark>");
        hit.ForumUrl.Should().Be($"/forum/{this.forumA}");
    }

    [Test]
    [Description("A post is indexed while another writer (another request or the index task) holds the index for a moment")]
    public async Task Add_Waits_For_Another_Writer_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "the first fox");

        var directory = Lucene.Net.Store.FSDirectory.Open(Path.Combine(this.webRoot, "App_Data", "Search_Data"));
        var analyzer = new StandardAnalyzer(LuceneVersion.LUCENE_48);
        var other = new IndexWriter(directory, new IndexWriterConfig(LuceneVersion.LUCENE_48, analyzer));

        // the other writer is closed a moment later
        var release = Task.Run(
            async () =>
            {
                await Task.Delay(1000);
                other.Dispose();
                analyzer.Dispose();
                directory.Dispose();
            });

        this.Index(2, 10, this.forumA, "Topic", "the second fox");

        await release;

        var (_, total) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        total.Should().Be(2, "the second post is indexed after the other writer is closed");

        this.searchLogger.ReceivedCalls().Where(call => call.GetMethodInfo().Name == nameof(Microsoft.Extensions.Logging.ILogger.Log))
            .Should().BeEmpty("the lock of the other writer is no error");
    }

    [Test]
    [Description("The highlighting of a match survives the BB code formatting of the message")]
    public async Task Highlight_In_Formatted_Message_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "the [b]quick fox[/b] <script>");

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        results.Single().Message.Should().Be("the <strong>quick <mark>fox</mark></strong> &lt;script&gt;");
    }

    [Test]
    [Description("A post of the html editor of older versions is shown formatted in the results, not as encoded html")]
    public async Task Html_Post_In_Results_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "<p>the <b>quick fox</b> &amp; <script>x</script></p>", new MessageFlags { IsHtml = true, IsApproved = true });

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        results.Single().Message.Should().Be("the <strong>quick <mark>fox</mark></strong> &amp; x");
    }

    [TestCase("[quote]a fox[/quote] quote", "quote", "<blockquote", TestName = "Highlight_Quote_Tag_Test")]
    [TestCase("[b]bold[/b] b", "b", "<strong>bold</strong> <mark>b</mark>", TestName = "Highlight_Bold_Tag_Test")]
    [TestCase("[size=5]big[/size] size", "size", "big</span> <mark>size</mark>", TestName = "Highlight_Size_Tag_Test")]
    [TestCase("[color=red]x[/color] red", "red", "<span style=\"color:red\">x</span> <mark>red</mark>", TestName = "Highlight_Color_Value_Test")]
    [TestCase("[color=red]red[/color]", "red", "<span style=\"color:red\"><mark>red</mark></span>", TestName = "Highlight_Color_Text_Test")]
    [TestCase("[code=csharp]var x;[/code] csharp", "csharp", "language-csharp", TestName = "Highlight_Code_Language_Test")]
    [TestCase("see https://example.com/fox and fox", "fox", "href=\"https://example.com/fox\"", TestName = "Highlight_Web_Address_Test")]
    [TestCase("[attach]123[/attach] 123", "123", "[attach]123[/attach] <mark>123</mark>", TestName = "Highlight_Attachment_Id_Test")]
    [TestCase("[userlink]Alice[/userlink] alice", "alice", "[userlink]Alice[/userlink] <mark>alice</mark>", TestName = "Highlight_User_Link_Test")]
    [TestCase("[solved] it works", "solved", "[<mark>solved</mark>] it works", TestName = "Highlight_Text_In_Brackets_Test")]
    [Description("A found word that is also the name or a value of a BB code is only marked in the text, the BB code is still formatted")]
    public async Task Highlight_Keeps_BBCode_Test(string text, string term, string expected)
    {
        this.Index(1, 10, this.forumA, "Topic", text);

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, term, 0, 10);

        results.Single().Message.Should().Contain(expected).And.Contain($"<mark>{term}</mark>")
            .And.NotContain("[/<mark>");
    }

    [Test]
    [Description("A tag of a post of the html editor of older versions is not marked")]
    public async Task Highlight_Keeps_Html_Tags_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "<p><b>bold</b> b</p>", new MessageFlags { IsHtml = true, IsApproved = true });

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "b", 0, 10);

        results.Single().Message.Should().Be("<strong>bold</strong> <mark>b</mark>");
    }

    [Test]
    [Description("The BB codes of a long post are not cut, with any maximum number of results")]
    public async Task Long_Post_Keeps_BBCode_Test()
    {
        this.board.BoardSettings.ReturnSearchMax = 0;

        var filler = string.Concat(Enumerable.Repeat("lorem ipsum ", 6000));

        this.Index(1, 10, this.forumA, "Topic", $"fox [b]{filler}[/b] fox");

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        results.Single().Message.Should().Be($"<mark>fox</mark> <strong>{filler}</strong> <mark>fox</mark>");
    }

    [TestCase("Topic", "the fox", TestName = "Found_Only_In_The_Post_Test")]
    [TestCase("The fox", "text", TestName = "Found_Only_In_The_Title_Test")]
    [Description("A word that is only found in the post or only in the title is no (hidden) error")]
    public async Task Found_In_One_Field_Test(string topic, string text)
    {
        this.Index(1, 10, this.forumA, topic, text);

        var errors = new List<Exception>();

        void OnException(object sender, System.Runtime.ExceptionServices.FirstChanceExceptionEventArgs e)
        {
            if (e.Exception is NullReferenceException)
            {
                errors.Add(e.Exception);
            }
        }

        AppDomain.CurrentDomain.FirstChanceException += OnException;

        try
        {
            var hit = (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item1.Single();

            hit.Topic.Should().Be(topic.Replace("fox", "<mark>fox</mark>"));
            hit.Message.Should().Be(text.Replace("fox", "<mark>fox</mark>"));
        }
        finally
        {
            AppDomain.CurrentDomain.FirstChanceException -= OnException;
        }

        errors.Should().BeEmpty();
    }

    [Test]
    [Description("A match in a code block is highlighted, no marker is left in the code")]
    public async Task Highlight_In_Code_Block_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "[code]var fox = 1;[/code]");

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        results.Single().Message.Should().Contain("<mark>fox</mark>").And.NotContain("[h]").And.NotContain("&lt;mark");
    }

    [Test]
    [Description("A match in the url of a link stays a working link, only its text is highlighted")]
    public async Task Highlight_In_Link_Url_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "[url=https://example.com/fox]the fox[/url]");

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        var message = results.Single().Message;

        message.Should().Contain("href=\"https://example.com/fox\"").And.Contain("the <mark>fox</mark>");
        message.Should().NotContain("").And.NotContain("");
    }

    [Test]
    [Description("A match in the url of an image keeps the image")]
    public async Task Highlight_In_Image_Url_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "[img]https://example.com/fox/image.png[/img]");

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        var message = results.Single().Message;

        message.Should().Contain("src=\"https://example.com/fox/image.png\"").And.NotContain("[img]");
        message.Should().NotContain("").And.NotContain("");
    }

    [Test]
    [Description("Hidden content (hide, hide-reply, hide-thanks, ...) is not indexed: it can't be found and is never in a result")]
    public async Task Hidden_Content_Is_Not_Indexed_Test()
    {
        var hidden = string.Join(" ", Enumerable.Repeat("filler", 80));

        this.Index(
            1,
            10,
            this.forumA,
            "Hidden",
            $"public introduction [hide-reply]{hidden} secretingredient {hidden}[/hide-reply] [hide-thanks]thankword[/hide-thanks] public end");

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "secretingredient", 0, 10);
        results.Should().BeEmpty("the hidden word must not be found");

        (await this.NewSearch().SearchPagedAsync(0, "thankword", 0, 10)).Item1.Should().BeEmpty();

        var (found, _) = await this.NewSearch().SearchPagedAsync(0, "introduction", 0, 10);
        found.Should().ContainSingle().Which.Message.Should().NotContain("secretingredient").And.NotContain("thankword");
    }

    [Test]
    [Description("Search hits in forums without read access are not returned")]
    public async Task Search_Respects_Access_Test()
    {
        this.Index(1, 10, this.forumA, "Public", "secret sauce");
        this.Index(2, 20, this.hiddenForum, "Staff", "secret plans");

        var (results, total) = await this.NewSearch().SearchPagedAsync(0, "secret", 0, 10);
        results.Select(r => r.MessageId).Should().Equal(1);
        total.Should().Be(1, "the hits that can't be seen are not counted (the pager showed empty pages)");

        // a search inside the hidden forum does not tell the number of hits
        (await this.NewSearch().SearchPagedAsync(this.hiddenForum, "secret", 0, 10)).Item2.Should().Be(0);

        this.board.LoginAs(this.eve);
        var (none, noneTotal) = await this.NewSearch().SearchPagedAsync(0, "secret", 0, 10);
        none.Should().BeEmpty();
        noneTotal.Should().Be(0);
    }

    [Test]
    [Description("Posts that are not approved (yet) or deleted are only found by moderators of the forum")]
    public async Task Search_Unapproved_Only_For_Moderators_Test()
    {
        this.Index(1, 10, this.forumA, "Approved", "moderation word");
        this.Index(2, 20, this.forumA, "Waiting", "moderation word", new MessageFlags { IsApproved = false });
        this.Index(3, 30, this.forumA, "Deleted", "moderation word", new MessageFlags { IsApproved = true, IsDeleted = true });

        var (results, total) = await this.NewSearch().SearchPagedAsync(0, "moderation", 0, 10);
        results.Select(r => r.MessageId).Should().Equal(1);
        total.Should().Be(1);

        this.board.GrantAccess(this.alice, this.forumA, TestDatabase.MemberAccess | AccessFlags.Flags.ModeratorAccess);

        var (moderator, _) = await this.NewSearch().SearchPagedAsync(0, "moderation", 0, 10);
        moderator.Select(r => r.MessageId).Should().BeEquivalentTo([1, 2, 3]);
    }

    [Test]
    [Description("Searching inside one forum only returns messages of that forum")]
    public async Task Search_Forum_Filter_Test()
    {
        this.Index(1, 10, this.forumA, "One", "shared word");
        this.Index(2, 20, this.forumB, "Two", "shared word");

        var (results, _) = await this.NewSearch().SearchPagedAsync(this.forumB, "shared", 0, 10);

        results.Select(r => r.MessageId).Should().Equal(2);
    }

    [Test]
    [Description("Results are ordered newest first and paged with a zero based page index")]
    public async Task Search_Paging_Test()
    {
        var search = this.NewSearch();

        for (var i = 1; i <= 5; i++)
        {
            search.UpdateSearchIndexItem(this.Message(i, 100 + i, this.forumA, $"Topic {i}", "paged content"));
        }

        search.Optimize();

        var (first, total) = await this.NewSearch().SearchPagedAsync(0, "paged", 0, 2);
        var (second, _) = await this.NewSearch().SearchPagedAsync(0, "paged", 1, 2);
        var (last, _) = await this.NewSearch().SearchPagedAsync(0, "paged", 2, 2);

        total.Should().Be(5);
        first.Select(r => r.MessageId).Should().Equal(5, 4);
        second.Select(r => r.MessageId).Should().Equal(3, 2);
        last.Select(r => r.MessageId).Should().Equal(1);
    }

    [Test]
    [Description("Grouped by topic each topic is one result (its latest matching post), counted and paged as one")]
    public async Task Search_Group_By_Topic_Test()
    {
        var search = this.NewSearch();

        search.UpdateSearchIndexItem(this.Message(1, 100, this.forumA, "First topic", "grouped content"));
        search.UpdateSearchIndexItem(this.Message(2, 100, this.forumA, "First topic", "grouped content"));
        search.UpdateSearchIndexItem(this.Message(3, 101, this.forumA, "Second topic", "grouped content"));
        search.UpdateSearchIndexItem(this.Message(4, 100, this.forumA, "First topic", "grouped content"));

        search.Optimize();

        var (posts, postsTotal) = await this.NewSearch().SearchPagedAsync(0, "grouped", 0, 10);

        postsTotal.Should().Be(4);
        posts.Select(r => r.MessageId).Should().Equal(4, 3, 2, 1);

        var (topics, topicsTotal) = await this.NewSearch().SearchPagedAsync(0, "grouped", 0, 10, groupByTopic: true);

        topicsTotal.Should().Be(2);
        topics.Select(r => r.MessageId).Should().Equal(4, 3);

        var (secondPage, _) = await this.NewSearch().SearchPagedAsync(0, "grouped", 1, 1, groupByTopic: true);

        secondPage.Select(r => r.MessageId).Should().Equal(3);
    }

    [Test]
    [Description("Message ids are sorted as numbers, not as strings, so newer messages are not cut off")]
    public async Task Search_Sorts_Ids_Numerically_Test()
    {
        this.board.BoardSettings.ReturnSearchMax = 2;

        this.Index(9, 10, this.forumA, "Nine", "sorting");
        this.Index(10, 11, this.forumA, "Ten", "sorting");
        this.Index(11, 12, this.forumA, "Eleven", "sorting");

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "sorting", 0, 10);

        results.Select(r => r.MessageId).Should().Equal(11, 10);
    }

    [Test]
    [Description("A single field search only looks into that field")]
    public async Task Search_Single_Field_Test()
    {
        this.Index(1, 10, this.forumA, "Gardening", "about tomatoes");
        this.Index(2, 20, this.forumA, "Tomatoes", "about gardening");

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "tomatoes", 0, 10, "Topic");

        results.Select(r => r.MessageId).Should().Equal(2);
        results[0].Topic.Should().Be("<mark>Tomatoes</mark>");
    }

    [Test]
    [Description("Author and tags are searched too")]
    public async Task Search_Author_And_Tags_Test()
    {
        var search = this.NewSearch();
        var message = this.Message(1, 10, this.forumA, "Hello", "body");
        message.UserName = "Zebedee";
        message.TopicTags = "astronomy,telescopes";
        await search.AddSearchIndexAsync([message]);

        (await this.NewSearch().SearchPagedAsync(0, "zebedee", 0, 10)).Item1.Should().ContainSingle();
        (await this.NewSearch().SearchPagedAsync(0, "astronomy", 0, 10)).Item1.Should().ContainSingle();
    }

    [Test]
    [Description("Editing a message replaces its index entry")]
    public async Task Update_Replaces_Entry_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "original text");

        this.NewSearch().UpdateSearchIndexItem(this.Message(1, 10, this.forumA, "Topic", "edited text"), true);

        var search = this.NewSearch();
        (await search.SearchPagedAsync(0, "original", 0, 10)).Item2.Should().Be(0);
        (await this.NewSearch().SearchPagedAsync(0, "edited", 0, 10)).Item2.Should().Be(1);
    }

    [Test]
    [Description("Editing a message keeps the topic tags searchable")]
    public async Task Update_Keeps_Topic_Tags_Test()
    {
        var message = this.Message(1, 10, this.forumA, "Topic", "text");
        message.TopicTags = "astronomy";
        this.NewSearch().AddSearchIndexItem(message);

        message.Message = "edited text";
        this.NewSearch().UpdateSearchIndexItem(message, true);

        (await this.NewSearch().SearchPagedAsync(0, "astronomy", 0, 10)).Item1.Should().ContainSingle();
    }

    [Test]
    [Description("Saving a post doesn't wait for the search index: the change is written in the background, also while another writer holds the index")]
    public async Task Add_Does_Not_Wait_For_The_Index_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "the first fox");

        var directory = Lucene.Net.Store.FSDirectory.Open(Path.Combine(this.webRoot, "App_Data", "Search_Data"));
        var analyzer = new StandardAnalyzer(LuceneVersion.LUCENE_48);
        var other = new IndexWriter(directory, new IndexWriterConfig(LuceneVersion.LUCENE_48, analyzer));

        try
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();

            var search = this.board.Create<Search>();
            search.AddSearchIndexItem(this.Message(2, 10, this.forumA, "Topic", "the second fox"));
            search.UpdateSearchIndexItem(this.Message(1, 10, this.forumA, "Topic", "the edited fox"), true);
            search.DeleteSearchIndexRecordByMessageId(3);
            search.Dispose();

            watch.ElapsedMilliseconds.Should().BeLessThan(1000, "the other writer holds the index for 2 seconds");

            await Task.Delay(2000);
        }
        finally
        {
            other.Dispose();
            analyzer.Dispose();
            directory.Dispose();
        }

        (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item2.Should().Be(2);
        this.NewSearch().CountHits("edited").Should().Be(1);
    }

    [Test]
    [Description("When the application stops it waits for the changes in the queue (at most the timeout)")]
    public void Wait_For_Pending_Writes_Test()
    {
        var search = this.board.Create<Search>();
        search.AddSearchIndexItem(this.Message(1, 10, this.forumA, "Topic", "the pending fox"));
        search.Dispose();

        Search.WaitForPendingWrites(TimeSpan.FromSeconds(30)).Should().BeTrue();

        using var directory = Lucene.Net.Store.FSDirectory.Open(Path.Combine(this.webRoot, "App_Data", "Search_Data"));
        using var reader = DirectoryReader.Open(directory);
        reader.NumDocs.Should().Be(1);
    }

    [Test]
    [Description("The changes of several requests are written in the order they were made")]
    public void Changes_Are_Written_In_Order_Test()
    {
        for (var i = 1; i <= 20; i++)
        {
            var search = this.board.Create<Search>();
            search.AddSearchIndexItem(this.Message(i, 10 + i % 2, this.forumA, "Topic", "ordered fox"));
            search.UpdateSearchIndexItem(this.Message(i, 10 + i % 2, this.forumA, "Topic", "ordered fox again"));

            if (i % 2 == 0)
            {
                search.DeleteSearchIndexRecordByMessageId(i);
            }

            search.Dispose();
        }

        // the odd messages are in topic 11, the even ones are deleted
        this.board.Create<Search>().DeleteSearchIndexRecordByTopicId(11);

        this.NewSearch().CountHits("fox").Should().Be(0);

        this.board.Create<Search>().AddSearchIndexItem(this.Message(99, 12, this.forumA, "Topic", "last fox"));

        this.NewSearch().CountHits("fox").Should().Be(1);
    }

    [Test]
    [Description("Messages without topic tags can be added to the index")]
    public void Add_Without_Tags_Test()
    {
        var message = this.Message(1, 10, this.forumA, "Topic", "text");
        message.TopicTags = null;

        this.NewSearch().Invoking(s => s.AddSearchIndexItem(message)).Should().NotThrow();
        this.NewSearch().CountHits("text").Should().Be(1);
    }

    [Test]
    [Description("Deleting by message or topic removes the entries")]
    public void Delete_Test()
    {
        this.Index(1, 10, this.forumA, "One", "delete me");
        this.Index(2, 10, this.forumA, "One", "delete me too");
        this.Index(3, 20, this.forumA, "Two", "delete me later");

        this.NewSearch().CountHits("delete").Should().Be(3);

        this.NewSearch().DeleteSearchIndexRecordByMessageId(3);
        this.NewSearch().CountHits("delete").Should().Be(2);

        this.NewSearch().DeleteSearchIndexRecordByTopicId(10);
        this.NewSearch().CountHits("delete").Should().Be(0);
    }

    [Test]
    [Description("Clearing the index removes everything")]
    public void Clear_Test()
    {
        this.Index(1, 10, this.forumA, "One", "content");

        var search = this.NewSearch();
        search.ClearSearchIndex().Should().BeTrue();
        search.Optimize();

        this.NewSearch().CountHits("content").Should().Be(0);
    }

    [Test]
    [Description("Without an index nothing is found and nothing throws")]
    public async Task No_Index_Test()
    {
        var search = this.NewSearch();

        search.CountHits("anything").Should().Be(0);
        search.SearchSimilar(string.Empty, "anything", "Topic").Should().BeEmpty();
        (await search.SearchPagedAsync(0, "anything", 0, 10)).Item2.Should().Be(0);
        search.Invoking(s => s.Optimize()).Should().NotThrow();
    }

    [Test]
    [Description("Empty and wildcard only input returns no results")]
    public async Task Empty_Input_Test()
    {
        this.Index(1, 10, this.forumA, "One", "content");
        var search = this.NewSearch();

        (await search.SearchPagedAsync(0, string.Empty, 0, 10)).Item2.Should().Be(0);
        (await search.SearchPagedAsync(0, "*?", 0, 10)).Item2.Should().Be(0);
        (await search.SearchDefaultAsync(0, null)).Item2.Should().Be(0);
        search.SearchSimilar(string.Empty, string.Empty).Should().BeEmpty();
        search.SearchSimilar(string.Empty, "**").Should().BeEmpty();
    }

    [Test]
    [Description("Invalid query syntax is escaped instead of failing")]
    public async Task Invalid_Syntax_Test()
    {
        this.Index(1, 10, this.forumA, "Brackets", "foo bar");

        var (results, _) = await this.NewSearch().SearchPagedAsync(0, "foo AND (", 0, 10);

        results.Should().ContainSingle();
        this.NewSearch().CountHits("bar)").Should().Be(1);
    }

    [Test]
    [Description("The default search returns all results on the first page")]
    public async Task Search_Default_Test()
    {
        this.Index(1, 10, this.forumA, "One", "default search");

        var (results, total) = await this.NewSearch().SearchDefaultAsync(0, "default");

        total.Should().Be(1);
        results.Should().ContainSingle();
    }

    [Test]
    [Description("Similar topics exclude the current topic and are grouped by topic")]
    public void Search_Similar_Test()
    {
        this.Index(1, 10, this.forumA, "Bread baking", "a");
        this.Index(2, 20, this.forumA, "Baking bread at home", "b");
        this.Index(3, 20, this.forumA, "Baking bread at home", "c");
        this.Index(4, 30, this.hiddenForum, "Bread for staff", "d");

        var similar = this.NewSearch().SearchSimilar("10", "bread", "Topic");

        similar.Select(s => s.TopicId).Should().Equal(20);
        similar[0].TopicUrl.Should().NotBeNull();

        this.NewSearch().SearchSimilar(string.Empty, "bread", "Topic").Select(s => s.TopicId).Should()
            .BeEquivalentTo([10, 20]);
    }

    [Test]
    [Description("The similar topics of a topic page stop at the number of topics that are shown")]
    public void Search_Similar_Max_Results_Test()
    {
        this.Index(1, 10, this.forumA, "Bread baking", "a");
        this.Index(2, 20, this.forumA, "Baking bread at home", "b");
        this.Index(3, 30, this.forumA, "Bread for everyone", "c");

        var search = this.NewSearch();

        search.SearchSimilar(string.Empty, "bread", "Topic", 2).Should().HaveCount(2);
        search.SearchSimilar(string.Empty, "bread", "Topic", 0).Should().BeEmpty();
        search.SearchSimilar(string.Empty, "bread", "Topic").Should().HaveCount(3);
    }

    [Test]
    [Description("The searcher of the index is shared by the instances and released after each search (a new reader was opened for every search); a change is found by the next search")]
    public void Searcher_Is_Shared_Test()
    {
        this.Index(1, 10, this.forumA, "Bread baking", "fresh bread");

        var first = this.NewSearch();
        var second = this.NewSearch();

        first.CountHits("bread").Should().Be(1);
        var reader = CurrentReader();
        var references = reader.RefCount;

        second.CountHits("bread").Should().Be(1);
        second.SearchSimilar(string.Empty, "bread", "Topic").Should().HaveCount(1);
        first.CountHits("bread").Should().Be(1);

        CurrentReader().Should().BeSameAs(reader);
        reader.RefCount.Should().Be(references, "every search released the searcher");

        this.Index(2, 20, this.forumA, "Baking bread at home", "more bread");

        second.CountHits("bread").Should().Be(2);
        CurrentReader().Should().NotBeSameAs(reader);
    }

    /// <summary>
    /// Gets the reader of the shared searcher of the index (it is acquired and released again).
    /// </summary>
    /// <returns>The reader.</returns>
    private static IndexReader CurrentReader()
    {
        var searchers = (System.Collections.IDictionary)typeof(Search)
            .GetField("Searchers", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .GetValue(null)!;

        searchers.Count.Should().Be(1);

        var shared = searchers.Values.Cast<object>().Single();
        var manager = (Lucene.Net.Search.SearcherManager)shared.GetType().GetProperty("Manager")!.GetValue(shared)!;
        var searcher = manager.Acquire();

        try
        {
            return searcher.IndexReader;
        }
        finally
        {
            manager.Release(searcher);
        }
    }

    [Test]
    [Description("The hits of the similar topics are posts: the links are built only for the first post of a topic (every topic page built two links for each of up to 1000 hits)")]
    public void Search_Similar_Builds_Links_Once_Per_Topic_Test()
    {
        for (var id = 1; id <= 30; id++)
        {
            this.Index(id, id <= 20 ? 20 : 30, this.forumA, id <= 20 ? "Baking bread at home" : "Bread for everyone", $"post {id}");
        }

        var search = this.NewSearch();
        this.board.LinkBuilder.ClearReceivedCalls();

        search.SearchSimilar(string.Empty, "bread", "Topic").Select(s => s.TopicId).Should().BeEquivalentTo([20, 30]);

        this.board.LinkBuilder.ReceivedCalls().Count(c => c.GetMethodInfo().Name == nameof(ILinkBuilder.GetTopicLink))
            .Should().Be(2);
    }

    [Test]
    [Description("Similar topics treat the title as plain text: query syntax characters and operator words do not throw")]
    public void Search_Similar_Title_With_Query_Syntax_Test()
    {
        this.Index(1, 10, this.forumA, "Auto Created Test Topic - 12.09.2025 11:55:58", "a");
        this.Index(2, 20, this.forumA, "Test Topic", "b");

        var search = this.NewSearch();

        search.SearchSimilar("10", "Auto Created Test Topic - 12.09.2025 11:55:58", "Topic").Select(s => s.TopicId)
            .Should().Equal(20);

        search.Invoking(s => s.SearchSimilar(string.Empty, "Topic: (test] AND", "Topic")).Should().NotThrow();
        search.Invoking(s => s.SearchSimilar(string.Empty, "NOT", "Topic")).Should().NotThrow();

        // only stop words: no query, no results
        search.SearchSimilar(string.Empty, "the and of", "Topic").Should().BeEmpty();

        // the searcher is released on that path too
        search.SearchSimilar("10", "test", "Topic").Select(s => s.TopicId).Should().Equal(20);
    }

    [Test]
    [Description("The results are shown with javascript (innerHTML): topic, description, tags and forum name are html encoded, the highlighting stays html")]
    public async Task Results_Are_Html_Encoded_Test()
    {
        const string evilTopic = "Cake <img src=x onerror=alert(1) x";

        var search = this.NewSearch();
        var message = this.Message(1, 10, this.forumA, evilTopic, "cake recipe");
        message.Description = "<b>bold</b>";
        message.TopicTags = "<i>tag</i>";
        message.ForumName = "Q&A <beta>";
        await search.AddSearchIndexAsync([message]);

        var hit = (await this.NewSearch().SearchPagedAsync(0, "cake", 0, 10)).Item1.Single();

        hit.Topic.Should().NotContain("<img").And.Contain("&lt;img").And.Contain("<mark>Cake</mark>");
        hit.Description.Should().Be("&lt;b&gt;bold&lt;/b&gt;");
        hit.TopicTags.Should().Be("&lt;i&gt;tag&lt;/i&gt;");
        hit.ForumName.Should().Be("Q&amp;A &lt;beta&gt;");

        var similar = this.NewSearch().SearchSimilar(string.Empty, "cake", "Topic").Single();

        similar.Topic.Should().Be("Cake &lt;img src=x onerror=alert(1) x");

        // the similar topics show the forum name with razor (encoded there)
        similar.ForumName.Should().Be("Q&A <beta>");
    }

    [Test]
    [Description("The same service instance can search after it has written to the index")]
    public async Task Search_After_Write_Same_Instance_Test()
    {
        var search = this.NewSearch();

        search.AddSearchIndexItem(this.Message(1, 10, this.forumA, "One", "written"));

        search.CountHits("written").Should().Be(1);
        search.SearchSimilar(string.Empty, "one", "Topic").Should().ContainSingle();
        (await search.SearchPagedAsync(0, "written", 0, 10)).Item2.Should().Be(1);

        search.AddSearchIndexItem(this.Message(2, 20, this.forumA, "Two", "written"));
        search.CountHits("written").Should().Be(2);
    }

    [Test]
    [Description("Documents of older versions have no flags: they are found in readable forums, an unreadable date is shown as stored")]
    public async Task Document_Without_Flags_Test()
    {
        this.IndexWithoutFlags(1, this.forumA, "an old fox");
        this.IndexWithoutFlags(2, this.hiddenForum, "a hidden fox");

        var (results, total) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10);

        total.Should().Be(1);
        var hit = results.Single();
        hit.MessageId.Should().Be(1);
        hit.Posted.Should().Be("some day");
        hit.PostedTime.Should().BeNull();
    }

    [Test]
    [Description("A write lock left by a crashed process is removed, the index can be written again")]
    public async Task Stale_Write_Lock_Test()
    {
        this.Index(1, 10, this.forumA, "first", "the first fox");

        await File.WriteAllTextAsync(Path.Combine(this.webRoot, "App_Data", "Search_Data", "write.lock"), string.Empty);

        this.Index(2, 11, this.forumA, "second", "the second fox");

        (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item2.Should().Be(2);
    }

    [TestCase("segments_*", 0, TestName = "Damaged_Index_Empty_Segments_Test")]
    [TestCase("segments_*", 20, TestName = "Damaged_Index_Cut_Segments_Test")]
    [TestCase("_*.cfs", -1, TestName = "Damaged_Index_Missing_File_Test")]
    [TestCase("_*.cfs", 0, TestName = "Damaged_Index_Empty_File_Test")]
    [Description("A damaged index (e.g. the disk was full or the server crashed) finds nothing instead of an error on the search and every topic page, and can be created again")]
    public async Task Damaged_Index_Test(string pattern, int length)
    {
        this.Index(1, 10, this.forumA, "first fox", "the first fox");
        this.Index(2, 11, this.forumA, "second fox", "the second fox");
        Search.CloseSearchers();

        foreach (var file in Directory.GetFiles(Path.Combine(this.webRoot, "App_Data", "Search_Data"), pattern))
        {
            if (length < 0)
            {
                File.Delete(file);
            }
            else
            {
                await using var stream = new FileStream(file, FileMode.Open);
                stream.SetLength(length);
            }
        }

        var search = this.NewSearch();

        search.IndexExists.Should().BeFalse("the index task creates an index again that does not exist");
        (await search.SearchPagedAsync(0, "fox", 0, 10)).Item2.Should().Be(0);
        search.SearchSimilar("10", "fox", "Topic").Should().BeEmpty();
        search.CountHits("fox").Should().Be(0);

        // the posts are not written into a new index without the other posts
        search.UpdateSearchIndexItem(this.Message(3, 12, this.forumA, "third fox", "the third fox"));
        search.Optimize();
        search.IndexExists.Should().BeFalse();

        search.ClearSearchIndex().Should().BeTrue(string.Join("\n", this.LoggedErrors()));
        search.IndexExists.Should().BeTrue();

        this.Index(1, 10, this.forumA, "first fox", "the first fox");
        (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item2.Should().Be(1);
    }

    [Test]
    [Description("The lock of another writer that is still open (e.g. of another process) is never removed: two writers damage the index")]
    public void Lock_Of_Another_Writer_Is_Not_Removed_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "the first fox");

        var folder = Path.Combine(this.webRoot, "App_Data", "Search_Data");

        using var directory = Lucene.Net.Store.FSDirectory.Open(folder);
        using var analyzer = new StandardAnalyzer(LuceneVersion.LUCENE_48);

        using (var other = new IndexWriter(directory, new IndexWriterConfig(LuceneVersion.LUCENE_48, analyzer)))
        {
            this.NewSearch().ClearSearchIndex().Should().BeFalse("the other writer holds the lock");

            other.AddDocument([new TextField("Message", "the fox of the other writer", Field.Store.YES)]);
            other.Commit();
        }

        this.LoggedErrors().Should().ContainSingle().Which.Should().BeOfType<Lucene.Net.Store.LockObtainFailedException>();
        this.NewSearch().CountHits("fox").Should().Be(2);
    }

    private List<Exception> LoggedErrors()
    {
        return
        [
            .. this.searchLogger.ReceivedCalls()
                .Where(call => call.GetMethodInfo().Name == nameof(Microsoft.Extensions.Logging.ILogger.Log))
                .Select(call => call.GetArguments()[3]).OfType<Exception>()
        ];
    }

    [Test]
    [Description("When the search index folder can't be created the posts are not indexed, the cause is logged instead of a lock error and nothing throws")]
    public async Task Search_Index_Folder_Not_Writable_Test()
    {
        Directory.CreateDirectory(Path.Combine(this.webRoot, "App_Data"));

        // a file with the name of the folder: the folder can't be created (like without write access to wwwroot)
        var folder = Path.Combine(this.webRoot, "App_Data", "Search_Data");
        await File.WriteAllTextAsync(folder, string.Empty);

        var search = this.NewSearch();
        var message = this.Message(1, 10, this.forumA, "Lucene rocks", "the quick brown fox");
        message.Flags = new MessageFlags { IsHtml = false, IsApproved = true }.BitValue;

        search.AddSearchIndexItem(message);
        search.UpdateSearchIndexItem(message, true);
        await search.AddSearchIndexAsync([message]);
        search.DeleteSearchIndexRecordByMessageId(1);
        search.DeleteSearchIndexRecordByTopicId(10);
        search.ClearSearchIndex().Should().BeFalse();
        search.Dispose();

        // the event log entries of the errors
        var logged = this.searchLogger.ReceivedCalls()
            .Where(call => call.GetMethodInfo().Name == nameof(Microsoft.Extensions.Logging.ILogger.Log))
            .Select(call => call.GetArguments()[3])
            .OfType<Exception>()
            .ToList();

        logged.Should().HaveCount(6).And.AllBeOfType<SearchIndexNotWritableException>();
        logged[0].Message.Should().Contain(folder).And.Contain(Environment.UserName);

        (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item2.Should().Be(0);
    }

    [Test]
    [Description("A change that can't be written completes after its error is reported: who waits for it (e.g. the stop of the application) finds the error in the event log")]
    public async Task Failed_Change_Completes_After_Its_Error_Is_Reported_Test()
    {
        // the queue is internal
        var type = typeof(Search).Assembly.GetType("YAF.Core.Services.SearchIndexQueue", true);
        Func<IndexWriter> openWriter = () => throw new IOException("not writable");
        var queue = Activator.CreateInstance(type, openWriter);

        using var enqueued = new ManualResetEventSlim();
        Task<bool> change = null;
        bool? completedBeforeReport = null;

        Action<IndexWriter> write = _ => { };
        Action<Exception> failed = _ =>
        {
            enqueued.Wait(TimeSpan.FromSeconds(10));
            completedBeforeReport = change.IsCompleted;
        };

        change = (Task<bool>)type.GetMethod("Enqueue", BindingFlags.Public | BindingFlags.Instance)!.Invoke(queue, [write, failed]);
        enqueued.Set();

        (await change!).Should().BeFalse();
        completedBeforeReport.Should().BeFalse();
    }

    [Test]
    [Description("Without a maximum of search results one page of results is returned")]
    public async Task No_Search_Maximum_Test()
    {
        for (var i = 1; i <= 3; i++)
        {
            this.Index(i, 10 + i, this.forumA, $"topic {i}", "fox");
        }

        this.board.BoardSettings.ReturnSearchMax = 0;

        var (results, total) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 2);

        total.Should().Be(2);
        results.Select(r => r.MessageId).Should().Equal(3, 2);
    }

    [Test]
    [Description("The date of a result is shown relative when the board shows relative times")]
    public async Task Relative_Time_Test()
    {
        this.Index(1, 10, this.forumA, "Lucene rocks", "the quick brown fox");

        this.board.BoardSettings.ShowRelativeTime = true;

        var hit = (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item1.Single();

        hit.Posted.Should().NotBe(this.Message(1, 10, this.forumA, "Lucene rocks", "fox").Posted)
            .And.NotBeNullOrEmpty();
    }

    [Test]
    [Description("The date of a result is read in the invariant culture of the index, also with a German browser")]
    public async Task Posted_Date_With_German_Culture_Test()
    {
        var message = this.Message(1, 10, this.forumA, "Lucene rocks", "the quick brown fox");

        // like the index of the board (the utc time in the invariant culture), a day after the 12th
        message.Posted = new DateTime(2026, 11, 28, 10, 38, 35, DateTimeKind.Utc).ToString(CultureInfo.InvariantCulture);

        var search = this.NewSearch();
        search.AddSearchIndexItem(message);
        search.Dispose();

        this.board.Current.Get<IDateTimeService>()
            .FormatDateTimeTopic(Arg.Any<DateTime>())
            .Returns(call => call.ArgAt<DateTime>(0).ToString("o", CultureInfo.InvariantCulture));

        var culture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");

            var hit = (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item1.Single();

            hit.Posted.Should().Be("2026-11-28T10:38:35.0000000Z");
            hit.PostedTime.Should().Be("2026-11-28T10:38:35.000Z", "the browser updates the relative time with it");
        }
        finally
        {
            CultureInfo.CurrentCulture = culture;
        }
    }

    [Test]
    [Description("Sorted by relevance a match in the title comes first, sorted by the date the newest post")]
    public async Task Sort_By_Relevance_Test()
    {
        this.Index(1, 10, this.forumA, "Fox hunting", "the fox and the other fox");
        this.Index(2, 20, this.forumA, "Animals", "a long text about many animals of the forest, one of them is a fox, others are not");

        (await this.SearchAsync("fox", SearchSortOrder.Relevance)).SearchResults.Select(r => r.MessageId).Should().Equal(1, 2);
        (await this.SearchAsync("fox", SearchSortOrder.Newest)).SearchResults.Select(r => r.MessageId).Should().Equal(2, 1);
    }

    [Test]
    [Description("Posts that match equally well are sorted newest first")]
    public async Task Sort_By_Relevance_Newest_First_Test()
    {
        for (var i = 1; i <= 3; i++)
        {
            this.Index(i, 10 + i, this.forumA, "Topic", "same fox");
        }

        (await this.SearchAsync("fox", SearchSortOrder.Relevance)).SearchResults.Select(r => r.MessageId).Should().Equal(3, 2, 1);
    }

    [TestCase("de-DE", "die alten Häuser am See", "Haus", "H&#228;user")]
    [TestCase("de-DE", "viele neue Beiträgen hier", "Beitrag", "Beitr&#228;gen")]
    [TestCase("en-US", "he was running home", "run", "running")]
    [TestCase("fr-FR", "les petites maisons", "maison", "maisons")]
    [Description("Other forms of a word are found in the language of the board and highlighted")]
    public async Task Word_Forms_Test(string culture, string text, string search, string marked)
    {
        this.board.BoardSettings.Culture = culture;
        this.Index(1, 10, this.forumA, "Topic", text);

        var results = await this.SearchAsync(search);

        results.SearchResults.Should().ContainSingle().Which.Message.Should().Contain($"<mark>{marked}</mark>");
        results.Corrections.Should().BeNull();
    }

    [Test]
    [Description("A quoted phrase only finds the words as they are written, the same word is better than another form of it")]
    public async Task Word_Forms_Phrase_And_Order_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "one house here");
        this.Index(2, 20, this.forumA, "Topic", "two houses here");

        (await this.SearchAsync("house", SearchSortOrder.Relevance)).SearchResults.Select(r => r.MessageId).Should().Equal(1, 2);
        (await this.SearchAsync("\"one house\"")).SearchResults.Select(r => r.MessageId).Should().Equal(1);
        (await this.SearchAsync("\"one houses\"")).SearchResults.Should().BeEmpty();
        (await this.SearchAsync("Message:house")).TotalRecords.Should().Be(2);
    }

    [Test]
    [Description("A language without an analyzer finds the words as they are written")]
    public async Task Language_Without_Analyzer_Test()
    {
        this.board.BoardSettings.Culture = "et-EE";
        this.Index(1, 10, this.forumA, "Topic", "kaks maja");

        (await this.SearchAsync("maja")).TotalRecords.Should().Be(1);
    }

    [TestCase("", TestName = "Maximum_Only_Counts_Visible_Posts_Test")]
    [TestCase("Message", TestName = "Maximum_Only_Counts_Visible_Posts_Single_Field_Test")]
    [Description("Newer posts the user can't see don't use up the maximum number of results")]
    public async Task Maximum_Only_Counts_Visible_Posts(string field)
    {
        this.board.BoardSettings.ReturnSearchMax = 2;

        this.Index(1, 10, this.forumA, "Visible", "limited fox");
        this.Index(2, 20, this.hiddenForum, "Staff", "limited fox");
        this.Index(3, 30, this.hiddenForum, "Staff", "limited fox");
        this.Index(4, 40, this.forumA, "Waiting", "limited fox", new MessageFlags { IsApproved = false });
        this.Index(5, 50, this.forumA, "Deleted", "limited fox", new MessageFlags { IsApproved = true, IsDeleted = true });

        var (results, total) = await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10, field);

        results.Select(r => r.MessageId).Should().Equal(1);
        total.Should().Be(1);
    }

    [Test]
    [Description("If nothing is found the misspelled words are corrected, the correct words stay")]
    public async Task Correction_Test()
    {
        this.Index(1, 10, this.forumA, "Database", "the restore of a backup");

        var results = await this.SearchAsync("(+databse +backup) AND Author:\"Alice\"");

        results.SearchResults.Select(r => r.MessageId).Should().Equal(1);
        results.Corrections.Should().BeEquivalentTo(new Dictionary<string, string> { ["databse"] = "database" });

        (await this.SearchAsync("Topic:databse")).SearchResults.Should().ContainSingle();
        (await this.SearchAsync("xyzxyzxyz")).Corrections.Should().BeNull();

        // not for the search of other code
        (await this.NewSearch().SearchPagedAsync(0, "databse", 0, 10)).Item2.Should().Be(0);
    }

    [Test]
    [Description("A word that is only in posts the user can't see is not suggested")]
    public async Task Correction_Does_Not_Show_Hidden_Words_Test()
    {
        this.Index(1, 10, this.hiddenForum, "Staff", "the acquisition of a company");
        this.Index(2, 20, this.forumA, "Waiting", "acquisitions", new MessageFlags { IsApproved = false });

        var results = await this.SearchAsync("aquisition");

        results.SearchResults.Should().BeEmpty();
        results.Corrections.Should().BeNull();
    }

    [Test]
    [Description("The index of older versions is moved out of the web root and still works")]
    public async Task Old_Index_Is_Moved_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "the moved fox");
        Search.CloseSearchers();

        // another application with the index in its web root
        var root = Path.Combine(this.webRoot, "old");
        var oldFolder = Path.Combine(root, "wwwroot", "Search_Data");
        Directory.CreateDirectory(Path.GetDirectoryName(oldFolder)!);
        Directory.Move(Path.Combine(this.webRoot, "App_Data", "Search_Data"), oldFolder);

        this.environment.ContentRootPath.Returns(root);
        this.environment.WebRootPath.Returns(Path.Combine(root, "wwwroot"));

        var search = this.NewSearch();

        search.IndexExists.Should().BeTrue();
        (await search.SearchPagedAsync(0, "fox", 0, 10)).Item2.Should().Be(1);
        Directory.Exists(oldFolder).Should().BeFalse();
        Directory.Exists(Path.Combine(root, "App_Data", "Search_Data")).Should().BeTrue();
    }

    [Test]
    [Description("The index stays in the web root if the new folder can't be written")]
    public async Task Old_Index_Stays_Without_Write_Access_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "the old fox");
        Search.CloseSearchers();

        var root = Path.Combine(this.webRoot, "readonly");
        var oldFolder = Path.Combine(root, "wwwroot", "Search_Data");
        Directory.CreateDirectory(Path.GetDirectoryName(oldFolder)!);
        Directory.Move(Path.Combine(this.webRoot, "App_Data", "Search_Data"), oldFolder);

        // a file with the name of the folder: it can't be created
        await File.WriteAllTextAsync(Path.Combine(root, "App_Data"), string.Empty);

        this.environment.ContentRootPath.Returns(root);
        this.environment.WebRootPath.Returns(Path.Combine(root, "wwwroot"));

        (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item2.Should().Be(1);
        Directory.Exists(oldFolder).Should().BeTrue();
    }

    [Test]
    [Description("An index in the web root is deleted if the new folder has one already, an empty new folder is replaced by it")]
    public async Task Old_Index_Next_To_New_Folder_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "the new fox");
        Search.CloseSearchers();

        var newFolder = Path.Combine(this.webRoot, "App_Data", "Search_Data");

        // a copy of the index in the web root of another application
        var root = Path.Combine(this.webRoot, "both");
        var oldFolder = Path.Combine(root, "wwwroot", "Search_Data");
        CopyFolder(newFolder, oldFolder);
        CopyFolder(newFolder, Path.Combine(root, "App_Data", "Search_Data"));

        this.environment.ContentRootPath.Returns(root);
        this.environment.WebRootPath.Returns(Path.Combine(root, "wwwroot"));

        (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item2.Should().Be(1);
        Directory.Exists(oldFolder).Should().BeFalse("the index of the new folder is used");

        // an empty new folder
        root = Path.Combine(this.webRoot, "empty");
        oldFolder = Path.Combine(root, "wwwroot", "Search_Data");
        CopyFolder(newFolder, oldFolder);
        Directory.CreateDirectory(Path.Combine(root, "App_Data", "Search_Data"));

        this.environment.ContentRootPath.Returns(root);
        this.environment.WebRootPath.Returns(Path.Combine(root, "wwwroot"));

        (await this.NewSearch().SearchPagedAsync(0, "fox", 0, 10)).Item2.Should().Be(1);
        Directory.Exists(oldFolder).Should().BeFalse("the index was moved");
    }

    [Test]
    [Description("If the old index can't be moved (a file is in the new folder) a new index is created")]
    public void Old_Index_Can_Not_Be_Moved_Test()
    {
        this.Index(1, 10, this.forumA, "Topic", "the old fox");
        Search.CloseSearchers();

        var root = Path.Combine(this.webRoot, "blocked");
        var oldFolder = Path.Combine(root, "wwwroot", "Search_Data");
        var newFolder = Path.Combine(root, "App_Data", "Search_Data");
        CopyFolder(Path.Combine(this.webRoot, "App_Data", "Search_Data"), oldFolder);
        Directory.CreateDirectory(newFolder);
        File.WriteAllText(Path.Combine(newFolder, "readme.txt"), "a file");

        this.environment.ContentRootPath.Returns(root);
        this.environment.WebRootPath.Returns(Path.Combine(root, "wwwroot"));

        this.NewSearch().IndexExists.Should().BeFalse("the new folder is used");

        this.Index(2, 20, this.forumA, "Topic", "the new fox");

        this.NewSearch().IndexExists.Should().BeTrue();
        File.Exists(Path.Combine(newFolder, "readme.txt")).Should().BeTrue();
        Directory.Exists(oldFolder).Should().BeTrue();
    }

    [Test]
    [Description("There are no similar topics without an index and for a user without access to a forum; without a maximum of search results the default is used")]
    public void Similar_Topics_Without_Index_Or_Access_Test()
    {
        this.NewSearch().SearchSimilar(string.Empty, "fox", "Topic").Should().BeEmpty("there is no index");

        this.Index(1, 10, this.forumA, "Fox", "text");

        this.board.BoardSettings.ReturnSearchMax = 0;
        this.NewSearch().SearchSimilar(string.Empty, "fox", "Topic").Should().ContainSingle();

        this.board.LoginAs(this.eve);
        this.NewSearch().SearchSimilar(string.Empty, "fox", "Topic").Should().BeEmpty("no access to a forum");
    }

    private static void CopyFolder(string source, string target)
    {
        Directory.CreateDirectory(target);

        foreach (var file in Directory.GetFiles(source))
        {
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
        }
    }

    private Task<SearchGridDataSet> SearchAsync(string term, SearchSortOrder sort = SearchSortOrder.Newest)
    {
        return this.NewSearch().SearchAsync(new SearchTopic { SearchTerm = term, PageSize = 10, Sort = sort });
    }

    /// <summary>
    /// Indexes a message like older versions did, without the flags.
    /// </summary>
    private void IndexWithoutFlags(int messageId, int forumId, string text)
    {
        using var directory = Lucene.Net.Store.FSDirectory.Open(Path.Combine(this.webRoot, "App_Data", "Search_Data"));
        using var analyzer = new StandardAnalyzer(LuceneVersion.LUCENE_48);
        using var writer = new IndexWriter(directory, new IndexWriterConfig(LuceneVersion.LUCENE_48, analyzer));

        writer.AddDocument(
        [
            new StringField("MessageId", messageId.ToString(), Field.Store.YES),
            new TextField("Message", text, Field.Store.YES),
            new StoredField("Posted", "some day"),
            new StringField("UserId", this.alice.ToString(), Field.Store.YES),
            new StringField("TopicId", "10", Field.Store.YES),
            new TextField("Topic", "Old topic", Field.Store.YES),
            new StringField("ForumName", "Forum", Field.Store.YES),
            new StringField("ForumId", forumId.ToString(), Field.Store.YES),
            new TextField("Author", "Alice", Field.Store.YES),
            new TextField("AuthorDisplay", "Alice", Field.Store.YES),
            new StoredField("AuthorStyle", string.Empty),
            new TextField("Description", string.Empty, Field.Store.YES),
            new TextField("TopicTags", string.Empty, Field.Store.YES)
        ]);

        writer.Commit();
    }

    /// <summary>
    /// A new search service, after the changes of the instances before are written (by the background worker).
    /// </summary>
    private Search NewSearch()
    {
        var search = this.board.Create<Search>();
        search.Optimize();

        return search;
    }

    private void Index(int messageId, int topicId, int forumId, string topic, string text, MessageFlags flags = null)
    {
        var search = this.NewSearch();
        var message = this.Message(messageId, topicId, forumId, topic, text);
        message.Flags = (flags ?? new MessageFlags { IsHtml = false, IsApproved = true }).BitValue;
        search.AddSearchIndexItem(message);
        search.Optimize();
        search.Dispose();
    }

    private SearchMessage Message(int messageId, int topicId, int forumId, string topic, string text)
    {
        return new SearchMessage
        {
            MessageId = messageId,
            Message = text,
            Flags = new MessageFlags { IsHtml = false, IsApproved = true }.BitValue,
            Posted = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
            UserName = "Alice",
            UserDisplayName = "Alice A.",
            UserId = this.alice,
            TopicId = topicId,
            Topic = topic,
            TopicTags = string.Empty,
            ForumId = forumId,
            ForumName = $"Forum {forumId}",
            Description = string.Empty
        };
    }
}
