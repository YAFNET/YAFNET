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

namespace YAF.Pages.Admin;

using System;
using System.Globalization;

using YAF.Core.Extensions;
using YAF.Core.Services;

/// <summary>
/// The community health: the topics waiting for a reply, the time to the first reply, the activity compared with the
/// period before and the regular posters who stopped posting.
/// </summary>
public class CommunityHealthModel : AdminPage
{
    /// <summary>
    /// The periods (in days) that can be chosen.
    /// </summary>
    public readonly static int[] Periods = [7, 30, 90];

    /// <summary>
    /// Initializes a new instance of the <see cref="CommunityHealthModel"/> class.
    /// </summary>
    public CommunityHealthModel()
        : base("ADMIN_COMMUNITYHEALTH", ForumPages.Admin_CommunityHealth)
    {
    }

    /// <summary>
    /// Gets or sets the report.
    /// </summary>
    public CommunityHealthReport Report { get; set; }

    /// <summary>
    /// A share in percent, or a dash without a total.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <param name="total">The total.</param>
    /// <returns>The share.</returns>
    public static string Percent(int part, int total)
    {
        return total == 0 ? "–" : string.Format(CultureInfo.CurrentCulture, "{0:0} %", 100.0 * part / total);
    }

    /// <summary>
    /// The change of a number from the period before in percent (e.g. "+12 %"), <see langword="null"/> without a value
    /// before.
    /// </summary>
    /// <param name="current">The number of the period.</param>
    /// <param name="previous">The number of the period before.</param>
    /// <returns>The change.</returns>
    public static string Change(double current, double previous)
    {
        if (previous <= 0)
        {
            return null;
        }

        var change = Math.Round(100 * (current - previous) / previous);

        return string.Format(CultureInfo.CurrentCulture, "{0}{1:0} %", change > 0 ? "+" : string.Empty, change);
    }

    /// <summary>
    /// The icon of a change: up, down or the same.
    /// </summary>
    /// <param name="change">The change (see <see cref="Change"/>).</param>
    /// <returns>The name of the icon.</returns>
    public static string ChangeIcon(string change)
    {
        if (change.StartsWith('+'))
        {
            return "arrow-up";
        }

        return change.StartsWith('-') ? "arrow-down" : "minus";
    }

    /// <summary>
    /// A duration for people: minutes, hours or days.
    /// </summary>
    /// <param name="time">The duration.</param>
    /// <returns>The text, or a dash without a duration.</returns>
    public string Duration(TimeSpan? time)
    {
        if (time is not { } value)
        {
            return "–";
        }

        if (value.TotalHours < 1)
        {
            return this.Text("MINUTES", Math.Max(1, (int)Math.Round(value.TotalMinutes)));
        }

        var digits = value.TotalHours < 10 ? 1 : 0;

        return value.TotalHours < 48
                   ? this.Text("HOURS", Math.Round(value.TotalHours, digits))
                   : this.Text("DAYS", Math.Round(value.TotalDays, 1));
    }

    /// <summary>
    /// Shows the report.
    /// </summary>
    /// <param name="d">The days of the period.</param>
    public void OnGet(int d = 30)
    {
        var days = Array.IndexOf(Periods, d) >= 0 ? d : 30;

        this.Report = this.Get<CommunityHealth>().GetReport(this.PageBoardContext.PageBoardID, days, DateTime.UtcNow);
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex().AddLink(this.GetText("ADMIN_COMMUNITYHEALTH", "TITLE"));
    }

    /// <summary>
    /// A (formatted) text of the page.
    /// </summary>
    /// <param name="tag">The tag.</param>
    /// <param name="args">The values of the placeholders.</param>
    /// <returns>The text.</returns>
    public string Text(string tag, params object[] args)
    {
        var text = this.GetText("ADMIN_COMMUNITYHEALTH", tag);

        return args.Length == 0 ? text : string.Format(CultureInfo.CurrentCulture, text, args);
    }
}
