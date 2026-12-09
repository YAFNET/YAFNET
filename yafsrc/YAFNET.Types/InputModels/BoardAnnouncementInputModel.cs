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

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the Admin &gt; Board Announcement page.
/// </summary>
public class BoardAnnouncementInputModel
{
    /// <summary>
    /// Gets or sets the text of the announcement (BB code).
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets the style of the announcement (a Bootstrap color name such as <c>info</c> or <c>warning</c>).
    /// </summary>
    public string BoardAnnouncementType { get; set; }

    /// <summary>
    /// Gets or sets how long the announcement is shown, in the unit of <see cref="BoardAnnouncementUntilUnit"/>.
    /// </summary>
    public int BoardAnnouncementUntil { get; set; }

    /// <summary>
    /// Gets or sets the unit of <see cref="BoardAnnouncementUntil"/>: <c>1</c> days, <c>2</c> hours, <c>3</c> months.
    /// </summary>
    public int BoardAnnouncementUntilUnit { get; set; }
}