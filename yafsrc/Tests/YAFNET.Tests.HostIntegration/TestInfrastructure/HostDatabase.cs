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

namespace YAF.Tests.HostIntegration.TestInfrastructure;

using System.Collections.Concurrent;
using System.Data.Common;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;

#if HOST_DATABASE_SERVERS
using Microsoft.Data.SqlClient;

using MySqlConnector;

using Npgsql;
#endif

/// <summary>
/// The database servers the host tests can run on.
/// </summary>
public enum HostDatabaseKind
{
    /// <summary>
    /// A SQLite file in the content root of the host (the default).
    /// </summary>
    Sqlite,

    /// <summary>
    /// SQL Server.
    /// </summary>
    SqlServer,

    /// <summary>
    /// MySQL or MariaDB.
    /// </summary>
    MySql,

    /// <summary>
    /// PostgreSQL.
    /// </summary>
    PostgreSQL
}

/// <summary>
/// The database of a host application: a SQLite file, or with <c>-p:HostDatabaseServers=true</c> and the environment
/// variables <c>YAF_TEST_DATABASE</c> (SqlServer, MySql or PostgreSQL) and <c>YAF_TEST_DATABASE_CONNECTION</c> (the
/// connection string of an admin of the server, without a database) a database of its own on that server, which is
/// deleted at the end. The tests write their SQL for SQLite, <see cref="Sql"/> translates it for the server.
/// </summary>
public sealed partial class HostDatabase
{
    /// <summary>
    /// The databases that were created on the server.
    /// </summary>
    private readonly static ConcurrentBag<string> Created = [];

    /// <summary>
    /// The login of the forum on SQL Server: an owner of the database whose default schema is not the schema of the
    /// forum (dbo), as on some hosting servers.
    /// </summary>
    private readonly static string ForumLogin = $"yaf_host_{Guid.NewGuid():N}";

    /// <summary>
    /// The password of the login, only for this test run.
    /// </summary>
    private readonly static string ForumPassword = $"Aa1!{Guid.NewGuid():N}";

    /// <summary>
    /// The columns of the tables of the forum: the name of the table, the name of the column and whether it is a bool.
    /// </summary>
    private ILookup<string, (string Table, string Column, bool IsBool)> columns;

    /// <summary>
    /// Initializes a new instance of the <see cref="HostDatabase"/> class.
    /// </summary>
    /// <param name="contentRoot">The content root of the host.</param>
    public HostDatabase(string contentRoot)
    {
        this.File = Path.Combine(contentRoot, "yafnet.db");
        this.Name = $"yaf_host_{Guid.NewGuid():N}";
    }

    /// <summary>
    /// Gets the kind of the database of this test run.
    /// </summary>
    public static HostDatabaseKind Kind { get; } =
        Environment.GetEnvironmentVariable("YAF_TEST_DATABASE") is { Length: > 0 } name
            ? Enum.Parse<HostDatabaseKind>(name, true)
            : HostDatabaseKind.Sqlite;

    /// <summary>
    /// Gets the SQLite file (only used on SQLite).
    /// </summary>
    public string File { get; }

    /// <summary>
    /// Gets the name of the database on the server.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the provider name of the forum configuration.
    /// </summary>
    public static string ProviderName =>
        Kind switch
        {
            HostDatabaseKind.SqlServer => "Microsoft.Data.SqlClient",
            HostDatabaseKind.MySql => "MySql.Data.MySqlClient",
            HostDatabaseKind.PostgreSQL => "Npgsql Data Provider",
            _ => SqliteHostProvider.ProviderName
        };

    /// <summary>
    /// Gets the name of the release package for the database.
    /// </summary>
    public static string PackageName => Kind == HostDatabaseKind.Sqlite ? SqliteHostProvider.PackageName : Kind.ToString();

    /// <summary>
    /// Gets the ADO.NET provider factory.
    /// </summary>
    public static DbProviderFactory Factory =>
        Kind switch
        {
#if HOST_DATABASE_SERVERS
            HostDatabaseKind.SqlServer => SqlClientFactory.Instance,
            HostDatabaseKind.MySql => MySqlConnectorFactory.Instance,
            HostDatabaseKind.PostgreSQL => NpgsqlFactory.Instance,
#endif
            HostDatabaseKind.Sqlite => SQLiteFactory.Instance,
            _ => throw new NotSupportedException("Build the tests with -p:HostDatabaseServers=true to run them on a database server.")
        };

    /// <summary>
    /// Gets the connection string of the forum.
    /// </summary>
    public string ForumConnectionString =>
        Kind switch
        {
            HostDatabaseKind.Sqlite => SqliteHostProvider.ForumConnectionString(this.File),
#if HOST_DATABASE_SERVERS
            HostDatabaseKind.SqlServer => new SqlConnectionStringBuilder(ServerConnectionString(this.Name))
                                              {
                                                  UserID = ForumLogin, Password = ForumPassword
                                              }.ConnectionString,
#endif
            _ => ServerConnectionString(this.Name)
        };

    /// <summary>
    /// Skips a test that only runs on SQLite, e.g. because its SQL changes what the other databases protect.
    /// </summary>
    /// <param name="reason">The reason.</param>
    public static void RequiresSqlite(string reason)
    {
        if (Kind != HostDatabaseKind.Sqlite)
        {
            Assert.Ignore($"Only on SQLite: {reason}");
        }
    }

    /// <summary>
    /// Skips a test of the database backup on SQL Server: the server writes the backup on its own disk, it is
    /// refused when the server does not see the folder of the forum (e.g. a server in a container).
    /// </summary>
    public static void RequiresBackup()
    {
        if (Kind == HostDatabaseKind.SqlServer)
        {
            Assert.Ignore("The server doesn't see the backup folder of the forum.");
        }
    }

    /// <summary>
    /// Creates the empty database on the server.
    /// </summary>
    public void Create()
    {
        if (Kind != HostDatabaseKind.Sqlite)
        {
            Created.Add(this.Name);
        }

        switch (Kind)
        {
            case HostDatabaseKind.SqlServer:
                ExecuteOnServer($"CREATE DATABASE [{this.Name}]");
                ExecuteOnServer(
                    $"""
                     IF SUSER_ID('{ForumLogin}') IS NULL
                         CREATE LOGIN [{ForumLogin}] WITH PASSWORD = '{ForumPassword}';
                     """);
                ExecuteOnServer(
                    $"""
                     EXEC('CREATE SCHEMA [other]');
                     CREATE USER [{ForumLogin}] WITH DEFAULT_SCHEMA = [other];
                     ALTER ROLE db_owner ADD MEMBER [{ForumLogin}];
                     """,
                    this.Name);
                break;
            case HostDatabaseKind.MySql:
                ExecuteOnServer($"CREATE DATABASE `{this.Name}` CHARACTER SET utf8mb4");
                break;
            case HostDatabaseKind.PostgreSQL:
                ExecuteOnServer($"CREATE DATABASE \"{this.Name}\"");
                break;
        }
    }

    /// <summary>
    /// Deletes the databases of this test run on the server, at the end of the run: a background task of a stopped
    /// host application can still use its database.
    /// </summary>
    public static void DropAll()
    {
        if (Created.IsEmpty)
        {
            return;
        }

#if HOST_DATABASE_SERVERS
        SqlConnection.ClearAllPools();
        MySqlConnection.ClearAllPools();
        NpgsqlConnection.ClearAllPools();
#endif

        while (Created.TryTake(out var name))
        {
            ExecuteOnServer(
                Kind switch
                {
                    HostDatabaseKind.SqlServer =>
                        $"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]",
                    HostDatabaseKind.MySql => $"DROP DATABASE `{name}`",
                    _ => $"DROP DATABASE \"{name}\" WITH (FORCE)"
                });
        }

        if (Kind == HostDatabaseKind.SqlServer)
        {
            ExecuteOnServer($"DROP LOGIN [{ForumLogin}]");
        }
    }

    /// <summary>
    /// Opens a connection of the tests.
    /// </summary>
    /// <returns>The open connection.</returns>
    public DbConnection Open()
    {
        var connection = Factory.CreateConnection()!;

        connection.ConnectionString = Kind == HostDatabaseKind.Sqlite
                                          ? SqliteHostProvider.TestConnectionString(this.File)
                                          : ServerConnectionString(this.Name);
        connection.Open();

        if (Kind == HostDatabaseKind.MySql)
        {
            using var command = connection.CreateCommand();

            // || concatenates texts, like in SQLite
            command.CommandText = "SET SESSION sql_mode = CONCAT(@@sql_mode, ',PIPES_AS_CONCAT')";
            command.ExecuteNonQuery();
        }

        return connection;
    }

    /// <summary>
    /// Translates the SQL of a test, written for SQLite, for the database: the names of the tables and columns are
    /// quoted as the database has them, and the parts that are different on the database are replaced.
    /// </summary>
    /// <param name="connection">The connection of the tests.</param>
    /// <param name="sql">The SQL for SQLite.</param>
    /// <returns>The SQL for the database.</returns>
    public string Sql(DbConnection connection, string sql)
    {
        if (Kind == HostDatabaseKind.Sqlite)
        {
            return sql;
        }

        this.columns ??= ReadColumns(connection);

        sql = TableInfoRegex().Replace(
            sql,
            m => $"select {m.Groups[1].Value}(column_name) from information_schema.columns where table_schema = {Schema} and table_name = '{m.Groups[2].Value}' and column_name");

        return string.Join(";", SplitTopLevel(sql, ';').Select(this.Statement));
    }

    /// <summary>
    /// The schema of the tables in the information schema (MySQL: the other databases of the server are in it too).
    /// </summary>
    private static string Schema => Kind switch
    {
        HostDatabaseKind.SqlServer => "'dbo'",
        HostDatabaseKind.MySql => "DATABASE()",
        _ => "'public'"
    };

    private static ILookup<string, (string Table, string Column, bool IsBool)> ReadColumns(DbConnection connection)
    {
        using var command = connection.CreateCommand();

        command.CommandText =
            $"select TABLE_NAME, COLUMN_NAME, DATA_TYPE from INFORMATION_SCHEMA.COLUMNS where TABLE_SCHEMA = {Schema}";

        using var reader = command.ExecuteReader();

        var rows = new List<(string Table, string Column, bool IsBool)>();

        while (reader.Read())
        {
            rows.Add((reader.GetString(0), reader.GetString(1), reader.GetString(2) == "boolean"));
        }

        return rows.ToLookup(r => r.Table, StringComparer.OrdinalIgnoreCase);
    }

    private static string Quote(string name) =>
        Kind switch
        {
            HostDatabaseKind.SqlServer => $"[{name}]",
            HostDatabaseKind.MySql => $"`{name}`",
            _ => $"\"{name}\""
        };

    /// <summary>
    /// Splits a text at a character that is not in a string or in brackets.
    /// </summary>
    private static List<string> SplitTopLevel(string text, char separator)
    {
        var parts = new List<string>();
        var start = 0;
        var depth = 0;
        var inText = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            if (c == '\'')
            {
                inText = !inText;
            }

            if (inText)
            {
                continue;
            }

            depth += c == '(' ? 1 : c == ')' ? -1 : 0;

            if (c == separator && depth == 0)
            {
                parts.Add(text[start..i]);
                start = i + 1;
            }
        }

        parts.Add(text[start..]);

        return parts;
    }

    private string Statement(string sql)
    {
        var known = TableRegex().Matches(sql).SelectMany(m => this.columns[m.Value]).ToList();
        var tables = known.Select(c => c.Table).Distinct().ToDictionary(t => t, StringComparer.OrdinalIgnoreCase);
        var names = known.GroupBy(c => c.Column, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        if (Kind == HostDatabaseKind.PostgreSQL)
        {
            sql = InsertBools(sql, names);
        }

        sql = GroupConcatRegex().Replace(sql, m => GroupConcat(m.Groups[1].Value));

        var result = new StringBuilder();

        foreach (Match token in TokenRegex().Matches(sql))
        {
            var text = token.Value;

            if (text[0] == '\'')
            {
                result.Append(Literal(text));
            }
            else if (text.StartsWith("X'", StringComparison.Ordinal))
            {
                // the bytes of a file
                result.Append(
                    Kind switch
                    {
                        HostDatabaseKind.SqlServer => $"0x{text[2..^1]}",
                        HostDatabaseKind.PostgreSQL => $"'\\x{text[2..^1]}'",
                        _ => text
                    });
            }
            else if (tables.TryGetValue(text, out var table))
            {
                result.Append(Quote(table));
            }
            else if (names.TryGetValue(text, out var column) && !sql[(token.Index + token.Length)..].StartsWith('('))
            {
                result.Append(Quote(column.Column));
            }
            else
            {
                result.Append(text == "||" && Kind == HostDatabaseKind.SqlServer ? "+" : text);
            }
        }

        sql = result.ToString();

        if (Kind == HostDatabaseKind.PostgreSQL)
        {
            // the conditions and changes of the bool columns
            foreach (var column in names.Values.Where(c => c.IsBool))
            {
                sql = Regex.Replace(
                    sql,
                    $"(\"{column.Column}\"\\s*(?:=|<>|!=)\\s*)([01])\\b",
                    m => m.Groups[1].Value + (m.Groups[2].Value == "1" ? "true" : "false"));
            }
        }

        sql = LastIdRegex().Replace(
            sql,
            Kind switch
            {
                HostDatabaseKind.SqlServer => "scope_identity()",
                HostDatabaseKind.MySql => "last_insert_id()",
                _ => "lastval()"
            });

        if (Kind == HostDatabaseKind.SqlServer)
        {
            sql = LengthRegex().Replace(sql, "len(");
        }

        if (Kind == HostDatabaseKind.MySql)
        {
            sql = sql.Replace(" as int)", " as signed)", StringComparison.OrdinalIgnoreCase);
        }

        return Kind == HostDatabaseKind.SqlServer
                   ? LimitRegex().Replace(
                       sql,
                       m => $"{(sql[..m.Index].Contains("order by", StringComparison.OrdinalIgnoreCase) ? string.Empty : "order by (select null) ")}"
                            + $"offset {(m.Groups[2].Success ? m.Groups[2].Value : "0")} rows fetch next {m.Groups[1].Value} rows only")
                   : sql;
    }

    /// <summary>
    /// The texts of the rows in one text: group_concat(text, separator).
    /// </summary>
    private static string GroupConcat(string arguments)
    {
        var parts = SplitTopLevel(arguments, ',');
        var text = parts[0].Trim();
        var separator = parts.Count > 1 ? parts[1].Trim() : "','";

        // the numbers in the text are converted by concat
        var texts = SplitTopLevel(text, '|').Where(t => t.Length > 0).ToList();

        if (texts.Count > 1)
        {
            text = $"concat({string.Join(",", texts)})";
        }

        return Kind switch
        {
            HostDatabaseKind.MySql => $"group_concat({text} separator {separator})",
            HostDatabaseKind.SqlServer => $"string_agg(cast({text} as nvarchar(max)), {separator})",
            _ => $"string_agg(cast({text} as text), {separator})"
        };
    }

    /// <summary>
    /// The 0 and 1 for the bool columns of an insert (PostgreSQL does not convert numbers).
    /// </summary>
    private static string InsertBools(string sql, Dictionary<string, (string Table, string Column, bool IsBool)> names)
    {
        var insert = InsertRegex().Match(sql);

        if (!insert.Success)
        {
            return sql;
        }

        var isBool = insert.Groups[2].Value.Split(',')
            .Select(c => names.TryGetValue(c.Trim(), out var column) && column.IsBool)
            .ToList();

        if (!isBool.Contains(true))
        {
            return sql;
        }

        var head = sql[..(insert.Index + insert.Length)];
        var rest = sql[(insert.Index + insert.Length)..].TrimStart();

        if (rest.StartsWith("values", StringComparison.OrdinalIgnoreCase))
        {
            var rows = SplitTopLevel(rest["values".Length..], ',').Select(r => $"({Values(r.Trim()[1..^1])})");

            return $"{head} values {string.Join(", ", rows)}";
        }

        // insert ... select values from table where ...
        var source = SelectSourceRegex().Match(rest);
        var end = source.Success ? source.Index : rest.Length;

        return $"{head} select {Values(rest["select".Length..end])}{rest[end..]}";

        string Values(string values) =>
            string.Join(
                ", ",
                SplitTopLevel(values, ',').Select(
                    (value, i) => i < isBool.Count && isBool[i]
                                      ? value.Trim() switch { "1" => "true", "0" => "false", _ => value }
                                      : value));
    }

    /// <summary>
    /// A date as the forum saves it in SQLite: the other databases have a date type, without the Z of UTC.
    /// </summary>
    private static string Literal(string text)
    {
        var date = DateRegex().Match(text);

        if (!date.Success)
        {
            return Kind == HostDatabaseKind.MySql ? text.Replace(@"\", @"\\") : text;
        }

        var fraction = Kind == HostDatabaseKind.MySql ? string.Empty : date.Groups[2].Value;

        return $"'{date.Groups[1].Value}{(fraction.Length > 4 ? fraction[..4] : fraction)}'";
    }

    private static string ServerConnectionString(string database)
    {
        var server = Environment.GetEnvironmentVariable("YAF_TEST_DATABASE_CONNECTION")
                     ?? throw new InvalidOperationException("YAF_TEST_DATABASE_CONNECTION has no connection string.");

        return database is null ? server : $"{server.TrimEnd(';')};Database={database}";
    }

    private static void ExecuteOnServer(string sql, string database = null)
    {
        using var connection = Factory.CreateConnection()!;

        connection.ConnectionString = ServerConnectionString(database);
        connection.Open();

        using var command = connection.CreateCommand();

        command.CommandText = sql;
        command.CommandTimeout = 120;
        command.ExecuteNonQuery();
    }

    [GeneratedRegex(@"X'[0-9A-Fa-f]*'|'(?:[^']|'')*'|[A-Za-z_]\w*|\|\||[\s\S]")]
    private static partial Regex TokenRegex();

    [GeneratedRegex(@"\byaf_\w+", RegexOptions.IgnoreCase)]
    private static partial Regex TableRegex();

    [GeneratedRegex(@"^\s*insert\s+into\s+(\w+)\s*\(([^)]*)\)", RegexOptions.IgnoreCase)]
    private static partial Regex InsertRegex();

    [GeneratedRegex(@"last_insert_rowid\(\)", RegexOptions.IgnoreCase)]
    private static partial Regex LastIdRegex();

    [GeneratedRegex(@"group_concat\(([^()]*)\)", RegexOptions.IgnoreCase)]
    private static partial Regex GroupConcatRegex();

    [GeneratedRegex(@"\blength\(", RegexOptions.IgnoreCase)]
    private static partial Regex LengthRegex();

    [GeneratedRegex(@"\s(?:from|where)\s", RegexOptions.IgnoreCase)]
    private static partial Regex SelectSourceRegex();

    [GeneratedRegex(@"\blimit\s+(\d+)(?:\s+offset\s+(\d+))?", RegexOptions.IgnoreCase)]
    private static partial Regex LimitRegex();

    [GeneratedRegex(@"^'(\d{4}-\d\d-\d\d[ T]\d\d:\d\d:\d\d)(\.\d+)?Z'$")]
    private static partial Regex DateRegex();

    [GeneratedRegex(@"select (\w+)\(name\) from pragma_table_info\('(\w+)'\) where name", RegexOptions.IgnoreCase)]
    private static partial Regex TableInfoRegex();
}
