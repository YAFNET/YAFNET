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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Tests.Data;

using System;
using System.Linq.Expressions;

using ServiceStack;

/// <summary>
/// The values of a query (captured locals, their fields and properties, static members) are read by getters
/// compiled once per member, they must be the ones the compiled expression gives.
/// </summary>
[TestFixture]
public class ExpressionValueTests
{
    private static int staticCounter = 41;

    private readonly Holder holder = new() { Inner = new Holder { Number = 5, Name = "inner" }, Point = new Pair { X = 3 } };

    private static int StaticNumber => staticCounter + 1;

    [Test]
    [Description("Captured locals, members of members, a struct member, static members and a constant")]
    public void Member_Chains_Give_The_Compiled_Value_Test()
    {
        var id = 7;
        var text = "abc";
        DateTime? maybe = null;
        var local = this.holder;

        Same(() => id).Should().Be(7);
        Same(() => text).Should().Be("abc");
        Same(() => maybe).Should().BeNull();
        Same(() => local.Inner.Number).Should().Be(5);
        Same(() => this.holder.Inner.Name).Should().Be("inner");
        Same(() => this.holder.Point.X).Should().Be(3);
        Same(() => StaticNumber).Should().Be(42);
        Same(() => staticCounter).Should().Be(41);
        Same(() => string.Empty).Should().Be(string.Empty);
        Same(() => text.Length).Should().Be(3);
    }

    [Test]
    [Description("The value of a captured local is read again each time, not cached with the getter")]
    public void Captured_Local_Is_Read_Each_Time_Test()
    {
        for (var i = 0; i < 3; i++)
        {
            var current = i;
            Same(() => current).Should().Be(i);
        }
    }

    [Test]
    [Description("A null in the chain throws like the compiled expression")]
    public void Null_In_The_Chain_Throws_Test()
    {
        var local = new Holder();

        var act = () => CachedExpressionCompiler.Evaluate(Body(() => local.Inner.Number));

        act.Should().Throw<NullReferenceException>();
    }

    [Test]
    [Description("Anything else (a method call, arithmetic) is evaluated like before")]
    public void Other_Expressions_Test()
    {
        var a = 2;

        Same(() => a + 3).Should().Be(5);
        Same(() => this.holder.Inner.Name.ToUpperInvariant()).Should().Be("INNER");
    }

    private static object Same<T>(Expression<Func<T>> lambda)
    {
        var value = CachedExpressionCompiler.Evaluate(lambda.Body);

        value.Should().Be(lambda.Compile()());

        return value;
    }

    private static Expression Body<T>(Expression<Func<T>> lambda) => lambda.Body;

    private class Holder
    {
        public Holder Inner { get; set; }

        public int Number { get; set; }

        public string Name;

        public Pair Point;
    }

    private struct Pair
    {
        public int X { get; set; }
    }
}
