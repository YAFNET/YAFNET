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

using Microsoft.AspNetCore.Mvc;

using System.ComponentModel.DataAnnotations;

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the Post Topic page (a new topic).
/// </summary>
public class PostTopicInputModel
{
    /// <summary>
    /// Gets or sets the subject of the topic.
    /// </summary>
    [BindProperty, MaxLength(100)]
    public string TopicSubject { get; set; }

    /// <summary>
    /// Gets or sets the description of the topic.
    /// </summary>
    public string TopicDescription { get; set; }

    /// <summary>
    /// Gets or sets the name of the author (entered by guests).
    /// </summary>
    public string From { get; set; }

    /// <summary>
    /// Gets or sets the CSS styles of the topic title (see the board setting for styled topic titles).
    /// </summary>
    public string TopicStyles { get; set; }

    /// <summary>
    /// Gets or sets the version of the product the topic applies to (empty: any version).
    /// </summary>
    public string Version { get; set; }

    /// <summary>
    /// Gets or sets the tags of the topic, separated by commas.
    /// </summary>
    public string TagsValue { get; set; }

    /// <summary>
    /// Gets or sets the text of the post (BB code).
    /// </summary>
    public string Editor { get; set; }

    /// <summary>
    /// Gets or sets the text that is shown in the preview.
    /// </summary>
    public string PreviewMessage { get; set; }

    /// <summary>
    /// Gets or sets the priority of the topic: <c>0</c> normal, <c>1</c> sticky, <c>2</c> announcement.
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Gets or sets the end of the priority (in the time zone of the user, empty: it stays).
    /// </summary>
    public DateTime? PriorityEnd { get; set; }

    /// <summary>
    /// Gets or sets the time the topic is published (in the time zone of the user, empty: now).
    /// </summary>
    public DateTime? PublishAt { get; set; }

    /// <summary>
    /// Gets or sets the event of the topic.
    /// </summary>
    public TopicEventInputModel Event { get; set; } = new();

    /// <summary>
    /// Gets or sets a value indicating whether a poll is added to the new topic (the poll page opens after saving).
    /// </summary>
    public bool AddPoll { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the post is persistent: it is not deleted when the forum is pruned.
    /// </summary>
    public bool Persistent { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user watches the topic and gets notifications about new posts.
    /// </summary>
    public bool TopicWatch { get; set; }
}