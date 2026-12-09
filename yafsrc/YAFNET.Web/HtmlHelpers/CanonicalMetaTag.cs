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

/// <summary>
/// Renders the canonical link or the robots meta tag of the page.
/// </summary>
public static class CanonicalMetaTagHtmlHelper
{
    /// <summary>
    /// Renders the tag for search engines: on the topic page a <c>&lt;link rel="canonical"&gt;</c> to the topic
    /// (or <c>noindex,follow</c> if the page shows a single message), on the board index and the topics of a forum
    /// nothing, on all other pages a <c>&lt;meta name="robots" content="noindex,follow"&gt;</c>.
    /// </summary>
    /// <param name="htmlHelper">
    /// The html helper.
    /// </param>
    /// <returns>
    /// The canonical link, the robots meta tag or nothing.
    /// </returns>
    public static IHtmlContent CanonicalMetaTag(this IHtmlHelper htmlHelper)
    {
        var context = BoardContext.Current;

        var content = new HtmlContentBuilder();

        // in cases where we are not going to index, but follow, we will not add a canonical tag.
        if (context.CurrentForumPage.PageName == ForumPages.Posts)
        {
            if (htmlHelper.ViewContext.HttpContext.Request.Query.ContainsKey("m")
                || htmlHelper.ViewContext.HttpContext.Request.RouteValues.ContainsKey("m"))
            {
                // add no-index tag
                return content.AppendHtml(GetNoIndexMetaBuilder());
            }

            var link = new TagBuilder(HtmlTag.Link);

            link.MergeAttribute(
                HtmlAttribute.Href,
                context.Get<ILinkBuilder>().GetAbsoluteLink(
                    ForumPages.Posts,
                    new { t = context.PageTopicID, name = context.PageTopic.TopicName }));

            link.MergeAttribute(HtmlAttribute.Rel, "canonical");

            link.TagRenderMode = TagRenderMode.SelfClosing;

            return content.AppendHtml(link);
        }

        if (context.CurrentForumPage.PageName != ForumPages.Index &&
            context.CurrentForumPage.PageName != ForumPages.Topics)
        {
            // there is not much SEO value to having lists indexed
            // because they change as soon as some adds a new topic
            // or post so don't index them, but follow the links
            // add no-index tag
            return content.AppendHtml(GetNoIndexMetaBuilder());
        }

        return content;
    }

    /// <summary>
    /// Creates the <c>&lt;meta name="robots" content="noindex,follow"&gt;</c> tag.
    /// </summary>
    /// <returns>
    /// The meta tag.
    /// </returns>
    private static TagBuilder GetNoIndexMetaBuilder()
    {
        // setup no index meta tag
        var noIndexMeta = new TagBuilder(HtmlTag.Meta);

        noIndexMeta.MergeAttribute("name", "robots");
        noIndexMeta.MergeAttribute("content", "noindex,follow");

        noIndexMeta.TagRenderMode = TagRenderMode.SelfClosing;

        return noIndexMeta;
    }
}