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

/// <summary>
/// The reputation of the users.
/// </summary>
public interface IReputation
{
    /// <summary>
    /// Checks if the user can vote again: the last vote is more than 24 hours ago.
    /// </summary>
    /// <param name="voteDateToCheck">The date of the last vote, or <c>null</c>.</param>
    /// <returns>
    /// <c>true</c> if there is no last vote or it is more than 24 hours ago.
    /// </returns>
    bool CheckIfAllowReputationVoting(object voteDateToCheck);

    /// <summary>
    /// Generates the HTML of the reputation bar of a user.
    /// </summary>
    /// <param name="points">
    /// The points.
    /// </param>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <returns>
    /// The HTML of the progress bar.
    /// </returns>
    string GenerateReputationBar(int points, int userId);

    /// <summary>
    /// Gets the localized reputation level of a percentage (e.g. "Neutral").
    /// </summary>
    /// <param name="percentage">The percentage.</param>
    /// <returns>The localized text of the level.</returns>
    string GetReputationBarText(float percentage);

    /// <summary>
    /// Gets the CSS background class of the reputation bar for a percentage.
    /// </summary>
    /// <param name="percentage">The percentage.</param>
    /// <returns>The CSS class (e.g. <c>bg-success</c>).</returns>
    string GetReputationBarColor(float percentage);

    /// <summary>
    /// Converts the reputation points to the percentage of the bar, using the minimum and maximum of the board settings.
    /// </summary>
    /// <param name="points">The points.</param>
    /// <returns>The percentage (0 - 100).</returns>
    float ConvertPointsToPercentage(int points);
}