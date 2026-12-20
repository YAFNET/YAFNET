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

namespace YAF.Tests.Services;

using Autofac;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// The loading and saving of the settings.
/// </summary>
[TestFixture]
[NonParallelizable]
public class BoardSettingsServiceTests
{
    [Test]
    [Description("The settings contain the version of the database: settings that were loaded before an upgrade and are saved after it (e.g. by the search index task) don't set the old version again")]
    public void SaveRegistry_Keeps_The_Database_Version_Test()
    {
        using var board = new TestBoardContext(
            b =>
            {
                b.RegisterType<BoardSettingsService>().AsSelf().PropertiesAutowired();
                b.RegisterType<CurrentBoardSettings>().AsSelf();
            },
            useDatabase: true);

        var registry = board.Resolve<IRepository<Registry>>();
        var service = board.Resolve<BoardSettingsService>();

        registry.Save("version", 64);
        registry.Save("versionname", "YAF.NET 2.2.4");

        var settings = service.LoadBoardSettings(TestDatabase.BoardId, null);

        // the upgrade
        registry.Save("version", 96);
        registry.Save("versionname", "YAF.NET 3.2.20");

        settings.CdvVersion = 7;
        service.SaveRegistry(settings);

        registry.GetDbVersion().Should().Be(96);
        registry.GetSingle(r => r.Name == "versionname").Value.Should().Be("YAF.NET 3.2.20");
        service.LoadBoardSettings(TestDatabase.BoardId, null).CdvVersion.Should().Be(7);
    }
}
