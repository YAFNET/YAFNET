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

namespace YAF.Tests.Data;

using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Tests.TestInfrastructure;
using YAF.Types.EventProxies;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Posting, deleting and restoring topics and messages through the real repository code.
/// </summary>
[TestFixture]
[NonParallelizable]
public class TopicMessageTests
{
    private TestBoardContext board;

    private TestDatabase db;

    private int alice;

    private int bob;

    private int forumId;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(useDatabase: true);
        this.db = this.board.Database;

        this.alice = this.db.AddUser("Alice");
        this.bob = this.db.AddUser("Bob");
        this.forumId = this.db.AddForum();

        this.LoginAs(this.alice);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("A new topic gets its first message at position 0 and all counters are updated")]
    public async Task SaveNewTopic_Test()
    {
        var startPoints = (await this.Users.GetByIdAsync(this.alice)).Points;

        var (topic, message) = await this.PostTopicAsync("Hello World", "first post");

        message.Position.Should().Be(0);
        message.UserDisplayName.Should().Be("Alice");

        var savedTopic = await this.Topics.GetByIdAsync(topic.ID);
        savedTopic.TopicName.Should().Be("Hello World");
        savedTopic.NumPosts.Should().Be(1);
        savedTopic.LastMessageID.Should().Be(message.ID);
        savedTopic.LastUserID.Should().Be(this.alice);

        var forum = await this.Forums.GetByIdAsync(this.forumId);
        forum.LastMessageID.Should().Be(message.ID);
        forum.LastTopicID.Should().Be(topic.ID);

        var user = await this.Users.GetByIdAsync(this.alice);
        user.NumPosts.Should().Be(1);
        user.Points.Should().Be(startPoints + 3);

        (await this.Messages.GetByIdAsync(message.ID)).MessageFlags.IsApproved.Should().BeTrue();
        this.board.Search.Indexed.Should().ContainKey(message.ID).WhoseValue.Topic.Should().Be("Hello World");
        this.board.Events.OfType<UpdateForumStatsEvent>().Should().NotBeEmpty();

        var published = this.board.Events.OfType<PostPublishedEvent>().Should().ContainSingle().Subject;
        published.ForumId.Should().Be(this.forumId);
        published.TopicId.Should().Be(topic.ID);
        published.MessageId.Should().Be(message.ID);
        published.IsNewTopic.Should().BeTrue();
    }

    [Test]
    [Description("Unapproved posts don't update the post counters until they are approved")]
    public async Task Unapproved_Post_Then_Approve_Test()
    {
        var (topic, message) = await this.PostTopicAsync("Moderated", "needs approval", approved: false);

        (await this.Messages.GetByIdAsync(message.ID)).MessageFlags.IsApproved.Should().BeFalse();
        (await this.Users.GetByIdAsync(this.alice)).NumPosts.Should().Be(0);
        (await this.Topics.GetByIdAsync(topic.ID)).LastMessageID.Should().BeNull();
        this.board.Events.OfType<PostPublishedEvent>().Should().BeEmpty("the real-time updates must not show a post before it is approved");

        await this.Messages.ApproveAsync(message.ID, this.forumId);

        this.board.Events.OfType<PostPublishedEvent>().Should().ContainSingle()
            .Which.MessageId.Should().Be(message.ID, "the approval publishes the post");

        (await this.Messages.GetByIdAsync(message.ID)).MessageFlags.IsApproved.Should().BeTrue();
        new MessageFlags(this.board.Search.Indexed[message.ID].Flags).IsApproved.Should()
            .BeTrue("the search index gets the approved flags, so the post can be found by everybody");
        (await this.Users.GetByIdAsync(this.alice)).NumPosts.Should().Be(1);
        (await this.Topics.GetByIdAsync(topic.ID)).LastMessageID.Should().Be(message.ID);
    }

    [Test]
    [Description("Approving an older post keeps a newer approved post as the last post of the topic")]
    public async Task Approve_Older_Post_Keeps_Last_Post_Test()
    {
        var now = DateTime.UtcNow;
        var (topic, _) = await this.PostTopicAsync("Moderated", "first", posted: now.AddMinutes(-3));
        var waiting = await this.ReplyAsync(topic, "waits for approval", posted: now.AddMinutes(-2), approved: false);
        var newer = await this.ReplyAsync(topic, "newer", posted: now.AddMinutes(-1));

        await this.Messages.ApproveAsync(waiting.ID, this.forumId);

        var savedTopic = await this.Topics.GetByIdAsync(topic.ID);
        savedTopic.LastMessageID.Should().Be(newer.ID);
        savedTopic.NumPosts.Should().Be(3);
    }

    [Test]
    [Description("Replies get the next position and become the last post")]
    public async Task Reply_Test()
    {
        var (topic, first) = await this.PostTopicAsync("Topic", "first");

        this.LoginAs(this.bob);
        var reply = await this.ReplyAsync(topic, "second", replyTo: first.ID);

        reply.Position.Should().Be(1);
        reply.ReplyTo.Should().Be(first.ID);

        var savedTopic = await this.Topics.GetByIdAsync(topic.ID);
        savedTopic.NumPosts.Should().Be(2);
        savedTopic.LastMessageID.Should().Be(reply.ID);
        savedTopic.LastUserID.Should().Be(this.bob);

        this.Messages.RepliedTopic(topic.ID, this.bob).Should().BeTrue();
        this.Messages.Replies(first.ID).Should().ContainSingle().Which.ID.Should().Be(reply.ID);

        var published = this.board.Events.OfType<PostPublishedEvent>().Last();
        published.MessageId.Should().Be(reply.ID);
        published.IsNewTopic.Should().BeFalse();
    }

    [Test]
    [Description("A quick reply (no quoted post) is not a new topic for the real-time updates")]
    public async Task Reply_Without_ReplyTo_Is_Not_New_Topic_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Topic", "first");

        var reply = await this.ReplyAsync(topic, "second");

        var published = this.board.Events.OfType<PostPublishedEvent>().Last();
        published.MessageId.Should().Be(reply.ID);
        published.IsNewTopic.Should().BeFalse();
    }

    [Test]
    [Description("A reply waiting for the approval is added to the search index with the tags and the description of the topic (moderators find it)")]
    public async Task Unapproved_Reply_Search_Index_Tags_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Topic", "first");

        await this.Topics.UpdateOnlyAsync(() => new Topic { Description = "The description" }, t => t.ID == topic.ID);
        await this.board.Current.GetRepository<TopicTag>().AddTagsToTopicAsync("astronomy,stars", topic.ID);

        var user = await this.Users.GetByIdAsync(this.board.PageUser.ID);

        var reply = await this.Messages.SaveNewAsync(
            await this.Forums.GetByIdAsync(this.forumId),
            await this.Topics.GetByIdAsync(topic.ID),
            user,
            "second",
            user.Name,
            "127.0.0.1",
            DateTime.UtcNow,
            null,
            new MessageFlags { IsHtml = true, IsBBCode = true, IsApproved = false });

        this.board.Search.Indexed[reply.ID].TopicTags.Should().Be("astronomy,stars");
        this.board.Search.Indexed[reply.ID].Description.Should().Be("The description");
    }

    [Test]
    [Description("Guests don't earn points and keep the name they entered")]
    public async Task Guest_Post_Test()
    {
        var guest = this.db.AddUser("Guest", u => u.Flags = (int)(UserFlags.Flags.IsGuest | UserFlags.Flags.IsApproved));
        var startPoints = (await this.Users.GetByIdAsync(guest)).Points;
        this.LoginAs(guest);
        this.board.User.IsGuest = true;

        var (_, message) = await this.PostTopicAsync("From a guest", "hi", userName: "Visitor");

        message.UserDisplayName.Should().Be("Visitor");
        (await this.Users.GetByIdAsync(guest)).Points.Should().Be(startPoints);
    }

    [Test]
    [Description("Posts in a test forum don't count towards the user's post count")]
    public async Task Test_Forum_Post_Count_Test()
    {
        this.forumId = this.db.AddForum("Testing", configure: f => f.Flags = new ForumFlags { IsTest = true }.BitValue);

        await this.PostTopicAsync("Test", "doesn't count");

        (await this.Users.GetByIdAsync(this.alice)).NumPosts.Should().Be(0);
    }

    [Test]
    [Description("Soft deleting a message flags it and updates the counters")]
    public async Task Delete_Message_Test()
    {
        var (topic, first) = await this.PostTopicAsync("Topic", "first");
        var reply = await this.ReplyAsync(topic, "second");

        await this.DeleteAsync(topic, reply, erase: false);

        (await this.Messages.GetByIdAsync(reply.ID)).MessageFlags.IsDeleted.Should().BeTrue();
        (await this.Messages.GetByIdAsync(reply.ID)).DeleteReason.Should().Be("test");
        (await this.Users.GetByIdAsync(this.alice)).NumPosts.Should().Be(1);
        (await this.Topics.GetByIdAsync(topic.ID)).NumPosts.Should().Be(1);
        this.board.Search.DeletedMessageIds.Should().Equal(reply.ID);

        // the deleted post was the last one, the last post columns are cleared for the UpdateTopicLastPostEvent handler
        (await this.Topics.GetByIdAsync(topic.ID)).LastMessageID.Should().BeNull();
        this.board.Events.OfType<UpdateTopicLastPostEvent>().Should().ContainSingle();

        this.Messages.LastPosts(topic.ID).Select(p => p.Item1.ID).Should().Equal(first.ID);
    }

    [Test]
    [Description("Restoring a deleted message gives the author the post back")]
    public async Task Restore_Message_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Topic", "first");
        var reply = await this.ReplyAsync(topic, "second");

        await this.DeleteAsync(topic, reply, erase: false);
        (await this.Users.GetByIdAsync(this.alice)).NumPosts.Should().Be(1);

        await this.Messages.RestoreAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(reply.ID));

        var restored = await this.Messages.GetByIdAsync(reply.ID);
        restored.MessageFlags.IsDeleted.Should().BeFalse();
        restored.DeleteReason.Should().BeNull();
        (await this.Topics.GetByIdAsync(topic.ID)).NumPosts.Should().Be(2);
        (await this.Users.GetByIdAsync(this.alice)).NumPosts.Should().Be(2);

        // the deleted post was removed from the search index, the restored post is found again
        new MessageFlags(this.board.Search.Indexed[reply.ID].Flags).IsDeleted.Should().BeFalse();
    }

    [Test]
    [Description("Erasing a reply removes the row and moves later posts up")]
    public async Task Erase_Message_Test()
    {
        var now = DateTime.UtcNow;
        var (topic, _) = await this.PostTopicAsync("Topic", "first", posted: now.AddMinutes(-3));
        var second = await this.ReplyAsync(topic, "second", posted: now.AddMinutes(-2));
        var third = await this.ReplyAsync(topic, "third", posted: now.AddMinutes(-1));

        await this.DeleteAsync(topic, second, erase: true);

        (await this.Messages.GetByIdAsync(second.ID)).Should().BeNull();
        (await this.Messages.GetByIdAsync(third.ID)).Position.Should().Be(1);
        (await this.Topics.GetByIdAsync(topic.ID)).Should().NotBeNull();
    }

    [Test]
    [Description("Erasing a message makes its replies replies of the first message")]
    public async Task Erase_Message_Keeps_Replies_Linked_Test()
    {
        var now = DateTime.UtcNow;
        var (topic, first) = await this.PostTopicAsync("Topic", "first", posted: now.AddMinutes(-3));
        var second = await this.ReplyAsync(topic, "second", replyTo: first.ID, posted: now.AddMinutes(-2));
        var third = await this.ReplyAsync(topic, "third", replyTo: second.ID, posted: now.AddMinutes(-1));

        await this.DeleteAsync(topic, second, erase: true);

        (await this.Messages.GetByIdAsync(third.ID)).ReplyTo.Should().Be(first.ID);
        this.Messages.Replies(first.ID).Should().ContainSingle().Which.ID.Should().Be(third.ID);
    }

    [Test]
    [Description("Erasing the first message makes its replies replies of the new first message")]
    public async Task Erase_First_Message_Keeps_Replies_Linked_Test()
    {
        var now = DateTime.UtcNow;
        var (topic, first) = await this.PostTopicAsync("Topic", "first", posted: now.AddMinutes(-3));
        var second = await this.ReplyAsync(topic, "second", replyTo: first.ID, posted: now.AddMinutes(-2));
        var third = await this.ReplyAsync(topic, "third", replyTo: first.ID, posted: now.AddMinutes(-1));

        await this.DeleteAsync(topic, first, erase: true);

        (await this.Messages.GetByIdAsync(second.ID)).ReplyTo.Should().BeNull("it is the first message now");
        (await this.Messages.GetByIdAsync(third.ID)).ReplyTo.Should().Be(second.ID);
    }

    [Test]
    [Description("Erasing the only message erases the topic too")]
    public async Task Erase_Last_Message_Deletes_Topic_Test()
    {
        var (topic, message) = await this.PostTopicAsync("Topic", "only post");

        await this.DeleteAsync(topic, message, erase: true);

        (await this.Topics.GetByIdAsync(topic.ID)).Should().BeNull();
        (await this.Messages.CountAsync(m => m.TopicID == topic.ID)).Should().Be(0);
    }

    [Test]
    [Description("Deleting with deleteLinked also deletes the replies")]
    public async Task Delete_Linked_Replies_Test()
    {
        var (topic, first) = await this.PostTopicAsync("Topic", "first");
        var reply = await this.ReplyAsync(topic, "reply", replyTo: first.ID);
        var replyToReply = await this.ReplyAsync(topic, "reply to reply", replyTo: reply.ID);
        var unrelated = await this.ReplyAsync(topic, "unrelated");

        await this.Messages.DeleteAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(reply.ID), false, "test", true, false);

        (await this.Messages.GetByIdAsync(reply.ID)).MessageFlags.IsDeleted.Should().BeTrue();
        (await this.Messages.GetByIdAsync(replyToReply.ID)).MessageFlags.IsDeleted.Should().BeTrue();
        (await this.Messages.GetByIdAsync(unrelated.ID)).MessageFlags.IsDeleted.Should().BeFalse();
        (await this.Messages.GetByIdAsync(first.ID)).MessageFlags.IsDeleted.Should().BeFalse();
    }

    [Test]
    [Description("Without deleteLinked only the post itself is deleted, the replies (quotes) of others stay")]
    public async Task Delete_Without_Linked_Replies_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Topic", "first");
        var post = await this.ReplyAsync(topic, "own post");
        var quote = await this.ReplyAsync(topic, "quote of the post", replyTo: post.ID);

        await this.Messages.DeleteAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(post.ID), false, "test", false, false);

        (await this.Messages.GetByIdAsync(post.ID)).MessageFlags.IsDeleted.Should().BeTrue();
        (await this.Messages.GetByIdAsync(quote.ID)).MessageFlags.IsDeleted.Should().BeFalse();
    }

    [Test]
    [Description("Restoring restores the deleted replies too, unless only the post itself is restored")]
    public async Task Restore_Linked_Replies_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Topic", "first");
        var post = await this.ReplyAsync(topic, "own post");
        var quote = await this.ReplyAsync(topic, "spam quote", replyTo: post.ID);

        // a moderator deleted the quote, the author later deletes the post
        await this.Messages.DeleteAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(quote.ID), true, "spam", false, false);
        await this.Messages.DeleteAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(post.ID), false, "test", false, false);

        await this.Messages.RestoreAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(post.ID), restoreLinked: false);

        (await this.Messages.GetByIdAsync(post.ID)).MessageFlags.IsDeleted.Should().BeFalse();
        (await this.Messages.GetByIdAsync(quote.ID)).MessageFlags.IsDeleted.Should().BeTrue("the moderator's delete stays");

        await this.Messages.RestoreAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(post.ID));
        (await this.Messages.GetByIdAsync(quote.ID)).MessageFlags.IsDeleted.Should().BeFalse("by default the replies are restored too");
    }

    [Test]
    [Description("The post count of the topic only changes when a post is really deleted or restored")]
    public async Task Topic_Post_Count_Delete_Restore_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Topic", "first");
        var post = await this.ReplyAsync(topic, "own post");
        var quote = await this.ReplyAsync(topic, "quote", replyTo: post.ID);

        (await this.Topics.GetByIdAsync(topic.ID)).NumPosts.Should().Be(3);

        // the delete form sent twice
        await this.Messages.DeleteAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(quote.ID), true, "spam", false, false);
        await this.Messages.DeleteAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(quote.ID), true, "spam", false, false);

        (await this.Topics.GetByIdAsync(topic.ID)).NumPosts.Should().Be(2);

        // the post with its replies, the deleted quote is not counted again
        await this.Messages.DeleteAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(post.ID), true, "test", true, false);

        (await this.Topics.GetByIdAsync(topic.ID)).NumPosts.Should().Be(1);

        // the post with its replies, then again (nothing is deleted anymore)
        await this.Messages.RestoreAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(post.ID));
        await this.Messages.RestoreAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(post.ID));

        (await this.Topics.GetByIdAsync(topic.ID)).NumPosts.Should().Be(3);

        // a deleted post erased later (Admin > Restore)
        await this.Messages.DeleteAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(quote.ID), true, "spam", false, false);
        await this.Messages.DeleteAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(quote.ID), true, string.Empty, true, true);

        (await this.Messages.GetByIdAsync(quote.ID)).Should().BeNull();
        (await this.Topics.GetByIdAsync(topic.ID)).NumPosts.Should().Be(2);
    }

    [Test]
    [Description("A deleted topic restored with its first post (Admin > Restore) has the post count of before")]
    public async Task Restore_Topic_Post_Count_Test()
    {
        var (topic, first) = await this.PostTopicAsync("Topic", "first");
        await this.ReplyAsync(topic, "second", replyTo: first.ID);
        await this.ReplyAsync(topic, "third", replyTo: first.ID);

        (await this.Topics.GetByIdAsync(topic.ID)).NumPosts.Should().Be(3);

        await this.Topics.DeleteAsync(this.forumId, topic.ID, false);

        await this.Messages.RestoreAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(first.ID));

        (await this.Topics.GetByIdAsync(topic.ID)).NumPosts.Should().Be(3);
    }

    [Test]
    [Description("Restoring a post counts the posts of the author like deleting, without the posts of test forums")]
    public async Task Restore_User_Post_Count_Without_Test_Forums_Test()
    {
        var normalForum = this.forumId;

        this.forumId = this.db.AddForum("Testing", configure: f => f.Flags = new ForumFlags { IsTest = true }.BitValue);

        await this.PostTopicAsync("Test", "doesn't count");

        this.forumId = normalForum;

        var (topic, _) = await this.PostTopicAsync("Topic", "first");
        var reply = await this.ReplyAsync(topic, "second");

        await this.DeleteAsync(topic, reply, erase: false);

        (await this.Users.GetByIdAsync(this.alice)).NumPosts.Should().Be(1);

        await this.Messages.RestoreAsync(this.forumId, topic.ID, await this.Messages.GetByIdAsync(reply.ID));

        (await this.Users.GetByIdAsync(this.alice)).NumPosts.Should().Be(2);
    }

    [Test]
    [Description("Soft deleting a topic flags the topic and all of its messages")]
    public async Task Delete_Topic_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Topic", "first");
        await this.ReplyAsync(topic, "second");

        await this.Topics.DeleteAsync(this.forumId, topic.ID);

        (await this.Topics.GetByIdAsync(topic.ID)).TopicFlags.IsDeleted.Should().BeTrue();
        (await this.Messages.GetAsync(m => m.TopicID == topic.ID)).Should().HaveCount(2)
            .And.OnlyContain(m => m.MessageFlags.IsDeleted);
        this.board.Search.DeletedTopicIds.Should().Equal(topic.ID);
        (await this.Forums.GetByIdAsync(this.forumId)).LastTopicID.Should().BeNull();
    }

    [Test]
    [Description("Erasing a topic removes the topic and its messages")]
    public async Task Erase_Topic_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Topic", "first");
        await this.ReplyAsync(topic, "second");
        var otherTopic = this.db.AddTopic(this.forumId, this.bob);
        this.db.AddMessage(otherTopic, this.bob);

        await this.Topics.DeleteAsync(this.forumId, topic.ID, true);

        (await this.Topics.GetByIdAsync(topic.ID)).Should().BeNull();
        (await this.Messages.CountAsync(m => m.TopicID == topic.ID)).Should().Be(0);
        (await this.Messages.CountAsync(m => m.TopicID == otherTopic)).Should().Be(1);
    }

    [Test]
    [Description("A deleted topic doesn't count as an existing subject")]
    public async Task CheckForDuplicate_Deleted_Topic_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Deleted subject", "first");

        this.Topics.CheckForDuplicate("Deleted subject").Should().BeTrue();

        await this.Topics.DeleteAsync(this.forumId, topic.ID, false);

        this.Topics.CheckForDuplicate("Deleted subject").Should().BeFalse("the topic is deleted");
    }

    [Test]
    [Description("An edited topic doesn't count as an existing subject for itself, another topic does")]
    public async Task CheckForDuplicate_Edited_Topic_Test()
    {
        var (topic, _) = await this.PostTopicAsync("Edited subject", "first");

        this.Topics.CheckForDuplicate("edited subject", topic.ID).Should().BeFalse("it is the edited topic itself");

        var (other, _) = await this.PostTopicAsync("Other subject", "second");

        this.Topics.CheckForDuplicate("Edited subject", other.ID).Should().BeTrue("another topic has the subject");
    }

    [Test]
    [Description("A topic of another board doesn't count as an existing subject")]
    public void CheckForDuplicate_Other_Board_Test()
    {
        var otherCategory = this.db.AddCategory(configure: c => c.BoardID = TestDatabase.BoardId + 1);
        var otherForum = this.db.AddForum(categoryId: otherCategory);
        this.db.AddTopic(otherForum, this.bob, "Other board subject");

        this.Topics.CheckForDuplicate("Other board subject").Should().BeFalse("the topic is on another board");

        this.db.AddTopic(this.forumId, this.bob, "Other board subject");

        this.Topics.CheckForDuplicate("Other board subject").Should().BeTrue();
    }

    [Test]
    [Description("Topic helpers: lock, answer, duplicates and lookups")]
    public async Task Topic_Helpers_Test()
    {
        var (topic, message) = await this.PostTopicAsync("How do I install YAF?", "question");

        this.Topics.Lock(topic.ID, new TopicFlags { IsLocked = true }.BitValue);
        (await this.Topics.GetByIdAsync(topic.ID)).TopicFlags.IsLocked.Should().BeTrue();

        await this.Topics.SetAnswerMessageAsync(topic.ID, message.ID);
        this.Topics.GetAnswerMessage(topic.ID).Should().Be(message.ID);
        await this.Topics.RemoveAnswerMessageAsync(topic.ID);
        this.Topics.GetAnswerMessage(topic.ID).Should().BeNull();
        this.Topics.GetAnswerMessage(-1).Should().BeNull();

        // the same subject (ignoring the case), not a part of it
        this.Topics.CheckForDuplicate("how do i install yaf? ").Should().BeTrue();
        this.Topics.CheckForDuplicate("install YAF").Should().BeFalse();
        this.Topics.CheckForDuplicate("something else").Should().BeFalse();

        (await this.Topics.GetTopicFromMessageAsync(message.ID)).ID.Should().Be(topic.ID);
        this.Topics.GetTopic(topic.ID).TopicName.Should().Be("How do I install YAF?");

        var tuple = this.Messages.GetMessageAsTuple(message.ID);
        tuple.Item1.ID.Should().Be(topic.ID);
        tuple.Item3.Name.Should().Be("Alice");
        tuple.Item4.ID.Should().Be(this.forumId);
    }

    [Test]
    [Description("FindNext and FindPrevious navigate by last post date and skip deleted topics")]
    public void Topic_Navigation_Test()
    {
        var now = DateTime.UtcNow;
        var oldest = this.AddTopicWithPost("Oldest", now.AddHours(-3));
        var deleted = this.AddTopicWithPost("Deleted", now.AddHours(-2));
        var middle = this.AddTopicWithPost("Middle", now.AddHours(-1));
        var newest = this.AddTopicWithPost("Newest", now);

        this.Topics.Lock(deleted, new TopicFlags { IsDeleted = true }.BitValue);

        var middleTopic = this.Topics.GetById(middle);

        this.Topics.FindNext(middleTopic).ID.Should().Be(newest);
        this.Topics.FindPrevious(middleTopic).ID.Should().Be(oldest);
        this.Topics.FindNext(this.Topics.GetById(newest)).Should().BeNull();
    }

    [Test]
    [Description("UpdateLastPostAsync picks the newest approved, not deleted message")]
    public async Task UpdateLastPost_Test()
    {
        var now = DateTime.UtcNow;
        var topic = this.db.AddTopic(this.forumId, this.alice);
        var older = this.db.AddMessage(topic, this.alice, posted: now.AddMinutes(-2));
        var newer = this.db.AddMessage(
            topic,
            this.bob,
            posted: now.AddMinutes(-1),
            configure: m => m.Flags = new MessageFlags { IsApproved = true, IsDeleted = true }.BitValue);

        (await this.Topics.GetByIdAsync(topic)).LastMessageID.Should().Be(newer);

        await this.Topics.UpdateLastPostAsync(topic);

        (await this.Topics.GetByIdAsync(topic)).LastMessageID.Should().Be(older);
    }

    [Test]
    [Description("GetUserLastPosted returns the date of the user's newest post")]
    public void GetUserLastPosted_Test()
    {
        var now = DateTime.UtcNow;
        var topic = this.db.AddTopic(this.forumId, this.alice);
        this.db.AddMessage(topic, this.alice, posted: now.AddDays(-2));
        this.db.AddMessage(topic, this.alice, posted: now.AddDays(-1));

        this.Messages.GetUserLastPosted(this.alice).Should().BeCloseTo(now.AddDays(-1), TimeSpan.FromSeconds(1));
        this.Messages.GetUserLastPosted(this.bob).Should().BeNull();
    }

    [Test]
    [Description("GetUserLastPosted with an address only returns the posts of that address (all guests are the same user)")]
    public void GetUserLastPosted_Of_Address_Test()
    {
        var now = DateTime.UtcNow;
        var topic = this.db.AddTopic(this.forumId, this.alice);
        this.db.AddMessage(topic, this.alice, posted: now.AddDays(-2), configure: m => m.IP = "10.0.0.1");
        this.db.AddMessage(topic, this.alice, posted: now.AddDays(-1), configure: m => m.IP = "10.0.0.2");

        this.Messages.GetUserLastPosted(this.alice, "10.0.0.1").Should().BeCloseTo(now.AddDays(-2), TimeSpan.FromSeconds(1));
        this.Messages.GetUserLastPosted(this.alice, "10.0.0.3").Should().BeNull();
        this.Messages.GetUserLastPosted(this.alice).Should().BeCloseTo(now.AddDays(-1), TimeSpan.FromSeconds(1));
    }

    private IRepository<Topic> Topics => this.board.Current.GetRepository<Topic>();

    private IRepository<Message> Messages => this.board.Current.GetRepository<Message>();

    private IRepository<Forum> Forums => this.board.Current.GetRepository<Forum>();

    private IRepository<User> Users => this.board.Current.GetRepository<User>();

    private void LoginAs(int userId)
    {
        var user = this.Users.GetById(userId);

        this.board.PageUser.ID = user.ID;
        this.board.PageUser.Name = user.Name;
        this.board.PageUser.DisplayName = user.DisplayName;
        this.board.User.IsGuest = false;
    }

    private Task<Tuple<Topic, Message>> PostTopicAsync(
        string subject,
        string text,
        bool approved = true,
        string userName = null,
        DateTime? posted = null)
    {
        var user = this.Users.GetById(this.board.PageUser.ID);

        return this.Topics.SaveNewAsync(
            this.Forums.GetById(this.forumId),
            subject,
            string.Empty,
            string.Empty,
            string.Empty,
            text,
            user,
            0,
            userName ?? user.Name,
            user.DisplayName,
            "127.0.0.1",
            posted ?? DateTime.UtcNow,
            new MessageFlags { IsHtml = true, IsBBCode = true, IsApproved = approved });
    }

    private Task<Message> ReplyAsync(Topic topic, string text, int? replyTo = null, DateTime? posted = null, bool approved = true)
    {
        var user = this.Users.GetById(this.board.PageUser.ID);

        return this.Messages.SaveNewAsync(
            this.Forums.GetById(this.forumId),
            topic,
            user,
            text,
            user.Name,
            "127.0.0.1",
            posted ?? DateTime.UtcNow,
            replyTo,
            new MessageFlags { IsHtml = true, IsBBCode = true, IsApproved = approved });
    }

    private Task DeleteAsync(Topic topic, Message message, bool erase)
    {
        return this.Messages.DeleteAsync(
            this.forumId,
            topic.ID,
            this.Messages.GetById(message.ID),
            false,
            "test",
            false,
            erase);
    }

    private int AddTopicWithPost(string subject, DateTime posted)
    {
        var topic = this.db.AddTopic(this.forumId, this.alice, subject);
        this.db.AddMessage(topic, this.alice, posted: posted);
        return topic;
    }
}
