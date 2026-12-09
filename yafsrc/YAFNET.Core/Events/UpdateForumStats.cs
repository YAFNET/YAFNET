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

using System;

namespace YAF.Core.Events;

using YAF.Core.Model;
using YAF.Types.Attributes;
using YAF.Types.Models;

/// <summary>
/// Updates the statistics (topic and post counts) and the last post of a forum, and the counts of its parent forum.
/// </summary>
[ExportService(ServiceLifetimeScope.OwnedByContainer)]
public class UpdateForumStats : IHaveServiceLocator, IHandleEvent<UpdateForumStatsEvent>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="UpdateForumStats"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public UpdateForumStats(IServiceLocator serviceLocator)
    {
        ArgumentNullException.ThrowIfNull(serviceLocator);

        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    ///   Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    ///     Gets the order in which the handler runs (handlers with lower values run first).
    /// </summary>
    public int Order => 10000;

    /// <summary>
    /// Updates the counts and the last post of the forum and the counts of its parent forum.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(UpdateForumStatsEvent @event)
    {
        this.GetRepository<Forum>().UpdateStats(@event.ForumId);
        this.GetRepository<Forum>().UpdateLastPost(@event.ForumId);

        // the counts of the parent forum include the topics of its sub forums (they were only updated with a
        // change in the parent forum itself)
        if (this.GetRepository<Forum>().GetById(@event.ForumId)?.ParentID is { } parentId)
        {
            this.GetRepository<Forum>().UpdateStats(parentId);
        }
    }
}