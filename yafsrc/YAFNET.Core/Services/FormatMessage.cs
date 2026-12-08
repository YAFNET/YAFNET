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

using System.Web;

namespace YAF.Core.Services;

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

/// <summary>
/// YAF FormatMessage provides functions related to formatting the post messages.
/// </summary>
public partial class FormatMessage : IFormatMessage, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Services.FormatMessage"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    /// <param name="processReplaceRuleFactory">
    /// The process replace rule factory.
    /// </param>
    public FormatMessage(
        IServiceLocator serviceLocator,
        Func<IEnumerable<bool>, IProcessReplaceRules> processReplaceRuleFactory)
    {
        this.ServiceLocator = serviceLocator;
        this.ProcessReplaceRuleFactory = processReplaceRuleFactory;
    }

    /// <summary>
    /// Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets or sets ProcessReplaceRuleFactory.
    /// </summary>
    public Func<IEnumerable<bool>, IProcessReplaceRules> ProcessReplaceRuleFactory { get; set; }

    /// <summary>
    /// The method to detect a forbidden BBCode tag from delimited delimiter list
    ///   'stringToMatch'
    /// </summary>
    /// <param name="stringToClear">
    /// Input string
    /// </param>
    /// <param name="stringToMatch">
    /// String with delimiter
    /// </param>
    /// <param name="delimiter">
    /// The delimiter.
    /// </param>
    /// <returns>
    /// The forbidden BB codes in lower case, comma separated (list items count as LIST), or an empty string
    /// </returns>
    public string BBCodeForbiddenDetector(
        string stringToClear,
        string stringToMatch,
        char delimiter)
    {
        // the allowed BB codes as the admin typed them (e.g. "URL, IMG")
        var allowed = (stringToMatch ?? string.Empty)
            .Split(delimiter, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var forbiddenTagList = new List<string>();

        // only tags are BB codes: [name], [/name] and [name=value] (text in brackets like [1] or [see below] is none)
        foreach (Match tag in BBCodeTagRegex().Matches(stringToClear ?? string.Empty))
        {
            var bbCode = tag.Groups["name"].Value.ToLowerInvariant();

            // the items of a list belong to the list
            if (bbCode is "*" or "li")
            {
                bbCode = "list";
            }

            if (!allowed.Contains(bbCode) && !forbiddenTagList.Contains(bbCode))
            {
                forbiddenTagList.Add(bbCode);
            }
        }

        return forbiddenTagList.ToDelimitedString(",");
    }

    /// <summary>
    /// A BB code tag: an opening tag with or without a value, or a closing tag.
    /// </summary>
    [GeneratedRegex(@"\[/?(?<name>\*|[a-z][a-z0-9_-]*)(?:=[^\]\r\n]*)?\]", RegexOptions.IgnoreCase, 1000)]
    private static partial Regex BBCodeTagRegex();

    /// <summary>
    /// Format message with all bb codes as an asynchronous operation.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="messageAuthorUserId">The message author user identifier.</param>
    /// <param name="targetBlankOverride">if set to <c>true</c> [target blank override].</param>
    /// <param name="messageLastEdited">The message last edited.</param>
    /// <param name="messageFlags">The flags of the message, a message of the html editor of older versions is converted.</param>
    /// <returns>A Task&lt;System.String&gt; representing the asynchronous operation.</returns>
    public async Task<string> FormatMessageWithAllBBCodesAsync(string message,
        int messageId,
        int? messageAuthorUserId = null,
        bool? targetBlankOverride = false,
        DateTime? messageLastEdited = null,
        MessageFlags messageFlags = null)
    {
        message = await this.ConvertHtmlMessageAsync(message, messageFlags);

        var formattedMessage = await this.FormatAsync(
            message,
            messageId,
            targetBlankOverride ?? false,
            messageLastEdited ?? DateTime.UtcNow);

        formattedMessage = await this.Get<IBBCodeService>().FormatMessageWithCustomBBCodeAsync(
            formattedMessage,
            messageId,
            messageAuthorUserId);

        return formattedMessage;
    }

    /// <summary>
    /// The format message.
    /// </summary>
    /// <param name="messageId">
    /// The message Id.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="targetBlankOverride">
    /// The target blank override.
    /// </param>
    /// <param name="messageLastEdited">
    /// The message last edited.
    /// </param>
    /// <returns>
    /// The formatted message.
    /// </returns>
    private async Task<string> FormatAsync(
        string message,
        int messageId,
        bool targetBlankOverride,
        DateTime messageLastEdited)
    {
        var boardSettings = this.Get<BoardSettings>();

        var useNoFollow = boardSettings.UseNoFollowLinks;

        // check to see if no follow should be disabled since the message is properly aged
        if (useNoFollow && boardSettings.DisableNoFollowLinksAfterDay > 0)
        {
            var messageAge = DateTime.UtcNow - messageLastEdited;
            if (messageAge.Days > boardSettings.DisableNoFollowLinksAfterDay)
            {
                // disable no follow
                useNoFollow = false;
            }
        }

        // do html damage control
        message = this.RepairHtml(message);

        // get the rules engine from the creator...
        var ruleEngine = this.ProcessReplaceRuleFactory(
            [true, targetBlankOverride, useNoFollow]);

        // see if the rules are already populated...
        if (!ruleEngine.HasRules)
        {
            // get rules for YafBBCode
            this.Get<IBBCodeService>().CreateBBCodeRules(
                messageId,
                ruleEngine,
                true,
                targetBlankOverride,
                useNoFollow);
        }

        // the good words are text in the html of the message
        message = this.Get<IBadWordReplace>().ReplaceHtml(message);

        // process...
        message = await ruleEngine.ProcessAsync(message);

        // Format Emoticons
        try
        {
            message = EmojiOne.ShortNameToUnicode(message, true);
        }
        catch (RegexMatchTimeoutException ex)
        {
            this.LogRegexTimeout(ex, nameof(this.FormatAsync));
        }

        return message;
    }

    /// <summary>
    /// Format the Syndication Message
    /// </summary>
    /// <param name="message">
    ///     The message.
    /// </param>
    /// <param name="messageId">
    ///     The Message Id</param>
    /// <param name="messageAuthorId">The Message Author User Id</param>
    /// <param name="messageFlags">The flags of the message, a message of the html editor of older versions is converted.</param>
    /// <returns>
    /// The formatted message.
    /// </returns>
    public async Task<string> FormatSyndicationMessageAsync(
        string message,
        int messageId,
        int messageAuthorId,
        MessageFlags messageFlags = null)
    {
        message = await this.ConvertHtmlMessageAsync(message, messageFlags);

        // Remove HIDDEN Text
        message = this.RemoveHiddenBBCodeContent(message);

        message = this.RemoveCustomBBCodes(message);

        var formattedMessage = await this.FormatAsync(message, messageId, false, DateTime.UtcNow);

        formattedMessage = await this.Get<IBBCodeService>().FormatMessageWithCustomBBCodeAsync(
            formattedMessage,
            messageId,
            messageAuthorId);

        return formattedMessage;
    }

    /// <summary>
    /// Converts a message of the html editor of older versions (<see cref="MessageFlags.IsHtml"/>) to bb code.
    /// Html is not shown as it is (it could contain scripts), the bb code is formatted and encoded like every other message.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="messageFlags">The message flags, without flags the message is bb code.</param>
    /// <returns>The bb code of the message.</returns>
    private async Task<string> ConvertHtmlMessageAsync(string message, MessageFlags messageFlags)
    {
        if (messageFlags is not { IsHtml: true } || message.IsNotSet())
        {
            return message;
        }

        return await this.Get<IBBCodeService>().ConvertHtmlToBBCodeForEditAsync(message);
    }

    /// <summary>
    /// Removes nested BBCode quotes from the given message body.
    /// </summary>
    /// <param name="body">
    /// Message body test to remove nested quotes from
    /// </param>
    /// <returns>
    /// A version of <paramref name="body"/> that contains no nested quotes.
    /// </returns>
    public string RemoveNestedQuotes(string body)
    {
        const RegexOptions regexOptions = RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Singleline
                                         ;

        var quote = new Regex(@"\[quote(\=[^\]]*)?\](.*?)\[/quote\]", regexOptions, Constants.RegexTimeout);

        try
        {
            // remove quotes from old messages
            return quote.Replace(body, string.Empty).TrimStart();
        }
        catch (RegexMatchTimeoutException ex)
        {
            this.LogRegexTimeout(ex, nameof(this.RemoveNestedQuotes));

            return body;
        }
    }

    /// <summary>
    /// Removes BBCode Posted Hidden Content
    /// </summary>
    /// <param name="body">
    /// Message body to remove the hidden content from
    /// </param>
    /// <returns>
    /// The Cleaned body.
    /// </returns>
    public string RemoveHiddenBBCodeContent(string body)
    {
        const RegexOptions regexOptions =
            RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Singleline;

        var hiddenRegex = new Regex(
            @"\[hide-reply\](?<inner>(.|\n)*?)\[\/hide-reply\]|\[hide-reply-thanks\](?<inner>(.|\n)*?)\[\/hide-reply-thanks\]|\[group-hide\](?<inner>(.|\n)*?)\[\/group-hide\]|\[hide\](?<inner>(.|\n)*?)\[\/hide\]|\[group-hide(\=[^\]]*)?\](?<inner>(.|\n)*?)\[\/group-hide\]|\[hide-thanks(\=[^\]]*)?\](?<inner>(.|\n)*?)\[\/hide-thanks\]|\[hide-posts(\=[^\]]*)?\](?<inner>(.|\n)*?)\[\/hide-posts\]",
            regexOptions,
            Constants.RegexTimeout);

        try
        {
            var hiddenTagMatch = hiddenRegex.Match(body);

            if (hiddenTagMatch.Success)
            {
                body = hiddenRegex.Replace(body, string.Empty);
            }

            return body;
        }
        catch (RegexMatchTimeoutException ex)
        {
            this.LogRegexTimeout(ex, nameof(this.RemoveHiddenBBCodeContent));

            // fail closed, never leak hidden content
            return string.Empty;
        }
    }

    /// <summary>
    /// Removes Custom BBCodes
    /// </summary>
    /// <param name="body">
    /// Message body to remove the hidden content from
    /// </param>
    /// <returns>
    /// The Cleaned body.
    /// </returns>
    public string RemoveCustomBBCodes(string body)
    {
        const RegexOptions regexOptions =
            RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Singleline;

        var spoilerRegex = new Regex(
            @"\[SPOILER\](?<inner>(.|\n)*?)\[\/SPOILER\]",
            regexOptions,
            Constants.RegexTimeout);

        try
        {
            // keep the spoiler content, only drop the tags
            body = spoilerRegex.Replace(body, "${inner}");
        }
        catch (RegexMatchTimeoutException ex)
        {
            this.LogRegexTimeout(ex, nameof(this.RemoveCustomBBCodes));
        }

        return body;
    }

    /// <summary>
    /// The repair html.
    /// </summary>
    /// <param name="html">
    /// The html.
    /// </param>
    /// <returns>
    /// The repaired html.
    /// </returns>
    public string RepairHtml(string html)
    {
        try
        {
            // These are '\n\r' things related to multiline regexps.
            var mc1 = Regex.Matches(html, "[^\r]\n[^\r]", RegexOptions.IgnoreCase,
                Constants.RegexTimeout);
            for (var i = mc1.Count - 1; i >= 0; i--)
            {
                html = html.Insert(mc1[i].Index + 1, " \r");
            }

            var mc2 = Regex.Matches(html, "[^\r]\n\r\n[^\r]", RegexOptions.IgnoreCase,
                Constants.RegexTimeout);
            for (var i = mc2.Count - 1; i >= 0; i--)
            {
                html = html.Insert(mc2[i].Index + 1, " \r");
            }
        }
        catch (RegexMatchTimeoutException ex)
        {
            // line breaks are only cosmetic, the encoding below must always run
            this.LogRegexTimeout(ex, nameof(this.RepairHtml));
        }

        return HttpUtility.HtmlEncode(html);
    }

    /// <summary>
    /// Surrounds a word list with prefix/postfix. Case insensitive.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="wordList">
    /// The word List.
    /// </param>
    /// <param name="prefix">
    /// The prefix.
    /// </param>
    /// <param name="postfix">
    /// The postfix.
    /// </param>
    /// <returns>
    /// The surround word list.
    /// </returns>
    public string SurroundWordList(
        string message,
        IList<string> wordList,
        string prefix,
        string postfix)
    {
        ArgumentNullException.ThrowIfNull(message);
        ArgumentNullException.ThrowIfNull(wordList);
        ArgumentNullException.ThrowIfNull(prefix);
        ArgumentNullException.ThrowIfNull(postfix);

        try
        {
            wordList.Where(w => w.Length > 3).ForEach(
                word => MatchAndPerformAction(
                    $"({word.ToLower().ToRegExString()})",
                    message,
                    (_, index, length) =>
                        {
                            message = message.Insert(index + length, postfix);
                            message = message.Insert(index, prefix);
                        }));
        }
        catch (RegexMatchTimeoutException ex)
        {
            // keep the words highlighted so far, the rest stays plain
            this.LogRegexTimeout(ex, nameof(this.SurroundWordList));
        }

        return message;
    }

    /// <summary>
    /// The match and perform action.
    /// </summary>
    /// <param name="matchRegEx">
    /// The match regex.
    /// </param>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="matchAction">
    /// The match action.
    /// </param>
    private static void MatchAndPerformAction(
        string matchRegEx,
        string text,
        Action<string, int, int> matchAction)
    {
        ArgumentNullException.ThrowIfNull(matchRegEx);
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(matchAction);

        const RegexOptions regexOptions = RegexOptions.IgnoreCase;

        var matches = Regex.Matches(text, matchRegEx, regexOptions, Constants.RegexTimeout)
            .OrderByDescending(x => x.Index);

        matches.ForEach(
            match =>
                {
                    var inner = text.Substring(match.Index + 1, match.Length - 1).Trim().ToLower();
                    matchAction(inner, match.Index, match.Length);
                });
    }

    /// <summary>
    /// Logs a regex timeout, so the caller can fall back instead of failing the page.
    /// </summary>
    /// <param name="ex">
    /// The timeout exception.
    /// </param>
    /// <param name="method">
    /// The method in which the timeout occurred.
    /// </param>
    private void LogRegexTimeout(RegexMatchTimeoutException ex, string method)
    {
        this.Get<ILogger<FormatMessage>>().LogWarning(
            ex,
            "Regex timed out in {Method} and was skipped (pattern: {Pattern})",
            method,
            ex.Pattern);
    }
}