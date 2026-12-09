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
    /// Creates the HTML of the reputation bar (a progress bar) of a user, with the percentage and the text of the
    /// reputation below the bar (an empty bar has no room for a text).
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
        var reputation = this.Get<IReputation>();

        var percentage = reputation.ConvertPointsToPercentage(points);

        var percentageText = percentage.ToString("0.#", CultureInfo.InvariantCulture);

        var text = reputation.GetReputationBarText(percentage);

        return $"""
                <div class="progress" role="progressbar" aria-label="{text}" aria-valuenow="{percentageText}" aria-valuemin="0" aria-valuemax="100">
                    <div class="progress-bar progress-bar-striped{reputation.GetReputationBarColor(percentage)}" style="width:{percentageText}%;"></div>
                </div>
                <div class="small text-body-secondary mt-1">{percentageText}% ({text})</div>
                """;
    }

    /// <summary>
    /// Gets the localized text of a reputation: Hated, Hostile and Unfriendly on the negative side of the bar,
    /// Neutral for 0 points, Friendly, Honored and Exalted on the positive side (each side in three even steps).
    /// </summary>
    /// <param name="percentage">The percentage of the reputation bar (see <see cref="ConvertPointsToPercentage"/>).</param>
    /// <returns>The text of the reputation.</returns>
    public string GetReputationBarText(float percentage)
    {
        var name = this.GetReputationLevel(percentage) switch
            {
                -3 => "HATED",
                -2 => "HOSTILE",
                -1 => "UNFRIENDLY",
                0 => "NEUTRAL",
                1 => "FRIENDLY",
                2 => "HONORED",
                _ => "EXALTED"
            };

        return this.Get<ILocalization>().GetText("REPUTATION_VALUES", name);
    }

    /// <summary>
    /// Gets the css class of the color of the reputation bar: red for Hated, yellow for Hostile and Unfriendly,
    /// gray for Neutral, blue for Friendly and green for Honored and Exalted.
    /// </summary>
    /// <param name="percentage">The percentage of the reputation bar (see <see cref="ConvertPointsToPercentage"/>).</param>
    /// <returns>The background css class with a leading space, it is appended to the other classes (e.g. <c> bg-success</c>).</returns>
    public string GetReputationBarColor(float percentage)
    {
        return this.GetReputationLevel(percentage) switch
            {
                -3 => " bg-danger",
                -2 or -1 => " bg-warning",
                0 => " bg-secondary",
                1 => " bg-info",
                _ => " bg-success"
            };
    }

    /// <summary>
    /// Converts reputation points to the percentage of the reputation bar.
    /// With negative reputation the bar has two sides: 0 points are the middle (50%), the lowest reputation of the
    /// board settings is 0% and the highest 100%, each side is scaled on its own. Without negative reputation the bar
    /// goes from 0 points (0%) to the highest reputation (100%).
    /// </summary>
    /// <param name="points">The points.</param>
    /// <returns>The percentage (0 to 100).</returns>
    public float ConvertPointsToPercentage(int points)
    {
        var settings = this.Get<BoardSettings>();

        var maxValue = System.Math.Max(settings.ReputationMaxPositive, 1);

        if (!settings.ReputationAllowNegative)
        {
            return points <= 0 ? 0 : 100f * System.Math.Min(points, maxValue) / maxValue;
        }

        // the lowest reputation is a negative number, an admin may have entered it without the minus
        var minValue = System.Math.Max(System.Math.Abs(settings.ReputationMaxNegative), 1);

        return points switch
            {
                0 => 50,
                > 0 => 50 + 50f * System.Math.Min(points, maxValue) / maxValue,
                _ => 50 - 50f * System.Math.Min(-(long)points, minValue) / minValue
            };
    }

    /// <summary>
    /// Gets the level of a reputation: 0 is neutral (0 points), 1 to 3 are the thirds of the positive side of the
    /// bar, -1 to -3 the thirds of the negative side (only with negative reputation).
    /// </summary>
    /// <param name="percentage">The percentage of the reputation bar.</param>
    /// <returns>The level, -3 to 3.</returns>
    private int GetReputationLevel(float percentage)
    {
        var neutral = this.Get<BoardSettings>().ReputationAllowNegative ? 50f : 0f;

        if (percentage > neutral)
        {
            // the position on the positive side, 0 to 1
            var side = (percentage - neutral) / (100 - neutral);

            return ThirdOf(side);
        }

        if (percentage < neutral)
        {
            var side = (neutral - percentage) / neutral;

            return -ThirdOf(side);
        }

        return 0;
    }

    /// <summary>
    /// Gets the third of a side of the reputation bar a position is in.
    /// </summary>
    /// <param name="side">The position on the side, 0 (neutral) to 1 (the end of the bar).</param>
    /// <returns>1 for the first third, 2 for the second, 3 for the last.</returns>
    private static int ThirdOf(float side)
    {
        if (side < 1f / 3)
        {
            return 1;
        }

        return side < 2f / 3 ? 2 : 3;
    }
}
