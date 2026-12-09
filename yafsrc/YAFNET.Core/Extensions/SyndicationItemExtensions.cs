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

namespace YAF.Core.Extensions;

using System;
using System.Collections.Generic;
using System.ServiceModel.Syndication;

using YAF.Core.Context;
using YAF.Core.Services.Syndication;
using YAF.Types.Extensions;
using YAF.Types.Interfaces;

using DateTime = System.DateTime;

/// <summary>
/// Extensions for the items of the RSS/Atom feeds.
/// </summary>
public static class SyndicationItemExtensions
{
    /// <summary>
    /// Adds a feed item to the list: the bad words of the title, content and summary are replaced, the author is
    /// the last contributor of the feed.
    /// </summary>
    /// <param name="currentList">
    /// The list of the feed items.
    /// </param>
    /// <param name="title">
    /// The title.
    /// </param>
    /// <param name="content">
    /// The content (html).
    /// </param>
    /// <param name="summary">
    /// The summary (html; when not set, the content is used).
    /// </param>
    /// <param name="link">
    /// The link of the item.
    /// </param>
    /// <param name="id">
    /// The id of the item.
    /// </param>
    /// <param name="posted">
    /// The date the item was posted.
    /// </param>
    /// <param name="feed">
    /// The feed the item belongs to.
    /// </param>
    public static void AddSyndicationItem(
        this List<SyndicationItem> currentList,
        string title,
        string content,
        string summary,
        string link,
        string id,
        DateTime posted,
        FeedItem feed)
    {
        var si = new SyndicationItem(
            BoardContext.Current.Get<IBadWordReplace>().Replace(title),
            new TextSyndicationContent(
                BoardContext.Current.Get<IBadWordReplace>().ReplaceHtml(content),
                TextSyndicationContentKind.Html),
            new Uri(link),
            id,
            new DateTimeOffset(posted)) { PublishDate = new DateTimeOffset(posted) };

        si.Authors.Add(
            new SyndicationPerson(string.Empty, feed.Contributors[^1].Name, string.Empty));
        si.SourceFeed = feed;
        if (summary.IsNotSet())
        {
            si.Summary = new TextSyndicationContent(
                BoardContext.Current.Get<IBadWordReplace>().ReplaceHtml(content),
                TextSyndicationContentKind.Html);
        }
        else
        {
            si.Summary = new TextSyndicationContent(
                BoardContext.Current.Get<IBadWordReplace>().ReplaceHtml(summary),
                TextSyndicationContentKind.Html);
        }

        currentList.Add(si);
    }

    /// <summary>
    /// Creates a feed person for a user with the display name (or the user name when display names are disabled)
    /// and the link to the profile of the user.
    /// </summary>
    /// <param name="userEmail">The email.</param>
    /// <param name="userId">The user Id.</param>
    /// <param name="userName">The user name (when not set, the name is loaded by the user id).</param>
    /// <param name="userDisplayName">The user display name (when not set, the name is loaded by the user id).</param>
    /// <returns>The feed person.</returns>
    public static SyndicationPerson NewSyndicationPerson(
        string userEmail,
        int userId,
        string userName,
        string userDisplayName)
    {
        string userNameToShow;

        if (BoardContext.Current.BoardSettings.EnableDisplayName)
        {
            userNameToShow = userDisplayName.IsNotSet()
                ? BoardContext.Current.Get<IUserDisplayName>().GetNameById(userId)
                : userDisplayName;
        }
        else
        {
            userNameToShow = userName.IsNotSet()
                ? BoardContext.Current.Get<IUserDisplayName>().GetNameById(userId)
                : userName;
        }

        return new SyndicationPerson(
            userEmail,
            userNameToShow,
            BoardContext.Current.Get<ILinkBuilder>().GetUserProfileLink(userId, userNameToShow));
    }
}