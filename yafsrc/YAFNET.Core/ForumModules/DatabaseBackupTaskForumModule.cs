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

namespace YAF.Core.ForumModules;

using System;

using YAF.Core.BaseModules;
using YAF.Types.Attributes;

/// <summary>
/// Starts the nightly database backup task, when the nightly backup is enabled.
/// </summary>
[Module("Database Backup Task Starting Module", "Ingo Herbote", 1)]
public class DatabaseBackupTaskForumModule : BaseForumModule
{
    /// <summary>
    /// Starts the task after the page data of a request was loaded (<see cref="BoardContext.AfterInit"/>).
    /// </summary>
    public override void Init()
    {
        this.PageContext.AfterInit += this.CurrentAfterInit;
    }

    /// <summary>
    /// Starts the task (once) if the nightly backup is enabled.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The event args.</param>
    private void CurrentAfterInit(object sender, EventArgs e)
    {
        if (!this.PageContext.BoardSettings.DatabaseBackupEnabled)
        {
            return;
        }

        this.Get<ITaskModuleManager>().StartTask(nameof(DatabaseBackupTask), () => new DatabaseBackupTask());
    }
}
