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

namespace YAF.Types.Interfaces.Services;

using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Types.Models;

/// <summary>
/// Converts BB code to HTML (and HTML of older versions to BB code) and handles the custom BB codes.
/// </summary>
public interface IBBCodeService
{
    /// <summary>
    /// Renders the custom BB codes of the message that use a module class (a <c>BBCodeControl</c>).
    /// </summary>
    /// <param name="message">
    ///     The message.
    /// </param>
    /// <param name="messageId">
    ///     The message id.
    /// </param>
    /// <param name="displayUserId">
    ///     The id of the author of the message.
    /// </param>
    /// <returns>
    /// The formatted message.
    /// </returns>
    Task<string> FormatMessageWithCustomBBCodeAsync(string message, int? messageId, int? displayUserId);

    /// <summary>
    /// Converts a message containing HTML to BBCode for editing.
    /// </summary>
    /// <param name="message">
    /// String containing the body of the message to convert
    /// </param>
    /// <returns>
    /// The converted text
    /// </returns>
    Task<string> ConvertHtmlToBBCodeForEditAsync(string message);

    /// <summary>
    /// Creates the rules that convert BBCode to HTML
    /// </summary>
    /// <param name="messageId">
    /// The message Id: the images of a post (greater than 0) are links to its gallery (lightbox). The rules are
    /// cached for all posts, the id itself is set by <see cref="SetImageGallery"/>.
    /// </param>
    /// <param name="ruleEngine">
    /// The rule Engine.
    /// </param>
    /// <param name="doFormatting">
    /// If set to <c>true</c> the rules of the formatting BB codes are added.
    /// </param>
    /// <param name="targetBlankOverride">
    /// If set to <c>true</c> the links open in a new window (even when the board setting <c>BlankLinks</c> is off).
    /// </param>
    /// <param name="useNoFollow">
    /// If set to <c>true</c> the links get <c>rel="nofollow"</c>.
    /// </param>
    /// <param name="isEditMode">
    /// Indicates if the formatting is for the Editor.
    /// </param>
    void CreateBBCodeRules(
        int messageId,
        IProcessReplaceRules ruleEngine,
        bool doFormatting,
        bool targetBlankOverride,
        bool useNoFollow,
        bool isEditMode = false);

    /// <summary>
    /// Replaces the codes <c>[localization=tag]default[/localization]</c> in the script or CSS of a custom BB code with
    ///   the text <c>tag</c> of the page <c>BBCODEMODULE</c> (or the default when the text does not exist).
    /// </summary>
    /// <param name="strToLocalize">
    /// The string to Localize
    /// </param>
    /// <returns>
    /// The localized string.
    /// </returns>
    string LocalizeCustomBBCodeElement(string strToLocalize);

    /// <summary>
    /// Replaces the placeholder of the alternative text of the images without a description (<c>[img]url[/img]</c>)
    /// with the text <c>POSTED_IMAGE</c> of the page <c>COMMON</c> in the language of the reader (the replace rules
    /// are cached for all languages).
    /// </summary>
    /// <param name="html">
    /// The html of the message.
    /// </param>
    /// <returns>
    /// The html with the localized alternative texts.
    /// </returns>
    string LocalizePostedImageAlt(string html);

    /// <summary>
    /// Sets the gallery of the images of a post (the replace rules are cached for all posts).
    /// </summary>
    /// <param name="html">
    /// The html of the message.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// The html with the gallery of the post.
    /// </returns>
    string SetImageGallery(string html, int messageId);

    /// <summary>
    /// Converts a string containing BBCode to the equivalent HTML string.
    /// </summary>
    /// <param name="inputString">
    /// Input string containing BBCode to convert to HTML
    /// </param>
    /// <param name="doFormatting">
    /// If set to <c>true</c> the formatting BB codes are converted too.
    /// </param>
    /// <param name="targetBlankOverride">
    /// If set to <c>true</c> the links open in a new window (even when the board setting <c>BlankLinks</c> is off).
    /// </param>
    /// <returns>
    /// The HTML.
    /// </returns>
    Task<string> MakeHtmlAsync(string inputString, bool doFormatting, bool targetBlankOverride);

    /// <summary>
    /// Adds the display JavaScript and CSS of all custom BB codes (if there is any) to the page.
    /// </summary>
    void RegisterCustomBBCodeInlineElements();

    /// <summary>
    /// Adds the display JavaScript and CSS of all custom BB codes (if there is any) to the page, with an editor id also
    ///   their editor JavaScript (<c>{editorid}</c> in it is replaced with the id).
    /// </summary>
    /// <param name="editorId">
    /// The editor ID, or <c>null</c> for no editor scripts.
    /// </param>
    void RegisterCustomBBCodeInlineElements(
        string editorId);

    /// <summary>
    ///     Gets the custom BB codes of the board (cached), in their execution order.
    /// </summary>
    /// <returns> The custom BB codes. </returns>
    IEnumerable<BBCode> GetCustomBBCodes();

    /// <summary>
    ///     Gets the custom BB codes of the board (cached), in their execution order.
    /// </summary>
    /// <returns> The custom BB codes. </returns>
    Task<IEnumerable<BBCode>> GetCustomBBCodesAsync();
}