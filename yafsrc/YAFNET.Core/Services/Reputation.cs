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

using System.Collections.Generic;

/// <summary>
/// Creates the reputation bar of the users and checks if a user can vote again.
/// </summary>
public class Reputation : IReputation, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="Reputation"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public Reputation(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Checks if a user can vote for the reputation of a user again: the last vote is more than 24 hours ago.
    /// </summary>
    /// <param name="voteDateToCheck">The date of the last vote, empty if there was none.</param>
    /// <returns>
    /// <see langword="true"/> if there was no vote or the last vote is more than 24 hours ago.
    /// </returns>
    public bool CheckIfAllowReputationVoting(object voteDateToCheck)
    {
        if (voteDateToCheck.IsNullOrEmptyField())
        {
            return true;
        }

        var reputationVoteDate = voteDateToCheck.ToType<System.DateTime>();

        return reputationVoteDate < System.DateTime.UtcNow.AddHours(-24);
    }

    /// <summary>
    /// Creates the HTML of the reputation bar (a progress bar) of a user.
    /// </summary>
    /// <param name="points">
    /// The reputation points of the user.
    /// </param>
    /// <param name="userId">
    /// The user id (not used).
    /// </param>
    /// <returns>
    /// The HTML of the reputation bar.
    /// </returns>
    public string GenerateReputationBar(int points, int userId)
    {
        var formatInfo = new NumberFormatInfo { NumberDecimalSeparator = "." };

        var percentage = this.Get<IReputation>().ConvertPointsToPercentage(points);

        return $"""
                <div class="progress">
                                      <div class="progress-bar progress-bar-striped{this.Get<IReputation>().GetReputationBarColor(percentage)}"
                                           role="progressbar"
                                           aria-label="{this.GetReputationBarText(percentage)}"
                                           style="width:{percentage.ToString(formatInfo)}%;"
                                           aria-valuenow="{percentage.ToString(formatInfo)}"
                                           aria-valuemax="100">
                                      {percentage.ToString(formatInfo)}% ({this.GetReputationBarText(percentage)})
                                      </div>
                                  </div>
                """;
    }

    /// <summary>
    /// Gets the localized text of a reputation (hated, hostile... exalted).
    /// </summary>
    /// <param name="percentage">The percentage of the reputation bar.</param>
    /// <returns>The text of the reputation.</returns>
    public string GetReputationBarText(float percentage)
    {
        var lookup = new Dictionary<int, string>
                         {
                             { 0, "HATED" },
                             { 20, "HOSTILE" },
                             { 30, "HOSTILE" },
                             { 40, "HOSTILE" },
                             { 50, "UNFRIENDLY" },
                             { 60, "NEUTRAL" },
                             { 80, "FRIENDLY" },
                             { 90, "HONORED" },
                             { int.MaxValue, "EXALTED" }
                         };

        var pageName = "HATED";

        if (percentage > 1)
        {
            pageName = lookup.Where(x => percentage < x.Key).OrderBy(s => s.Key).Select(x => x.Value).FirstOrDefault();
        }

        return this.Get<ILocalization>().GetText("REPUTATION_VALUES", pageName);
    }

    /// <summary>
    /// Gets the css class of the color of the reputation bar.
    /// </summary>
    /// <param name="percentage">The percentage of the reputation bar.</param>
    /// <returns>The background css class with a leading space, it is appended to the other classes (e.g. <c> bg-success</c>).</returns>
    public string GetReputationBarColor(float percentage)
    {
        var lookup = new Dictionary<int, string>
                         {
                             { 0, " bg-danger" },
                             { 20, " bg-warning" },
                             { 30, " bg-warning" },
                             { 40, " bg-warning" },
                             { 50, " bg-info" },
                             { 60, " bg-info" },
                             { 80, " bg-success" },
                             { 90, " bg-success" },
                             { int.MaxValue, " bg-success" }
                         };

        var color = " bg-danger";

        if (percentage > 1)
        {
            color =
                lookup.Where(x => percentage < x.Key).OrderBy(s => s.Key).Select(x => x.Value).FirstOrDefault();
        }

        return color;
    }

    /// <summary>
    /// Converts reputation points to the percentage of the reputation bar, between the maximum negative and
    /// positive reputation of the board settings (0 points are 50% if negative reputation is allowed).
    /// </summary>
    /// <param name="points">The points.</param>
    /// <returns>The percentage (0 to 100).</returns>
    public float ConvertPointsToPercentage(int points)
    {
        var percentage = points;

        var minValue = this.Get<BoardSettings>().ReputationMaxNegative;

        var maxValue = this.Get<BoardSettings>().ReputationMaxPositive;

        if (!this.Get<BoardSettings>().ReputationAllowNegative)
        {
            minValue = 0;
        }

        var testValue = minValue + maxValue;

        if (percentage.Equals(0) && this.Get<BoardSettings>().ReputationAllowNegative)
        {
            return 50;
        }

        if (percentage >= maxValue)
        {
            return 100;
        }

        if (percentage <= minValue)
        {
            return 0;
        }

        var returnValue = 100 / (float)testValue * percentage + 50;

        return returnValue > 100 ? 100 : returnValue;
    }
}