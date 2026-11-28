using System.Collections;
using System.Linq;

namespace YAF.Tests.UITests.Infrastructure;

/// <summary>
/// Provides the scenarios every <see cref="DatabaseTestBase"/> class runs against.
/// NUnit runs the fixtures class by class, so with all scenarios the docker stack has to be
/// switched for every class. Set the YAF_TEST_SCENARIOS environment variable (e.g. "SqlServer"
/// or "MySql,Sqlite") to only run the given scenarios, so each stack is only started once.
/// SqliteData (SQLite with Microsoft.Data.Sqlite) only runs when the variable names it, the other scenarios
/// without the variable too.
/// </summary>
public class DatabaseFixtureSource : IEnumerable
{
    private readonly static ComposeScenario[] Scenarios =
    [
        ComposeScenario.SqlServer,
        ComposeScenario.MySql,
        ComposeScenario.PostgreSQL,
        ComposeScenario.Sqlite
    ];

    /// <summary>
    /// The scenarios that only run when YAF_TEST_SCENARIOS names them: the same database as another scenario with
    /// a second provider, a full run would take an hour longer.
    /// </summary>
    private readonly static ComposeScenario[] OptInScenarios =
    [
        ComposeScenario.SqliteData
    ];

    public IEnumerator GetEnumerator()
    {
        var filter = Environment.GetEnvironmentVariable("YAF_TEST_SCENARIOS")?
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (filter is not { Length: > 0 })
        {
            return Scenarios.Select(scenario => new object[] { scenario }).GetEnumerator();
        }

        return Scenarios.Concat(OptInScenarios)
            .Where(scenario => filter.Contains(scenario.Name, StringComparer.OrdinalIgnoreCase))
            .Select(scenario => new object[] { scenario })
            .GetEnumerator();
    }
}
