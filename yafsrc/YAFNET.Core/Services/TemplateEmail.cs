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

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using System.Web;

using MimeKit;

/// <summary>
///     An email made of a template of the language file (<c>TEMPLATES</c> page): the text template
///     <c>{TemplateName}_TEXT</c> with the parameters replaced, as text and inside the HTML email template of the theme.
/// </summary>
public class TemplateEmail : IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TemplateEmail"/> class.
    /// </summary>
    /// <param name="templateName">
    /// The template name (the text template is <c>{templateName}_TEXT</c>).
    /// </param>
    public TemplateEmail(string templateName)
    {
        this.HtmlTemplateFileName = "EmailTemplate.html";
        this.TemplateName = templateName;

        var logoUrl =
            $"/{this.Get<BoardFolders>().Logos}/{this.Get<BoardSettings>().ForumLogo}";

        this.TemplateParams["{forumname}"] = this.Get<BoardSettings>().Name;
        this.TemplateParams["{forumlink}"] = this.Get<ILinkBuilder>().ForumUrl;
        this.TemplateParams["%%forumlink%%"] = this.Get<ILinkBuilder>().ForumUrl;
        this.TemplateParams["%%logo%%"] = $"{this.Get<BoardInfo>().ForumBaseUrl}{logoUrl}";
        this.TemplateParams["%%manageLink%%"] =
            this.Get<ILinkBuilder>().GetAbsoluteLink(ForumPages.Profile_Subscriptions);
    }

    /// <summary>
    ///     Gets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    ///     Gets or sets the language file of the template (e.g. of the recipient); empty for the current language.
    /// </summary>
    public string TemplateLanguageFile { get; set; }

    /// <summary>
    ///     Gets or sets the template name (the text template is <c>{TemplateName}_TEXT</c>).
    /// </summary>
    public string TemplateName { get; set; }

    /// <summary>
    /// Gets or sets the file name of the HTML email template in the theme folder (default <c>EmailTemplate.html</c>).
    /// </summary>
    public string HtmlTemplateFileName { get; set; }

    /// <summary>
    ///     Gets or sets the parameters of the template: the placeholder (e.g. <c>{forumname}</c>) and its value.
    /// </summary>
    public IDictionary<string, string> TemplateParams { get; set; } = new Dictionary<string, string>();

    /// <summary>
    /// Sends the email from the email address of the board.
    /// </summary>
    /// <param name="toAddress">
    /// The to address.
    /// </param>
    /// <param name="subject">
    /// The subject.
    /// </param>
    /// <returns>A task that completes when the email is sent (or queued).</returns>
    public Task SendEmailAsync(MailboxAddress toAddress, string subject)
    {
        return this.SendEmailAsync(
            new MailboxAddress(this.Get<BoardSettings>().Name, this.Get<BoardSettings>().ForumEmail),
            toAddress,
            subject);
    }

    /// <summary>
    /// Sends the email (text and HTML body).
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
    /// <returns>A task that completes when the email is sent (or queued).</returns>
    public async Task SendEmailAsync(MailboxAddress fromAddress, MailboxAddress toAddress, string subject)
    {
        var textBody = this.ProcessTemplate($"{this.TemplateName}_TEXT").Trim();

        // just send directly
        await this.Get<IMailService>().SendAsync(
            fromAddress,
            toAddress,
            fromAddress,
            subject,
            textBody,
            await this.ProcessHtmlAsync());
    }

    /// <summary>
    /// Creates the email (text and HTML body) without sending it.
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
    /// The <see cref="MimeMessage"/>.
    /// </returns>
    public async Task<MimeMessage> CreateEmailAsync(MailboxAddress fromAddress, MailboxAddress toAddress, string subject)
    {
        var textBody = this.ProcessTemplate($"{this.TemplateName}_TEXT").Trim();

        // Create Mail Message
        return this.Get<IMailService>().CreateMessage(
            fromAddress,
            toAddress,
            fromAddress,
            subject,
            textBody,
            await this.ProcessHtmlAsync());
    }

    /// <summary>
    /// Gets a template of the language file with the parameters replaced.
    /// </summary>
    /// <param name="templateName">
    /// The template Name.
    /// </param>
    /// <returns>
    /// The text of the template.
    /// </returns>
    public string ProcessTemplate(string templateName)
    {
        return this.ProcessTemplate(templateName, value => value);
    }

    /// <summary>
    /// Gets a template of the language file with the parameters replaced, the values are changed with the format function.
    /// </summary>
    /// <param name="templateName">The template Name.</param>
    /// <param name="formatValue">Changes the values before they are inserted.</param>
    /// <returns>The text of the template.</returns>
    private string ProcessTemplate(string templateName, Func<string, string> formatValue)
    {
        var email = this.ReadTemplate(templateName, this.TemplateLanguageFile);

        if (email.IsSet())
        {
            email = this.TemplateParams.Keys.Aggregate(
                email,
                (current, key) => this.TemplateParams[key].IsSet()
                                      ? current.Replace(key, formatValue(this.TemplateParams[key]))
                                      : current.Replace(key, string.Empty));
        }

        return email;
    }

    /// <summary>
    /// Creates the HTML body: the text template, HTML encoded with its BB codes formatted, inside the HTML email
    /// template of the theme.
    /// </summary>
    /// <returns>
    /// The HTML body.
    /// </returns>
    private async Task<string> ProcessHtmlAsync()
    {
        var path = this.Get<ITheme>().BuildMappedThemePath(this.HtmlTemplateFileName);

        var htmlTemplate = await File.ReadAllTextAsync(path);

        // the values are texts of users (topic names, names, report reasons...): the text is html encoded like
        // the posts, and the brackets of the values are no bb codes (e.g. disguised links or code blocks, which
        // the highlighter decodes), only the bb codes and links of the template text itself are formatted
        const string bracketOpen = "\uE000";
        const string bracketClose = "\uE001";

        var textBody = this.ProcessTemplate(
            $"{this.TemplateName}_TEXT",
            value => value.Replace("[", bracketOpen).Replace("]", bracketClose)).Trim();

        var encodedBody = HttpUtility.HtmlEncode(textBody).Replace(bracketOpen, "&#91;").Replace(bracketClose, "&#93;");

        var formattedBody = await this.Get<IBBCodeService>().MakeHtmlAsync(encodedBody, true, true);

        this.TemplateParams["{manageText}"] = this.Get<ILocalization>().GetText("DIGEST", "REMOVALTEXT", this.TemplateLanguageFile);

        this.TemplateParams["{manageLinkText}"] =
            this.Get<ILocalization>().GetText("DIGEST", "REMOVALLINK", this.TemplateLanguageFile);

        var html = this.TemplateParams.Keys.Aggregate(
            htmlTemplate,
            (current, key) => current.Replace(key, this.TemplateParams[key]));

        return html.Replace("{CONTENT}", formattedBody);
    }

    /// <summary>
    /// Reads a template from the language file
    /// </summary>
    /// <param name="templateName">
    /// The template Name.
    /// </param>
    /// <param name="templateLanguageFile">
    /// The template Language File.
    /// </param>
    /// <returns>
    /// The template, or <see langword="null"/> if <paramref name="templateName"/> is empty.
    /// </returns>
    private string ReadTemplate(string templateName, string templateLanguageFile)
    {
        if (templateName.IsNotSet())
        {
            return null;
        }

        if (templateLanguageFile.IsNotSet())
        {
            return this.Get<ILocalization>().GetText("TEMPLATES", templateName);
        }

        var localization = new Localization.Localization();

        localization.LoadTranslation(templateLanguageFile);

        return localization.GetText("TEMPLATES", templateName, templateLanguageFile);
    }
}