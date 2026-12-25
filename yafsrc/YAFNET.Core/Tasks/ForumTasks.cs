/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

namespace YAF.Core.Tasks;

using YAF.Types.Attributes;

/// <summary>
/// Starts the background tasks of the forum.
/// </summary>
[ExportService(ServiceLifetimeScope.Singleton)]
public class ForumTasks : IStartTasks
{
    /// <summary>
    /// Starts the tasks that do not exist yet. The nightly backup is only started when it is turned on.
    /// </summary>
    /// <param name="manager">The task manager that starts the tasks.</param>
    public void Start(ITaskModuleManager manager)
    {
        manager.StartTask(nameof(CleanUpTask), () => new CleanUpTask { TaskManager = manager });
        manager.StartTask(nameof(MailSendTask), () => new MailSendTask());
        manager.StartTask(nameof(DigestSendTask), () => new DigestSendTask());
        manager.StartTask(nameof(UpdateSearchIndexTask), () => new UpdateSearchIndexTask());
        manager.StartTask(nameof(ScheduledTopicsTask), () => new ScheduledTopicsTask());
        manager.StartTask(nameof(AutoLockTopicsTask), () => new AutoLockTopicsTask());
        manager.StartTask(nameof(UserCleanUpTask), () => new UserCleanUpTask());
        manager.StartTask(nameof(LinkedTopicCleanUpTask), () => new LinkedTopicCleanUpTask());
        manager.StartTask(nameof(EventLogCleanUpTask), () => new EventLogCleanUpTask());
        manager.StartTask(nameof(EventLogDigestTask), () => new EventLogDigestTask());

        if (BoardContext.Current.BoardSettings.DatabaseBackupEnabled)
        {
            manager.StartTask(nameof(DatabaseBackupTask), () => new DatabaseBackupTask());
        }
    }
}
