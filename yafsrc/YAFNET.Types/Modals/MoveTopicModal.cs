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

namespace YAF.Types.Modals;

using System.ComponentModel.DataAnnotations;

/// <summary>
/// The dialog to move a topic to another forum.
/// </summary>
public class MoveTopicModal
{
    /// <summary>
    /// Gets or sets the id of the forum the topic is moved to.
    /// </summary>
    /// <value>The forum list selected.</value>
    [Required]
    public int ForumListSelected { get; set; }

    /// <summary>
    /// Gets or sets the number of days the link in the old forum is kept.
    /// </summary>
    /// <value>The link days.</value>
    public int LinkDays { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a link to the moved topic is left in the old forum.
    /// </summary>
    /// <value><c>true</c> if a link is left in the old forum; otherwise, <c>false</c>.</value>
    public bool LeavePointer { get; set; }
}