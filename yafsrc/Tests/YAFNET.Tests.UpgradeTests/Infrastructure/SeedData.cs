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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.UpgradeTests.Infrastructure;

/// <summary>
/// The data the generator creates in each old release, and the upgrade tests expect after the upgrade.
/// </summary>
public static class SeedData
{
    /// <summary>
    /// The name of the forum.
    /// </summary>
    public const string ForumName = "Upgrade Test Forum";

    /// <summary>
    /// The admin, created by the install wizard.
    /// </summary>
    public const string AdminName = "UpgradeAdmin";

    /// <summary>
    /// The email address of the admin.
    /// </summary>
    public const string AdminEmail = "upgradeadmin@example.com";

    /// <summary>
    /// A user registered by the admin.
    /// </summary>
    public const string UserName = "UpgradeUser";

    /// <summary>
    /// The email address of the user.
    /// </summary>
    public const string UserEmail = "upgradeuser@example.com";

    /// <summary>
    /// The password of both users.
    /// </summary>
    public const string Password = "Upgrade-Pass-1234";

    /// <summary>
    /// The subject of the topic of the admin.
    /// </summary>
    public const string TopicSubject = "Topic from the old version";

    /// <summary>
    /// The first message of the topic.
    /// </summary>
    public const string TopicMessage = "The [b]first message[/b] before the upgrade.";

    /// <summary>
    /// The reply of the user.
    /// </summary>
    public const string ReplyMessage = "A reply of the user before the upgrade.";

    /// <summary>
    /// The data of the snapshots made by the generator.
    /// </summary>
    public static ForumSeed Generated { get; } = new(
        ForumName,
        AdminName,
        UserName,
        Password,
        TopicSubject,
        [TopicMessage, ReplyMessage],
        ["first message", ReplyMessage]);
}

/// <summary>
/// The data of the forum in a snapshot, which the upgrade tests expect after the upgrade.
/// </summary>
/// <param name="ForumName">The name of the board.</param>
/// <param name="AdminName">The admin.</param>
/// <param name="UserName">A user that replies to the old topic (can be the admin).</param>
/// <param name="Password">The password of the admin and the user.</param>
/// <param name="TopicSubject">An old topic.</param>
/// <param name="TopicMessages">The messages of the old topic (as saved).</param>
/// <param name="TopicPageTexts">Texts that the page of the old topic shows.</param>
public record ForumSeed(
    string ForumName,
    string AdminName,
    string UserName,
    string Password,
    string TopicSubject,
    IReadOnlyList<string> TopicMessages,
    IReadOnlyList<string> TopicPageTexts);
