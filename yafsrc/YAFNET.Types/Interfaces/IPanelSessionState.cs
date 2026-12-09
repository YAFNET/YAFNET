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

namespace YAF.Types.Interfaces;

using YAF.Types.Constants;

/// <summary>
/// Stores the state (collapsed or expanded) of the collapsible panels of the user in the session and a cookie.
/// </summary>
public interface IPanelSessionState
{
    /// <summary>
    ///   Gets or sets the state of a panel (<see cref="CollapsiblePanelState.None"/> if it is not stored).
    /// </summary>
    /// <param name = "panelID">The panel id.</param>
    CollapsiblePanelState this[string panelID] { get; set; }

    /// <summary>
    /// Toggles the state of a panel between collapsed and expanded.
    /// </summary>
    /// <param name="panelID">
    /// The panel id.
    /// </param>
    /// <param name="defaultState">
    /// The state that is toggled when no state is stored for the panel.
    /// </param>
    void TogglePanelState(string panelID, CollapsiblePanelState defaultState);
}