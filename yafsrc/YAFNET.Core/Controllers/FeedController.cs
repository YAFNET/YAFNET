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

namespace YAF.Core.Controllers;

using System;
using System.IO;
using System.ServiceModel.Syndication;
using System.Threading.Tasks;
using System.Xml;

using YAF.Core.BasePages;

/// <summary>
/// The Atom feeds of the forum: the latest posts, the topics of a forum and the posts of a topic.
/// </summary>
[Route("api/[controller]")]
public class Feed : ForumBaseController
{
    /// <summary>
    /// Gets the feed of the latest posts of the board. Needs the feed links and the active discussions to be on and the
    /// feed access permission of the board settings.
    /// </summary>
    /// <returns>The feed, or not found when the feed is off, the user lacks the permission or the feed could not be created.</returns>
    [Produces("application/atom+xml")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ActionResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetLatestPosts")]
    public async Task<ActionResult> GetLatestPosts()
    {
        if ((this.PageBoardContext.IsGuest && this.Get<BoardSettings>().RequireLogin) ||
            !this.Get<BoardSettings>().ShowAtomLink || !(this.Get<BoardSettings>().ShowActiveDiscussions && this
                .Get<IPermissions>()
                .Check(this.Get<BoardSettings>().PostLatestFeedAccess)))
        {
            return this.NotFound();
        }


        try
        {
            var feed = await this.Get<SyndicationFeeds>().GetPostLatestFeedAsync();

            var settings = new XmlWriterSettings { Encoding = Encoding.UTF8, Async = true };

            using var stream = new MemoryStream();
            await using (var xmlWriter = XmlWriter.Create(stream, settings))
            {
                var formatter = new Atom10FeedFormatter(feed);
                formatter.WriteTo(xmlWriter);
                await xmlWriter.FlushAsync();
            }

            return this.File(stream.ToArray(), "application/atom+xml; charset=utf-8");
        }
        catch (Exception)
        {
            return this.NotFound();
        }
    }

    /// <summary>
    /// Gets the feed of the topics of a forum. Needs the feed links to be on, read access to the forum and the
    /// feed access permission of the board settings.
    /// </summary>
    /// <param name="f">The forum identifier.</param>
    /// <returns>The feed, or not found when the feed is off, the user lacks the permission or the feed could not be created.</returns>
    [Produces("application/atom+xml")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ActionResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetTopicsFeed")]
    public async Task<ActionResult> GetTopicsFeed(int f)
    {
        if ((this.PageBoardContext.IsGuest && this.Get<BoardSettings>().RequireLogin) ||
            !this.Get<BoardSettings>().ShowAtomLink || !(this.PageBoardContext.ForumReadAccess && this
                .Get<IPermissions>()
                .Check(this.Get<BoardSettings>().TopicsFeedAccess)))
        {
            return this.NotFound();
        }

        try
        {
            var feed = await this.Get<SyndicationFeeds>().GetTopicsFeedAsync(f);

            var settings = new XmlWriterSettings { Encoding = Encoding.UTF8, Async = true };

            using var stream = new MemoryStream();
            await using (var xmlWriter = XmlWriter.Create(stream, settings))
            {
                var formatter = new Atom10FeedFormatter(feed);
                formatter.WriteTo(xmlWriter);
                await xmlWriter.FlushAsync();
            }

            return this.File(stream.ToArray(), "application/atom+xml; charset=utf-8");
        }
        catch (Exception)
        {
            return this.NotFound();
        }
    }

    /// <summary>
    /// Gets the feed of the posts of a topic. Needs the feed links to be on, read access to the forum and the
    /// feed access permission of the board settings.
    /// </summary>
    /// <param name="t">The topic identifier (must be the topic of the page, a post in the address can be of another one).</param>
    /// <returns>The feed, or not found when the feed is off, the user lacks the permission or the feed could not be created.</returns>
    [Produces("application/atom+xml")]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(ActionResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("GetPostsFeed")]
    public async Task<ActionResult> GetPostsFeed(int t)
    {
        if ((this.PageBoardContext.IsGuest && this.Get<BoardSettings>().RequireLogin) ||
            !this.Get<BoardSettings>().ShowAtomLink || !(this.PageBoardContext.ForumReadAccess && this
                .Get<IPermissions>()
                .Check(this.Get<BoardSettings>().PostsFeedAccess)))
        {
            return this.NotFound();
        }

        // the read access is the access to the forum of the page topic, with a post id (m) in the address that is the
        // topic of the post and not the requested topic
        if (this.PageBoardContext.PageTopic?.ID != t)
        {
            return this.NotFound();
        }

        try
        {
            var feed = await this.Get<SyndicationFeeds>().GetPostsFeedAsync(t);

            var settings = new XmlWriterSettings { Encoding = Encoding.UTF8, Async = true };

            using var stream = new MemoryStream();
            await using (var xmlWriter = XmlWriter.Create(stream, settings))
            {
                var formatter = new Atom10FeedFormatter(feed);
                formatter.WriteTo(xmlWriter);
                await xmlWriter.FlushAsync();
            }

            return this.File(stream.ToArray(), "application/atom+xml; charset=utf-8");
        }
        catch (Exception)
        {
            return this.NotFound();
        }
    }
}