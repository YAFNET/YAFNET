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

namespace YAF.Core.Services;

using System;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.Extensions.Diagnostics.HealthChecks;

/// <summary>
/// The health check of the forum: the database answers. A forum that is not installed yet is healthy too (it shows the
/// install wizard).
/// </summary>
/// <param name="dbAccess">The database access, created when the check runs.</param>
public class DatabaseHealthCheck(Func<IDbAccess> dbAccess) : IHealthCheck
{
    /// <summary>
    /// The name of the check.
    /// </summary>
    public const string Name = "database";

    /// <summary>
    /// Runs a query on a connection of its own (an open connection of the pool can be dead). An error is not caught: the
    /// health check service reports it as unhealthy and logs it.
    /// </summary>
    /// <param name="context">The context of the check.</param>
    /// <param name="cancellationToken">Cancels the query, e.g. after the timeout of the check.</param>
    /// <returns>The result: healthy.</returns>
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        await using var connection = await dbAccess().CreateConnectionOpenAsync();
        await using var command = connection.CreateCommand();

        command.CommandText = "SELECT 1";

        await command.ExecuteScalarAsync(cancellationToken);

        return HealthCheckResult.Healthy();
    }
}
