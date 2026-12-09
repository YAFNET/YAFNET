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

namespace YAF.Web.HtmlHelpers;

using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Renders a topic in the topic list.
/// </summary>
public static class TopicContainerHtmlHelper
{
    /// <summary>
    /// Renders the row of a topic in the topic list: the topic icon, the status badge (moved, poll, sticky,
    /// announcement), the new posts badge, the linked name, the replies and views, a pager to the pages of the
    /// topic, the description, the topic starter (with a button to mark a read topic as unread) and the last post.
    /// </summary>
    /// <param name="htmlHelper">
    /// The html helper.
    /// </param>
    /// <param name="topic">
    /// The Paged Topic
    /// </param>
    /// <param name="isLastItem">
    /// Whether it is the last topic of the list (rendered without the bottom border).
    /// </param>
    /// <returns>
    /// The row of the topic.
    /// </returns>
    public static IHtmlContent TopicContainer(
        this IHtmlHelper htmlHelper,
        PagedTopic topic,
        bool isLastItem)
    {
        var content = new HtmlContentBuilder();

        var context = BoardContext.Current;

        var lastRead = context.Get<IReadTrackCurrentUser>().GetForumTopicRead(
            topic.ForumID,
            topic.TopicID,
            topic.LastForumAccess ?? DateTimeHelper.SqlDbMinTime(),
            topic.LastTopicAccess ?? DateTimeHelper.SqlDbMinTime());

        var mainDiv = new TagBuilder(HtmlTag.Div);

        mainDiv.AddCssClass(isLastItem ? "row" : "row border-bottom mb-3 pb-3");

        // the real-time updates replace the row of the topic
        mainDiv.MergeAttribute("data-topic-id", topic.TopicID.ToString(CultureInfo.InvariantCulture));

        var titleColumn = new TagBuilder(HtmlTag.Div);

        titleColumn.AddCssClass("col-md-8 topic-main");

        // the icon has its own column, the title, the counts, the description and the starter wrap next to it
        var topicBody = new TagBuilder(HtmlTag.Div);

        topicBody.AddCssClass("topic-body");

        // h3: the topic list follows the h2 of the page header (and the h3 of the sub forums)
        var header = new TagBuilder(HtmlTag.H3);

        header.AddCssClass("h5");

        var topicIcon = new TagBuilder(HtmlTag.A);

        topicIcon.AddCssClass("topic-icon-legend-popvover");
        topicIcon.AddCssClass("rounded");

        topicIcon.MergeAttribute(HtmlAttribute.Tabindex, "0");
        topicIcon.MergeAttribute(HtmlAttribute.Role, HtmlTag.Button);
        topicIcon.MergeAttribute(HtmlAttribute.AriaLabel, "topic indicator icon");
        topicIcon.MergeAttribute("data-bs-toggle", "popover");
        topicIcon.MergeAttribute(HtmlAttribute.Href, "#!");

        topicIcon.InnerHtml.AppendHtml(GetTopicIcon(topic, lastRead, htmlHelper));

        titleColumn.InnerHtml.AppendHtml(topicIcon);

        var priorityMessage = RenderPriorityMessage(topic, htmlHelper);

        if (priorityMessage is not null)
        {
            header.InnerHtml.AppendHtml(priorityMessage);
        }

        var topicLink = new TagBuilder(HtmlTag.A);

        topicLink.AddCssClass("topic-title");

        topicLink.MergeAttribute(HtmlAttribute.Href, context.Get<ILinkBuilder>().GetTopicLink(topic.LinkTopicID, topic.Subject));

        topicLink.InnerHtml.AppendHtml(FormatTopicName(topic, htmlHelper));

        if (topic.LastMessageID.HasValue && topic.LastPosted > lastRead)
        {
            var success = new TagBuilder(HtmlTag.Span);

            success.AddCssClass("badge text-bg-success me-1");

            success.InnerHtml.Append(context.Get<ILocalization>().GetText("NEW_POSTS"));

            header.InnerHtml.AppendHtml(success);
        }

        header.InnerHtml.AppendHtml(topicLink);

        if (!topic.TopicMovedID.HasValue)
        {
            // Render Replies & Views
            var repliesLabel = new TagBuilder(HtmlTag.Span);

            repliesLabel.AddCssClass("badge text-light-emphasis bg-light-subtle ms-1 me-1");

            repliesLabel.MergeAttribute(HtmlAttribute.Title, context.Get<ILocalization>().GetText("MODERATE", "REPLIES"));

            repliesLabel.MergeAttribute("data-bs-toggle", "tooltip");

            repliesLabel.InnerHtml.AppendHtml(htmlHelper.Icon("comment", " ", "far"));
            repliesLabel.InnerHtml.Append(FormatReplies(topic));

            header.InnerHtml.AppendHtml(repliesLabel);

            var viewsLabel = new TagBuilder(HtmlTag.Span);

            viewsLabel.AddCssClass("badge text-light-emphasis bg-light-subtle");

            viewsLabel.MergeAttribute(HtmlAttribute.Title, context.Get<ILocalization>().GetText("MODERATE", "VIEWS"));
            viewsLabel.MergeAttribute("data-bs-toggle", "tooltip");

            viewsLabel.InnerHtml.AppendHtml(htmlHelper.Icon("eye", " ", "far"));
            viewsLabel.InnerHtml.Append(FormatViews(topic));

            header.InnerHtml.AppendHtml(viewsLabel);
        }

        // Render Pager
        var actualPostCount = topic.Replies + 1;

        if (context.BoardSettings.ShowDeletedMessages)
        {
            // add deleted posts not included in replies...
            actualPostCount += topic.NumPostsDeleted;
        }

        header.InnerHtml.AppendHtml(
            CreatePostPager(
                topic,
                actualPostCount,
                context.BoardSettings.PostsPerPage,
                topic.LinkTopicID));

        topicBody.InnerHtml.AppendHtml(header);

        var topicDescription = HtmlTagHelper.StripHtml(topic.Description);

        if (topicDescription.IsSet())
        {
            RenderTopicDescription(topicDescription, topicBody);
        }

        var starter = RenderTopicStarter(htmlHelper, topic, context);

        // a read topic can be marked as unread again (the script of the list sends it, the row shows it as unread)
        if (!context.IsGuest && topic.LastMessageID.HasValue && !topic.TopicMovedID.HasValue && topic.LastPosted <= lastRead)
        {
            starter.InnerHtml.AppendHtml(RenderMarkUnreadButton(htmlHelper, topic, context));
        }

        topicBody.InnerHtml.AppendHtml(starter);

        titleColumn.InnerHtml.AppendHtml(topicBody);

        mainDiv.InnerHtml.AppendHtml(titleColumn);

        // No Last Post
        return !topic.LastMessageID.HasValue
            ? content.AppendHtml(mainDiv)
            : RenderLastPost(htmlHelper, topic, mainDiv, content);
    }

    /// <summary>
    /// Adds the column with the last post of the topic to the row and the row to the content.
    /// </summary>
    /// <param name="htmlHelper">The HTML helper.</param>
    /// <param name="topic">The topic.</param>
    /// <param name="mainDiv">The row of the topic.</param>
    /// <param name="content">The content the row is added to.</param>
    /// <returns>The content.</returns>
    private static IHtmlContentBuilder RenderLastPost(IHtmlHelper htmlHelper, PagedTopic topic, TagBuilder mainDiv, HtmlContentBuilder content)
    {
        var lastPostColumn = new TagBuilder(HtmlTag.Div);

        lastPostColumn.AddCssClass("col-md-4");

        // the topic is the row itself, the new posts badge is next to its name
        lastPostColumn.InnerHtml.AppendHtml(
            htmlHelper.LastPost(
                new LastPostItem
                {
                    TopicID = topic.TopicID,
                    TopicName = topic.Subject,
                    ShowTopic = false,
                    MessageID = topic.LastMessageID,
                    UserID = topic.LastUserID!.Value,
                    UserName = topic.LastUserName,
                    UserDisplayName = topic.LastUserDisplayName,
                    UserStyle = topic.LastUserStyle,
                    UserSuspended = topic.LastUserSuspended,
                    Posted = topic.LastPosted!.Value
                }));

        mainDiv.InnerHtml.AppendHtml(lastPostColumn);

        return content.AppendHtml(mainDiv);
    }

    /// <summary>
    /// Renders the button that marks a read topic as unread.
    /// </summary>
    /// <param name="htmlHelper">The HTML helper.</param>
    /// <param name="topic">The topic.</param>
    /// <param name="context">The context.</param>
    /// <returns>The button.</returns>
    private static TagBuilder RenderMarkUnreadButton(IHtmlHelper htmlHelper, PagedTopic topic, BoardContext context)
    {
        var localization = context.Get<ILocalization>();
        var text = localization.GetText("POSTS", "MARK_TOPIC_UNREAD");

        var button = new TagBuilder(HtmlTag.Button);

        button.AddCssClass("btn btn-link btn-sm topic-mark-unread");

        button.MergeAttribute(HtmlAttribute.Type, HtmlTag.Button);
        button.MergeAttribute(HtmlAttribute.Title, text);
        button.MergeAttribute(HtmlAttribute.AriaLabel, text);
        button.MergeAttribute(
            "data-mark-unread-url",
            context.Get<IUrlHelper>().Action("MarkUnread", "ReadTracking", new { t = topic.TopicID }));
        button.MergeAttribute("data-new-text", localization.GetText("NEW_POSTS"));

        button.InnerHtml.AppendHtml(htmlHelper.Icon("envelope", string.Empty, "far", marginEnd: false));

        return button;
    }

    /// <summary>
    /// Renders who started the topic and when.
    /// </summary>
    /// <param name="htmlHelper">The HTML helper.</param>
    /// <param name="topic">The topic.</param>
    /// <param name="context">The context.</param>
    /// <returns>The <c>div</c> with the starter and the time.</returns>
    private static TagBuilder RenderTopicStarter(IHtmlHelper htmlHelper, PagedTopic topic, BoardContext context)
    {
        var starter = new TagBuilder(HtmlTag.Div);

        starter.AddCssClass("topic-starter-meta");

        // the line is the topic starter (for screen readers, others see it below the topic)
        var label = new TagBuilder(HtmlTag.Span);

        label.AddCssClass("visually-hidden");

        label.InnerHtml.Append(context.Get<ILocalization>().GetText("TOPICS", "TOPIC_STARTER"));

        starter.InnerHtml.AppendHtml(label);

        starter.InnerHtml.AppendHtml(
            htmlHelper.UserLink(
                topic.UserID,
                context.BoardSettings.EnableDisplayName && topic.StarterDisplay.IsSet()
                    ? topic.StarterDisplay
                    : topic.Starter,
                topic.StarterSuspended,
                topic.StarterStyle,
                topic.UserID == context.GuestUserID));

        starter.InnerHtml.AppendHtml(LastPostHtmlHelper.Separator());

        starter.InnerHtml.AppendHtml(htmlHelper.DisplayDateTime(DateTimeFormat.BothTopic, topic.Posted));

        return starter;
    }

    private static void RenderTopicDescription(string topicDescription, TagBuilder titleColumn)
    {
        var descriptionHeader = new TagBuilder(HtmlTag.H6);

        descriptionHeader.AddCssClass("card-subtitle text-body-secondary");

        descriptionHeader.InnerHtml.Append(topicDescription);

        titleColumn.InnerHtml.AppendHtml(descriptionHeader);
    }

    /// <summary>
    /// Gets the icon of a topic: a comment icon (green with new posts) with a second icon for a moved, locked or
    /// popular (fire) topic.
    /// </summary>
    /// <param name="item">
    ///     The topic.
    /// </param>
    /// <param name="lastRead">
    ///     The time the current user last read the topic.
    /// </param>
    /// <param name="htmlHelper">The HTML helper.</param>
    /// <returns>
    /// The stacked icons
    /// </returns>
    private static IHtmlContent GetTopicIcon(PagedTopic item, DateTime lastRead, IHtmlHelper htmlHelper)
    {
        var lastPosted = item.LastPosted ?? DateTimeHelper.SqlDbMinTime();

        var topicFlags = new TopicFlags(item.TopicFlags);
        var forumFlags = new ForumFlags(item.ForumFlags);

        var isHotTopic = IsPopularTopic(lastPosted, item);

        if (item.TopicMovedID.HasValue)
        {
            return htmlHelper.IconStack(
                "comment",
                "text-secondary",
                "arrows-alt",
                "fa-inverse",
                "fa-1x");
        }

        var topic = isHotTopic ? "fire" : "comment";

        if (lastPosted > lastRead)
        {
            if (topicFlags.IsLocked || forumFlags.IsLocked)
            {
                return htmlHelper.IconStack(
                    "comment",
                    "text-success",
                    "lock",
                    "fa-inverse",
                    "fa-1x");
            }

            return htmlHelper.IconStack(
                "comment",
                "text-success",
                topic,
                "fa-inverse",
                "fa-1x");
        }

        if (topicFlags.IsLocked || forumFlags.IsLocked)
        {
            return htmlHelper.IconStack(
                "comment",
                "text-secondary",
                "lock",
                "fa-inverse",
                "fa-1x");
        }

        return htmlHelper.IconStack(
            "comment",
            "text-secondary",
            topic,
            "fa-inverse",
            "fa-1x");
    }

    /// <summary>
    /// Checks whether the topic is popular (hot): the last post is within the popular topic days and the topic has at
    /// least the popular number of replies or views (board settings).
    /// </summary>
    /// <param name="lastPosted">
    /// The time of the last post (UTC).
    /// </param>
    /// <param name="item">
    /// The topic.
    /// </param>
    /// <returns>
    /// <c>true</c> if the topic is popular
    /// </returns>
    private static bool IsPopularTopic(DateTime lastPosted, PagedTopic item)
    {
        // the time of the last post is stored in UTC
        if (lastPosted > DateTime.UtcNow.AddDays(-BoardContext.Current.BoardSettings.PopularTopicDays))
        {
            return item.Replies >= BoardContext.Current.BoardSettings.PopularTopicReplys ||
                   item.Views >= BoardContext.Current.BoardSettings.PopularTopicViews;
        }

        return false;
    }

    /// <summary>
    /// Creates the status badge of a topic (moved, poll, sticky or announcement).
    /// </summary>
    /// <param name="item">
    /// The topic.
    /// </param>
    /// <param name="htmlHelper">The HTML helper.</param>
    /// <returns>The badge, or <c>null</c> if the topic has no status.</returns>
    private static TagBuilder RenderPriorityMessage(PagedTopic item, IHtmlHelper htmlHelper)
    {
        var priorityLabel = new TagBuilder(HtmlTag.Span);

        if (item.TopicMovedID.HasValue)
        {
            priorityLabel.InnerHtml.AppendHtml(htmlHelper.IconHeader("arrows-alt", "ICONLEGEND", "MOVED", "", " "));

            priorityLabel.AddCssClass("badge text-bg-secondary me-1");

            return priorityLabel;
        }

        if (item.PollID.HasValue)
        {
            priorityLabel.InnerHtml.AppendHtml(htmlHelper.IconHeader("poll-h", "ICONLEGEND", "POLL", "", " "));

            priorityLabel.AddCssClass("badge text-bg-secondary me-1");

            return priorityLabel;
        }

        switch (item.Priority)
        {
            case 1:
                priorityLabel.InnerHtml.AppendHtml(
                    htmlHelper.IconHeader("thumbtack", "ICONLEGEND", "STICKY", "", " "));

                priorityLabel.AddCssClass("badge text-bg-warning me-1");

                return priorityLabel;
            case 2:
                priorityLabel.InnerHtml.AppendHtml(
                    htmlHelper.IconHeader("bullhorn", "ICONLEGEND", "ANNOUNCEMENT", "", " "));

                priorityLabel.AddCssClass("badge text-bg-primary me-1");

                return priorityLabel;
        }

        return null;
    }

    /// <summary>
    /// Formats the topic name: encoded, with the bad words replaced and with the styles of the topic (if styled topic
    /// titles are enabled).
    /// </summary>
    /// <param name="item">The topic.</param>
    /// <param name="htmlHelper">The HTML helper.</param>
    /// <returns>
    /// The <c>span</c> with the topic name
    /// </returns>
    private static TagBuilder FormatTopicName(PagedTopic item, IHtmlHelper htmlHelper)
    {
        var context = BoardContext.Current;

        var topicLabel = new TagBuilder(HtmlTag.Span);

        var topicSubject = context.Get<IBadWordReplace>().ReplaceHtml(htmlHelper.HtmlEncode(item.Subject).ToString());

        topicLabel.InnerHtml.AppendHtml(topicSubject);

        var styles = context.BoardSettings.UseStyledTopicTitles
                         ? context.Get<IStyleTransform>().Decode(item.Styles)
                         : string.Empty;

        if (styles.IsNotSet())
        {
            return topicLabel;
        }

        // the tag builder encodes the attribute value itself
        topicLabel.MergeAttribute(HtmlAttribute.Style, styles);

        return topicLabel;
    }

    /// <summary>
    /// Formats the number of replies (with the deleted posts if they are shown).
    /// </summary>
    /// <param name="item">The topic.</param>
    /// <returns>
    /// The formatted number, or <c>&amp;nbsp;</c> if the number is negative.
    /// </returns>
    private static string FormatReplies(PagedTopic item)
    {
        var repStr = "&nbsp;";

        var replies = item.Replies;
        var numDeleted = item.NumPostsDeleted;

        if (replies < 0)
        {
            return repStr;
        }

        if (BoardContext.Current.BoardSettings.ShowDeletedMessages && numDeleted > 0)
        {
            repStr = $"{replies + numDeleted:N0}";
        }
        else
        {
            repStr = $"{replies:N0}";
        }

        return repStr;
    }

    /// <summary>
    /// Formats the number of views.
    /// </summary>
    /// <param name="item">The topic.</param>
    /// <returns>
    /// The formatted number, or <c>&amp;nbsp;</c> for a moved topic.
    /// </returns>
    private static string FormatViews(PagedTopic item)
    {
        var views = item.Views;
        return item.TopicMovedID.HasValue ? "&nbsp;" : $"{views:N0}";
    }

    /// <summary>
    /// Creates the small pager with links to the pages of the topic (the first page and the last three pages if the
    /// topic has more than four pages).
    /// </summary>
    /// <param name="item">
    /// The topic.
    /// </param>
    /// <param name="count">
    /// The number of posts.
    /// </param>
    /// <param name="pageSize">
    /// The number of posts per page.
    /// </param>
    /// <param name="topicId">
    /// The topic ID.
    /// </param>
    /// <returns>The pager, or nothing if the topic has only one page.</returns>
    private static IHtmlContent CreatePostPager(PagedTopic item, int count, int pageSize, int topicId)
    {
        var context = BoardContext.Current;

        var content = new HtmlContentBuilder();

        const int numToDisplay = 4;
        var pageCount = IPagerExtensions.PageCount(count, pageSize);

        if (pageCount <= 1)
        {
            // No Paging
            return content;
        }

        var buttonGroup = new TagBuilder(HtmlTag.Nav);

        buttonGroup.AddCssClass("ms-2 d-inline-flex");

        var pagination = new TagBuilder(HtmlTag.Ul);

        pagination.AddCssClass("pagination pagination-sm m-0");

        if (pageCount > numToDisplay)
        {
            var pageItemFirst = new TagBuilder(HtmlTag.Li);

            pageItemFirst.AddCssClass("page-item");

            var pageLinkFirst = new TagBuilder(HtmlTag.A);

            pageLinkFirst.AddCssClass("page-link");

            pageLinkFirst.MergeAttribute(
                HtmlAttribute.Href,
                context.Get<ILinkBuilder>().GetTopicLink(topicId, item.Subject));

            pageLinkFirst.InnerHtml.Append("1");

            pageItemFirst.InnerHtml.AppendHtml(pageLinkFirst);
            pagination.InnerHtml.AppendHtml(pageItemFirst);

            // show links from the end
            for (var i = pageCount - (numToDisplay - 1); i < pageCount; i++)
            {
                var post = i + 1;

                var pageItem = new TagBuilder(HtmlTag.Li);

                pageItem.AddCssClass("page-item");

                var pageLink = new TagBuilder(HtmlTag.A);

                pageLink.AddCssClass("page-link");

                pageLink.MergeAttribute(
                    HtmlAttribute.Href,
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Posts, new { t = topicId, name = item.Subject, p = post }));

                pageLink.InnerHtml.Append(post.ToString());

                pageItem.InnerHtml.AppendHtml(pageLink);
                pagination.InnerHtml.AppendHtml(pageItem);
            }
        }
        else
        {
            for (var i = 0; i < pageCount; i++)
            {
                var post = i + 1;

                var pageItem = new TagBuilder(HtmlTag.Li);

                pageItem.AddCssClass("page-item");

                var pageLink = new TagBuilder(HtmlTag.A);

                pageLink.AddCssClass("page-link");

                pageLink.MergeAttribute(
                    HtmlAttribute.Href,
                    context.Get<ILinkBuilder>().GetLink(ForumPages.Posts, new { t = topicId, name = item.Subject, p = post }));

                pageLink.InnerHtml.Append(post.ToString());

                pageItem.InnerHtml.AppendHtml(pageLink);
                pagination.InnerHtml.AppendHtml(pageItem);
            }
        }

        buttonGroup.InnerHtml.AppendHtml(pagination);

        return content.AppendHtml(buttonGroup);
    }
}