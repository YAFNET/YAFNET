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

namespace YAF.Core.Handlers;

using System;

/// <summary>
/// Provides the theme of the current page, created on first use.
/// </summary>
public class ThemeProvider
{
    /// <summary>
    ///   A value indicating whether the theme is initialized.
    /// </summary>
    private bool initTheme;

    /// <summary>
    ///   Occurs after the theme was initialized.
    /// </summary>
    public event EventHandler<EventArgs> AfterInit;

    /// <summary>
    ///   Occurs before the theme is initialized.
    /// </summary>
    public event EventHandler<EventArgs> BeforeInit;

    /// <summary>
    ///   Gets or sets the theme; it is initialized on first use.
    /// </summary>
    public ITheme Theme
    {
        get
        {
            if (!this.initTheme)
            {
                this.InitTheme();
            }

            return field;
        }

        set
        {
            field = value;
            this.initTheme = value != null;
        }
    }

    /// <summary>
    /// Initializes the theme: the theme an admin previews, the theme of the user (if users may choose one), else the theme of the forum, else the
    /// theme of the board (outside of a request always the theme of the board). An invalid theme falls back to
    /// <c>yaf</c>. Raises <see cref="BeforeInit"/> and <see cref="AfterInit"/>.
    /// </summary>
    private void InitTheme()
    {
        if (this.initTheme)
        {
            return;
        }

        this.BeforeInit?.Invoke(this, EventArgs.Empty);

        string themeFile;


        if (BoardContext.Current.Get<IHttpContextAccessor>().HttpContext is null)
        {
            themeFile = BoardContext.Current.BoardSettings.Theme;
        }
        else
        {
            var preview = ThemePackageHelper.GetPreview(BoardContext.Current);

            if (preview != null)
            {
                // the theme an admin previews (Admin > Themes), only in the session of the admin
                themeFile = preview;
            }
            else if (BoardContext.Current.PageData != null && BoardContext.Current.PageUser.ThemeFile.IsSet() &&
                BoardContext.Current.BoardSettings.AllowUserTheme)
            {
                // use user-selected theme
                themeFile = BoardContext.Current.PageUser.ThemeFile;
            }
            else if (BoardContext.Current.PageData != null && BoardContext.Current.PageData.Item2.Item4 != null &&
                     BoardContext.Current.PageData.Item2.Item4.ThemeURL.IsSet())
            {
                themeFile = BoardContext.Current.PageData.Item2.Item4.ThemeURL;
            }
            else
            {
                themeFile = BoardContext.Current.BoardSettings.Theme;
            }
        }


        if (!Services.Theme.IsValidTheme(themeFile))
        {
            themeFile = "yaf";
        }

        // create the theme class
        this.Theme = new Theme(themeFile);

        this.AfterInit?.Invoke(this, EventArgs.Empty);
    }
}