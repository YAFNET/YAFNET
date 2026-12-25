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

using System.Threading.Tasks;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using NSubstitute;
using NSubstitute.ExceptionExtensions;

using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces.Data;

/// <summary>
/// The health check of the database.
/// </summary>
[TestFixture]
[NonParallelizable]
public class DatabaseHealthCheckTests
{
    [Test]
    [Description("The database answers")]
    public async Task Healthy_Test()
    {
        using var board = new TestBoardContext(useDatabase: true);

        (await CheckAsync(board.Resolve<IDbAccess>())).Should().Be(HealthStatus.Healthy);
    }

    [Test]
    [Description("The database server is down")]
    public async Task Unhealthy_Test()
    {
        var dbAccess = Substitute.For<IDbAccess>();

        dbAccess.CreateConnectionOpenAsync().ThrowsAsync(new InvalidOperationException("no connection"));

        (await CheckAsync(dbAccess)).Should().Be(HealthStatus.Unhealthy);
    }

    private async static Task<HealthStatus> CheckAsync(IDbAccess dbAccess)
    {
        var services = new ServiceCollection();

        services.AddLogging();
        services.AddSingleton<Func<IDbAccess>>(() => dbAccess);
        services.AddHealthChecks().AddCheck<DatabaseHealthCheck>(DatabaseHealthCheck.Name);

        await using var provider = services.BuildServiceProvider();

        return (await provider.GetRequiredService<HealthCheckService>().CheckHealthAsync()).Status;
    }
}
