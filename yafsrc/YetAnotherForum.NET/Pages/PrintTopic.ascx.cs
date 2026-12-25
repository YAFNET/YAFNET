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

using YAF.Types.Models;

/// <summary>
/// Print topic Page.
/// </summary>
public partial class PrintTopic : ForumPage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "PrintTopic" /> class.
    /// </summary>
    public PrintTopic()
        : base("PRINTTOPIC", ForumPages.PrintTopic)
    {
    }

    /// <summary>
    /// Gets the print body.
    /// </summary>
    /// <param name="o">The o.</param>
    /// <returns>
    /// The get print body.
    /// </returns>
    protected string GetPrintBody(object o)
    {
        var row = (PagedMessage)o;

        var message = row.Message;

        message = this.Get<IFormatMessage>().Format(row.MessageID, message, new MessageFlags(row.Flags));

        // Remove HIDDEN Text
        message = this.Get<IFormatMessage>().RemoveHiddenBBCodeContent(message);

        message = this.Get<IFormatMessage>().RemoveCustomBBCodes(message);

        return message;
    }

    /// <summary>
    /// Gets the print header.
    /// </summary>
    /// <param name="o">The o.</param>
    /// <returns>
    /// The get print header.
    /// </returns>
    protected string GetPrintHeader(object o)
    {
        var row = (PagedMessage)o;
        return
            $"<strong>{this.GetText("postedby")}: {this.HtmlEncode(this.PageBoardContext.BoardSettings.EnableDisplayName ? row.DisplayName : row.UserName)}</strong> - {this.Get<IDateTimeService>().FormatDateTime(row.Posted)}";
    }

    /// <summary>
    /// The page_ load.
    /// </summary>
    /// <param name="sender">
    /// The sender.
    /// </param>
    /// <param name="e">
    /// The e.
    /// </param>
    protected void Page_Load(object sender, EventArgs e)
    {
        // without a topic (e.g. a topic in a disabled category) the read access is the access to the forum of the address
        if (!this.Get<HttpRequestBase>().QueryString.Exists("t") || this.PageBoardContext.PageTopic is null
                                                                 || !this.PageBoardContext.ForumReadAccess)
        {
            this.Get<LinkBuilder>().AccessDenied();
        }

        this.ShowToolBar = false;

        if (this.IsPostBack)
        {
            return;
        }

        // deleted posts are not printed (the topic only shows a placeholder for them, the print view showed the text)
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

        this.Posts.DataSource = posts;

        this.DataBind();
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddRoot();
        this.PageBoardContext.PageLinks.AddCategory(this.PageBoardContext.PageCategory);

        this.PageBoardContext.PageLinks.AddForum(this.PageBoardContext.PageForum);
        this.PageBoardContext.PageLinks.AddTopic(this.PageBoardContext.PageTopic);
    }
}