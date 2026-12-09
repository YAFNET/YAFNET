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

namespace YAF.Core.BBCode.ReplaceRules;

using System;
using System.Threading.Tasks;

/// <summary>
/// Base class for all replacement rules. The rules are sorted by their rank (lower ranks run first);
/// override <see cref="Replace"/> (or <see cref="ReplaceAsync"/>) to do the replacement.
/// </summary>
// the rank only defines the order of the rules, two rules with the same rank are not equal
#pragma warning disable S1210
public abstract class BaseReplaceRule : IComparable, IReplaceRule
#pragma warning restore S1210
{
    /// <summary>
    ///   Gets or sets the rank of the rule: rules with a lower rank run first (default 50).
    /// </summary>
    public int RuleRank { get; set; } = 50;

    /// <summary>
    ///   Gets a description of the rule (e.g. its search expression, for debugging).
    /// </summary>
    public virtual string RuleDescription => string.Empty;

    /// <summary>
    /// Applies the rule to the text.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="replacement">
    /// The replacement blocks that keep the generated HTML out of the text until the end.
    /// </param>
    public abstract void Replace(ref string text, IReplaceBlocks replacement);

    /// <summary>
    /// Applies the rule. The regex rules work synchronously, rules that need I/O override this.
    /// </summary>
    /// <param name="text">
    /// The text.
    /// </param>
    /// <param name="replacement">
    /// The replacement.
    /// </param>
    /// <returns>
    /// The text with the rule applied.
    /// </returns>
    public virtual Task<string> ReplaceAsync(string text, IReplaceBlocks replacement)
    {
        this.Replace(ref text, replacement);

        return Task.FromResult(text);
    }

    /// <summary>
    /// Compares the rank of the rule with the rank of another rule.
    /// </summary>
    /// <param name="obj">
    /// The object to compare to.
    /// </param>
    /// <returns>
    /// A negative number if this rule has a lower rank, 0 if the ranks are equal, a positive number if it has a higher rank.
    /// </returns>
    /// <exception cref="ArgumentException"><paramref name="obj"/> is no <see cref="BaseReplaceRule"/>.</exception>
    public int CompareTo(object obj)
    {
        if (obj is not BaseReplaceRule otherRule)
        {
            throw new ArgumentException("Object is not of type BaseReplaceRule.");
        }

        if (this.RuleRank > otherRule.RuleRank)
        {
            return 1;
        }

        if (this.RuleRank < otherRule.RuleRank)
        {
            return -1;
        }

        return 0;
    }
}