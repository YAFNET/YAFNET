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

namespace YAF.Core.Services;

using System.Collections.Generic;
using System.IO;
using System.Web;

using MimeKit;

using YAF.Types.Objects.Model;

/// <summary>
///     The digest email: the topics with new posts, each in the HTML digest topic template, inside the HTML email
///     template of the theme.
/// </summary>
public class TemplateDigestEmail : IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TemplateDigestEmail"/> class.
    /// </summary>
    /// <param name="topics">The topics of the digest.</param>
    public TemplateDigestEmail(List<PagedTopic> topics)
    {
        this.HtmlTemplateFileName = "EmailTemplate.html";
        this.HtmlDigestTopicTemplateFileName = "DigestTopicTemplate.html";

        this.Topics = topics;

        var logoUrl =
            $"/{this.Get<BoardFolders>().Logos}/{this.Get<BoardSettings>().ForumLogo}";

        this.TemplateParams["{forumname}"] = this.Get<BoardSettings>().Name;
        this.TemplateParams["{forumlink}"] = this.Get<ILinkBuilder>().ForumUrl;
        this.TemplateParams["%%forumlink%%"] = this.Get<ILinkBuilder>().ForumUrl;
        this.TemplateParams["%%logo%%"] = $"{this.Get<BoardInfo>().ForumBaseUrl}{logoUrl}";
        this.TemplateParams["%%manageLink%%"] = this.Get<ILinkBuilder>().GetAbsoluteLink(ForumPages.Profile_Subscriptions);
    }

    /// <summary>
    ///     Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    ///     Gets or sets the language file of the email (of the recipient); empty for the current language.
    /// </summary>
    public string TemplateLanguageFile { get; set; }

    /// <summary>
    /// Gets or sets the topics of the digest.
    /// </summary>
    /// <value>The topics.</value>
    public List<PagedTopic> Topics { get; set; }

    /// <summary>
    /// Gets or sets the file name of the HTML template of a topic in the theme folder (default <c>DigestTopicTemplate.html</c>).
    /// </summary>
    public string HtmlDigestTopicTemplateFileName { get; set; }

    /// <summary>
    /// Gets or sets the file name of the HTML email template in the theme folder (default <c>EmailTemplate.html</c>).
    /// </summary>
    public string HtmlTemplateFileName { get; set; }

    /// <summary>
    ///     Gets or sets the parameters of the email template: the placeholder (e.g. <c>{forumname}</c>) and its value.
    /// </summary>
    public IDictionary<string, string> TemplateParams { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// Gets or sets the parameters of the topic template, set for each topic.
    /// </summary>
    /// <value>The template topic parameters.</value>
    public IDictionary<string, string> TemplateTopicParams { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// Creates the digest email (HTML only, the text body says that an HTML viewer is needed).
    /// </summary>
    /// <param name="fromAddress">
    /// The from address (also the reply-to address).
    /// </param>
    /// <param name="toAddress">
    /// The to address.
    /// </param>
    /// <param name="subject">
    /// The subject.
    /// </param>
    /// <returns>
    /// The email.
    /// </returns>
    public MimeMessage CreateEmail(MailboxAddress fromAddress, MailboxAddress toAddress, string subject)
    {
        // Create Mail Message
        return this.Get<IMailService>().CreateMessage(
            fromAddress,
            toAddress,
            fromAddress,
            subject,
            "You must have HTML Email Viewer to View.",
            this.ProcessHtml(subject));
    }

    /// <summary>
    /// Creates the HTML body: the subject and the topics inside the HTML email template.
    /// </summary>
    /// <param name="subject">The subject (the first line of the content).</param>
    /// <returns>The HTML body.</returns>
    public string ProcessHtml(string subject)
    {
        var path =
            $"{this.Get<BoardInfo>().WebRootPath}{this.Get<ITheme>().BuildThemePath(this.HtmlTemplateFileName).Replace("/", Path.DirectorySeparatorChar.ToString())}";

        var htmlTemplate = File.ReadAllText(path);

        var formattedBody = new StringBuilder();

        formattedBody.AppendLine(subject);

        this.Topics.ForEach(topic => formattedBody.Append(this.ProcessTopic(topic)));

        this.TemplateParams["{manageText}"] = this.Get<ILocalization>().GetText("DIGEST", "REMOVALTEXT", this.TemplateLanguageFile);

        this.TemplateParams["{manageLinkText}"] =
            this.Get<ILocalization>().GetText("DIGEST", "REMOVALLINK", this.TemplateLanguageFile);

        var html = this.TemplateParams.Keys.Aggregate(
            htmlTemplate,
            (current, key) => current.Replace(key, this.TemplateParams[key]));

        return html.Replace("{CONTENT}", formattedBody.ToString());
    }

    /// <summary>
    /// Creates the HTML of a topic with the topic template: name, forum, replies, starter, link and the
    /// beginning of the last message as plain text (without the hidden content).
    /// </summary>
    /// <param name="topic">The topic.</param>
    /// <returns>The HTML of the topic.</returns>
    private string ProcessTopic(PagedTopic topic)
    {
        var path =
            $"{this.Get<BoardInfo>().WebRootPath}{this.Get<ITheme>().BuildThemePath(this.HtmlDigestTopicTemplateFileName).Replace("/", Path.DirectorySeparatorChar.ToString())}";

        var htmlTemplate = File.ReadAllText(path);

        var commentsText = this.Get<ILocalization>().GetText("DIGEST", "COMMENTS", this.TemplateLanguageFile);
        var starterText = this.Get<ILocalization>().GetText("DIGEST", "STARTEDBY", this.TemplateLanguageFile);

        // names are user input (e.g. the name a guest chooses), the template is html
        this.TemplateTopicParams["{topicName}"] = HttpUtility.HtmlEncode(topic.Subject);
        this.TemplateTopicParams["{forumName}"] = HttpUtility.HtmlEncode(topic.ForumName);
        this.TemplateTopicParams["{replies}"] = string.Format(
            commentsText,
            topic.Replies);
        this.TemplateTopicParams["{starter}"] = string.Format(
            starterText,
            HttpUtility.HtmlEncode(topic.Starter));
        this.TemplateTopicParams["{link}"] =
            this.Get<ILocalization>().GetText("DIGEST", "LINK", this.TemplateLanguageFile);
        // decode first, older html posts contain entities (no double encoding)
        this.TemplateTopicParams["{message}"] = HttpUtility.HtmlEncode(
            HttpUtility.HtmlDecode(
                BBCodeHelper.StripBBCode(
                        HtmlTagHelper.StripHtml(
                            HtmlTagHelper.CleanHtmlString(
                                // hidden content (hide, hide-reply, hide-thanks, ...) is only shown in the forum
                                this.Get<IFormatMessage>().RemoveHiddenBBCodeContent(topic.LastMessage))))
                    .RemoveMultipleWhitespace().Truncate(200)));

        this.TemplateTopicParams["%%topicLink%%"] = this.Get<ILinkBuilder>().GetAbsoluteLink(
            ForumPages.Posts,
            new { m = topic.LastMessageID, name = topic.Subject, t = topic.TopicID });

        var html = this.TemplateTopicParams.Keys.Aggregate(
            htmlTemplate,
            (current, key) => current.Replace(key, this.TemplateTopicParams[key]));

        return html;
    }
}