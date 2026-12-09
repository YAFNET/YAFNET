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

using ServiceStack.Data;

namespace YAF.Types.Extensions.Data;

using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Linq.Expressions;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using YAF.Types.Interfaces.Data;
using YAF.Types.Objects;

/// <summary>
///     Extension methods of <see cref="IDbAccess"/>: connections, ORMLite helpers and the database maintenance functions.
/// </summary>
public static class IDbAccessExtensions
{
    /// <param name="dbAccess">The DB access.</param>
    extension(IDbAccess dbAccess)
    {
        /// <summary>
        /// Creates a connection (not opened) of the provider factory with the connection string of the forum.
        /// </summary>
        /// <returns>
        /// The new, closed <see cref="DbConnection" />.
        /// </returns>
        public DbConnection CreateConnection()
        {
            var connection = dbAccess.DbProviderFactory.CreateConnection();
            connection.ConnectionString = dbAccess.Information.ConnectionString();

            return connection;
        }

        /// <summary>
        /// Creates a connection with the connection string of the forum and opens it.
        /// </summary>
        /// <returns>
        /// The open <see cref="DbConnection"/>; the caller has to dispose it.
        /// </returns>
        public DbConnection CreateConnectionOpen()
        {
            var connection = dbAccess.CreateConnection();

            if (connection.State != ConnectionState.Open)
            {
                // open it up...
                connection.Open();
            }

            return connection;
        }

        /// <summary>
        /// Opens an ORMLite connection with the connection string of the forum and the current dialect provider.
        /// </summary>
        /// <returns>
        /// The open <see cref="IDbConnection"/>; the caller has to dispose it.
        /// </returns>
        public async Task<IDbConnection> CreateConnectionOpenAsync()
        {
            var factory = new OrmLiteConnectionFactory(
                dbAccess.Information.ConnectionString(),
                OrmLiteConfig.DialectProvider);

            var connection = await factory.OpenDbConnectionAsync();

            return connection;
        }

        /// <summary>
        /// Creates an ORMLite connection factory with the connection string of the forum and the current dialect provider
        /// (e.g. for the database migrations).
        /// </summary>
        /// <returns>The new connection factory.</returns>
        public IDbConnectionFactory ResolveDbFactory()
        {
            return  new OrmLiteConnectionFactory(
                dbAccess.Information.ConnectionString(),
                OrmLiteConfig.DialectProvider);
        }

        /// <summary>
        /// Updates all fields of the entity (the row is found by its primary key).
        /// </summary>
        /// <typeparam name="T">
        /// The entity type.
        /// </typeparam>
        /// <param name="update">
        /// The entity with the new values.
        /// </param>
        /// <returns>
        /// The number of updated rows.
        /// </returns>
        public int Update<T>(T update)
            where T : IEntity
        {
            return dbAccess.Execute(db => db.Connection.Update(update));
        }

        /// <summary>
        /// Updates the row that matches <paramref name="where"/> with the entity, or inserts the entity if no row matches.
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="entity">The entity.</param>
        /// <param name="where">The condition that finds the existing row.</param>
        public void Upsert<T>(T entity,
            Expression<Func<T, bool>> where)
            where T : IEntity
        {
            dbAccess.Execute(db => db.Connection.Upsert(entity, where));
        }

        /// <summary>
        /// Updates all fields of the entity (the row is found by its primary key).
        /// </summary>
        /// <typeparam name="T">
        /// The entity type.
        /// </typeparam>
        /// <param name="update">
        /// The entity with the new values.
        /// </param>
        /// <param name="token">
        /// The cancellation token
        /// </param>
        /// <returns>
        /// The number of updated rows.
        /// </returns>
        public Task<int> UpdateAsync<T>(T update, CancellationToken token = default)
            where T : IEntity
        {
            return dbAccess.ExecuteAsync(db => db.UpdateAsync(update, token: token));
        }

        /// <summary>
        /// Updates only the fields set in <paramref name="updateFields"/> of the rows that match the where condition (if any);
        /// numeric fields are incremented by the value, which is useful to increment counters without concurrency conflicts, E.g:
        /// 
        ///   db.UpdateAdd(() => new Person { Age = 5 }, where: p => p.LastName == "Hendrix");
        ///   UPDATE "Person" SET "Age" = "Age" + 5 WHERE ("LastName" = 'Hendrix')
        /// 
        ///   db.UpdateAdd(() => new Person { Age = 5 });
        ///   UPDATE "Person" SET "Age" = "Age" + 5
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="updateFields">The fields to update and the values to add (or set).</param>
        /// <param name="where">The condition of the rows to update; all rows if <see langword="null"/>.</param>
        /// <param name="commandFilter">An action that can change the command before it runs.</param>
        /// <returns>The number of updated rows.</returns>
        public int UpdateAdd<T>(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null,
            Action<IDbCommand> commandFilter = null)
            where T : class, IEntity, IHaveID, new()
        {
            return dbAccess.Execute(
                db => db.Connection.UpdateAdd(
                    updateFields,
                    OrmLiteConfig.DialectProvider.SqlExpression<T>().Where(where),
                    commandFilter));
        }

        /// <summary>
        /// Updates only the fields set in <paramref name="updateFields"/> of the rows that match the where condition (if any);
        /// numeric fields are incremented by the value, which is useful to increment counters without concurrency conflicts, E.g:
        /// 
        ///   db.UpdateAdd(() => new Person { Age = 5 }, where: p => p.LastName == "Hendrix");
        ///   UPDATE "Person" SET "Age" = "Age" + 5 WHERE ("LastName" = 'Hendrix')
        /// 
        ///   db.UpdateAdd(() => new Person { Age = 5 });
        ///   UPDATE "Person" SET "Age" = "Age" + 5
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="updateFields">The fields to update and the values to add (or set).</param>
        /// <param name="where">The condition of the rows to update; all rows if <see langword="null"/>.</param>
        /// <param name="commandFilter">An action that can change the command before it runs.</param>
        /// <returns>The number of updated rows.</returns>
        public Task<int> UpdateAddAsync<T>(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null,
            Action<IDbCommand> commandFilter = null)
            where T : class, IEntity, IHaveID, new()
        {
            return dbAccess.ExecuteAsync(
                db => db.UpdateAddAsync(
                    updateFields,
                    OrmLiteConfig.DialectProvider.SqlExpression<T>().Where(where),
                    commandFilter));
        }

        /// <summary>
        ///  Update only fields in the specified expression that matches the where condition (if any), E.g:
        /// 
        ///   db.UpdateOnly(() => new Person { FirstName = "JJ" }, where: p => p.LastName == "Hendrix");
        ///   UPDATE "Person" SET "FirstName" = 'JJ' WHERE ("LastName" = 'Hendrix')
        /// 
        ///   db.UpdateOnly(() => new Person { FirstName = "JJ" });
        ///   UPDATE "Person" SET "FirstName" = 'JJ'
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="updateFields">The fields to update and their new values.</param>
        /// <param name="where">The condition of the rows to update; all rows if <see langword="null"/>.</param>
        /// <returns>The number of updated rows.</returns>
        public int UpdateOnly<T>(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null)
            where T : class, IEntity, new()
        {
            return dbAccess.Execute(
                db => db.Connection.UpdateOnlyFields(
                    updateFields,
                    where));
        }

        /// <summary>
        ///  Update only fields in the specified expression that matches the where condition (if any), E.g:
        /// 
        ///   db.UpdateOnly(() => new Person { FirstName = "JJ" }, where: p => p.LastName == "Hendrix");
        ///   UPDATE "Person" SET "FirstName" = 'JJ' WHERE ("LastName" = 'Hendrix')
        /// 
        ///   db.UpdateOnly(() => new Person { FirstName = "JJ" });
        ///   UPDATE "Person" SET "FirstName" = 'JJ'
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="updateFields">The fields to update and their new values.</param>
        /// <param name="where">The condition of the rows to update; all rows if <see langword="null"/>.</param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>The number of updated rows.</returns>
        public Task<int> UpdateOnlyAsync<T>(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null,
            CancellationToken token = default)
            where T : class, IEntity, new()
        {
            return dbAccess.ExecuteAsync(
                db => db.UpdateOnlyFieldsAsync(
                    updateFields,
                    where,
                    token: token));
        }

        /// <summary>
        /// Checks whether the table of the entity exists. E.g:
        /// <para>db.TableExists&lt;Person&gt;()</para>
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <returns><see langword="true"/> if the table exists.</returns>
        public bool TableExists<T>()
            where T : class, IEntity, new()
        {
            return dbAccess.Execute(
                db => db.Connection.TableExists<T>());
        }

        /// <summary>
        /// Checks whether the table of the entity exists. E.g:
        /// <para>db.TableExistsAsync&lt;Person&gt;()</para>
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <returns><see langword="true"/> if the table exists.</returns>
        public Task<bool> TableExistsAsync<T>()
            where T : class, IEntity, new()
        {
            return dbAccess.ExecuteAsync(
                db => db.TableExistsAsync<T>());
        }

        /// <summary>
        /// Checks whether the table has any rows that match the condition, E.g:
        /// <para>db.Exists&lt;Person&gt;(x =&gt; x.Age &lt; 50)</para>
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="where">The condition; any row if <see langword="null"/>.</param>
        /// <returns><see langword="true"/> if at least one row matches.</returns>
        public bool Exists<T>(Expression<Func<T, bool>> where = null)
            where T : class, IEntity, new()
        {
            return dbAccess.Execute(
                db => db.Connection.Exists(OrmLiteConfig.DialectProvider.SqlExpression<T>().Where(where)));
        }

        /// <summary>
        /// Checks whether the table has any rows that match the condition, E.g:
        /// <para>db.ExistsAsync&lt;Person&gt;(x =&gt; x.Age &lt; 50)</para>
        /// </summary>
        /// <typeparam name="T">The entity type.</typeparam>
        /// <param name="where">The condition; any row if <see langword="null"/>.</param>
        /// <returns><see langword="true"/> if at least one row matches.</returns>
        public Task<bool> ExistsAsync<T>(Expression<Func<T, bool>> where = null)
            where T : class, IEntity, new()
        {
            return dbAccess.ExecuteAsync(
                db => db.ExistsAsync(OrmLiteConfig.DialectProvider.SqlExpression<T>().Where(where)));
        }

        /// <summary>
        /// Gets the fragmentation info of the database (the statement of the dialect provider), one line per row with <c>column : value</c> pairs.
        /// </summary>
        /// <returns>
        /// The fragmentation info; a <c>Not Supported by ... Server</c> text if the query failed.
        /// </returns>
        public async Task<string> GetDatabaseFragmentationInfoAsync()
        {
            var result = new StringBuilder();

            try
            {
                var infos = await dbAccess.ExecuteAsync(
                    db => db.SqlListAsync<dynamic>(
                        OrmLiteConfig.DialectProvider.DatabaseFragmentationInfo(db.Database)));

                if (infos is null)
                {
                    return null;
                }

                infos.ForEach(
                    info =>
                    {
                        IDictionary<string, object> propertyValues = info;

                        propertyValues.Keys.ForEach(
                            property => result.AppendFormat("{0} : {1} ", property, propertyValues[property]));

                        result.Append("\r\n");
                    });
            }
            catch (Exception)
            {
                return $"Not Supported by {OrmLiteConfig.DialectProvider.SQLServerName()} Server";
            }

            return result.ToString();
        }

        /// <summary>
        /// Gets the size of the database (the statement of the dialect provider).
        /// </summary>
        /// <returns>Returns the size of the database</returns>
        public Task<int> GetDatabaseSizeAsync()
        {
            return dbAccess.ExecuteAsync(
                db => db.ScalarAsync<int>(OrmLiteConfig.DialectProvider.DatabaseSize(db.Database)));
        }

        /// <summary>
        /// Gets the name and version of the database server.
        /// </summary>
        /// <returns>
        /// The version text, starting with the server name (e.g. <c>MySQL 8.0.36</c>).
        /// </returns>
        public async Task<string> GetSqlVersionAsync()
        {
            var version = await dbAccess.ExecuteAsync(
                db => db.ScalarAsync<string>(OrmLiteConfig.DialectProvider.SQLVersion()));

            var serverName = OrmLiteConfig.DialectProvider.SQLServerName();

            return version.StartsWith(serverName) ? version : $"{serverName} {version}";
        }

        /// <summary>
        /// Shrinks the database; on MySQL the forum tables are optimized (<c>OPTIMIZE TABLE</c>) instead.
        /// </summary>
        /// <param name="objectQualifier">
        /// The object Qualifier (the prefix of the forum tables).
        /// </param>
        /// <returns>
        /// The result text of the database.
        /// </returns>
        /// <exception cref="NotSupportedException">The database has no shrink statement.</exception>
        public Task<string> ShrinkDatabaseAsync(string objectQualifier)
        {
            return dbAccess.ExecuteAsync(
                async db =>
                {
                    // MySQL has no shrink of a database: OPTIMIZE TABLE frees the unused space of the tables
                    if (OrmLiteConfig.DialectProvider.SQLServerName() == "MySQL")
                    {
                        return OptimizeTables(db, objectQualifier);
                    }

                    var sql = OrmLiteConfig.DialectProvider.ShrinkDatabase(db.Database);

                    // an empty statement can not be run (the text was shown as a success)
                    if (string.IsNullOrWhiteSpace(sql))
                    {
                        throw new NotSupportedException(
                            $"Not Supported by {OrmLiteConfig.DialectProvider.SQLServerName()} Server");
                    }

                    return await db.ScalarAsync<string>(sql);
                });
        }

        /// <summary>
        /// Rebuilds the indexes of the forum tables; on MySQL the forum tables are optimized (<c>OPTIMIZE TABLE</c>) instead.
        /// </summary>
        /// <param name="objectQualifier">
        /// The object Qualifier (the prefix of the forum tables).
        /// </param>
        /// <returns>
        /// The result text of the database.
        /// </returns>
        /// <exception cref="NotSupportedException">The database has no re-index statement.</exception>
        public Task<string> ReIndexDatabaseAsync(string objectQualifier)
        {
            return dbAccess.ExecuteAsync(
                async db =>
                {
                    // MySQL has no re-index of a database: OPTIMIZE TABLE rebuilds the tables and their indexes
                    if (OrmLiteConfig.DialectProvider.SQLServerName() == "MySQL")
                    {
                        return OptimizeTables(db, objectQualifier);
                    }

                    var sql = OrmLiteConfig.DialectProvider.ReIndexDatabase(db.Database, objectQualifier);

                    // an empty statement can not be run (the text was shown as a success)
                    if (string.IsNullOrWhiteSpace(sql))
                    {
                        throw new NotSupportedException(
                            $"Not Supported by {OrmLiteConfig.DialectProvider.SQLServerName()} Server");
                    }

                    return await db.ScalarAsync<string>(sql);
                });
        }

        /// <summary>
        /// Changes the recovery mode of the database (SQL Server).
        /// </summary>
        /// <param name="recoveryMode">
        /// The recovery mode: <c>FULL</c>, <c>SIMPLE</c> or <c>BULK_LOGGED</c>.
        /// </param>
        /// <returns>
        /// The result text of the database.
        /// </returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="recoveryMode"/> is no recovery mode.</exception>
        /// <exception cref="NotSupportedException">The database has no recovery mode.</exception>
        /// <remarks>
        /// An error of the database (e.g. the user is not allowed to change it) is thrown, it was reported as the
        /// success of the change.
        /// </remarks>
        public Task<string> ChangeRecoveryModeAsync(string recoveryMode)
        {
            // the mode is added to the statement, only the recovery modes are allowed (it is posted by the page)
            if (recoveryMode is not ("FULL" or "SIMPLE" or "BULK_LOGGED"))
            {
                throw new ArgumentOutOfRangeException(nameof(recoveryMode), recoveryMode, "Unknown recovery mode");
            }

            return dbAccess.ExecuteAsync(
                db =>
                {
                    var sql = OrmLiteConfig.DialectProvider.ChangeRecoveryMode(db.Database, recoveryMode);

                    // an empty statement can not be run
                    if (string.IsNullOrWhiteSpace(sql))
                    {
                        throw new NotSupportedException(
                            $"Not Supported by {OrmLiteConfig.DialectProvider.SQLServerName()} Server");
                    }

                    return db.ScalarAsync<string>(sql);
                });
        }

        /// <summary>
        /// Runs the SQL statement (from the Run SQL page of the host admin).
        /// </summary>
        /// <param name="sql">
        /// The SQL Statement.
        /// </param>
        /// <param name="timeOut">
        /// The command time-out in seconds.
        /// </param>
        /// <returns>
        /// The result: the result sets (at most <see cref="RunSqlResult.MaxRows"/> rows each),
        /// the records affected or the error.
        /// </returns>
        public RunSqlResult RunSql(string sql,
            int timeOut)
        {
            return dbAccess.Execute(
                db =>
                {
                    var result = new RunSqlResult();

                    using var cmd = (DbCommand)db.Connection.CreateCommand();

                    // added so command won't time out anymore...
                    cmd.CommandTimeout = timeOut;
                    cmd.CommandType = CommandType.Text;
                    cmd.CommandText = sql;

                    try
                    {
                        using var reader = cmd.ExecuteReader();

                        do
                        {
                            // FieldCount is 0 for a statement without a result set (insert, update, ...)
                            if (reader.FieldCount == 0)
                            {
                                continue;
                            }

                            var resultSet = new RunSqlResultSet();

                            for (var i = 0; i < reader.FieldCount; i++)
                            {
                                resultSet.Columns.Add(reader.GetName(i));
                            }

                            while (reader.Read())
                            {
                                if (resultSet.Rows.Count == RunSqlResult.MaxRows)
                                {
                                    resultSet.Truncated = true;
                                    break;
                                }

                                var row = new string[reader.FieldCount];

                                for (var i = 0; i < reader.FieldCount; i++)
                                {
                                    row[i] = reader.IsDBNull(i) ? null : reader.GetValue(i).ToString();
                                }

                                resultSet.Rows.Add(row);
                            }

                            result.ResultSets.Add(resultSet);
                        }
                        while (reader.NextResult());

                        reader.Close();

                        result.RecordsAffected = reader.RecordsAffected;
                    }
                    catch (Exception x)
                    {
                        result.Error = x.Message;
                    }

                    return result;
                });
        }

        /// <summary>
        /// Runs a SQL script in one transaction; the statements are separated by <c>GO</c> lines.
        /// </summary>
        /// <param name="script">
        /// The script.
        /// </param>
        /// <param name="scriptFile">
        /// The name of the script file (for the error message).
        /// </param>
        /// <param name="timeOut">
        /// The command time-out in seconds.
        /// </param>
        /// <exception cref="FormatException">A statement failed; the transaction is rolled back, the message has the file, the error and the statement.</exception>
        public void SystemInitializeExecuteScripts(string script,
            string scriptFile,
            int timeOut)
        {
            var statements = Regex.Split(script, @"\sGO\s", RegexOptions.IgnoreCase, Constants.Constants.RegexTimeout)
                .ToList();

            using var trans = dbAccess.CreateConnectionOpen().BeginTransaction();

            statements.Select(sql0 => sql0.Trim()).Where(sql => sql.Length > 0).ForEach(
                sql =>
                {
                    try
                    {
                        using var cmd = trans.Connection.CreateCommand();

                        // added so command won't time out anymore...
                        cmd.CommandTimeout = timeOut;
                        cmd.Transaction = trans;
                        cmd.CommandType = CommandType.Text;
                        cmd.CommandText = sql.Trim();
                        cmd.ExecuteNonQuery();
                    }
                    catch (Exception x)
                    {
                        trans.Rollback();
                        throw new FormatException($"FILE:\n{scriptFile}\n\nERROR:\n{x.Message}\n\nSTATEMENT:\n{sql}");
                    }
                });

            trans.Commit();
        }
    }

    /// <summary>
    /// Runs OPTIMIZE TABLE (MySQL) for all tables of the forum.
    /// </summary>
    /// <param name="db">The database connection.</param>
    /// <param name="objectQualifier">The object qualifier (the prefix of the forum tables).</param>
    /// <returns>Returns the errors, or the number of optimized tables.</returns>
    private static string OptimizeTables(IDbConnection db, string objectQualifier)
    {
        var tables = db.GetTableNames()
            .Where(t => t.StartsWith(objectQualifier ?? string.Empty, StringComparison.OrdinalIgnoreCase)).ToList();

        if (tables.Count == 0)
        {
            return "No tables found";
        }

        using var cmd = db.CreateCommand();

        // table names cannot be passed as parameters, they come from the database and are quoted by the dialect provider
#pragma warning disable S2077
        cmd.CommandText =
            $"OPTIMIZE TABLE {string.Join(", ", tables.Select(t => OrmLiteConfig.DialectProvider.GetQuotedName(t)))}";
#pragma warning restore S2077

        // one row per table (and notes, e.g. InnoDB recreates the table), only the errors are shown
        var errors = new List<string>();

        using var reader = cmd.ExecuteReader();

        while (reader.Read())
        {
            if (string.Equals(reader["Msg_type"]?.ToString(), "error", StringComparison.OrdinalIgnoreCase))
            {
                errors.Add($"{reader["Table"]}: {reader["Msg_text"]}");
            }
        }

        return errors.Count != 0 ? string.Join(Environment.NewLine, errors) : $"{tables.Count} tables optimized";
    }
}