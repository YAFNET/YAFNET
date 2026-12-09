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

namespace YAF.Core.Extensions;

using Autofac.Builder;

/// <summary>
///     Extensions for the Autofac <see cref="IRegistrationBuilder{TLimit, TActivatorData, TRegistrationStyle}"/>.
/// </summary>
public static class IRegistrationBuilderExtension
{
    /// <summary>
    /// Registers the component with one instance per request (the request lifetime scope).
    /// </summary>
    /// <typeparam name="TLimit">
    /// The most specific type the component can be cast to.
    /// </typeparam>
    /// <typeparam name="TActivatorData">
    /// The activator data type.
    /// </typeparam>
    /// <typeparam name="TRegistrationStyle">
    /// The registration style.
    /// </typeparam>
    /// <param name="builder">
    /// The registration builder.
    /// </param>
    /// <returns>
    /// The registration builder.
    /// </returns>
    public static IRegistrationBuilder<TLimit, TActivatorData, TRegistrationStyle>
        InstancePerBoardContext<TLimit, TActivatorData, TRegistrationStyle>(
            this IRegistrationBuilder<TLimit, TActivatorData, TRegistrationStyle> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        return builder.InstancePerMatchingLifetimeScope(MatchingScopeLifetimeTags.RequestLifetimeScopeTag);
    }
}