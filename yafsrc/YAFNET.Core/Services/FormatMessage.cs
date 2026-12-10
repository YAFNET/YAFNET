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
/// Formats the messages of the posts: BB codes to HTML, bad words, emoticons and the helpers that clean up
/// a message (quotes, hidden content, custom BB codes).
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
    /// The factory of the replace rules engine for a combination of flags.
    /// </param>
    public FormatMessage(
        IServiceLocator serviceLocator,
        Func<IEnumerable<bool>, IProcessReplaceRules> processReplaceRuleFactory)
    {
        this.ServiceLocator = serviceLocator;
        this.ProcessReplaceRuleFactory = processReplaceRuleFactory;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets or sets the factory of the replace rules engine for a combination of flags (cached per combination).
    /// </summary>
    public Func<IEnumerable<bool>, IProcessReplaceRules> ProcessReplaceRuleFactory { get; set; }

    /// <summary>
    /// Detects the BB codes of a message that are not in a list of allowed BB codes.
    /// </summary>
    /// <param name="stringToClear">
    /// The message.
    /// </param>
    /// <param name="stringToMatch">
    /// The allowed BB codes, separated by <paramref name="delimiter"/> (case insensitive).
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
    /// Formats a message for display: the message is HTML encoded, the bad words are replaced, the BB codes
    /// (also the custom BB codes) are converted to HTML and the emoticons to unicode.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="messageAuthorUserId">The id of the author of the message (for the custom BB codes).</param>
    /// <param name="targetBlankOverride">Whether the links open in a new window.</param>
    /// <param name="messageLastEdited">The date the message was last edited (links of a message that is old enough are not no-follow); now if not set.</param>
    /// <param name="messageFlags">The flags of the message, a message of the html editor of older versions is converted.</param>
    /// <returns>The HTML of the message.</returns>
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
    /// Formats a signature for the display; all places that show a signature (below the posts of a topic, the
    /// signature previews) use this method, so a signature looks the same everywhere. The signature is formatted like
    /// a message: the text is HTML encoded (e.g. <c>1 &lt; 2</c> is shown as typed, HTML tags as text), the BB codes,
    /// the bad words and the emoji short names are converted.
    /// </summary>
    /// <param name="signature">The signature (BB code); <c>null</c> is formatted as an empty signature.</param>
    /// <param name="messageId">The id of the post the signature is shown below (<c>0</c> e.g. for a preview).</param>
    /// <param name="signatureUserId">The id of the user the signature belongs to (for the custom BB codes and the
    /// attachments).</param>
    /// <returns>The formatted signature (HTML).</returns>
    public Task<string> FormatSignatureAsync(string signature, int messageId, int? signatureUserId)
    {
        return this.FormatMessageWithAllBBCodesAsync(signature ?? string.Empty, messageId, signatureUserId);
    }

    /// <summary>
    /// Formats a message with the BB code rules (without the custom BB codes): HTML encoding, bad words, BB codes
    /// and emoticons.
    /// </summary>
    /// <param name="messageId">
    /// The message Id.
    /// </param>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="targetBlankOverride">
    /// Whether the links open in a new window.
    /// </param>
    /// <param name="messageLastEdited">
    /// The date the message was last edited (the links of an old enough message are not no-follow).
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
        message = this.Get<IBBCodeService>().LocalizePostedImageAlt(await ruleEngine.ProcessAsync(message));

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
    /// Formats a message for a syndication feed: like a post, but without the hidden content and the spoiler tags.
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
    /// Removes the <c>[quote]</c> blocks (also quotes in quotes, completely) from a message (e.g. before it is quoted).
    /// </summary>
    /// <param name="body">
    /// The message.
    /// </param>
    /// <returns>
    /// The message without the quotes; the unchanged message if the regex timed out.
    /// </returns>
    public string RemoveNestedQuotes(string body)
    {
        const RegexOptions regexOptions = RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Singleline
                                         ;

        // the innermost quotes (without a quote inside), a quote in a quote is removed from the inside out,
        // otherwise the end tag of the outer quote and the text before it would be left
        var quote = new Regex(
            @"\[quote(\=[^\]]*)?\]((?!\[quote[=\]]).)*?\[/quote\]",
            regexOptions,
            Constants.RegexTimeout);

        try
        {
            // remove quotes from old messages
            var result = body;
            string previous;

            do
            {
                previous = result;
                result = quote.Replace(previous, string.Empty);
            }
            while (result != previous);

            return result.TrimStart();
        }
        catch (RegexMatchTimeoutException ex)
        {
            this.LogRegexTimeout(ex, nameof(this.RemoveNestedQuotes));

            return body;
        }
    }

    /// <summary>
    /// Removes the hidden content (the <c>[hide]</c>, <c>[hide-reply]</c>, <c>[hide-thanks]</c>, <c>[hide-posts]</c>,
    /// <c>[group-hide]</c>... blocks) from a message.
    /// </summary>
    /// <param name="body">
    /// Message body to remove the hidden content from
    /// </param>
    /// <returns>
    /// The message without the hidden content; an empty string if the regex timed out.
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
    /// Removes the <c>[spoiler]</c> tags from a message, their content is kept.
    /// </summary>
    /// <param name="body">
    /// The message.
    /// </param>
    /// <returns>
    /// The message without the spoiler tags.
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
    /// Normalizes the line breaks of a message and HTML encodes it.
    /// </summary>
    /// <param name="html">
    /// The message.
    /// </param>
    /// <returns>
    /// The encoded message.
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
    /// Surrounds the words of a list in a message with a prefix and a postfix (e.g. to highlight them). Case
    /// insensitive, words with up to 3 characters are skipped.
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="wordList">
    /// The words.
    /// </param>
    /// <param name="prefix">
    /// The text inserted before a word.
    /// </param>
    /// <param name="postfix">
    /// The text inserted after a word.
    /// </param>
    /// <returns>
    /// The message with the surrounded words.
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
    /// Calls an action for every match of a regex in a text, the last match first (so the action can insert text).
    /// </summary>
    /// <param name="matchRegEx">
    /// The regex (case insensitive).
    /// </param>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="matchAction">
    /// The action, called with the matched text (without its first character, trimmed, lower case), the index and
    /// the length of the match.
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