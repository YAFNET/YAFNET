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
/// A pair of two types, used as a key (e.g. of the cache of the properties the service locator injects).
/// </summary>
public readonly struct TypePair : IEquatable<TypePair>
{
    /// <summary>
    /// Gets the first type.
    /// </summary>
    public Type Source { get; }

    /// <summary>
    /// Gets the second type.
    /// </summary>
    public Type Target { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="TypePair"/> struct.
    /// </summary>
    /// <param name="source">The first type.</param>
    /// <param name="target">The second type.</param>
    public TypePair(Type source, Type target)
    {
        this.Source = source;
        this.Target = target;
    }

    /// <summary>
    /// Indicates whether both types are the same as the types of the other pair.
    /// </summary>
    /// <param name="other">The other pair.</param>
    /// <returns>True if both types are the same.</returns>
    public bool Equals(TypePair other)
    {
        return this.Source == other.Source && this.Target == other.Target;
    }

    /// <summary>
    /// Indicates whether the object is a <see cref="TypePair"/> with the same types.
    /// </summary>
    /// <param name="obj">The object.</param>
    /// <returns>True if the object is a pair with the same types.</returns>
    public override bool Equals(object obj)
    {
        return obj is TypePair other && this.Equals(other);
    }

    /// <summary>
    /// Gets the hash code of both types.
    /// </summary>
    /// <returns>The hash code.</returns>
    public override int GetHashCode()
    {
        return HashCode.Combine(this.Source, this.Target);
    }

    /// <summary>
    /// Indicates whether two pairs have the same types.
    /// </summary>
    /// <param name="left">The first pair.</param>
    /// <param name="right">The second pair.</param>
    /// <returns>True if both pairs have the same types.</returns>
    public static bool operator ==(TypePair left, TypePair right)
    {
        return left.Equals(right);
    }

    /// <summary>
    /// Indicates whether two pairs have different types.
    /// </summary>
    /// <param name="left">The first pair.</param>
    /// <param name="right">The second pair.</param>
    /// <returns>True if the pairs have different types.</returns>
    public static bool operator !=(TypePair left, TypePair right)
    {
        return !(left == right);
    }
}