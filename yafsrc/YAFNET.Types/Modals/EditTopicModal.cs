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

namespace YAF.Types.Modals;

using YAF.Types.InputModels;

/// <summary>
/// The dialog to edit the title and the options of a topic. The fields of the event are inherited, the dialogs send
/// their fields as a flat JSON object.
/// </summary>
/// <remarks>No validation attributes: the edit action answers wrong values with its own (localized) messages.</remarks>
public class EditTopicModal : TopicEventInputModel
{
    /// <summary>
    /// Gets or sets the subject of the topic.
    /// </summary>
    public string Subject { get; set; }

    /// <summary>
    /// Gets or sets the description of the topic.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the priority of the topic: <c>0</c> normal, <c>1</c> sticky, <c>2</c> announcement.
    /// </summary>
    public int Priority { get; set; }

    /// <summary>
    /// Gets or sets the end of the priority (in the time zone of the user, empty: it stays).
    /// </summary>
    public DateTime? PriorityEnd { get; set; }

    /// <summary>
    /// Gets or sets the CSS styles of the topic title (see the board setting for styled topic titles).
    /// </summary>
    public string Styles { get; set; }

    /// <summary>
    /// Gets or sets the version of the product the topic applies to (empty: any version).
    /// </summary>
    public string Version { get; set; }

    /// <summary>
    /// Gets or sets the id of the status of the topic (0: no status, null: the field was not shown).
    /// </summary>
    public int? StatusId { get; set; }

    /// <summary>
    /// Gets or sets the tags of the topic, separated by commas.
    /// </summary>
    public string TagsValue { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the topic is persistent: it is not deleted when the forum is pruned.
    /// </summary>
    public bool Persistent { get; set; }
}
