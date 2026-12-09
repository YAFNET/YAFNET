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
/// Renders the letter filter of the members list.
/// </summary>
public static class AlphaSortHtmlHelper
{
    /// <summary>
    /// Renders a button group with a link to all members and a link to the members list for every letter of the
    /// character set of the language (<c>LANGUAGE.CHARSET</c>, <c>#</c> for the names that start with none of the
    /// letters); the selected letter (or "All" when no letter is selected) is shown as active. A letter without
    /// members (no user name or display name starts with it, in either case) is disabled. Hidden on small screens.
    /// </summary>
    /// <param name="htmlHelper">
    ///     The html helper.
    /// </param>
    /// <param name="userList">
    /// The user list (not used).
    ///  </param>
    /// <param name="currentLetter">
    /// The current selected letter.
    /// </param>
    /// <returns>
    /// The button group.
    /// </returns>
    public static IHtmlContent AlphaSort(this IHtmlHelper htmlHelper, List<PagedUser> userList, char currentLetter)
    {
        var content = new HtmlContentBuilder();

        var context = BoardContext.Current;

        var buttonGroup = new TagBuilder(HtmlTag.Div);
        buttonGroup.AddCssClass("btn-group mb-3 d-none d-md-block");

        // the link to all members (no letter selected)
        var allLink = new TagBuilder(HtmlTag.A);

        allLink.MergeAttribute(HtmlAttribute.Href, context.Get<ILinkBuilder>().GetLink(ForumPages.Members));
        allLink.InnerHtml.Append(context.Get<ILocalization>().GetText("MEMBERS", "ALL"));
        allLink.AddCssClass(currentLetter == char.MinValue ? "btn btn-secondary active" : "btn btn-secondary");

        buttonGroup.InnerHtml.AppendHtml(allLink);

        // get the localized character set
        var charSet = context.Get<ILocalization>().GetText("LANGUAGE", "CHARSET");

        var letters = charSet.Where(c => c is not '#' and not '/').Select(char.ToUpperInvariant).ToHashSet();

        // the first characters of the member names (cached, a few rows)
        var initials = context.Get<IDataCache>().GetOrSet(
                Constants.Cache.MemberInitials,
                () => context.GetRepository<User>().GetMemberInitials(context.PageBoardID),
                TimeSpan.FromMinutes(5))
            .Select(i => char.ToUpperInvariant(i[0])).ToHashSet();

        // go through all letters of the sets
        charSet.Where(c => c != '/').ForEach(
            letter =>
                {
                    var hasMembers = letter == '#'
                                         ? initials.Any(i => !letters.Contains(i))
                                         : initials.Contains(char.ToUpperInvariant(letter));

                    var isSelected = currentLetter != char.MinValue && currentLetter == letter;

                    // create a link to this letter
                    var link = new TagBuilder(HtmlTag.A);

                    link.MergeAttribute(
                        HtmlAttribute.Title,
                        context.Get<ILocalization>().GetTextFormatted("ALPHABET_FILTER_BY", letter.ToString()));

                    link.InnerHtml.Append(letter.ToString());

                    if (isSelected)
                    {
                        // current letter is selected, use specified style
                        link.MergeAttribute(
                            HtmlAttribute.Href,
                            context.Get<ILinkBuilder>().GetLink(ForumPages.Members, new { letter = letter == '#' ? '_' : letter }));

                        link.AddCssClass("btn btn-secondary active");
                    }
                    else if (hasMembers)
                    {
                        link.MergeAttribute(
                            HtmlAttribute.Href,
                            context.Get<ILinkBuilder>().GetLink(ForumPages.Members, new { letter = letter == '#' ? '_' : letter }));

                        link.AddCssClass("btn btn-secondary");
                    }
                    else
                    {
                        // no member starts with this letter: a disabled button without a link
                        link.MergeAttribute("role", "button");
                        link.MergeAttribute("aria-disabled", "true");
                        link.AddCssClass("btn btn-secondary disabled");
                    }

                    buttonGroup.InnerHtml.AppendHtml(link);
                });

        return content.AppendHtml(buttonGroup);
    }
}
