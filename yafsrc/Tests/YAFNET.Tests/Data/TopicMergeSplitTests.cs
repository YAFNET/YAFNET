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

namespace YAF.Tests.Data;

using System.Threading.Tasks;

using SlimRow;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.EventProxies;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Merging a topic into another topic and splitting posts from a topic.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TopicMergeSplitTests
{
    private readonly DateTime start = DateTime.UtcNow.AddDays(-1);

    private TestBoardContext board;

    private int alice;

    private int bob;

    private int forum;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);

        this.alice = this.board.Database.AddUser("Alice");
        this.bob = this.board.Database.AddUser("Bob");
        this.forum = this.board.Database.AddForum();
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The posts of both topics are sorted by their dates, the first post starts the topic, the merged topic is erased")]
    public async Task Merge_Sorts_Posts_By_Date_Test()
    {
        var target = this.AddTopic(this.alice, ("a1", 1), ("a3", 3));
        var source = this.AddTopic(this.bob, ("b2", 2), ("b4", 4));

        await this.Topics.MergeAsync(this.Topic(source), this.Topic(target), false, 1);

        var posts = this.Posts(target);

        posts.Select(m => m.MessageText).Should().Equal("a1", "b2", "a3", "b4");
        posts.Select(m => m.Position).Should().Equal(0, 1, 2, 3);
        posts[0].ReplyTo.Should().BeNull();
        posts.Skip(1).Should().AllSatisfy(m => m.ReplyTo.Should().Be(posts[0].ID));

        // the last post of the topic is set by the handler of the event
        this.board.Events.OfType<UpdateTopicLastPostEvent>().Should().Contain(e => e.TopicId == target);
        await this.Topics.UpdateLastPostAsync(target);

        var topic = this.Topic(target);

        topic.NumPosts.Should().Be(4);
        topic.LastMessageID.Should().Be(posts[3].ID);
        topic.UserID.Should().Be(this.alice);

        (await this.Topics.GetByIdAsync(source)).Should().BeNull("the merged topic is erased");
    }

    [Test]
    [Description("Merging an older topic: its first post starts the topic, the starter of the topic changes")]
    public async Task Merge_Older_Topic_Test()
    {
        var target = this.AddTopic(this.alice, ("a2", 2));
        var source = this.AddTopic(this.bob, ("b1", 1), ("b3", 3));

        await this.Topics.MergeAsync(this.Topic(source), this.Topic(target), false, 1);

        var posts = this.Posts(target);

        posts.Select(m => m.MessageText).Should().Equal("b1", "a2", "b3");
        posts[0].ReplyTo.Should().BeNull();
        posts[1].ReplyTo.Should().Be(posts[0].ID, "the old first post replies to the new first post");

        var topic = this.Topic(target);

        topic.UserID.Should().Be(this.bob);
        topic.Posted.Should().BeCloseTo(this.start.AddHours(1), TimeSpan.FromSeconds(1));
    }

    [Test]
    [Description("The watches, tags and reply drafts of the merged topic go to the other topic without duplicates, the poll and answer too if it has none")]
    public async Task Merge_Moves_Watches_Tags_Drafts_Poll_And_Answer_Test()
    {
        var target = this.AddTopic(this.alice, ("a1", 1));
        var source = this.AddTopic(this.bob, ("b2", 2), ("b3", 3));
        var answer = this.Posts(source)[1].ID;

        using (var db = this.board.Database.Open())
        {
            await db.InsertAsync(new WatchTopic { TopicID = target, UserID = this.alice, Created = DateTime.UtcNow });
            await db.InsertAsync(new WatchTopic { TopicID = source, UserID = this.alice, Created = DateTime.UtcNow });
            await db.InsertAsync(new WatchTopic { TopicID = source, UserID = this.bob, Created = DateTime.UtcNow });

            var shared = (int)await db.InsertAsync(new Tag { BoardID = TestDatabase.BoardId, TagName = "shared" }, selectIdentity: true);
            var own = (int)await db.InsertAsync(new Tag { BoardID = TestDatabase.BoardId, TagName = "own" }, selectIdentity: true);

            await db.InsertAsync(new TopicTag { TopicID = target, TagID = shared });
            await db.InsertAsync(new TopicTag { TopicID = source, TagID = shared });
            await db.InsertAsync(new TopicTag { TopicID = source, TagID = own });

            var poll = (int)await db.InsertAsync(new Poll { Question = "Why?", UserID = this.bob }, selectIdentity: true);

            await db.UpdateOnlyAsync(() => new Topic { PollID = poll, AnswerMessageId = answer }, t => t.ID == source);
        }

        await this.board.Current.GetRepository<Draft>().SaveDraftAsync(this.alice, null, target, null, null, "alice target");
        await this.board.Current.GetRepository<Draft>().SaveDraftAsync(this.alice, null, source, null, null, "alice source");
        await this.board.Current.GetRepository<Draft>().SaveDraftAsync(this.bob, null, source, null, null, "bob source");

        var pollId = this.Topic(source).PollID;

        await this.Topics.MergeAsync(this.Topic(source), this.Topic(target), false, 1);

        using (var db = this.board.Database.Open())
        {
            (await db.SelectAsync<WatchTopic>(w => w.TopicID == target)).Select(w => w.UserID).Should().BeEquivalentTo([this.alice, this.bob]);
            (await db.CountAsync<WatchTopic>(w => w.TopicID == source)).Should().Be(0);
            (await db.CountAsync<TopicTag>(t => t.TopicID == target)).Should().Be(2);
        }

        var drafts = this.board.Current.GetRepository<Draft>();

        drafts.GetReplyDraft(this.alice, target).MessageText.Should().Be("alice target", "a draft of the other topic is kept");
        drafts.GetReplyDraft(this.bob, target).MessageText.Should().Be("bob source");

        var topic = this.Topic(target);

        topic.PollID.Should().Be(pollId);
        topic.AnswerMessageId.Should().Be(answer);
    }

    [Test]
    [Description("The other topic keeps its answer, the answer of the merged topic is no answer anymore")]
    public async Task Merge_Keeps_Answer_Of_Target_Test()
    {
        var target = this.AddTopic(this.alice, ("a1", 1), ("a2", 2));
        var source = this.AddTopic(this.bob, ("b3", 3), ("b4", 4));
        var targetAnswer = this.Posts(target)[1].ID;
        var sourceAnswer = this.Posts(source)[1].ID;

        await this.Topics.SetAnswerMessageAsync(target, targetAnswer);
        await this.Topics.SetAnswerMessageAsync(source, sourceAnswer);
        await this.SetAnswerFlagAsync(targetAnswer);
        await this.SetAnswerFlagAsync(sourceAnswer);

        await this.Topics.MergeAsync(this.Topic(source), this.Topic(target), false, 1);

        this.Topic(target).AnswerMessageId.Should().Be(targetAnswer);
        (await this.Messages.GetByIdAsync(sourceAnswer)).MessageFlags.IsAnswer.Should().BeFalse();
        (await this.Messages.GetByIdAsync(targetAnswer)).MessageFlags.IsAnswer.Should().BeTrue();
    }

    [Test]
    [Description("With a link the merged topic stays in its forum as a link to the other topic, older links lead there too")]
    public async Task Merge_Leaves_Link_Test()
    {
        var otherForum = this.board.Database.AddForum();
        var target = this.AddTopic(this.alice, ("a1", 1));
        var source = this.AddTopic(this.bob, ("b2", 2));

        int oldLink;

        using (var db = this.board.Database.Open())
        {
            await db.UpdateOnlyAsync(() => new Topic { ForumID = otherForum }, t => t.ID == target);
            oldLink = (int)await db.InsertAsync(new Topic { ForumID = this.forum, TopicName = "link", UserID = this.bob, Posted = DateTime.UtcNow, TopicMovedID = source }, selectIdentity: true);
        }

        await this.Topics.MergeAsync(this.Topic(source), this.Topic(target), true, 3);

        var link = this.Topic(source);

        link.TopicMovedID.Should().Be(target);
        link.NumPosts.Should().Be(0);
        link.LastMessageID.Should().BeNull();
        link.LinkDate.Should().BeCloseTo(DateTime.UtcNow.AddDays(3), TimeSpan.FromMinutes(1));
        link.ForumID.Should().Be(this.forum);

        this.Topic(oldLink).TopicMovedID.Should().Be(target);
        this.Posts(target).Should().HaveCount(2);
        this.Topic(target).ForumID.Should().Be(otherForum);
    }

    [Test]
    [Description("Splitting moves the selected posts (not the first post) to the other topic in the order of their dates")]
    public async Task Split_Moves_Selected_Posts_Test()
    {
        var source = this.AddTopic(this.alice, ("s1", 1), ("s2", 2), ("s3", 3), ("s5", 5));
        var target = this.AddTopic(this.bob, ("t4", 4));
        var posts = this.Posts(source);

        var moved = await this.Messages.SplitAsync(this.Topic(source), [posts[0].ID, posts[1].ID, posts[3].ID], target);

        moved.Should().Be(2, "the first post of the topic stays");

        this.Posts(source).Select(m => m.MessageText).Should().Equal("s1", "s3");
        this.Posts(source).Select(m => m.Position).Should().Equal(0, 1);
        this.Posts(target).Select(m => m.MessageText).Should().Equal("s2", "t4", "s5");
        this.Posts(target).Select(m => m.Position).Should().Equal(0, 1, 2);
        this.Topic(source).NumPosts.Should().Be(2);
        this.Topic(target).NumPosts.Should().Be(3);
    }

    [Test]
    [Description("Splitting into a new topic: the topic is created from the first selected post, the answer of the old topic moves out")]
    public async Task Split_Into_New_Topic_Test()
    {
        var source = this.AddTopic(this.alice, ("s1", 1), ("s2", 2), ("s3", 3));
        var posts = this.Posts(source);

        await this.Topics.SetAnswerMessageAsync(source, posts[2].ID);
        await this.SetAnswerFlagAsync(posts[2].ID);

        var newTopic = await this.Topics.CreateByMessageAsync(posts[1].ID, this.forum, "Split off");

        await this.Messages.SplitAsync(this.Topic(source), [posts[1].ID, posts[2].ID], newTopic);

        this.Posts(newTopic).Select(m => m.MessageText).Should().Equal("s2", "s3");
        this.Posts(newTopic)[0].ReplyTo.Should().BeNull();
        this.Posts(newTopic)[1].ReplyTo.Should().Be(posts[1].ID, "the posts reply to the first post of the new topic");
        this.board.Events.OfType<UpdateTopicLastPostEvent>().Should().Contain(e => e.TopicId == newTopic)
            .And.Contain(e => e.TopicId == source);
        this.Topic(source).AnswerMessageId.Should().BeNull();
        (await this.Messages.GetByIdAsync(posts[2].ID)).MessageFlags.IsAnswer.Should().BeFalse();
    }

    private IRepository<Topic> Topics => this.board.Current.GetRepository<Topic>();

    private IRepository<Message> Messages => this.board.Current.GetRepository<Message>();

    private Topic Topic(int id) => this.Topics.GetById(id);

    private List<Message> Posts(int topicId) =>
        [.. this.Messages.Get(m => m.TopicID == topicId).OrderBy(m => m.Position)];

    private int AddTopic(int userId, params (string Text, int Hour)[] posts)
    {
        var topic = this.board.Database.AddTopic(this.forum, userId, configure: t => t.Posted = this.start.AddHours(posts[0].Hour));

        foreach (var (text, hour) in posts)
        {
            this.board.Database.AddMessage(topic, userId, text, this.start.AddHours(hour));
        }

        return topic;
    }

    private Task SetAnswerFlagAsync(int messageId)
    {
        var flags = this.Messages.GetById(messageId).MessageFlags;

        flags.IsAnswer = true;

        return this.Messages.UpdateFlagsAsync(messageId, flags.BitValue);
    }
}
