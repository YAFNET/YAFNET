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

using Microsoft.Extensions.Configuration;

using YAF.Core.Context;
using YAF.Types.Interfaces;

namespace YAF.Data.Sqlite;

/// <summary>
/// MySQL DB Information
/// </summary>
public class SqliteDbInformation : IDbInformation, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteDbInformation"/> class.
    /// </summary>
    public SqliteDbInformation()
    {
        this.ConnectionString = () => WithConcurrencySettings(this.Get<IConfiguration>().GetConnectionString("DefaultConnection"));
        this.ProviderName = SqliteDbAccess.ProviderTypeName;
    }

    /// <summary>
    ///   Gets the ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    /// Gets or sets the DB Connection String
    /// </summary>
    public Func<string> ConnectionString { get; set; }

    /// <summary>
    /// Gets or sets the DB Provider Name
    /// </summary>
    public string ProviderName { get; protected set; }

    /// <summary>
    /// Adds the busy timeout and the connection pooling to the connection string, if it does not set them itself:
    /// a connection waits up to 5 seconds for a lock instead of failing at once with "database is locked",
    /// and pooled connections keep the WAL index of the database open.
    /// The WAL journal mode is set once, see <see cref="EnableWalJournalMode"/>.
    /// </summary>
    /// <param name="connectionString">The configured connection string.</param>
    /// <returns>The connection string with the setting.</returns>
    public static string WithConcurrencySettings(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return connectionString;
        }

#if MICROSOFT_DATA_SQLITE
        // Microsoft.Data.Sqlite waits for a locked database until the command timeout has passed, and pools the
        // connections by default. Version=3 of the System.Data.SQLite connection strings is no keyword of
        // Microsoft.Data.Sqlite, it is removed so the same connection string works with both providers.
        var settings = new DbConnectionStringBuilder { ConnectionString = connectionString };

        settings.Remove("version");

        var builder = new SqliteConnectionStringBuilder(settings.ConnectionString);

        // the SQLite library checks foreign keys by default: YAF deletes rows in an order which does not fit to that (e.g. a board with its forums and users)
        if (!builder.ContainsKey("foreign keys") || builder.ForeignKeys == null)
        {
            builder.ForeignKeys = false;
        }

        return builder.ConnectionString;
#else
        var builder = new SQLiteConnectionStringBuilder(connectionString);

        if (!builder.ContainsKey("busytimeout"))
        {
            builder.BusyTimeout = 5000;
        }

        // connections stay open: otherwise the last closed connection removes the WAL index and the next one
        // rebuilds it, while other connections fail with "database is locked" (busy recovery, not retried)
        if (!builder.ContainsKey("pooling"))
        {
            builder.Pooling = true;
        }

        // with the WAL journal a commit is not synced to the disk (only at a checkpoint): a write took about 2.5 ms
        // (3 to 4 writes on each page) instead of a few microseconds, the database can not get corrupted, a power
        // loss or a crash of the system (not of the application) can lose the last commits; with an own journal mode
        // of the admin (not WAL) NORMAL is not safe, the default of SQLite stays
        if (!builder.ContainsKey("synchronous") && !builder.ContainsKey("journal mode"))
        {
            builder.SyncMode = SynchronizationModes.Normal;
        }

        // the SQLite library checks foreign keys by default, see above
        if (!builder.ContainsKey("foreign keys"))
        {
            builder.ForeignKeys = false;
        }

        return builder.ConnectionString;
#endif
    }

    /// <summary>
    /// Switches the database to the WAL journal mode (readers do not block writers and the other way round),
    /// unless the connection string sets a journal mode itself. The mode is stored in the database file, it is
    /// set once with a single connection: switching it needs the database exclusively, as a connection string
    /// setting every new connection tried it and failed with "database is locked" when others were open.
    /// </summary>
    /// <param name="connection">An open connection, the only one of the application.</param>
    /// <param name="connectionString">The configured connection string.</param>
    /// <returns>Returns if the journal mode was set.</returns>
    public static bool EnableWalJournalMode(IDbConnection connection, string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString)
            || new DbConnectionStringBuilder { ConnectionString = connectionString }.ContainsKey("journal mode"))
        {
            return false;
        }

        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA journal_mode=WAL;";

        // an in-memory database stays in its own mode ("memory")
        return string.Equals(command.ExecuteScalar()?.ToString(), "wal", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Create Table Views
    /// </summary>
    /// <param name="dbAccess">
    /// The database access.
    /// </param>
    /// <param name="db">
    /// The database connection.
    /// </param>
    public bool CreateViews(IDbAccess dbAccess, IDbConnection db)
    {
        var vaccessGroupSelect = new StringBuilder();

        vaccessGroupSelect.Append(" select ");

        vaccessGroupSelect.Append("e.BoardID,");
        vaccessGroupSelect.Append("b.UserID,");
        vaccessGroupSelect.Append("c.ForumID,");
        vaccessGroupSelect.Append("d.AccessMaskID,");
        vaccessGroupSelect.Append("b.GroupID,");
        vaccessGroupSelect.Append("d.Flags & 1 AS ReadAccess,");
        vaccessGroupSelect.Append("d.Flags & 2 AS PostAccess,");
        vaccessGroupSelect.Append("d.Flags & 4 AS ReplyAccess,");
        vaccessGroupSelect.Append("d.Flags & 8 AS PriorityAccess,");
        vaccessGroupSelect.Append("d.Flags & 16 AS PollAccess,");
        vaccessGroupSelect.Append("d.Flags & 32 AS VoteAccess,");
        vaccessGroupSelect.Append("d.Flags & 64 AS ModeratorAccess,");
        vaccessGroupSelect.Append("d.Flags & 128 AS EditAccess,");
        vaccessGroupSelect.Append("d.Flags & 256 AS DeleteAccess,");
        vaccessGroupSelect.Append("e.Flags & 1 AS AdminGroup");

        vaccessGroupSelect.Append(" from");

        vaccessGroupSelect.Append($" {db.GetTableName<UserGroup>()} AS b");
        vaccessGroupSelect.Append(
            $" INNER JOIN {db.GetTableName<ForumAccess>()} AS c on c.GroupID=b.GroupID");
        vaccessGroupSelect.Append(
            $" INNER JOIN {db.GetTableName<AccessMask>()} AS d on d.AccessMaskID=c.AccessMaskID");
        vaccessGroupSelect.Append(
            $" INNER JOIN {db.GetTableName<Group>()} AS e on e.GroupID=b.GroupID");

        db.CreateView<VaccessGroup>(vaccessGroupSelect.ToString());

        var vaccessNullSelect = new StringBuilder();

        vaccessNullSelect.Append(" select ");

        vaccessNullSelect.Append("a.UserID,");
        vaccessNullSelect.Append("0 AS ForumID,");
        vaccessNullSelect.Append("0 AS GroupID,");
        vaccessNullSelect.Append("0 AS ReadAccess,");
        vaccessNullSelect.Append("0 AS PostAccess,");
        vaccessNullSelect.Append("0 AS ReplyAccess,");
        vaccessNullSelect.Append("0 AS PriorityAccess,");
        vaccessNullSelect.Append("0 AS PollAccess,");
        vaccessNullSelect.Append("0 AS VoteAccess,");
        vaccessNullSelect.Append("0 AS ModeratorAccess,");
        vaccessNullSelect.Append("0 AS EditAccess,");
        vaccessNullSelect.Append("0 AS DeleteAccess,");
        vaccessNullSelect.Append("0 AS AdminGroup ");

        vaccessNullSelect.Append(" from");

        vaccessNullSelect.Append($" {db.GetTableName<User>()} AS a");

        db.CreateView<VaccessNull>(vaccessNullSelect.ToString());

        var vaccessUserSelect = new StringBuilder();

        vaccessUserSelect.Append(" select ");

        vaccessUserSelect.Append("b.UserID,");
        vaccessUserSelect.Append("b.ForumID,");
        vaccessUserSelect.Append("c.AccessMaskID,");
        vaccessUserSelect.Append("0 AS GroupID,");
        vaccessUserSelect.Append("c.Flags & 1 AS ReadAccess,");
        vaccessUserSelect.Append("c.Flags & 2 AS PostAccess,");
        vaccessUserSelect.Append("c.Flags & 4 AS ReplyAccess,");
        vaccessUserSelect.Append("c.Flags & 8 AS PriorityAccess,");
        vaccessUserSelect.Append("c.Flags & 16 AS PollAccess,");
        vaccessUserSelect.Append("c.Flags & 32 AS VoteAccess,");
        vaccessUserSelect.Append("c.Flags & 64 AS ModeratorAccess,");
        vaccessUserSelect.Append("c.Flags & 128 AS EditAccess,");
        vaccessUserSelect.Append("c.Flags & 256 AS DeleteAccess");

        vaccessUserSelect.Append(" from");
        vaccessUserSelect.Append($" {db.GetTableName<UserForum>()} AS b");
        vaccessUserSelect.Append(
            $" INNER JOIN {db.GetTableName<AccessMask>()} AS c on c.AccessMaskID=b.AccessMaskID");

        db.CreateView<VaccessUser>(vaccessUserSelect.ToString());

        var vaccessFullSelect = new StringBuilder();

        vaccessFullSelect.Append(" select ");

        vaccessFullSelect.Append("b.UserID,");
        vaccessFullSelect.Append("b.ForumID,");
        vaccessFullSelect.Append("c.Flags & 1 AS ReadAccess,");
        vaccessFullSelect.Append(" c.Flags & 2 AS PostAccess,");
        vaccessFullSelect.Append("c.Flags & 4 AS ReplyAccess,");
        vaccessFullSelect.Append("c.Flags & 8 AS PriorityAccess,");
        vaccessFullSelect.Append("c.Flags & 16 AS PollAccess,");
        vaccessFullSelect.Append("c.Flags & 32 AS VoteAccess,");
        vaccessFullSelect.Append("c.Flags & 64 AS ModeratorAccess,");
        vaccessFullSelect.Append("c.Flags & 128 AS EditAccess,");
        vaccessFullSelect.Append("c.Flags & 256 AS DeleteAccess,");
        vaccessFullSelect.Append("0 AS AdminGroup ");

        vaccessFullSelect.Append($"FROM {db.GetTableName<UserForum>()} AS b ");

        vaccessFullSelect.Append($"INNER JOIN {db.GetTableName<AccessMask>()} AS c ");

        vaccessFullSelect.Append("ON c.AccessMaskID = b.AccessMaskID ");

        vaccessFullSelect.Append("UNION ALL ");
        vaccessFullSelect.Append(" SELECT ");

        vaccessFullSelect.Append("b.UserID,");
        vaccessFullSelect.Append("c.ForumID,");
        vaccessFullSelect.Append("d.Flags & 1 AS ReadAccess,");
        vaccessFullSelect.Append("d.Flags & 2 AS PostAccess,");
        vaccessFullSelect.Append("d.Flags & 4 AS ReplyAccess,");
        vaccessFullSelect.Append("d.Flags & 8 AS PriorityAccess,");
        vaccessFullSelect.Append("d.Flags & 16 AS PollAccess,");
        vaccessFullSelect.Append("d.Flags & 32 AS VoteAccess,");
        vaccessFullSelect.Append("d.Flags & 64 AS ModeratorAccess,");
        vaccessFullSelect.Append("d.Flags & 128 AS EditAccess,");
        vaccessFullSelect.Append("d.Flags & 256 AS DeleteAccess,");
        vaccessFullSelect.Append("e.Flags & 1 AS AdminGroup");

        vaccessFullSelect.Append($" FROM {db.GetTableName<UserGroup>()} AS b");

        vaccessFullSelect.Append(
            $" INNER JOIN {db.GetTableName<ForumAccess>()} AS c ON c.GroupID = b.GroupID ");

        vaccessFullSelect.Append(
            $" INNER JOIN {db.GetTableName<AccessMask>()} AS d ON d.AccessMaskID = c.AccessMaskID ");

        vaccessFullSelect.Append(
            $" INNER JOIN {db.GetTableName<Group>()} e ON e.GroupID = b.GroupID ");

        vaccessFullSelect.Append(" UNION ALL ");
        vaccessFullSelect.Append(" SELECT ");

        vaccessFullSelect.Append("UserID,");
        vaccessFullSelect.Append("0 AS ForumID,");
        vaccessFullSelect.Append("0 AS ReadAccess,");
        vaccessFullSelect.Append("0 AS PostAccess,");
        vaccessFullSelect.Append("0 AS ReplyAccess,");
        vaccessFullSelect.Append("0 AS PriorityAccess,");
        vaccessFullSelect.Append("0 AS PollAccess,");
        vaccessFullSelect.Append("0 AS VoteAccess,");
        vaccessFullSelect.Append("0 AS ModeratorAccess,");
        vaccessFullSelect.Append("0 AS EditAccess,");
        vaccessFullSelect.Append("0 AS DeleteAccess,");
        vaccessFullSelect.Append("0 AS AdminGroup ");

        vaccessFullSelect.Append($"FROM {db.GetTableName<User>()} AS a");

        db.CreateView<VAccessFull>(vaccessFullSelect.ToString());

        var vaccessSelect = new StringBuilder();

        vaccessSelect.Append(" select ");

        vaccessSelect.Append("a.UserID,");
        vaccessSelect.Append("x_1.ForumID,");
        vaccessSelect.Append("MAX(b.Flags & 1) AS IsAdmin,");
        vaccessSelect.Append("MAX(b.Flags & 2) AS IsGuest,");
        vaccessSelect.Append("MAX(b.Flags & 8) AS IsForumModerator,");
        vaccessSelect.Append("(SELECT COUNT(1) AS Expr1 ");

        vaccessSelect.Append($"FROM {db.GetTableName<UserGroup>()} AS v");
        vaccessSelect.Append($" INNER JOIN {db.GetTableName<Group>()} AS w ON v.GroupID = w.GroupID");

        vaccessSelect.Append($" CROSS JOIN {db.GetTableName<ForumAccess>()} AS x");

        vaccessSelect.Append($" CROSS JOIN {db.GetTableName<AccessMask>()} AS y");

        vaccessSelect.Append(" WHERE(v.UserID = a.UserID)");
        vaccessSelect.Append(" AND(x.GroupID = w.GroupID)");
        vaccessSelect.Append(" AND(y.AccessMaskID = x.AccessMaskID)");

        vaccessSelect.Append(" AND(y.Flags & 64 <> 0)) AS IsModerator,");
        vaccessSelect.Append("MAX(x_1.ReadAccess) AS ReadAccess,");
        vaccessSelect.Append("MAX(x_1.PostAccess) AS PostAccess,");
        vaccessSelect.Append("MAX(x_1.ReplyAccess) AS ReplyAccess,");
        vaccessSelect.Append("MAX(x_1.PriorityAccess) AS PriorityAccess,");
        vaccessSelect.Append("MAX(x_1.PollAccess) AS PollAccess,");
        vaccessSelect.Append("MAX(x_1.VoteAccess) AS VoteAccess,");
        vaccessSelect.Append("MAX(x_1.ModeratorAccess) AS ModeratorAccess,");
        vaccessSelect.Append("MAX(x_1.EditAccess) AS EditAccess,");
        vaccessSelect.Append("MAX(x_1.DeleteAccess) AS DeleteAccess");

        vaccessSelect.Append($" FROM {db.GetTableName<VAccessFull>()} x_1 ");

        vaccessSelect.Append(
            $" INNER JOIN {db.GetTableName<UserGroup>()} AS a ON a.UserID = x_1.UserID ");

        vaccessSelect.Append(
            $" INNER JOIN {db.GetTableName<Group>()} AS b ON b.GroupID = a.GroupID ");

        vaccessSelect.Append(" GROUP BY a.UserID, x_1.ForumID");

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
    /// The database connection.
    /// </param>
    public bool CreateIndexViews(IDbAccess dbAccess, IDbConnection db)
    {
        return true;
    }

    /// <summary>
    /// Gets the statement that reads the version of the database server.
    /// </summary>
    /// <returns>The SQL.</returns>
    public string GetVersionSql()
    {
        return "SELECT sqlite_version()";
    }

    /// <summary>
    /// Gets the statement that reads the size of the database.
    /// </summary>
    /// <returns>The SQL, it returns the size in MB.</returns>
    public string GetDatabaseSizeSql()
    {
        return "SELECT CAST(ROUND(page_count * page_size / 1048576.0) AS INTEGER) FROM pragma_page_count(), pragma_page_size()";
    }

    /// <summary>
    /// Gets the statement that reads the fragmentation of the tables or indexes.
    /// </summary>
    /// <returns>The SQL, or <c>null</c> if it is not supported.</returns>
    public string GetFragmentationInfoSql()
    {
        // SQLite has no such statement
        return null;
    }

    /// <summary>
    /// Gets the statement that frees the unused space of the database.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <returns>The SQL, or <c>null</c> if it is not supported.</returns>
    public string GetShrinkDatabaseSql(string databaseName)
    {
        // builds the file again without the unused pages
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
        return "REINDEX";
    }

    /// <summary>
    /// Gets the statement that changes the recovery mode of the database.
    /// </summary>
    /// <param name="databaseName">The name of the database.</param>
    /// <param name="recoveryMode">The recovery mode.</param>
    /// <returns>The SQL, or <c>null</c> if it is not supported.</returns>
    public string GetChangeRecoveryModeSql(string databaseName, string recoveryMode)
    {
        // SQLite has no recovery mode
        return null;
    }
}