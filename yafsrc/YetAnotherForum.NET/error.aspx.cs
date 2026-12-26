/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

namespace YAF;

using System.Web.UI;

/// <summary>
/// Custom Error Page
/// </summary>
public partial class Error : Page
{
    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void Page_Load(object sender, EventArgs e)
    {
        if (this.IsPostBack)
        {
            return;
        }

        // show error message if one was provided...
        if (this.Session["StartupException"] != null)
        {
            this.ErrorMessage.Text = this.Server.HtmlEncode(this.Session["StartupException"].ToString());

            this.Session["StartupException"] = null;

            // the database is only checked at the start of a session: "Try Again" checks it again, the next page of the
            // same session failed with an error 500
            this.Session.Abandon();
        }
        else if (this.Application["Exception"] != null && IsHostAdmin())
        {
            // the message and the stack trace only for host admins: they were shown to every visitor (the last error
            // of any user, the error is in the event log)
            this.ErrorDescriptionHolder.Visible = true;

            this.ErrorMessage.Text = this.Server.HtmlEncode(this.Application["ExceptionMessage"].ToString());
            this.ErrorDescription.Text = this.Server.HtmlEncode(this.Application["Exception"].ToString());
        }
        else
        {
            this.ErrorMessage.Text =
                "There has been a serious error loading the forum. No further information is available.";
        }
    }

    /// <summary>
    /// Is the current user a host admin (the forum may not be loaded on the error page)?
    /// </summary>
    /// <returns>True for a host admin.</returns>
    private static bool IsHostAdmin()
    {
        try
        {
            return YAF.Core.Context.BoardContext.Current?.PageUser?.UserFlags.IsHostAdmin ?? false;
        }
        catch (Exception)
        {
            return false;
        }
    }
}
