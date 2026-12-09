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

namespace YAF.Types.Interfaces.Events;

/// <summary>
/// The arguments of the .NET event that an <see cref="IFireEvent{T}"/> raises for a forum event.
/// </summary>
/// <typeparam name="T">
/// The type of the forum event.
/// </typeparam>
public class ConverterEventArgs<T> : EventArgs
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ConverterEventArgs{T}"/> class.
    /// </summary>
    /// <param name="eventData">
    /// The event data.
    /// </param>
    public ConverterEventArgs(T eventData)
    {
        this.EventData = eventData;
    }

    /// <summary>
    ///   Gets or sets the forum event.
    /// </summary>
    public T EventData { get; set; }
}