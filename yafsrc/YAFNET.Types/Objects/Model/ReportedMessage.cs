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

namespace YAF.Types.Objects.Model;

/// <summary>
/// A reported post with the report, as it is listed on the reported posts page of the moderators.
/// </summary>
public class ReportedMessage
{
    /// <summary>
    /// Gets or sets the message identifier.
    /// </summary>
    /// <value>The message identifier.</value>
    public int MessageID { get; set; }

    /// <summary>
    /// Gets or sets the text of the post when it was reported.
    /// </summary>
    /// <value>The reported text.</value>
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets the id of the user who resolved the report.
    /// </summary>
    public int? ResolvedBy { get; set; }

    /// <summary>
    /// Gets or sets the date the report was resolved.
    /// </summary>
    public DateTime? ResolvedDate { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the report is resolved.
    /// </summary>
    public bool? Resolved { get; set; }

    /// <summary>
    /// Gets or sets the current text of the post.
    /// </summary>
    /// <value>The current text of the post.</value>
    public string OriginalMessage { get; set; }

    /// <summary>
    /// Gets or sets the flags of the post (see <see cref="YAF.Types.Flags.MessageFlags"/>).
    /// </summary>
    /// <value>The flags.</value>
    public int Flags { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the post was changed by a moderator.
    /// </summary>
    /// <value><c>true</c> if a moderator changed the post; otherwise, <c>false</c> or <see langword="null"/>.</value>
    public bool? IsModeratorChanged { get; set; }

    /// <summary>
    /// Gets or sets the name of the author.
    /// </summary>
    /// <value>The name of the author.</value>
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the display name of the author.
    /// </summary>
    /// <value>The display name of the author.</value>
    public string UserDisplayName { get; set; }

    /// <summary>
    /// Gets or sets the id of the author.
    /// </summary>
    /// <value>The id of the author.</value>
    public int UserID { get; set; }

    /// <summary>
    /// Gets or sets the date until the author is suspended.
    /// </summary>
    /// <value>The end of the suspension, or <see langword="null"/>.</value>
    public DateTime? Suspended { get; set; }

    /// <summary>
    /// Gets or sets the style of the author.
    /// </summary>
    /// <value>The user style.</value>
    public string UserStyle { get; set; }

    /// <summary>
    /// Gets or sets the date the post was posted.
    /// </summary>
    /// <value>The posted date.</value>
    public DateTime Posted { get; set; }

    /// <summary>
    /// Gets or sets the topic identifier.
    /// </summary>
    /// <value>The topic identifier.</value>
    public int TopicID { get; set; }

    /// <summary>
    /// Gets or sets the name of the topic.
    /// </summary>
    /// <value>The name of the topic.</value>
    public string TopicName { get; set; }

    /// <summary>
    /// Gets or sets how often the post was reported.
    /// </summary>
    /// <value>The number of reports.</value>
    public int NumberOfReports { get; set; }
}