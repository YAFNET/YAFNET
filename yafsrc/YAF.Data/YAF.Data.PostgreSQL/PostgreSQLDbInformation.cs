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

namespace YAF.Data.PostgreSQL;

/// <summary>
/// MySQL DB Information
/// </summary>
#pragma warning disable S101 // public API (type name of the PostgreSQL provider), renaming would break existing code
public class PostgreSQLDbInformation : IDbInformation
#pragma warning restore S101
{
    /// <summary>
    /// The YAF Provider Upgrade script list
    /// </summary>
    private readonly static string[] IdentityUpgradeScriptList = [];

    /// <summary>
    /// The DB parameters
    /// </summary>
    private readonly DbConnectionParam[] connectionParameters = [
        new DbConnectionParam(0, "Password", string.Empty), new DbConnectionParam(1, "Data Source", "(local)")
    ];

    /// <summary>
    /// Initializes a new instance of the <see cref="PostgreSQLDbInformation"/> class.
    /// </summary>
    public PostgreSQLDbInformation()
    {
        this.ConnectionString = () => Config.ConnectionString;
        this.ProviderName = PostgreSQLDbAccess.ProviderTypeName;
    }

    /// <summary>
    /// Gets or sets the DB Connection String
    /// </summary>
    public Func<string> ConnectionString { get; set; }

    /// <summary>
    /// Gets or sets the DB Provider Name
    /// </summary>
    public string ProviderName { get; protected set; }

    /// <summary>
    /// Gets the YAF Provider Upgrade Script List.
    /// </summary>
    public IEnumerable<string> IdentityUpgradeScripts => IdentityUpgradeScriptList;

    /// <summary>
    /// Gets the DB Connection Parameters.
    /// </summary>
    public IDbConnectionParam[] DbConnectionParameters()
    {
        return [.. this.connectionParameters.OfType<IDbConnectionParam>()];
    }

    /// <summary>
    /// Builds a connection string.
    /// </summary>
    /// <param name="parameters">The Connection Parameters</param>
    /// <returns>Returns the Connection String</returns>
    public string BuildConnectionString(IEnumerable<IDbConnectionParam> parameters)
    {
        var connectionParams = parameters.ToList();

        var connBuilder = new NpgsqlConnectionStringBuilder();

        connectionParams.ForEach(param => connBuilder[param.Name] = param.Value);

        return connBuilder.ConnectionString;
    }

    /// <summary>
    /// Create Table Views
    /// </summary>
    /// <param name="dbAccess">
    /// The database access.
    /// </param>
    /// <param name="db">
    /// The open connection.
    /// </param>
    public bool CreateViews(IDbAccess dbAccess, IDbConnection db)
    {
        var dialect = db.GetDialect();

        var vaccessGroupSelect = new StringBuilder();

        vaccessGroupSelect.Append(" select ");

        vaccessGroupSelect.Append("e.\"BoardID\",");
        vaccessGroupSelect.Append("b.\"UserID\",");
        vaccessGroupSelect.Append("c.\"ForumID\",");
        vaccessGroupSelect.Append("d.\"AccessMaskID\",");
        vaccessGroupSelect.Append("b.\"GroupID\",");
        vaccessGroupSelect.Append("d.\"Flags\" & 1 AS \"ReadAccess\",");
        vaccessGroupSelect.Append("d.\"Flags\" & 2 AS \"PostAccess\",");
        vaccessGroupSelect.Append("d.\"Flags\" & 4 AS \"ReplyAccess\",");
        vaccessGroupSelect.Append("d.\"Flags\" & 8 AS \"PriorityAccess\",");
        vaccessGroupSelect.Append("d.\"Flags\" & 16 AS \"PollAccess\",");
        vaccessGroupSelect.Append("d.\"Flags\" & 32 AS \"VoteAccess\",");
        vaccessGroupSelect.Append("d.\"Flags\" & 64 AS \"ModeratorAccess\",");
        vaccessGroupSelect.Append("d.\"Flags\" & 128 AS \"EditAccess\",");
        vaccessGroupSelect.Append("d.\"Flags\" & 256 AS \"DeleteAccess\",");
        vaccessGroupSelect.Append("e.\"Flags\" & 1 AS \"AdminGroup\"");

        vaccessGroupSelect.Append(" from");

        vaccessGroupSelect.AppendFormat(
            " {0} AS b",
            dialect.QuoteTable<UserGroup>());
        vaccessGroupSelect.AppendFormat(
            " INNER JOIN {0} AS c on c.{1}=b.{1}",
            dialect.QuoteTable<ForumAccess>(),
            dialect.QuoteName("GroupID"));
        vaccessGroupSelect.AppendFormat(
            " INNER JOIN {0} AS d on d.{1}=c.{1}",
            dialect.QuoteTable<AccessMask>(),
            dialect.QuoteName("AccessMaskID"));
        vaccessGroupSelect.AppendFormat(
            " INNER JOIN {0} AS e on e.{1}=b.{1}",
            dialect.QuoteTable<Group>(),
            dialect.QuoteName("GroupID"));

        db.CreateView<vaccess_group>(vaccessGroupSelect.ToString());

        var vaccessNullSelect = new StringBuilder();

        vaccessNullSelect.Append(" select ");

        vaccessNullSelect.Append("a.\"UserID\",");
        vaccessNullSelect.Append("0 AS \"ForumID\",");
        vaccessNullSelect.Append("0 AS \"ReadAccess\",");
        vaccessNullSelect.Append("0 AS \"PostAccess\",");
        vaccessNullSelect.Append("0 AS \"ReplyAccess\",");
        vaccessNullSelect.Append("0 AS \"PriorityAccess\",");
        vaccessNullSelect.Append("0 AS \"PollAccess\",");
        vaccessNullSelect.Append("0 AS \"VoteAccess\",");
        vaccessNullSelect.Append("0 AS \"ModeratorAccess\",");
        vaccessNullSelect.Append("0 AS \"EditAccess\",");
        vaccessNullSelect.Append("0 AS \"DeleteAccess\",");
        vaccessNullSelect.Append("0 AS \"AdminGroup\" ");

        vaccessNullSelect.Append(" from");

        vaccessNullSelect.AppendFormat(
            " {0} AS a",
            dialect.QuoteTable<User>());

        db.CreateView<vaccess_null>(vaccessNullSelect.ToString());

        var vaccessUserSelect = new StringBuilder();

        vaccessUserSelect.Append(" select ");

        vaccessUserSelect.Append("b.\"UserID\",");
        vaccessUserSelect.Append("b.\"ForumID\",");
        vaccessUserSelect.Append("c.\"AccessMaskID\",");
        vaccessUserSelect.Append("0 AS \"GroupID\",");
        vaccessUserSelect.Append("c.\"Flags\" & 1 AS \"ReadAccess\",");
        vaccessUserSelect.Append("c.\"Flags\" & 2 AS \"PostAccess\",");
        vaccessUserSelect.Append("c.\"Flags\" & 4 AS \"ReplyAccess\",");
        vaccessUserSelect.Append("c.\"Flags\" & 8 AS \"PriorityAccess\",");
        vaccessUserSelect.Append("c.\"Flags\" & 16 AS \"PollAccess\",");
        vaccessUserSelect.Append("c.\"Flags\" & 32 AS \"VoteAccess\",");
        vaccessUserSelect.Append("c.\"Flags\" & 64 AS \"ModeratorAccess\",");
        vaccessUserSelect.Append("c.\"Flags\" & 128 AS \"EditAccess\",");
        vaccessUserSelect.Append("c.\"Flags\" & 256 AS \"DeleteAccess\"");

        vaccessUserSelect.Append(" from");
        vaccessUserSelect.AppendFormat(
            " {0} AS b",
            dialect.QuoteTable<UserForum>());
        vaccessUserSelect.AppendFormat(
            " INNER JOIN {0} AS c on c.{1}=b.{1}",
            dialect.QuoteTable<AccessMask>(),
            dialect.QuoteName("AccessMaskID"));

        db.CreateView<vaccess_user>(vaccessUserSelect.ToString());

        var vaccessFullSelect = new StringBuilder();

        vaccessFullSelect.Append(" select ");

        vaccessFullSelect.Append("b.\"UserID\",");
        vaccessFullSelect.Append("b.\"ForumID\",");
        vaccessFullSelect.Append("c.\"Flags\" & 1 AS \"ReadAccess\",");
        vaccessFullSelect.Append("c.\"Flags\" & 2 AS \"PostAccess\",");
        vaccessFullSelect.Append("c.\"Flags\" & 4 AS \"ReplyAccess\",");
        vaccessFullSelect.Append("c.\"Flags\" & 8 AS \"PriorityAccess\",");
        vaccessFullSelect.Append("c.\"Flags\" & 16 AS \"PollAccess\",");
        vaccessFullSelect.Append("c.\"Flags\" & 32 AS \"VoteAccess\",");
        vaccessFullSelect.Append("c.\"Flags\" & 64 AS \"ModeratorAccess\",");
        vaccessFullSelect.Append("c.\"Flags\" & 128 AS \"EditAccess\",");
        vaccessFullSelect.Append("c.\"Flags\" & 256 AS \"DeleteAccess\",");
        vaccessFullSelect.Append("0 AS \"AdminGroup\" ");

        vaccessFullSelect.AppendFormat(
            "FROM {0} AS b ",
            dialect.QuoteTable<UserForum>());

        vaccessFullSelect.AppendFormat(
            "INNER JOIN {0} AS c ",
            dialect.QuoteTable<AccessMask>());

        vaccessFullSelect.AppendFormat("ON c.{0} = b.{0} ",
            dialect.QuoteName("AccessMaskID"));

        vaccessFullSelect.Append("UNION ALL ");
        vaccessFullSelect.Append(" SELECT ");

        vaccessFullSelect.Append("b.\"UserID\",");
        vaccessFullSelect.Append("c.\"ForumID\",");
        vaccessFullSelect.Append("d.\"Flags\" & 1 AS \"ReadAccess\",");
        vaccessFullSelect.Append("d.\"Flags\" & 2 AS \"PostAccess\",");
        vaccessFullSelect.Append("d.\"Flags\" & 4 AS \"ReplyAccess\",");
        vaccessFullSelect.Append("d.\"Flags\" & 8 AS \"PriorityAccess\",");
        vaccessFullSelect.Append("d.\"Flags\" & 16 AS \"PollAccess\",");
        vaccessFullSelect.Append("d.\"Flags\" & 32 AS \"VoteAccess\",");
        vaccessFullSelect.Append("d.\"Flags\" & 64 AS \"ModeratorAccess\",");
        vaccessFullSelect.Append("d.\"Flags\" & 128 AS \"EditAccess\",");
        vaccessFullSelect.Append("d.\"Flags\" & 256 AS \"DeleteAccess\",");
        vaccessFullSelect.Append("e.\"Flags\" & 1 AS \"AdminGroup\"");

        vaccessFullSelect.AppendFormat(
            " FROM {0} AS b",
            dialect.QuoteTable<UserGroup>());

        vaccessFullSelect.AppendFormat(
            " INNER JOIN {0} AS c ON c.{1} = b.{1} ",
            dialect.QuoteTable<ForumAccess>(),
            dialect.QuoteName("GroupID"));

        vaccessFullSelect.AppendFormat(
            " INNER JOIN {0} AS d ON d.{1} = c.{1} ",
            dialect.QuoteTable<AccessMask>(),
            dialect.QuoteName("AccessMaskID"));

        vaccessFullSelect.AppendFormat(
            " INNER JOIN {0} e ON e.{1} = b.{1} ",
            dialect.QuoteTable<Group>(),
            dialect.QuoteName("GroupID"));

        vaccessFullSelect.Append(" UNION ALL ");
        vaccessFullSelect.Append(" SELECT ");

        vaccessFullSelect.Append("\"UserID\",");
        vaccessFullSelect.Append("0 AS \"ForumID\",");
        vaccessFullSelect.Append("0 AS \"ReadAccess\",");
        vaccessFullSelect.Append("0 AS \"PostAccess\",");
        vaccessFullSelect.Append("0 AS \"ReplyAccess\",");
        vaccessFullSelect.Append("0 AS \"PriorityAccess\",");
        vaccessFullSelect.Append("0 AS \"PollAccess\",");
        vaccessFullSelect.Append("0 AS \"VoteAccess\",");
        vaccessFullSelect.Append("0 AS \"ModeratorAccess\",");
        vaccessFullSelect.Append("0 AS \"EditAccess\",");
        vaccessFullSelect.Append("0 AS \"DeleteAccess\",");
        vaccessFullSelect.Append("0 AS \"AdminGroup\" ");

        vaccessFullSelect.AppendFormat(
            "FROM {0} AS a",
            dialect.QuoteTable<User>());

        db.CreateView<vaccessfull>(vaccessFullSelect.ToString());

        var vaccessSelect = new StringBuilder();

        vaccessSelect.Append(" select ");

        vaccessSelect.Append("a.\"UserID\",");
        vaccessSelect.Append("x_1.\"ForumID\",");
        vaccessSelect.Append("MAX(b.\"Flags\" & 1) AS \"IsAdmin\",");
        vaccessSelect.Append("MAX(b.\"Flags\" & 2) AS \"IsGuest\",");
        vaccessSelect.Append("MAX(b.\"Flags\" & 8) AS \"IsForumModerator\",");
        vaccessSelect.Append("(SELECT COUNT(1) AS Expr1 ");

        vaccessSelect.AppendFormat(
            "FROM {0} AS v",
            dialect.QuoteTable<UserGroup>());
        vaccessSelect.AppendFormat(
            " INNER JOIN {0} AS w ON v.{1} = w.{1}",
            dialect.QuoteTable<Group>(),
            dialect.QuoteName("GroupID"));

        vaccessSelect.AppendFormat(
            " CROSS JOIN  {0} AS x",
            dialect.QuoteTable<ForumAccess>());

        vaccessSelect.AppendFormat(
            " CROSS JOIN  {0} AS y",
            dialect.QuoteTable<AccessMask>());

        vaccessSelect.Append(" WHERE(v.\"UserID\" = a.\"UserID\")");
        vaccessSelect.Append(" AND(x.\"GroupID\" = w.\"GroupID\")");
        vaccessSelect.Append(" AND(y.\"AccessMaskID\" = x.\"AccessMaskID\")");

        vaccessSelect.Append(" AND(y.\"Flags\" & 64 <> 0)) AS \"IsModerator\",");
        vaccessSelect.Append("MAX(x_1.\"ReadAccess\") AS \"ReadAccess\",");
        vaccessSelect.Append("MAX(x_1.\"PostAccess\") AS \"PostAccess\",");
        vaccessSelect.Append("MAX(x_1.\"ReplyAccess\") AS \"ReplyAccess\",");
        vaccessSelect.Append("MAX(x_1.\"PriorityAccess\") AS \"PriorityAccess\",");
        vaccessSelect.Append("MAX(x_1.\"PollAccess\") AS \"PollAccess\",");
        vaccessSelect.Append("MAX(x_1.\"VoteAccess\") AS \"VoteAccess\",");
        vaccessSelect.Append("MAX(x_1.\"ModeratorAccess\") AS \"ModeratorAccess\",");
        vaccessSelect.Append("MAX(x_1.\"EditAccess\") AS \"EditAccess\",");
        vaccessSelect.Append("MAX(x_1.\"DeleteAccess\") AS \"DeleteAccess\"");

        vaccessSelect.AppendFormat(
            " FROM {0} x_1 ",
            dialect.QuoteTable<vaccessfull>());

        vaccessSelect.AppendFormat(
            " INNER JOIN  {0} AS a ON a.{1} = x_1.{1} ",
            dialect.QuoteTable<UserGroup>(),
            dialect.QuoteName("UserID"));

        vaccessSelect.AppendFormat(
            " INNER JOIN {0} AS b ON b.{1} = a.{1} ",
            dialect.QuoteTable<Group>(),
            dialect.QuoteName("GroupID"));

        vaccessSelect.Append(" GROUP BY a.\"UserID\", x_1.\"ForumID\"");

        db.CreateView<VAccess>(vaccessSelect.ToString());

        return true;
    }

    /// <summary>
    /// Create Indexes on Table Views
    /// </summary>
    /// <param name="dbAccess">
    /// The database access.
    /// </param>
    /// <param name="db">
    /// The open connection.
    /// </param>
    public bool CreateIndexViews(IDbAccess dbAccess, IDbConnection db)
    {
        // Not Supported
        return true;
    }

    /// <summary>
    /// Gets the statement that reads the version of the database server.
    /// </summary>
    /// <returns>The SQL.</returns>
    public string GetVersionSql()
    {
        return "SELECT version()";
    }

    /// <summary>
    /// Gets the statement that reads the size of the database.
    /// </summary>
    /// <returns>The SQL, it returns the size in MB.</returns>
    public string GetDatabaseSizeSql()
    {
        return "SELECT CAST(pg_database_size(current_database()) / 1048576 AS integer)";
    }

    /// <summary>
    /// Gets the statement that reads the fragmentation of the tables or indexes.
    /// </summary>
    /// <returns>The SQL, or <c>null</c> if it is not supported.</returns>
    public string GetFragmentationInfoSql()
    {
        return """
               SELECT schemaname AS schema_name, relname AS table_name,
                   round(pg_total_relation_size(relid) / 1048576.0, 2) AS size_mb,
                   n_live_tup AS live_rows, n_dead_tup AS dead_rows,
                   round(100.0 * n_dead_tup / greatest(n_live_tup + n_dead_tup, 1), 2) AS dead_percent,
                   greatest(last_vacuum, last_autovacuum) AS last_vacuum
               FROM pg_stat_user_tables
               ORDER BY dead_percent DESC, relname
               """;
    }

    /// <summary>
    /// Gets the statement that frees the unused space of the database.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <returns>The SQL, or <c>null</c> if it is not supported.</returns>
    public string GetShrinkDatabaseSql(string databaseName)
    {
        return "VACUUM";
    }

    /// <summary>
    /// Gets the statement that builds the indexes again.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <param name="objectQualifier">The start of the table names of the forum.</param>
    /// <returns>The SQL, or <c>null</c> if it is not supported.</returns>
    public string GetReIndexDatabaseSql(string databaseName, string objectQualifier)
    {
        return $"REINDEX DATABASE \"{databaseName.Replace("\"", "\"\"")}\"";
    }

    /// <summary>
    /// Gets the statement that changes the recovery mode of the database.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <param name="recoveryMode">The recovery mode.</param>
    /// <returns>The SQL, or <c>null</c> if it is not supported.</returns>
    public string GetChangeRecoveryModeSql(string databaseName, string recoveryMode)
    {
        // PostgreSQL has no recovery mode
        return null;
    }
}
