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
/// A task that runs in the background, outside of a request.
/// </summary>
public interface IBackgroundTask : IDisposable
{
    /// <summary>
    /// Gets the name of the task.
    /// </summary>
    /// <value>
    /// The name of the task.
    /// </value>
    string TaskName { get; }

    /// <summary>
    /// Gets the task description.
    /// </summary>
    /// <value>
    /// The task description.
    /// </value>
    string TaskDescription { get; }

    /// <summary>
    /// Gets or sets the data of the task (the base task uses it for the board id).
    /// </summary>
    object Data { get; set; }

    /// <summary>
    /// Gets the time (UTC) when the task was started the last time.
    /// </summary>
    DateTime Started
    {
        get;
    }

    /// <summary>
    /// Gets a value indicating whether the task is running.
    /// </summary>
    bool IsRunning
    {
        get;
    }

    /// <summary>
    /// Runs the task.
    /// </summary>
    void Run();
}