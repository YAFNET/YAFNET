/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the Admin &gt; Edit Forum page.
/// </summary>
public class EditForumInputModel
{
    /// <summary>
    /// Gets or sets the id of the forum (<c>0</c> for a new forum; for a copy the id of the copied forum).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the forum is a copy of the forum <see cref="Id"/>, saved as a new forum.
    /// </summary>
    public bool Copy { get; set; }

    /// <summary>
    /// Gets or sets the id of the category of the forum.
    /// </summary>
    public int CategoryID { get; set; }

    /// <summary>
    /// Gets or sets the id of the parent forum, which makes the forum a sub forum.
    /// </summary>
    public int? ParentID { get; set; }

    /// <summary>
    /// Gets or sets the name of the forum.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the forum.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the sort order of the forum in its category.
    /// </summary>
    public int SortOrder { get; set; }

    /// <summary>
    /// Gets or sets a URL the forum links to instead of showing its topics.
    /// </summary>
    public string RemoteURL { get; set; }

    /// <summary>
    /// Gets or sets the theme of the forum, if it differs from the theme of the board.
    /// </summary>
    public string ThemeURL { get; set; }

    /// <summary>
    /// Gets or sets the image shown next to the forum (empty: the default image).
    /// </summary>
    public string ImageURL { get; set; }

    /// <summary>
    /// Gets or sets the CSS styles of the forum name in the forum lists.
    /// </summary>
    public string Styles { get; set; }

    /// <summary>
    /// Gets or sets the number of posts from which on the posts of a user are no longer moderated (see <see cref="ModerateAllPosts"/>).
    /// </summary>
    public int ModeratedPostCount { get; set; } = 5;

    /// <summary>
    /// Gets or sets the days without a new post after which a topic is locked (empty or 0: never).
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(0, 3650)]
    public int? AutoLockDays { get; set; }

    /// <summary>
    /// Gets or sets the days after the last post after which a solved topic is locked (empty or 0: never).
    /// </summary>
    [System.ComponentModel.DataAnnotations.Range(0, 3650)]
    public int? AutoLockSolvedDays { get; set; }

    /// <summary>
    /// Gets or sets the versions of the product the forum is about, separated by commas, the oldest first.
    /// </summary>
    [System.ComponentModel.DataAnnotations.StringLength(255)]
    public string Versions { get; set; }

    /// <summary>
    /// Gets or sets the rules of the forum (BB code), empty for a forum without rules.
    /// </summary>
    public string Rules { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether all posts are moderated, whatever the post count of the user is.
    /// </summary>
    public bool ModerateAllPosts { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether only new topics are moderated, not the replies.
    /// </summary>
    public bool ModerateNewTopicOnly { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the posts of the forum must be approved by a moderator.
    /// </summary>
    public bool Moderated { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the posts of the forum do not count (for the ranks and the statistics).
    /// </summary>
    public bool IsTest { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the forum is locked (no one can post or reply).
    /// </summary>
    public bool Locked { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the forum is hidden from users without read access.
    /// </summary>
    public bool HideNoAccess { get; set; }
}