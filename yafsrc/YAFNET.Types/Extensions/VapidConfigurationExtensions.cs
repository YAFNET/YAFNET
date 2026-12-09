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

namespace YAF.Types.Extensions;

using YAF.Types.Objects;

/// <summary>
/// Extension methods for <see cref="VapidConfiguration"/>.
/// </summary>
public static class VapidConfigurationExtensions
{
    /// <summary>
    /// Determines whether web push notifications are enabled, i.e. whether the VAPID configuration
    /// has a private and a public key.
    /// </summary>
    /// <param name="vapidConfig">The vapid configuration, can be <see langword="null"/>.</param>
    /// <returns>
    ///   <c>true</c> if both VAPID keys are set; otherwise, <c>false</c>.
    /// </returns>
    public static bool IsPwaEnabled(this VapidConfiguration vapidConfig)
    {
        return vapidConfig != null && vapidConfig.PrivateKey.IsSet() && vapidConfig.PublicKey.IsSet();
    }
}