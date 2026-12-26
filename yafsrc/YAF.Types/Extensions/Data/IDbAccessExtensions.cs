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

namespace YAF.Types.Extensions.Data;

using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Linq.Expressions;
using System.Text.RegularExpressions;

/// <summary>
///     The DBAccess extensions.
/// </summary>
public static class IDbAccessExtensions
{
    /// <summary>
    /// The begin transaction.
    /// </summary>
    /// <param name="dbAccess">
    /// The Database access.
    /// </param>
    /// <param name="isolationLevel">
    /// The isolation level.
    /// </param>
    /// <returns>
    /// The <see cref="IDbTransaction"/> .
    /// </returns>
    public static IDbTransaction BeginTransaction(
        this IDbAccess dbAccess,
        IsolationLevel isolationLevel = IsolationLevel.ReadUncommitted)
    {
        return dbAccess.CreateConnectionOpen().BeginTransaction(isolationLevel);
    }

    /// <summary>
    /// Creates the connection.
    /// </summary>
    /// <param name="dbAccess">The DB access.</param>
    /// <returns>
    /// The <see cref="DbConnection" /> .
    /// </returns>
    public static DbConnection CreateConnection(this IDbAccess dbAccess)
    {
        var connection = dbAccess.DbProviderFactory.CreateConnection();
        connection.ConnectionString = dbAccess.Information.ConnectionString();

        return connection;
    }

    /// <summary>
    /// Starts a query of a table; the query is run with a connection.
    /// </summary>
    /// <typeparam name="T">The type of the table.</typeparam>
    /// <param name="dbAccess">The database access.</param>
    /// <returns>The new query.</returns>
    public static Query<T> From<T>(this IDbAccess dbAccess)
    {
        return dbAccess.Dialect.From<T>();
    }

    /// <summary>
    /// Update/Insert entity.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="dbAccess">The database access.</param>
    /// <param name="entity">The entity.</param>
    /// <param name="where">The where.</param>
    public static void Upsert<T>(this IDbAccess dbAccess, T entity,
        Expression<Func<T, bool>> where)
        where T : class, IEntity
    {
        dbAccess.Execute(db => db.Upsert(entity, where));
    }

    /// <summary>
    /// Runs the update command.
    /// </summary>
    /// <typeparam name="T">
    /// The type Parameter
    /// </typeparam>
    /// <param name="dbAccess">
    /// The Database access.
    /// </param>
    /// <param name="update">
    /// The update.
    /// </param>
    /// <returns>
    /// The <see cref="int"/>.
    /// </returns>
    public static int Update<T>(this IDbAccess dbAccess, T update)
        where T : class, IEntity
    {
        return dbAccess.Execute(db => db.Update(update));
    }

    /// <summary>
    /// Update record, updating only fields specified in updateOnly that matches the where condition (if any), E.g:
    /// Numeric fields generates an increment sql which is useful to increment counters, etc...
    /// avoiding concurrency conflicts
    ///
    ///   db.UpdateAdd(() => new Person { Age = 5 }, where: p => p.LastName == "Hendrix");
    ///   UPDATE "Person" SET "Age" = "Age" + 5 WHERE ("LastName" = 'Hendrix')
    ///
    ///   db.UpdateAdd(() => new Person { Age = 5 });
    ///   UPDATE "Person" SET "Age" = "Age" + 5
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="dbAccess">The database access.</param>
    /// <param name="updateFields">The update fields.</param>
    /// <param name="where">The where.</param>
    /// <param name="commandFilter">The command filter.</param>
    /// <returns></returns>
    public static int UpdateAdd<T>(
        this IDbAccess dbAccess,
        Expression<Func<T>> updateFields,
        Expression<Func<T, bool>> where = null,
        Action<DbCommand> commandFilter = null)
        where T : class, IEntity, IHaveID, new()
    {
        return dbAccess.Execute(
            db => db.UpdateAdd(
                updateFields,
                where,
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
    /// <typeparam name="T"></typeparam>
    /// <param name="dbAccess">The database access.</param>
    /// <param name="updateFields">The update fields.</param>
    /// <param name="where">The where.</param>
    /// <returns></returns>
    public static int UpdateOnly<T>(
        this IDbAccess dbAccess,
        Expression<Func<T>> updateFields,
        Expression<Func<T, bool>> where = null)
        where T : class, IEntity, new()
    {
        return dbAccess.Execute(
            db => db.UpdateOnly(updateFields, where));
    }

    /// <summary>
    /// Checks whether a Table Exists. E.g:
    /// <para>db.TableExists&lt;Person&gt;()</para>
    /// </summary>
    public static bool TableExists<T>(this IDbAccess dbAccess)
        where T : class, IEntity, new()
    {
        return dbAccess.Execute(
            db => db.TableExists<T>());
    }

    /// <summary>
    /// Returns true if the Query returns any records that match the supplied SqlExpression, E.g:
    /// <para>db.Exists(db.From&lt;Person&gt;().Where(x =&gt; x.Age &lt; 50))</para>
    /// </summary>
    public static bool Exists<T>(this IDbAccess dbAccess, Expression<Func<T, bool>> where = null)
        where T : class, IEntity, new()
    {
        return dbAccess.Execute(
            db => db.Exists(where));
    }

    /// <summary>
    /// The get database fragmentation info.
    /// </summary>
    /// <param name="dbAccess">
    /// The Database access.
    /// </param>
    /// <returns>
    /// The <see cref="string"/>.
    /// </returns>
    public static string GetDatabaseFragmentationInfo(this IDbAccess dbAccess)
    {
        var result = new StringBuilder();

        try
        {
            var sql = dbAccess.Information.GetFragmentationInfoSql();

            if (sql is null)
            {
                return $"Not Supported by {dbAccess.Dialect.ServerName} Server";
            }

            var infos = dbAccess.Execute(db => db.Select<dynamic>(sql));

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
            return $"Not Supported by {dbAccess.Dialect.ServerName} Server";
        }

        return result.ToString();
    }

    /// <summary>
    /// Gets the size of the database.
    /// </summary>
    /// <param name="dbAccess">The database access.</param>
    /// <returns>Returns the size of the database</returns>
    public static int GetDatabaseSize(this IDbAccess dbAccess)
    {
        return dbAccess.Execute(
            db => db.Scalar<int>(dbAccess.Information.GetDatabaseSizeSql()));
    }

    /// <summary>
    /// Gets the current SQL Engine Edition.
    /// </summary>
    /// <param name="dbAccess">The database access.</param>
    /// <returns>
    /// Returns the current SQL Engine Edition.
    /// </returns>
    public static string GetSQLVersion(this IDbAccess dbAccess)
    {
        var version = dbAccess.Execute(
            db => db.Scalar<string>(dbAccess.Information.GetVersionSql()));

        var serverName = dbAccess.Dialect.ServerName;

        return version.StartsWith(serverName) ? version : $"{serverName} {version}";
    }

    /// <summary>
    /// The shrink database.
    /// </summary>
    /// <param name="dbAccess">The database access.</param>
    /// <param name="objectQualifier">The object qualifier (the prefix of the forum tables, used on MySQL).</param>
    public static string ShrinkDatabase(this IDbAccess dbAccess, string objectQualifier = null)
    {
        return dbAccess.Execute(
            db =>
                {
                    // MySQL has no shrink of a database: OPTIMIZE TABLE frees the unused space of the tables
                    if (dbAccess.Dialect.Kind == DatabaseKind.MySql)
                    {
                        return OptimizeTables(dbAccess, db, objectQualifier);
                    }

                    var sql = dbAccess.Information.GetShrinkDatabaseSql(db.Database);

                    // an empty statement can not be run (the text was shown as a success)
                    if (sql.IsNotSet())
                    {
                        throw new NotSupportedException(
                            $"Not Supported by {dbAccess.Dialect.ServerName} Server");
                    }

                    // SQL Server returns a row for each file, it starts with the id of the database (no message)
                    db.Execute(sql);

                    return null;
                });
    }

    /// <summary>
    /// Re-Index the Database
    /// </summary>
    /// <param name="dbAccess">
    /// The database access.
    /// </param>
    /// <param name="objectQualifier">
    /// The object Qualifier.
    /// </param>
    /// <returns>
    /// The <see cref="string"/>.
    /// </returns>
    public static string ReIndexDatabase(this IDbAccess dbAccess, string objectQualifier)
    {
        return dbAccess.Execute(
            db =>
                {
                    // MySQL has no re-index of a database: OPTIMIZE TABLE rebuilds the tables and their indexes
                    if (dbAccess.Dialect.Kind == DatabaseKind.MySql)
                    {
                        return OptimizeTables(dbAccess, db, objectQualifier);
                    }

                    var sql = dbAccess.Information.GetReIndexDatabaseSql(db.Database, objectQualifier);

                    // an empty statement can not be run (the text was shown as a success)
                    if (sql.IsNotSet())
                    {
                        throw new NotSupportedException(
                            $"Not Supported by {dbAccess.Dialect.ServerName} Server");
                    }

                    return db.Scalar<string>(sql);
                });
    }

    /// <summary>
    /// Runs OPTIMIZE TABLE (MySQL) for all tables of the forum.
    /// </summary>
    /// <param name="dbAccess">The database access.</param>
    /// <param name="db">The database connection.</param>
    /// <param name="objectQualifier">The object qualifier (the prefix of the forum tables).</param>
    /// <returns>Returns the errors, or the number of optimized tables.</returns>
    private static string OptimizeTables(IDbAccess dbAccess, IDbConnection db, string objectQualifier)
    {
        var tables = db.GetTableNames()
            .Where(t => t.StartsWith(objectQualifier ?? string.Empty, StringComparison.OrdinalIgnoreCase)).ToList();

        if (tables.Count == 0)
        {
            return "No tables found";
        }

        using var cmd = db.CreateCommand();

#pragma warning disable S2077 // only the quoted names of the existing forum tables are formatted in (table names can't be parameters)
        cmd.CommandText =
            $"OPTIMIZE TABLE {string.Join(", ", tables.Select(t => dbAccess.Dialect.QuoteName(t)))}";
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

    /// <summary>
    /// Change Database Recovery Mode
    /// </summary>
    /// <param name="dbAccess">
    /// The Database access.
    /// </param>
    /// <param name="recoveryMode">
    /// The recovery mode.
    /// </param>
    public static string ChangeRecoveryMode(this IDbAccess dbAccess, string recoveryMode)
    {
        // the mode is added to the statement, only the recovery modes are allowed (it is posted by the page)
        if (recoveryMode is not ("FULL" or "SIMPLE" or "BULK_LOGGED"))
        {
            throw new ArgumentOutOfRangeException(nameof(recoveryMode), recoveryMode, "Unknown recovery mode");
        }

        // an error of the database (e.g. the user is not allowed to change it) is thrown, it was reported as the
        // success of the change
        return dbAccess.Execute(
            db =>
                {
                    var sql = dbAccess.Information.GetChangeRecoveryModeSql(db.Database, recoveryMode);

                    // an empty statement can not be run
                    if (sql.IsNotSet())
                    {
                        throw new NotSupportedException(
                            $"Not Supported by {dbAccess.Dialect.ServerName} Server");
                    }

                    return db.Scalar<string>(sql);
                });
    }

    /// <summary>
    /// Run the SQL Statement.
    /// </summary>
    /// <param name="dbAccess">
    /// The Database access.
    /// </param>
    /// <param name="sql">
    /// The SQL Statement.
    /// </param>
    /// <param name="timeOut">
    /// The time Out.
    /// </param>
    /// <returns>
    /// The <see cref="string"/>.
    /// </returns>
    public static string RunSQL(
        this IDbAccess dbAccess,
        string sql,
        int timeOut)
    {
       return dbAccess.Execute(
            db =>
                {
                    using var cmd = db.CreateCommand();

                    // added so command won't timeout anymore...
                    cmd.CommandTimeout = timeOut;
                    cmd.CommandType = CommandType.Text;
                    cmd.CommandText = sql;

                    var results = new StringBuilder();

                    try
                    {
                        using var reader = cmd.ExecuteReader();

                        AppendResultSet(results, reader);

                        reader.Close();

                        if (results.Length == 0)
                        {
                            results.AppendLine(
                                reader.RecordsAffected > 0
                                    ? $"{reader.RecordsAffected} Record(s) Affected"
                                    : "No Results Returned.");
                        }
                    }
                    catch (Exception x)
                    {
                        results.AppendLine();
                        results.Append($"SQL ERROR: {x.Message}");
                    }

                    return results.ToString();
                });
    }

    /// <summary>
    /// Writes the rows of the current result set as comma separated text: a line with the column names, and a line
    /// with the number and the values of each row. Nothing is written without rows.
    /// </summary>
    /// <param name="results">The text.</param>
    /// <param name="reader">The reader.</param>
    private static void AppendResultSet(StringBuilder results, IDataReader reader)
    {
        var rowNumber = 0;

        while (reader.Read())
        {
            if (rowNumber == 0)
            {
                results.AppendLine(
                    string.Join(",", Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).Prepend("RowNumber")));
            }

            rowNumber++;

            results.AppendLine(
                string.Join(
                    ",",
                    Enumerable.Range(0, reader.FieldCount)
                        .Select(i => $"\"{(reader.IsDBNull(i) ? string.Empty : reader.GetValue(i))}\"")
                        .Prepend($"\"{rowNumber}\"")));
        }
    }

    /// <summary>
    /// The system initialize execute scripts.
    /// </summary>
    /// <param name="dbAccess">
    /// The Database access.
    /// </param>
    /// <param name="script">
    /// The script.
    /// </param>
    /// <param name="scriptFile">
    /// The script file.
    /// </param>
    /// <param name="timeOut">
    /// The time Out.
    /// </param>
    public static void SystemInitializeExecuteScripts(
        this IDbAccess dbAccess,
        string script,
        string scriptFile,
        int timeOut)
    {
        var statements = Regex.Split(script, "\\sGO\\s", RegexOptions.IgnoreCase, Constants.Constants.Regex.Timeout).ToList();

        using var connection = dbAccess.CreateConnectionOpen();
        using var trans = connection.BeginTransaction();

        statements.Select(sql0 => sql0.Trim()).Where(sql => sql.Length > 0).ForEach(
            sql =>
                {
                    try
                    {
                        // the command uses the transaction of the connection
                        using var cmd = connection.CreateCommand();

                        // added so command won't timeout anymore...
                        cmd.CommandTimeout = timeOut;
                        cmd.CommandType = CommandType.Text;
                        cmd.CommandText = sql.Trim();
                        cmd.ExecuteNonQuery();
                    }
                    catch (Exception x)
                    {
                        trans.Rollback();
                        throw new InvalidOperationException(
                            $"FILE:\n{scriptFile}\n\nERROR:\n{x.Message}\n\nSTATEMENT:\n{sql}",
                            x);
                    }
                });

        trans.Commit();
    }
}