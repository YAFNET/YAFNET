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

namespace YAF.Core.Services;

using System;

/// <summary>
/// The collapsed or expanded state of the collapsible panels of the current user, stored in the session and in a
/// cookie (for a year).
/// </summary>
public class PanelSessionState : IPanelSessionState
{
    /// <summary>
    ///   Gets or sets the state of a panel: from the session, otherwise from the cookie,
    ///   otherwise <see cref="CollapsiblePanelState.None"/>.
    /// </summary>
    /// <param name="panelID">The id of the panel.</param>
    /// <returns>The state of the panel.</returns>
    public CollapsiblePanelState this[string panelID]
    {
        // Ederon : 7/14/2007
        get
        {
            var context = BoardContext.Current.Get<IHttpContextAccessor>().HttpContext;

            var sessionPanelID = $"panelstate_{panelID}";

            // try to get panel state from session state first
            if (context.Session.GetString(sessionPanelID).IsSet())
            {
                return context.Session.GetData<CollapsiblePanelState>(sessionPanelID);
            }

            // if no panel state info is in session state, try cookie
            if (context.Request.Cookies[sessionPanelID] == null)
            {
                return CollapsiblePanelState.None;
            }

            // an unreadable cookie counts as no state, it is overwritten the next time the panel is toggled
            return int.TryParse(context.Request.Cookies[sessionPanelID], out var state)
                   && Enum.IsDefined(typeof(CollapsiblePanelState), state)
                       ? (CollapsiblePanelState)state
                       : CollapsiblePanelState.None;
        }

        // Ederon : 7/14/2007
        set
        {
            var context = BoardContext.Current.Get<IHttpContextAccessor>().HttpContext;

            var sessionPanelID = $"panelstate_{panelID}";

            context.Session.SetData(sessionPanelID, value);

            // create persistent cookie with visibility setting for panel
            context.Response.Cookies.Append(
                sessionPanelID,
                ((int)value).ToString(),

                // a board can run without https, a browser would not store a secure cookie then
#pragma warning disable S2092
                new CookieOptions
                {
                    Expires = DateTime.UtcNow.AddYears(1), HttpOnly = true, Secure = context.Request.IsHttps
                });
#pragma warning restore S2092
        }
    }

    /// <summary>
    /// Toggles the state of a panel between collapsed and expanded.
    /// </summary>
    /// <param name="panelID">
    /// The panel id.
    /// </param>
    /// <param name="defaultState">
    /// The state of the panel if no state is stored.
    /// </param>
    public void TogglePanelState(string panelID, CollapsiblePanelState defaultState)
    {
        var currentState = this[panelID];

        if (currentState == CollapsiblePanelState.None)
        {
            currentState = defaultState;
        }

        this[panelID] = currentState switch
            {
                CollapsiblePanelState.Collapsed => CollapsiblePanelState.Expanded,
                CollapsiblePanelState.Expanded => CollapsiblePanelState.Collapsed,
                _ => this[panelID]
            };
    }
}