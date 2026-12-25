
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

namespace YAF.Pages;

using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.Flags;
using YAF.Types.Models;
using YAF.Types.Objects.Model;

/// <summary>
/// Print topic Page.
/// </summary>
public class PrintTopicModel : ForumPage
{
    /// <summary>
    /// Gets or sets the announcements.
    /// </summary>
    [BindProperty]
    public List<PagedMessage> Posts { get; set; }

    /// <summary>
    ///   Initializes a new instance of the <see cref = "PrintTopicModel" /> class.
    /// </summary>
    public PrintTopicModel()
        : base("PRINTTOPIC", ForumPages.PrintTopic)
    {
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="t">The topic Id.</param>
    public async Task<IActionResult> OnGetAsync(int? t = null)
    {
        // without a topic (unknown, or in a disabled category) the read access is the access to the forum of the address
        if (!t.HasValue || this.PageBoardContext.PageTopic is null || !this.PageBoardContext.ForumReadAccess)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        // deleted posts are never printed, the topic only shows a placeholder for them (like the feed)
        var posts = this.GetRepository<Message>().PostListPaged(
            this.PageBoardContext.PageTopicID,
            this.PageBoardContext.PageUserID,
            !this.PageBoardContext.IsCrawler,
            false,
            DateTimeHelper.SqlDbMinTime(),
            DateTime.UtcNow,
            0,
            500,
            -1);

        // the message text is the stored bb code, it is formatted (and html encoded) like the feed messages,
        // which also removes hidden and custom bb codes
        foreach (var post in posts)
        {
            post.Message = await this.Get<IFormatMessage>().FormatSyndicationMessageAsync(
                post.Message,
                post.MessageID,
                post.UserID,
                new MessageFlags(post.Flags));
        }

        this.Posts = posts;

        return this.Page();
    }
}