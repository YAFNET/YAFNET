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

namespace YAF.Core.Extensions;

using System;

/// <summary>
/// Extensions for the <see cref="ITaskModuleManager"/>.
/// </summary>
public static class ITaskModuleManagerExtensions
{
    /// <param name="taskModuleManager">
    /// The task module manager.
    /// </param>
    extension(ITaskModuleManager taskModuleManager)
    {
        /// <summary>
        /// Starts a background task named after its type, unless a task of this type is running already.
        /// </summary>
        /// <param name="createTask">
        /// The function that creates the task.
        /// </param>
        /// <typeparam name="T">
        /// The type of the task.
        /// </typeparam>
        /// <returns>
        /// <see langword="true"/> if the task was started.
        /// </returns>
        public bool Start<T>(Func<T> createTask)
            where T : IBackgroundTask
        {
            ArgumentNullException.ThrowIfNull(taskModuleManager);
            ArgumentNullException.ThrowIfNull(createTask);

            var taskName = typeof(T).ToString();

            return taskModuleManager.StartTask(taskName, () => createTask());
        }

        /// <summary>
        /// Starts a new background task of the type with the data, unless a task of this type is running already.
        /// </summary>
        /// <param name="data">
        /// The data of the task.
        /// </param>
        /// <typeparam name="T">
        /// The type of the task.
        /// </typeparam>
        /// <returns>
        /// <see langword="true"/> if the task was started.
        /// </returns>
        public bool Start<T>(object data)
            where T : IBackgroundTask, new()
        {
            ArgumentNullException.ThrowIfNull(taskModuleManager);

            return taskModuleManager.Start(() => new T { Data = data });
        }
    }
}