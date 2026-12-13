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

namespace YAF.Tests.HostIntegration.TestInfrastructure;

using YAF.Core.Context;
using YAF.Core.Plugins;

/// <summary>
/// The menu links of a plugin, the test sets them (no links by default, the other tests see the normal menus).
/// </summary>
public class FakeMenuItemProvider : IForumMenuItemProvider
{
    /// <summary>
    /// Gets or sets the links, <c>null</c> for none. A function that throws makes the provider fail.
    /// </summary>
    public Func<IEnumerable<ForumMenuItem>> Items { get; set; }

    /// <inheritdoc />
    public IEnumerable<ForumMenuItem> GetMenuItems(BoardContext context)
    {
        return this.Items?.Invoke() ?? [];
    }
}
