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

namespace YAF.Types.Interfaces;

/// <summary>
/// Starts background tasks when the application has started and the forum is installed. The classes are registered in
/// the dependency injection container. They are called again every minute: the task manager does not start a task that
/// exists already, a task that has finished is started again.
/// </summary>
public interface IStartTasks
{
    /// <summary>
    /// Starts the tasks.
    /// </summary>
    /// <param name="manager">The task manager that starts the tasks.</param>
    void Start(ITaskModuleManager manager);
}