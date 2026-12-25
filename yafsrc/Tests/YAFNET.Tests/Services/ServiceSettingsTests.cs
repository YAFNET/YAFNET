/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Tests.Services;

using Autofac;

using YAF.Configuration;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;

/// <summary>
/// The services get the values that change while the forum runs (the settings) as a function: a service that lives as
/// long as the application (background tasks) must not keep the settings of its start.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ServiceSettingsTests
{
    [Test]
    [Description("A service uses the settings an administrator saved after the service was created")]
    public void Changed_Settings_Are_Used_Test()
    {
        var settings = new BoardSettings { ReputationAllowNegative = false };

        using var board = new TestBoardContext(
            b =>
            {
                b.Register(_ => settings).As<BoardSettings>().ExternallyOwned();
                b.RegisterType<Reputation>().As<IReputation>().SingleInstance();
            });

        var reputation = board.Resolve<IReputation>();

        reputation.ConvertPointsToPercentage(0).Should().Be(0);

        // saving the settings creates a new instance
        settings = new BoardSettings { ReputationAllowNegative = true };

        reputation.ConvertPointsToPercentage(0).Should().Be(50);
    }
}
