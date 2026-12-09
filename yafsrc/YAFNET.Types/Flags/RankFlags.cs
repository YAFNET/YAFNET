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

namespace YAF.Types.Flags;

/// <summary>
/// The flags of a rank.
/// </summary>
[Serializable]
public class RankFlags : FlagsBase
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RankFlags"/> class.
    /// </summary>
    public RankFlags()
        : this(0)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RankFlags"/> class.
    /// </summary>
    /// <param name="flags">
    /// The flags to set.
    /// </param>
    public RankFlags(Flags flags)
        : this((int)flags)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RankFlags"/> class.
    /// </summary>
    /// <param name="bitValue">
    /// The bit value of the flags, a boxed <see cref="int"/>.
    /// </param>
    public RankFlags(object bitValue)
        : this((int)bitValue)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RankFlags"/> class.
    /// </summary>
    /// <param name="bitValue">
    /// The bit value of the flags.
    /// </param>
    public RankFlags(int bitValue)
        : base(bitValue)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="RankFlags"/> class.
    /// </summary>
    /// <param name="bits">
    /// The values of the bits, starting with the lowest bit; only the first 31 values are used.
    /// </param>
    public RankFlags(params bool[] bits)
        : base(bits)
    {
    }

    /// <summary>
    /// The single flags with their bit values, used for bit comparisons (e.g. in database queries).
    /// </summary>
    public enum Flags
    {
        /// <summary>
        /// No flag is set.
        /// </summary>
        None = 0,

        /// <summary>
        /// The rank is the starting rank of new users.
        /// </summary>
        IsStart = 1,

        /// <summary>
        /// The rank is a ladder rank: users get it when they reach its minimum number of posts.
        /// </summary>
        IsLadder = 2

        /* for future use
              xxxxx = 4,
              xxxxx = 8,
              xxxxx = 16,
              xxxxx = 32,
              xxxxx = 64,
              xxxxx = 128,
              xxxxx = 256,
              xxxxx = 512
               */
    }

    /// <summary>
    /// Gets or sets a value indicating whether the rank is default starting rank of new users.
    /// </summary>
    public bool IsStart
    {
        // int value 1
        get => this[0];

        set => this[0] = value;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the rank is a ladder rank: users get it when they reach its minimum
    /// number of posts.
    /// </summary>
    public bool IsLadder
    {
        // int value 2
        get => this[1];

        set => this[1] = value;
    }

    /// <summary>
    /// Converts a bit value to <see cref="RankFlags"/>.
    /// </summary>
    /// <param name="newBitValue">
    /// The bit value of the flags.
    /// </param>
    /// <returns>
    /// The flags with the bit value <paramref name="newBitValue"/>.
    /// </returns>
    public static implicit operator RankFlags(int newBitValue)
    {
        return new RankFlags(newBitValue);
    }

    /// <summary>
    /// Converts <see cref="Flags"/> values to <see cref="RankFlags"/>.
    /// </summary>
    /// <param name="flags">
    /// The flags to set.
    /// </param>
    /// <returns>
    /// The flags with the bits of <paramref name="flags"/> set.
    /// </returns>
    public static implicit operator RankFlags(Flags flags)
    {
        return new RankFlags(flags);
    }
}