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

namespace YAF.Core.Utilities;

using System;

/// <summary>
/// Gets information about the server and the process (shown in the host settings).
/// </summary>
public static class SystemInfo
{
    /// <summary>
    /// Gets the number of memory bytes currently thought to be allocated.
    /// </summary>
    public static long AllocatedMemory => GC.GetTotalMemory(false);

    /// <summary>
    /// Gets the amount of physical memory mapped to the process context.
    /// </summary>
    public static long MappedMemory => Environment.WorkingSet;

    /// <summary>
    /// Gets the number of processors.
    /// </summary>
    public static string Processors => Environment.ProcessorCount.ToString();

    /// <summary>
    /// Gets the name and version of the operating system.
    /// </summary>
    /// <value>
    /// The operating system version string.
    /// </value>
    public static string VersionString => Environment.OSVersion.VersionString;
}