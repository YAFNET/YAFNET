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

namespace YAF.Tests.Helpers;

using System.Globalization;

using Autofac;

using NSubstitute;

using YAF.Tests.TestInfrastructure;
using YAF.Types.Constants;
using YAF.Types.Flags;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models;

/// <summary>
/// The icons and texts of the entries of the moderation log.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ModerationLogHelperTests
{
    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        var dateTime = Substitute.For<IDateTimeService>();

        dateTime.FormatDateTimeShort(Arg.Any<DateTime>())
            .Returns(call => call.Arg<DateTime>().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        this.board = new TestBoardContext(b => b.RegisterInstance(dateTime).As<IDateTimeService>());

        this.board.Localization
            .Add("MODERATION_LOG", "ACTION_SUSPEND", "Suspended until {1}")
            .Add("MODERATION_LOG", "ACTION_MOVETOPIC", "Moved {0} to {1}")
            .Add("MODERATION_LOG", "ACTION_DELETEPOST", "Deleted a post in {0}");

        this.board.LinkBuilder.GetLink(ForumPages.Post, Arg.Any<object>()).Returns("/post/7");
        this.board.LinkBuilder.GetLink(ForumPages.Posts, Arg.Any<object>()).Returns("/topic/3");
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("Every action has an icon of its own kind, an unknown one the gavel")]
    public void Icon_Test()
    {
        foreach (var action in Enum.GetValues<ModerationActionType>())
        {
            ModerationLogHelper.Icon(action).Should().NotBeNullOrEmpty().And.NotBe("gavel", $"{action} has an icon");
        }

        ModerationLogHelper.Icon(ModerationActionType.LockTopic).Should().Be("lock");
        ModerationLogHelper.Icon(ModerationActionType.UnlockTopic).Should().Be("lock-open");
        ModerationLogHelper.Icon((ModerationActionType)999).Should().Be("gavel");
    }

    [Test]
    [Description("The notification tells about the action, or about the decision of the appeal")]
    public void NotificationTag_Test()
    {
        ModerationLogHelper.NotificationTag(false, new ModerationAction()).Should().Be("MODERATION_MSG");
        ModerationLogHelper.NotificationTag(true, new ModerationAction { AppealStatus = (int)AppealStatus.Accepted })
            .Should().Be("APPEAL_ACCEPTED_MSG");
        ModerationLogHelper.NotificationTag(true, new ModerationAction { AppealStatus = (int)AppealStatus.Rejected })
            .Should().Be("APPEAL_REJECTED_MSG");
    }

    [Test]
    [Description("The end of a suspension is shown as a date, a text that is no date as it is")]
    public void Describe_Suspension_Test()
    {
        this.Describe(ModerationActionType.Suspend, null, "2030-01-02T00:00:00Z").Should().Be("Suspended until <strong>2030-01-02</strong>");
        this.Describe(ModerationActionType.Suspend, null, "forever").Should().Be("Suspended until <strong>forever</strong>");
    }

    [Test]
    [Description("The topic is linked (the post if there is one), not a deleted one; the subject and the details are encoded")]
    public void Describe_Topic_Test()
    {
        var topic = new Topic { ID = 3, TopicName = "<b>Topic</b>" };

        this.Describe(ModerationActionType.MoveTopic, topic, "<i>Forum</i>").Should()
            .Be("Moved <a href=\"/topic/3\">&lt;b&gt;Topic&lt;/b&gt;</a> to <strong>&lt;i&gt;Forum&lt;/i&gt;</strong>");
        this.Describe(ModerationActionType.DeletePost, topic, null, 7).Should().Contain("href=\"/post/7\"");

        topic.Flags = new TopicFlags { IsDeleted = true }.BitValue;

        this.Describe(ModerationActionType.DeletePost, topic, null, 7).Should()
            .Be("Deleted a post in <strong>&lt;b&gt;Topic&lt;/b&gt;</strong>");
        this.Describe(ModerationActionType.DeletePost, null, null).Should()
            .Be("Deleted a post in <strong>The subject</strong>", "the subject of the entry if the topic is gone");
    }

    private string Describe(ModerationActionType type, Topic topic, string details, int? messageId = null)
    {
        return ModerationLogHelper.Describe(
            this.board.Current,
            new ModerationAction { Action = (int)type, Subject = "The subject", Details = details, MessageID = messageId },
            topic);
    }
}
