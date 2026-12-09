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

namespace YAF.Core.Context;

using YAF.Types.Attributes;

/// <summary>
/// Reads the ids of the category, forum, topic, message and the page number from the query or route values
/// (<c>c</c>, <c>f</c>, <c>t</c>, <c>m</c>, <c>p</c>) into the page data (<see cref="InitPageLoadEvent"/>).
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerContext, null, typeof(IHandleEvent<InitPageLoadEvent>))]
public class LoadPageVariablesFromQuery : IHandleEvent<InitPageLoadEvent>, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LoadPageVariablesFromQuery"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public LoadPageVariablesFromQuery(IServiceLocator serviceLocator)
    {
        ArgumentNullException.ThrowIfNull(serviceLocator);

        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    ///   Gets the order of the handler: before the page data is loaded from the database (1000).
    /// </summary>
    public int Order => 10;

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Sets the query data of <paramref name="event"/>. The category of the control settings replaces the category
    /// of the query.
    /// </summary>
    /// <param name="event">The event that collects the page data.</param>
    public void Handle(InitPageLoadEvent @event)
    {
        var context = this.Get<IHttpContextAccessor>().HttpContext;

        ArgumentNullException.ThrowIfNull(context);

        @event.PageQueryData.CategoryID = context.Request.GetQueryOrRouteValue<int>("c").ToTypeOrDefault(0);
        @event.PageQueryData.ForumID = context.Request.GetQueryOrRouteValue<int>("f").ToTypeOrDefault(0);
        @event.PageQueryData.TopicID = context.Request.GetQueryOrRouteValue<int>("t").ToTypeOrDefault(0);
        @event.PageQueryData.MessageID = context.Request.GetQueryOrRouteValue<int>("m").ToTypeOrDefault(0);
        @event.PageQueryData.PageIndex = context.Request.GetQueryOrRouteValue<int>("p").ToTypeOrDefault(0);

        if (BoardContext.Current.Settings.CategoryID != 0)
        {
            @event.PageQueryData.CategoryID = BoardContext.Current.Settings.CategoryID;
        }
    }
}