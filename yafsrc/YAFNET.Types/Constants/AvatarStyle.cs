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

namespace YAF.Types.Constants;

/// <summary>
/// The generated avatar of users without an own avatar (Host Settings > Avatars).
/// </summary>
public enum AvatarStyle
{
    /// <summary>
    /// The initials of the name on a colored background.
    /// </summary>
    Text = 0,

    /// <summary>
    /// A symmetric 5x5 pattern in one color (like GitHub).
    /// </summary>
    Identicon = 1,

    /// <summary>
    /// A colorful 8x8 pixel grid.
    /// </summary>
    Pixel = 2,

    /// <summary>
    /// Soft blurred color shapes.
    /// </summary>
    Marble = 3,

    /// <summary>
    /// Geometric shapes (square, circle, line).
    /// </summary>
    Bauhaus = 4,

    /// <summary>
    /// Concentric color rings.
    /// </summary>
    Rings = 5,

    /// <summary>
    /// Two color gradients like a sunset.
    /// </summary>
    Sunset = 6,

    /// <summary>
    /// A simple face on a colored background.
    /// </summary>
    Face = 7
}
