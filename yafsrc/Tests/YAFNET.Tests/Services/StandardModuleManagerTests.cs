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

namespace YAF.Tests.Services;

using YAF.Core.BaseModules;
using YAF.Core.Extensions;
using YAF.Types.Interfaces;

/// <summary>
/// The module manager (e.g. of the forum modules that start with the forum): all or only the active modules, a module
/// by its id.
/// </summary>
[TestFixture]
public class StandardModuleManagerTests
{
    private readonly StandardModuleManager<TestModule> manager = new(
        [new TestModule("on", true), new TestModule("off", false)]);

    [Test]
    public void GetAll_Returns_The_Active_Modules_Or_All()
    {
        this.manager.GetAll().Select(m => m.ModuleId).Should().Equal("on");
        this.manager.GetAll(true).Select(m => m.ModuleId).Should().Equal("on", "off");
    }

    [Test]
    public void GetBy_Finds_A_Module_By_Its_Id()
    {
        this.manager.GetBy("on", false).ModuleId.Should().Be("on");
        this.manager.GetBy("off", false).Should().BeNull("an inactive module only with getInactive");
        this.manager.GetBy("off", true).ModuleId.Should().Be("off");
        this.manager.GetBy("off").ModuleId.Should().Be("off", "active or not");
        this.manager.GetBy("missing").Should().BeNull();

        var withoutId = () => this.manager.GetBy(null);

        withoutId.Should().Throw<ArgumentNullException>();
    }

    /// <summary>
    /// A module of the test.
    /// </summary>
    public sealed record TestModule(string ModuleId, bool Active) : IModuleDefinition
    {
        /// <inheritdoc />
        public string Description => this.ModuleId;
    }
}
