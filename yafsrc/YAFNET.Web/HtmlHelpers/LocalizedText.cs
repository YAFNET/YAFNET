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
/// Renders localized texts (the texts of the language file).
/// </summary>
public static class LocalizedTextHtmlHelper
{
    /// <param name="_">
    /// The html helper.
    /// </param>
    extension(IHtmlHelper _)
    {
        /// <summary>
        /// Renders the localized text of the tag on the page of the current page (not encoded).
        /// </summary>
        /// <param name="tag">
        /// The tag.
        /// </param>
        /// <returns>
        /// The localized text.
        /// </returns>
        public IHtmlContent LocalizedText(string tag)
        {
            var content = new HtmlContentBuilder();

            var text = BoardContext.Current.Get<ILocalization>().GetText(tag);

            return content.AppendHtml(text);
        }

        /// <summary>
        /// Renders the localized text of the tag on the given page of the language file (not encoded).
        /// </summary>
        /// <param name="page">
        /// The page (section) of the language file.
        /// </param>
        /// <param name="tag">
        /// The tag.
        /// </param>
        /// <returns>
        /// The localized text.
        /// </returns>
        public IHtmlContent LocalizedText(string page,
            string tag)
        {
            var content = new HtmlContentBuilder();

            var text = BoardContext.Current.Get<ILocalization>().GetText(page, tag);

            return content.AppendHtml(text);
        }

        /// <summary>
        /// The localized text, optionally with BBCode converted to HTML (use with <c>@await</c>).
        /// </summary>
        /// <param name="page">
        /// The page (section) of the language file.
        /// </param>
        /// <param name="tag">
        /// The tag.
        /// </param>
        /// <param name="enableBBCode">
        /// Convert BBCode to HTML.
        /// </param>
        /// <returns>
        /// The localized text.
        /// </returns>
        public async Task<IHtmlContent> LocalizedTextAsync(string page,
            string tag,
            bool enableBBCode)
        {
            var content = new HtmlContentBuilder();

            var text = BoardContext.Current.Get<ILocalization>().GetText(page, tag);

            // convert from BBCode to HTML
            if (enableBBCode)
            {
                text = await BoardContext.Current.Get<IBBCodeService>().MakeHtmlAsync(text, true, true);
            }

            return content.AppendHtml(text);
        }

        /// <summary>
        /// Renders the localized text of the tag on the page of the current page with the placeholders (<c>{0}</c>, <c>{1}</c>, ...) replaced by the arguments (not encoded).
        /// </summary>
        /// <param name="tag">
        /// The tag.
        /// </param>
        /// <param name="args">
        /// The values of the placeholders.
        /// </param>
        /// <returns>
        /// The formatted text.
        /// </returns>
        public IHtmlContent LocalizedTextFormatted(string tag,
            params object[] args)
        {
            var content = new HtmlContentBuilder();

            var text = BoardContext.Current.Get<ILocalization>().GetTextFormatted(tag, args);

            return content.AppendHtml(text);
        }
    }
}