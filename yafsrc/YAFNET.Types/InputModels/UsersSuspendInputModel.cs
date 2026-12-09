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
/// The input of the suspend tab of Admin &gt; Edit User.
/// </summary>
public class UsersSuspendInputModel
{
    /// <summary>
    /// Gets or sets the id of the edited user.
    /// </summary>
    public int UserId { get; set; }

    /// <summary>
    /// Gets or sets the reason of the suspension.
    /// </summary>
    public string SuspendedReason { get; set; }

    /// <summary>
    /// Gets or sets how long the user is suspended, in the unit of <see cref="SuspendUnit"/>.
    /// </summary>
    public int SuspendCount { get; set; } = 2;

    /// <summary>
    /// Gets or sets the unit of <see cref="SuspendCount"/>: <c>1</c> days, <c>2</c> hours, <c>3</c> minutes.
    /// </summary>
    public int SuspendUnit { get; set; } = 2;
}