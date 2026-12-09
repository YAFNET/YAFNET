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

namespace YAF.Web.BBCodes;

/// <summary>
/// Renders the <c>[hide]</c>, <c>[hide-thanks=n]</c> and <c>[hide-posts=n]</c> BB codes: content that is only shown
/// after the user thanked the post, received n thanks or wrote n posts.
/// </summary>
public class HideBBCodeModule : BBCodeControl
{
    /// <summary>
    /// Renders the hidden content for admins, the author and the users who meet the condition of the BB code;
    /// guests and other users see an alert that says what is needed.
    /// </summary>
    /// <param name="stringBuilder">
    ///     The string builder the HTML is appended to.
    /// </param>
    public override Task RenderAsync(StringBuilder stringBuilder)
    {
        var hiddenContent = this.Parameters["inner"];

        var postsCount = -1;

        if (this.Parameters.TryGetValue("posts", out var parameter))
        {
            postsCount = ParseCount(parameter);
        }

        var thanksCount = -1;

        if (this.Parameters.TryGetValue("thanks", out var parameter1))
        {
            thanksCount = ParseCount(parameter1);
        }

        var messageId = this.MessageID;

        if (hiddenContent.IsNotSet())
        {
            return Task.CompletedTask;
        }

        var description = this.LocalizedString(
            "HIDDENMOD_DESC",
            "The content of this post is hidden. After you THANK the poster, refresh the page to see the hidden content. You only need to thank the Current Post");

        var descriptionGuest = this.LocalizedString(
            "HIDDENMOD_GUEST",
            "This board requires you to be registered and logged-in before you can view hidden messages.");

        var shownContentGuest = $"<div class=\"alert alert-danger\" role=\"alert\">{descriptionGuest}</div>";

        string shownContent;

        if (BoardContext.Current.IsAdmin)
        {
            stringBuilder.Append(hiddenContent);
            return Task.CompletedTask;
        }

        var userId = BoardContext.Current.PageUserID;

        if (postsCount > -1)
        {
            // Handle Hide Posts Count X BBCOde
            var descriptionPost = string.Format(
                this.LocalizedString(
                    "HIDDENMOD_POST",
                    "Hidden Content (You must be registered and have {0} post(s) or more)"),
                postsCount);

            var shownContentPost = $"<div class=\"alert alert-danger\" role=\"alert\">{descriptionPost}</div>";

            if (BoardContext.Current.IsGuest)
            {
                stringBuilder.Append(shownContentGuest);
                return Task.CompletedTask;
            }

            if (this.DisplayUserID == userId ||
                BoardContext.Current.PageUser.NumPosts >= postsCount)
            {
                shownContent = hiddenContent;
            }
            else
            {
                shownContent = shownContentPost;
            }
        }
        else if (thanksCount > -1)
        {
            // Handle Hide Thanks Count X BBCode
            var descriptionPost = string.Format(
                this.LocalizedString(
                    "HIDDENMOD_THANKS",
                    "Hidden Content (You must be registered and have at least {0} thank(s) received)"),
                thanksCount);

            var shownContentPost = $"<div class=\"alert alert-danger\" role=\"alert\">{descriptionPost}</div>";

            if (BoardContext.Current.IsGuest)
            {
                stringBuilder.Append(shownContentGuest);
                return Task.CompletedTask;
            }

            if (this.DisplayUserID == userId ||
                this.GetRepository<Thanks>().Count(t => t.ThanksToUserID == userId) >= thanksCount)
            {
                shownContent = hiddenContent;
            }
            else
            {
                shownContent = shownContentPost;
            }
        }
        else
        {
            // Handle Hide Thanks
            if (BoardContext.Current.IsGuest)
            {
                stringBuilder.Append(shownContentGuest);
                return Task.CompletedTask;
            }

            if (this.DisplayUserID == userId ||
                this.GetRepository<Thanks>().ThankedMessage(messageId.ToType<int>(), userId))
            {
                // Show hidden content if user is the poster or have thanked the poster.
                shownContent = hiddenContent;
            }
            else
            {
                var title = this.LocalizedString("HIDDENMOD_TITLE", "Hidden Content");

                shownContent = $"""
                                <div class="alert alert-danger" role="alert">
                                                <h4 class="alert-heading">{title}</h4>
                                                <hr>
                                                <p class="mb-0">{description}</p>
                                </div>
                                """;
            }
        }

        stringBuilder.Append(shownContent);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Reads the number of posts or thanks of the BBCode ([hide-posts=5]): the expression also allows an empty
    /// number, a number that is too big hides the content from everybody (except the author and the admins).
    /// </summary>
    /// <param name="value">The number of the BBCode.</param>
    /// <returns>Returns the number.</returns>
    public static int ParseCount(string value)
    {
        if (value.IsNotSet())
        {
            return 0;
        }

        return int.TryParse(value, out var count) ? count : int.MaxValue;
    }
}