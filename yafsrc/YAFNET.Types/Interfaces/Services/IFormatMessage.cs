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

namespace YAF.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

/// <summary>
/// Formats the messages (BB code to HTML) and cleans message texts.
/// </summary>
public interface IFormatMessage
{
    /// <summary>
    /// Finds the BB code tags in the text that are not in the list of allowed BB codes.
    /// </summary>
    /// <param name="stringToClear">
    /// The text to check.
    /// </param>
    /// <param name="stringToMatch">
    /// The allowed BB codes, separated by <paramref name="delimiter"/> (e.g. <c>URL,IMG</c>).
    /// </param>
    /// <param name="delimiter">
    /// The delimiter
    /// </param>
    /// <returns>
    /// The forbidden BB codes in lower case, comma separated (list items count as LIST), or an empty string
    /// </returns>
    string BBCodeForbiddenDetector(string stringToClear, string stringToMatch, char delimiter);

    /// <summary>
    /// Formats the message for the display: HTML-encodes the text and converts the BB codes (also the custom BB codes),
    /// the bad words and the emoji short names.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="messageId">The message identifier.</param>
    /// <param name="messageAuthorUserId">The message author user identifier.</param>
    /// <param name="targetBlankOverride">If set to <c>true</c> the links open in a new window (even when the board
    /// setting <c>BlankLinks</c> is off).</param>
    /// <param name="messageLastEdited">The time the message was last edited; links of messages older than the board
    /// setting <c>DisableNoFollowLinksAfterDay</c> get no <c>nofollow</c>.</param>
    /// <param name="messageFlags">The flags of the message, a message of the html editor of older versions is converted.</param>
    /// <returns>The formatted message (HTML).</returns>
    Task<string> FormatMessageWithAllBBCodesAsync(string message,
        int messageId,
        int? messageAuthorUserId = null,
        bool? targetBlankOverride = false,
        DateTime? messageLastEdited = null,
        MessageFlags messageFlags = null);

    /// <summary>
    /// Formats a signature for the display; all places that show a signature (below the posts of a topic, the
    /// signature previews) use this method, so a signature looks the same everywhere. The signature is formatted like
    /// a message (see <see cref="FormatMessageWithAllBBCodesAsync"/>): the text is HTML encoded (e.g. <c>1 &lt; 2</c>
    /// is shown as typed, HTML tags as text), the BB codes, the bad words and the emoji short names are converted.
    /// </summary>
    /// <param name="signature">The signature (BB code); <c>null</c> is formatted as an empty signature.</param>
    /// <param name="messageId">The id of the post the signature is shown below (<c>0</c> e.g. for a preview).</param>
    /// <param name="signatureUserId">The id of the user the signature belongs to (for the custom BB codes and the
    /// attachments).</param>
    /// <returns>The formatted signature (HTML).</returns>
    Task<string> FormatSignatureAsync(string signature, int messageId, int? signatureUserId);

    /// <summary>
    /// Formats a message for the RSS/Atom feeds: like <see cref="FormatMessageWithAllBBCodesAsync"/>, but the hidden
    /// content is removed and the spoiler tags are dropped (their content is kept).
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
    Task<string> FormatSyndicationMessageAsync(string message, int messageId, int messageAuthorId, MessageFlags messageFlags = null);

    /// <summary>
    /// Removes the quotes (<c>[quote]</c>) from the message body, so a quote of the message contains no nested quotes.
    /// </summary>
    /// <param name="body">
    /// Message body to remove the quotes from
    /// </param>
    /// <returns>
    /// A version of <paramref name="body"/> that contains no quotes.
    /// </returns>
    string RemoveNestedQuotes(string body);

    /// <summary>
    /// Removes the hidden content (<c>[hide]</c>, <c>[hide-reply]</c>, <c>[hide-thanks]</c>, <c>[hide-posts]</c>,
    /// <c>[group-hide]</c> ...) with its tags.
    /// </summary>
    /// <param name="body">
    /// Message body to remove the hidden content from
    /// </param>
    /// <returns>
    /// The cleaned body, or an empty string when the check timed out (hidden content is never shown).
    /// </returns>
    string RemoveHiddenBBCodeContent(string body);

    /// <summary>
    /// Removes the <c>[spoiler]</c> tags, their content is kept.
    /// </summary>
    /// <param name="body">
    /// Message body to remove the tags from
    /// </param>
    /// <returns>
    /// The cleaned body.
    /// </returns>
    string RemoveCustomBBCodes(string body);

    /// <summary>
    /// Prepares the text of a message for the BB code conversion: makes the line breaks <c>\r\n</c> and HTML-encodes the
    /// text.
    /// </summary>
    /// <param name="html">
    /// The text.
    /// </param>
    /// <returns>
    /// The encoded text.
    /// </returns>
    string RepairHtml(string html);

    /// <summary>
    /// Surrounds the words of the list (only words longer than 3 characters) with prefix/postfix, e.g. to highlight the
    /// search words. Case insensitive.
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
    /// The message with the surrounded words.
    /// </returns>
    string SurroundWordList(
        string message, IList<string> wordList, string prefix, string postfix);
}