// ***********************************************************************
// <copyright file="SqliteOrmLiteDialectProviderBase.cs" company="ServiceStack, Inc.">
//     Copyright (c) ServiceStack, Inc. All Rights Reserved.
// </copyright>
// <summary>Fork for YetAnotherForum.NET, Licensed under the Apache License, Version 2.0</summary>
// ***********************************************************************

#nullable enable

using ServiceStack.OrmLite.Base.Text;

namespace ServiceStack.OrmLite.Sqlite;

using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite.Base.Common;
using ServiceStack.OrmLite.Sqlite.Converters;

/// <summary>
/// Class SqliteOrmLiteDialectProviderBase.
/// Implements the <see cref="SqliteOrmLiteDialectProviderBase" />
/// </summary>
/// <seealso cref="SqliteOrmLiteDialectProviderBase" />
public abstract class SqliteOrmLiteDialectProviderBase : OrmLiteDialectProviderBase<SqliteOrmLiteDialectProviderBase>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SqliteOrmLiteDialectProviderBase" /> class.
    /// </summary>
    protected SqliteOrmLiteDialectProviderBase()
    {
        base.SelectIdentitySql = "SELECT last_insert_rowid()";

        base.InitColumnTypeMap();

        // Only for SQLite, GetValues() changes the behavior of System.Data.SQLite's GetGuid()
        DeoptimizeReader = true;

        // Microsoft.Data.Sqlite: the dates and Guids are written as System.Data.SQLite writes them,
        // so a database can be used with both providers
#if MICROSOFT_DATA_SQLITE
        base.RegisterConverter<DateTime>(new SqliteDataDateTimeConverter());
        base.RegisterConverter<Guid>(new SqliteDataGuidConverter());
#else
        base.RegisterConverter<DateTime>(new SqliteCoreDateTimeConverter());
        base.RegisterConverter<Guid>(new SqliteGuidConverter());
#endif

        base.RegisterConverter<string>(new SqliteStringConverter());
        base.RegisterConverter<DateTimeOffset>(new SqliteDateTimeOffsetConverter());
        base.RegisterConverter<bool>(new SqliteBoolConverter());
        base.RegisterConverter<byte[]>(new SqliteByteArrayConverter());
#if NET10_0_OR_GREATER
            base.RegisterConverter<char>(new SqliteCharConverter());
#endif
        this.Variables = new Dictionary<string, string>
                             {
                                 { OrmLiteVariables.SystemUtc, "CURRENT_TIMESTAMP" },
                                 { OrmLiteVariables.MaxText, "VARCHAR(1000000)" },
                                 { OrmLiteVariables.MaxTextUnicode, "NVARCHAR(1000000)" },
                                 { OrmLiteVariables.True, ToSqlBool(true) },
                                 { OrmLiteVariables.False, ToSqlBool(false) }
                             };
    }

    /// <summary>
    /// Enable Write Ahead Logging (PRAGMA journal_mode=WAL)
    /// </summary>
    public bool EnableWal
    {
        get => this.OneTimeConnectionCommands.Contains(SqlitePragmas.JournalModeWal);
        set
        {
            if (value)
            {
                OneTimeConnectionCommands.AddIfNotExists(SqlitePragmas.JournalModeWal);
            }
            else
            {
                OneTimeConnectionCommands.Remove(SqlitePragmas.JournalModeWal);
            }
        }
    }

    /// <summary>
    /// PRAGMA busy_timeout
    /// </summary>
    public TimeSpan BusyTimeout
    {
        get;
        set
        {
            field = value;

            this.ConnectionCommands.RemoveAll(x => x.StartsWith("PRAGMA busy_timeout"));
            if (value > TimeSpan.Zero)
            {
                ConnectionCommands.Add(SqlitePragmas.BusyTimeout(value));
            }
        }
    }

    /// <summary>
    /// Whether to use UTC for DateTime fields
    /// </summary>
    public bool UseUtc
    {
        get => ((OrmLite.Converters.DateTimeConverter)this.GetConverter<DateTime>()).DateStyle == DateTimeKind.Utc;
        set => ((OrmLite.Converters.DateTimeConverter)this.GetConverter<DateTime>()).DateStyle = value
            ? DateTimeKind.Utc
            : DateTimeKind.Unspecified;
    }

    public bool EnableWriterLock { get; set; }

    /// <summary>
    /// Gets or sets the password.
    /// </summary>
    /// <value>The password.</value>
    public static string? Password { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [ut f8 encoded].
    /// </summary>
    /// <value><c>true</c> if [ut f8 encoded]; otherwise, <c>false</c>.</value>
    public static bool UTF8Encoded { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [parse via framework].
    /// </summary>
    /// <value><c>true</c> if [parse via framework]; otherwise, <c>false</c>.</value>
    public static bool ParseViaFramework { get; set; }

    /// <summary>
    /// Gets a value indicating whether [supports schema].
    /// </summary>
    /// <value><c>true</c> if [supports schema]; otherwise, <c>false</c>.</value>
    public override bool SupportsSchema => false;

    /// <summary>
    /// The text of a LIKE pattern with the letters a-z in upper case, like upper() of SQLite, which only changes
    /// ASCII letters ("über" upper-cased by .NET to "ÜBER" never matched upper('über') = 'üBER').
    /// </summary>
    /// <param name="value">The text.</param>
    /// <returns>The text with its ASCII letters in upper case.</returns>
    public override string? ToUpperLikePattern(string? value)
    {
        if (value == null)
        {
            return null;
        }

        return string.Create(value.Length, value, static (chars, text) =>
        {
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                chars[i] = c is >= 'a' and <= 'z' ? (char)(c - 32) : c;
            }
        });
    }

    /// <summary>
    /// Its drivers already wait for a lock to be released until the command times out, and an embedded database
    /// doesn't lose its connection, so retries would only wait longer
    /// </summary>
    public override bool SupportsRetries => false;

    public override string ToReadOnlySessionStatement(bool readOnly) => readOnly
        ? "PRAGMA query_only = ON"
        : "PRAGMA query_only = OFF";

    protected virtual bool ShouldReturnOnInsert(ModelDefinition modelDef, FieldDefinition fieldDef) =>
        fieldDef.ReturnOnInsert || (fieldDef.IsPrimaryKey && fieldDef.AutoIncrement && HasInsertReturnValues(modelDef));

    // SQLite only has database-level locks, ForUpdate() is ignored
    public override string? GetForUpdateClause(string? lockTable, bool skipLocked) => null;

    public override bool HasInsertReturnValues(ModelDefinition modelDef) =>
        modelDef.FieldDefinitions.Any(x => x.ReturnOnInsert);

    public override void PrepareParameterizedInsertStatement<T>(IDbCommand cmd, ICollection<string>? insertFields = null,
        Func<FieldDefinition, bool>? shouldInclude = null)
    {
        var sbColumnNames = StringBuilderCache.Allocate();
        var sbColumnValues = StringBuilderCacheAlt.Allocate();
        var sbReturningColumns = StringBuilderCacheAlt.Allocate();
        var modelDef = OrmLiteUtils.GetModelDefinition(typeof(T));

        cmd.Parameters.Clear();

        var fieldDefs = GetInsertFieldDefinitions(modelDef, insertFields);
        foreach (var fieldDef in fieldDefs)
        {
            if (ShouldReturnOnInsert(modelDef, fieldDef))
            {
                sbReturningColumns.Append(sbReturningColumns.Length == 0 ? " RETURNING " : ",");
                sbReturningColumns.Append(GetQuotedColumnName(fieldDef));
            }

            if ((ShouldSkipInsert(fieldDef) && !fieldDef.AutoId)
                && shouldInclude?.Invoke(fieldDef) != true)
            {
                continue;
            }

            if (sbColumnNames.Length > 0)
            {
                sbColumnNames.Append(",");
            }

            if (sbColumnValues.Length > 0)
            {
                sbColumnValues.Append(",");
            }

            try
            {
                sbColumnNames.Append(GetQuotedColumnName(fieldDef));

                sbColumnValues.Append(this.GetParam(SanitizeFieldNameForParamName(fieldDef.FieldName), fieldDef.CustomInsert));
                var p = AddParameter(cmd, fieldDef);
                if (fieldDef.AutoId)
                {
                    p.Value = GetInsertDefaultValue(fieldDef);
                }
            }
            catch (Exception ex)
            {
                Log.Error("ERROR in PrepareParameterizedInsertStatement(): " + ex.Message, ex);
                throw;
            }
        }

        foreach (var fieldDef in modelDef.AutoIdFields) // need to include any AutoId fields that weren't included 
        {
            if (fieldDefs.Contains(fieldDef))
            {
                continue;
            }

            sbReturningColumns.Append(sbReturningColumns.Length == 0 ? " RETURNING " : ",");
            sbReturningColumns.Append(GetQuotedColumnName(fieldDef));
        }

        var strReturning = StringBuilderCacheAlt.ReturnAndFree(sbReturningColumns);
        cmd.CommandText = sbColumnNames.Length > 0
            ? $"INSERT INTO {GetQuotedTableName(modelDef)} ({StringBuilderCache.ReturnAndFree(sbColumnNames)}) " +
              $"VALUES ({StringBuilderCacheAlt.ReturnAndFree(sbColumnValues)}){strReturning}"
            : $"INSERT INTO {GetQuotedTableName(modelDef)} DEFAULT VALUES{strReturning}";
    }

    public override bool SupportsUpsert => true;

    public override string ToUpsertReturningStatement(string sql, ModelDefinition modelDef, ICollection<FieldDefinition>? returnFields = null) =>
        this.ToReturningStatement(sql, modelDef, isDelete: false, returnFields);

    public override void PrepareParameterizedUpsertStatement<T>(IDbCommand cmd,
        ICollection<string>? insertFields = null, ICollection<string>? updateOnly = null)
    {
        PrepareUpsertFields<T>(cmd, insertFields, updateOnly,
            out var modelDef, out var insertFieldDefs, out var updateFieldDefs);

        var conflictTarget = GetQuotedColumnName(modelDef.PrimaryKey);
        var conflictAction = updateFieldDefs.Count == 0
            ? "DO NOTHING"
            : "DO UPDATE SET " + GetUpsertUpdateSql(updateFieldDefs);

        // the values are parameters, only the quoted names of the table and columns are part of the statement
#pragma warning disable S2077
        cmd.CommandText = $"{GetUpsertInsertSql(modelDef, insertFieldDefs)} " +
                          $"ON CONFLICT ({conflictTarget}) {conflictAction}";
#pragma warning restore S2077
    }

    /// <summary>
    /// The statement that upserts the rows of the staging table into the model's table
    /// </summary>
    /// <param name="modelDef">The model definition.</param>
    /// <param name="stagingTable">The staging table.</param>
    /// <param name="insertFieldDefs">The insert field definitions.</param>
    /// <param name="updateFieldDefs">The update field definitions.</param>
    /// <returns>System.String.</returns>
    protected override string ToBulkUpsertStatement(ModelDefinition modelDef, string stagingTable,
        List<FieldDefinition> insertFieldDefs, List<FieldDefinition> updateFieldDefs)
    {
        var conflictAction = updateFieldDefs.Count == 0
            ? "DO NOTHING"
            : "DO UPDATE SET " + updateFieldDefs.Map(x =>
                GetQuotedColumnName(x) + "=" + GetBulkUpsertValue(x.CustomUpdate, "excluded." + GetQuotedColumnName(x))).Join(", ");

        // WHERE true tells SQLite's parser that ON starts the upsert clause, and not a join of the SELECT
        return $"{this.GetBulkUpsertInsertSql(modelDef, stagingTable, insertFieldDefs)} WHERE true " +
               $"ON CONFLICT ({this.GetQuotedColumnName(modelDef.PrimaryKey)}) {conflictAction}";
    }

    /// <summary>
    /// Converts to insertrowssql.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="objs">The objs.</param>
    /// <param name="insertFields">The insert fields.</param>
    /// <returns>System.String.</returns>
    public override string ToInsertRowsSql<T>(IEnumerable<T> objs, ICollection<string>? insertFields = null)
    {
        var modelDef = ModelDefinition<T>.Definition;
        var sb = StringBuilderCache.Allocate()
            .Append($"INSERT INTO {this.GetQuotedTableName(modelDef)} (");

        var fieldDefs = this.GetInsertFieldDefinitions(modelDef);
        var i = 0;
        foreach (var fieldDef in fieldDefs)
        {
            if (this.ShouldSkipInsert(fieldDef) && !fieldDef.AutoId)
            {
                continue;
            }

            if (i++ > 0)
            {
                sb.Append(',');
            }

            sb.Append(this.GetQuotedColumnName(fieldDef));
        }

        sb.Append(") VALUES");

        var count = 0;
        foreach (var obj in objs)
        {
            count++;
            sb.AppendLine();
            sb.Append('(');
            i = 0;
            foreach (var fieldDef in fieldDefs)
            {
                if (this.ShouldSkipInsert(fieldDef) && !fieldDef.AutoId)
                {
                    continue;
                }

                if (i++ > 0)
                {
                    sb.Append(',');
                }

                this.AppendInsertRowValueSql(sb, fieldDef, obj);
            }

            sb.Append("),");
        }
        if (count == 0)
        {
            return "";
        }

        sb.Length--;
        sb.AppendLine(";");
        var sql = StringBuilderCache.ReturnAndFree(sb);
        return sql;
    }

    /// <summary>
    /// The row version trigger format
    /// </summary>
    public const string RowVersionTriggerFormat = "{0}RowVersionUpdateTrigger";

    /// <summary>
    /// Gets or sets a value indicating whether [enable foreign keys].
    /// </summary>
    /// <value><c>true</c> if [enable foreign keys]; otherwise, <c>false</c>.</value>
    public bool EnableForeignKeys
    {
        get => this.OneTimeConnectionCommands.Contains(SqlitePragmas.EnableForeignKeys);
        set
        {
            if (value)
            {
                this.OneTimeConnectionCommands.AddIfNotExists(SqlitePragmas.EnableForeignKeys);
            }
            else
            {
                this.OneTimeConnectionCommands.Remove(SqlitePragmas.DisableForeignKeys);
            }
        }
    }

    /// <summary>
    /// Converts to postdroptablestatement.
    /// </summary>
    /// <param name="modelDef">The model definition.</param>
    /// <returns>System.String.</returns>
    public override string? ToPostDropTableStatement(ModelDefinition modelDef)
    {
        if (modelDef.RowVersion == null)
        {
            return null;
        }

        var triggerName = this.GetTriggerName(modelDef);
        return $"DROP TRIGGER IF EXISTS {this.GetQuotedName(triggerName)}";
    }

    /// <summary>
    /// Gets the name of the trigger.
    /// </summary>
    /// <param name="modelDef">The model definition.</param>
    /// <returns>System.String.</returns>
    private string GetTriggerName(ModelDefinition modelDef)
    {
        return RowVersionTriggerFormat.Fmt(GetTableNameOnly(new TableRef(modelDef)));
    }

    /// <summary>
    /// Gets the type of the column data.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="columnName">Name of the column.</param>
    /// <param name="tableRef">The table reference.</param>
    /// <returns>System.String.</returns>
    public override string GetColumnDataType(
        IDbConnection db,
        string columnName,
        TableRef tableRef)
    {
        var tableName = this.UnquotedTable(tableRef);
        var sql =
            "select type from pragma_table_info(@tableName) where name= @columnName;"
                .SqlFmt(tableName, columnName);

        var schema = this.GetSchemaName(tableRef);
        if (schema != null)
        {
            sql += " AND TABLE_SCHEMA = @schema";
        }

        return db.SqlScalar<string>(sql, new { tableName, columnName, schema });
    }

    /// <summary>
    /// Converts to postcreatetablestatement.
    /// </summary>
    /// <param name="modelDef">The model definition.</param>
    /// <returns>System.String.</returns>
    public override string? ToPostCreateTableStatement(ModelDefinition modelDef)
    {
        if (modelDef.RowVersion == null)
        {
            return null;
        }

        var triggerName = this.GetTriggerName(modelDef);
        var tableName = this.GetQuotedTableName(modelDef);
        var triggerBody = string.Format("UPDATE {0} SET {1} = OLD.{1} + 1 WHERE {2} = NEW.{2};",
            tableName,
            modelDef.RowVersion.FieldName.SqlColumn(this),
            modelDef.PrimaryKey.FieldName.SqlColumn(this));

        var sql = $"CREATE TRIGGER {triggerName} BEFORE UPDATE ON {tableName} FOR EACH ROW BEGIN {triggerBody} END;";

        return sql;
    }

    /// <summary>
    /// Creates the connection.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <param name="options">The options.</param>
    /// <returns>IDbConnection.</returns>
    public override IDbConnection CreateConnection(string connectionString, Dictionary<string, string> options)
    {
        if (connectionString == "DataSource=:memory:")
        {
            connectionString = ":memory:";
        }

        var isFullConnectionString = connectionString.Contains(';');
        var connString = StringBuilderCache.Allocate();
        if (!isFullConnectionString)
        {
            if (connectionString != ":memory:")
            {
                var existingDir = Path.GetDirectoryName(connectionString);
                if (!string.IsNullOrEmpty(existingDir) && !Directory.Exists(existingDir))
                {
                    Directory.CreateDirectory(existingDir);
                }
            }

            connString.AppendFormat("Data Source={0};", connectionString.Trim());
        }
        else
        {
            connString.Append(connectionString);
        }
        if (!string.IsNullOrEmpty(Password))
        {
            connString.AppendFormat("Password={0};", Password);
        }
        if (UTF8Encoded)
        {
            connString.Append("UseUTF16Encoding=True;");
        }

        if (options != null)
        {
            foreach (var option in options)
            {
                connString.AppendFormat("{0}={1};", option.Key, option.Value);
            }
        }

        this.ConnectionStringFilter?.Invoke(connString);

        return this.CreateConnection(StringBuilderCache.ReturnAndFree(connString));
    }

    public override OrmLiteConnection CreateOrmLiteConnection(OrmLiteConnectionFactory factory, string? namedConnection = null)
    {
        var conn = base.CreateOrmLiteConnection(factory, namedConnection);
        if (EnableWriterLock)
        {
            conn.WriteLock = namedConnection == null
                ? Locks.AppDb
                : Locks.GetDbLock(namedConnection);
        }
        return conn;
    }

    /// <summary>
    /// Gets or sets the connection string filter.
    /// </summary>
    /// <value>The connection string filter.</value>
    public Action<StringBuilder>? ConnectionStringFilter { get; set; }

    /// <summary>
    /// Creates the connection.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <returns>IDbConnection.</returns>
    protected abstract IDbConnection CreateConnection(string connectionString);

    /// <summary>
    /// Gets the name of the quoted.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="schema">The schema.</param>
    /// <returns>System.String.</returns>
    public override string GetQuotedName(string name, string schema)
    {
        return this.GetQuotedName(name);
        //schema name is embedded in table name in MySql
    }

    /// <summary>
    /// Converts to tablenamesstatement.
    /// </summary>
    /// <param name="schema">The schema.</param>
    /// <returns>System.String.</returns>
    public override string ToTableNamesStatement(string schema)
    {
        return schema == null
                   ? "SELECT name FROM sqlite_master WHERE type ='table' AND name NOT LIKE 'sqlite_%'"
                   : "SELECT name FROM sqlite_master WHERE type ='table' AND name LIKE {0}".SqlFmt(this, NamingStrategy.GetSchemaName(schema) + "%");
    }
    public override string QuoteSchema(string schema, string table) =>
        GetQuotedName(JoinSchema(schema, table));
    public override string JoinSchema(string schema, string table) => string.IsNullOrEmpty(schema) || table.StartsWith(schema + "_")
        ? table
        : schema + "_" + table;

    public override string UnquotedTable(TableRef tableRef)
    {
        if (tableRef.QuotedName != null)
        {
            return tableRef.QuotedName.Replace("\"", "");
        }

        var alias = tableRef.ModelDef?.Alias;
        if (alias != null)
        {
            return tableRef.ModelDef?.Schema != null
                ? this.NamingStrategy.GetSchemaName(tableRef.ModelDef.Schema) + "_" + this.NamingStrategy.GetTableAlias(alias)
                : this.NamingStrategy.GetTableAlias(alias);
        }

        var schema = tableRef.ModelDef?.Schema ?? tableRef.Schema;
        var tableName = tableRef.ModelDef?.Name ?? tableRef.Name;
        return schema != null
            ? NamingStrategy.GetSchemaName(schema) + "_" + NamingStrategy.GetTableName(tableName)
            : NamingStrategy.GetTableName(tableName);
    }

    /// <summary>
    /// SQLs the expression.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns>SqlExpression&lt;T&gt;.</returns>
    public override SqlExpression<T> SqlExpression<T>()
    {
        return new SqliteExpression<T>(this);
    }

    /// <summary>
    /// Gets the schema tables.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <returns>Dictionary&lt;System.String, List&lt;System.String&gt;&gt;.</returns>
    public override Dictionary<string, List<string>> GetSchemaTables(IDbCommand dbCmd)
    {
        return new Dictionary<string, List<string>>
        {
            ["default"] = dbCmd.SqlColumn<string>("SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%'")
        };
    }

    /// <summary>
    /// Doeses the schema exist.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <param name="schemaName">Name of the schema.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    /// <exception cref="System.NotImplementedException">Schemas are not supported by sqlite</exception>
    public override bool DoesSchemaExist(IDbCommand dbCmd, string schemaName)
    {
        return false;
    }

    /// <summary>
    /// Converts to createschemastatement.
    /// </summary>
    /// <param name="schemaName">Name of the schema.</param>
    /// <returns>System.String.</returns>
    /// <exception cref="System.NotImplementedException">Schemas are not supported by sqlite</exception>
    public override string ToCreateSchemaStatement(string schemaName)
    {
        throw new NotImplementedException("Schemas are not supported by sqlite");
    }

    // Columns are read from the table's definition, which has their declared type and if they allow nulls
    public override ColumnSchema[] GetSchemaColumns(IDbConnection db, string quotedTable)
    {
        var columns = db.SqlList<Dictionary<string, object>>($"PRAGMA table_xinfo({quotedTable})");
        return
        [
            .. columns.Map(column =>
            {
                var to = new ColumnSchema
                {
                    ColumnName = column["name"]?.ToString(),
                    ColumnOrdinal = Convert.ToInt32(column["cid"]),
                    DataTypeName = column["type"]?.ToString(),
                    DataType = typeof(object),
                    ColumnSize = -1,
                    // A primary key is only reported as not null when it's declared as NOT NULL
                    AllowDBNull = Convert.ToInt32(column["notnull"]) == 0 && Convert.ToInt32(column["pk"]) == 0,
                    IsKey = Convert.ToInt32(column["pk"]) > 0,
                    DefaultValue = column["dflt_value"],
                };
                // VARCHAR(50) or DECIMAL(18,2)
                var size = to.DataTypeName?.RightPart('(').LeftPart(')').Split(',');
                if (size != null && to.DataTypeName?.EndsWith(')') == true &&
                    int.TryParse(size[0].Trim(), out var first))
                {
                    to.DataTypeName = to.DataTypeName.LeftPart('(').Trim();
                    if (size.Length == 2 && int.TryParse(size[1].Trim(), out var scale))
                    {
                        to.NumericPrecision = first;
                        to.NumericScale = scale;
                    }
                    else
                    {
                        to.ColumnSize = first;
                    }
                }

                return to;
            })
        ];
    }

    public override List<string> GetTableIndexNames(IDbConnection db, TableRef tableRef) => db.Column<string>(
        "SELECT name FROM sqlite_master WHERE type='index' AND tbl_name = {0} COLLATE NOCASE".SqlFmt(this, this.UnquotedTable(tableRef)));

    // Indexes that aren't created with CREATE INDEX are for primary keys and unique constraints. SQLite keeps the
    // statements that create indexes, which the WHERE of a partial index is read from.
    public override List<IndexSchema> GetTableIndexes(IDbConnection db, TableRef tableRef)
    {
        var rows = db.SqlList<Dictionary<string, object>>(
            ("SELECT il.name AS name, il.\"unique\" AS is_unique, CASE WHEN il.origin = 'c' THEN 0 ELSE 1 END AS is_constraint, " +
             "CASE WHEN il.origin = 'pk' THEN 1 ELSE 0 END AS is_primary_key, " +
             "(SELECT group_concat(name, ',') FROM (SELECT ii.name FROM pragma_index_info(il.name) ii ORDER BY ii.seqno)) AS columns, " +
             "(SELECT m.sql FROM sqlite_master m WHERE m.type = 'index' AND m.name = il.name) AS index_sql " +
             "FROM pragma_index_list({0}) il").SqlFmt(this, this.UnquotedTable(tableRef)));
        var indexes = ToIndexSchemas(rows);
        for (var i = 0; i < rows.Count; i++)
        {
            if (rows[i]["index_sql"] is string sql)
            {
                indexes[i].Where = IndexSchema.Parse(sql)?.Where;
            }
        }
        return indexes;
    }

    // The named CHECK constraints of the statement that created the table, which SQLite keeps as it was written
    public override List<CheckConstraintSchema> GetCheckConstraints(IDbConnection db, string quotedTable)
    {
        var name = quotedTable.StripDbQuotes();
        var sql = db.Scalar<string>(("SELECT sql FROM sqlite_master WHERE type = 'table' AND name = {0} COLLATE NOCASE " +
            "UNION ALL SELECT sql FROM sqlite_temp_master WHERE type = 'table' AND name = {0} COLLATE NOCASE").SqlFmt(this, name));
        var to = new List<CheckConstraintSchema>();
        if (sql == null)
        {
            return to;
        }

        foreach (System.Text.RegularExpressions.Match match in CheckConstraintRegex.Matches(sql))
        {
            // The condition is in the parentheses after CHECK, which can have parentheses of their own
            var start = match.Index + match.Length;
            var depth = 1;
            var inQuotes = false;
            for (var i = start; i < sql.Length; i++)
            {
                var c = sql[i];
                if (c == '\'')
                {
                    inQuotes = !inQuotes;
                }
                else if (!inQuotes && c == '(')
                {
                    depth++;
                }
                else if (!inQuotes && c == ')' && --depth == 0)
                {
                    to.Add(new CheckConstraintSchema
                    {
                        Name = match.Groups[1].Value.Trim('"', '`', '[', ']'),
                        Condition = sql.Substring(start, i - start).Trim(),
                    });
                    break;
                }
            }
        }
        return to;
    }

    private readonly static System.Text.RegularExpressions.Regex CheckConstraintRegex = new(
        @"\bCONSTRAINT\s+(""[^""]+""|`[^`]+`|\[[^\]]+\]|[^\s(]+)\s+CHECK\s*\(",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    // An FTS5 table that indexes the text of the table's rows by their integer primary key, which it reads from the
    // table instead of storing it again. Triggers keep it in sync with the table's rows.
    public override string GetFullTextIndexName(ModelDefinition modelDef) =>
        modelDef.FullTextIndex?.Name ?? this.GetTableNameOnly(new TableRef(modelDef)) + "_fts";

    public override List<string> ToCreateFullTextIndexStatements(ModelDefinition modelDef)
    {
        var primaryKey = modelDef.PrimaryKey;
        if (primaryKey == null || !primaryKey.FieldType.IsIntegerType())
        {
            throw new NotSupportedException($"SQLite's full-text index of {modelDef.Name} needs an integer primary key");
        }

        var table = this.GetQuotedTableName(modelDef);
        var name = this.GetFullTextIndexName(modelDef);
        var fts = this.GetQuotedName(name);
        var columns = this.GetFullTextColumnNames(modelDef);
        var pk = this.GetQuotedColumnName(primaryKey);
        string Values(string row) => columns.Map(x => row + "." + x).Join(", ");
        var ftsColumns = columns.Join(", ");
        var insert = $"INSERT INTO {fts}(rowid, {ftsColumns}) VALUES (new.{pk}, {Values("new")});";
        var delete = $"INSERT INTO {fts}({fts}, rowid, {ftsColumns}) VALUES ('delete', old.{pk}, {Values("old")});";

        return [
            $"CREATE VIRTUAL TABLE {fts} USING fts5({ftsColumns}, content={this.GetQuotedValue(this.UnquotedTable(new TableRef(modelDef)))}, " +
                $"content_rowid={this.GetQuotedValue(this.NamingStrategy.GetColumnName(primaryKey.FieldName))});",
            $"CREATE TRIGGER {this.GetQuotedName(name + "_ai")} AFTER INSERT ON {table} BEGIN {insert} END;",
            $"CREATE TRIGGER {this.GetQuotedName(name + "_ad")} AFTER DELETE ON {table} BEGIN {delete} END;",
            $"CREATE TRIGGER {this.GetQuotedName(name + "_au")} AFTER UPDATE OF {pk}, {ftsColumns} ON {table} BEGIN {delete} {insert} END;",
            // Index the rows the table already has
            $"INSERT INTO {fts}({fts}) VALUES ('rebuild');",
        ];
    }

    public override List<string> ToDropFullTextIndexStatements(ModelDefinition modelDef)
    {
        var name = this.GetFullTextIndexName(modelDef);
        return [
            $"DROP TRIGGER IF EXISTS {this.GetQuotedName(name + "_ai")};",
            $"DROP TRIGGER IF EXISTS {this.GetQuotedName(name + "_ad")};",
            $"DROP TRIGGER IF EXISTS {this.GetQuotedName(name + "_au")};",
            $"DROP TABLE IF EXISTS {this.GetQuotedName(name)};",
        ];
    }

    public override bool SupportsFullTextSearch(IDbConnection db) =>
        db.Scalar<long>("SELECT COUNT(*) FROM pragma_module_list WHERE name = 'fts5'") > 0;

    public override bool HasFullTextIndex(IDbConnection db, ModelDefinition modelDef) =>
        db.Scalar<long>("SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name = {0} COLLATE NOCASE"
            .SqlFmt(this, this.GetFullTextIndexName(modelDef))) > 0;

    // Words are prefixes of the words they match, e.g. "data"*
    public override List<string> ToFullTextSearch(List<FullTextTerm> terms) => [
        terms.Map(x => x.IsPhrase ? "\"" + x.Words.Join(" ") + "\"" : "\"" + x.Words[0] + "\"*").Join(" AND "),
    ];

    public override string ToFullTextMatch(FullTextColumns columns, List<string> parameters)
    {
        var fts = this.GetQuotedName(this.GetFullTextIndexName(columns.ModelDef));
        return $"{columns.PrimaryKey} IN (SELECT rowid FROM {fts} WHERE {fts} MATCH {parameters[0]})";
    }

    // bm25() is lower for more relevant rows, so it's negated
    public override string ToFullTextRank(FullTextColumns columns, List<string> parameters)
    {
        var fts = this.GetQuotedName(this.GetFullTextIndexName(columns.ModelDef));
        return $"COALESCE((SELECT -bm25({fts}) FROM {fts} WHERE {fts} MATCH {parameters[0]} AND rowid = {columns.PrimaryKey}), 0)";
    }

    public override string? ToAddConstraintStatement(TableRef tableRef, string constraint) => null;

    public override string? ToDropUniqueConstraintStatement(TableRef tableRef, string constraintName) => null;

    public override string? ToDropCheckConstraintStatement(TableRef tableRef, string constraintName) => null;

    public override Dictionary<string, string?> GetColumnDefaults(IDbConnection db, string quotedTable)
    {
        var to = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
        foreach (var column in db.SqlList<Dictionary<string, object>>($"PRAGMA table_xinfo({quotedTable})"))
        {
            var defaultValue = column["dflt_value"];
            to[column["name"].ToString()!] = defaultValue is null or DBNull ? null : defaultValue.ToString();
        }
        return to;
    }

    // SQLite doesn't keep the names of foreign keys, and "to" is null for foreign keys of the referenced primary key
    public override List<ForeignKeySchema> GetTableForeignKeys(IDbConnection db, TableRef tableRef) => ToForeignKeySchemas(
        db.SqlList<Dictionary<string, object>>(
            ("SELECT NULL AS name, group_concat(\"from\", ',') AS columns, \"table\" AS ref_table, " +
             "group_concat(\"to\", ',') AS ref_columns, on_delete, on_update " +
             "FROM (SELECT * FROM pragma_foreign_key_list({0}) ORDER BY id, seq) GROUP BY id")
                .SqlFmt(this, this.UnquotedTable(tableRef))));

    // Constraints and defaults can only be changed by creating the table again
    public override string? ToAddForeignKeyStatement(TableRef tableRef, FieldDefinition fieldDef) => null;

    public override string? ToAlterColumnDefaultStatement(TableRef tableRef, FieldDefinition fieldDef) => null;

    /// <summary>
    /// Doeses the table exist.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <param name="tableName">Name of the table.</param>
    /// <param name="schema">The schema.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    public override bool DoesTableExist(IDbCommand dbCmd, TableRef tableRef)
    {
        // The names of tables aren't case sensitive
        // the real table name (with naming strategy / prefix), tableRef.Name is not set for model types
        var sql = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name = {0} COLLATE NOCASE"
            .SqlFmt(this.GetTableNameOnly(tableRef));

        dbCmd.CommandText = sql;
        var result = dbCmd.LongScalar();

        return result > 0;
    }

    /// <summary>
    /// Doeses the column exist.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="columnName">Name of the column.</param>
    /// <param name="tableName">Name of the table.</param>
    /// <param name="schema">The schema.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    public override bool DoesColumnExist(IDbConnection db, string columnName, TableRef tableRef)
    {
        var sql = "PRAGMA table_info({0})"
            .SqlFmt(this.GetTableNameOnly(tableRef));

        var columns = db.SqlList<Dictionary<string, object>>(sql);
        foreach (var column in columns)
        {
            if (column.TryGetValue("name", out var name) && name.ToString().EqualsIgnoreCase(columnName))
            {
                return true;
            }
        }
        return false;
    }

    // Vectors are stored as the bytes of their floats, which the functions of the sqlite-vec extension compare
    public override string GetVectorColumnDefinition(int dimensions) => "BLOB";

    public override string ToVectorDistance(VectorDistance distance, string vector, string other) => distance switch
    {
        VectorDistance.Cosine => $"vec_distance_cosine({vector}, {other})",
        VectorDistance.L2 => $"vec_distance_L2({vector}, {other})",
        _ => throw new NotSupportedException("sqlite-vec doesn't have an inner product vector distance"),
    };

    /// <summary>
    /// Gets the column definition.
    /// </summary>
    /// <param name="fieldDef">The field definition.</param>
    /// <returns>System.String.</returns>
    public override string GetColumnDefinition(FieldDefinition fieldDef)
    {
        return WithSqliteRules(fieldDef, base.GetColumnDefinition(fieldDef));
    }

    /// <summary>
    /// Gets the column definition of CREATE TABLE, with the rules of SQLite as <see cref="GetColumnDefinition(FieldDefinition)"/>
    /// (a long primary key was BIGINT, which can't be AUTOINCREMENT, and a RowVersion had no default, an insert failed).
    /// </summary>
    /// <param name="fieldDef">The field definition.</param>
    /// <param name="modelDef">The model definition.</param>
    /// <returns>System.String.</returns>
    public override string GetColumnDefinition(FieldDefinition fieldDef, ModelDefinition modelDef)
    {
        return WithSqliteRules(fieldDef, base.GetColumnDefinition(fieldDef, modelDef));
    }

    /// <summary>
    /// The rules of SQLite for a column definition: a primary key of an integer type is INTEGER, the alias of the rowid
    /// (http://www.sqlite.org/lang_createtable.html#rowid), a RowVersion starts at 1 (the trigger of the table increments it).
    /// </summary>
    private static string WithSqliteRules(FieldDefinition fieldDef, string? definition)
    {
        if (definition == null)
        {
            // the base has no definition for a column it leaves out, as the overridden method returns null
            return null!;
        }

        if (fieldDef.IsSinglePrimaryKey)
        {
            return definition.Replace(" BIGINT ", " INTEGER ");
        }

        return fieldDef.IsRowVersion ? definition + " DEFAULT 1" : definition;
    }

    /// <summary>
    /// SQLs the conflict.
    /// </summary>
    /// <param name="sql">The SQL.</param>
    /// <param name="conflictResolution">The conflict resolution.</param>
    /// <returns>System.String.</returns>
    public override string SqlConflict(string sql, string conflictResolution)
    {
        // http://www.sqlite.org/lang_conflict.html
        var parts = sql.SplitOnFirst(' ');
        return parts[0] + " OR " + conflictResolution + " " + parts[1];
    }

    /// <summary>
    /// SQLs the concat.
    /// </summary>
    /// <param name="args">The arguments.</param>
    /// <returns>System.String.</returns>
    public override string SqlConcat(IEnumerable<object> args)
    {
        return string.Join(" || ", args);
    }

    /// <summary>
    /// SQLs the currency.
    /// </summary>
    /// <param name="fieldOrValue">The field or value.</param>
    /// <param name="currencySymbol">The currency symbol.</param>
    /// <returns>System.String.</returns>
    public override string SqlCurrency(string fieldOrValue, string currencySymbol)
    {
        return this.SqlConcat([GetQuotedValue(currencySymbol), "printf(\"%.2f\", " + fieldOrValue + ")"]);
    }

    /// <summary>
    /// SQLs the bool.
    /// </summary>
    /// <param name="value">if set to <c>true</c> [value].</param>
    /// <returns>System.String.</returns>
    public override string SqlBool(bool value)
    {
        return ToSqlBool(value);
    }

    /// <summary>
    /// The SQL value of a bool (the constructor can't call the virtual <see cref="SqlBool"/>).
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>System.String.</returns>
    private static string ToSqlBool(bool value)
    {
        return value ? "1" : "0";
    }

    /// <summary>
    /// The query that returns the query plan of the SQL
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="sql">The SQL.</param>
    /// <param name="analyze">if set to <c>true</c> [analyze].</param>
    /// <returns>ExplainQuery.</returns>
    public override ExplainQuery ToExplainQuery(IDbConnection db, string sql, bool analyze) => analyze
        ? throw new NotSupportedException("SQLite doesn't support analyzing query plans")
        : new() { Sql = "EXPLAIN QUERY PLAN " + sql, ReadPlan = ReadQueryPlan };

    // EXPLAIN QUERY PLAN returns the steps of the plan as a tree of (id, parent, notused, detail) rows
    private static string ReadQueryPlan(IDataReader reader)
    {
        var depths = new Dictionary<long, int>();
        var sb = new StringBuilder();
        while (reader.Read())
        {
            var id = Convert.ToInt64(reader.GetValue(0));
            var parent = Convert.ToInt64(reader.GetValue(1));
            var depth = depths.TryGetValue(parent, out var parentDepth) ? parentDepth + 1 : 0;
            depths[id] = depth;

            if (sb.Length > 0)
            {
                sb.Append('\n');
            }

            sb.Append(' ', depth * 2).Append(Convert.ToString(reader.GetValue(3)));
        }

        return sb.ToString();
    }

    /// <summary>
    /// Converts to returning statement. Requires SQLite 3.35+
    /// </summary>
    /// <param name="sql">The SQL.</param>
    /// <param name="modelDef">The model definition.</param>
    /// <param name="isDelete">if set to <c>true</c> [is delete].</param>
    /// <param name="returnFields">The fields to return, or null for all fields.</param>
    /// <returns>System.String.</returns>
    public override string ToReturningStatement(string sql, ModelDefinition modelDef, bool isDelete, ICollection<FieldDefinition>? returnFields = null) =>
        sql.TrimEnd().TrimEnd(';') + " RETURNING " + this.GetReturningColumns(modelDef, returnFields);

    /// <summary>
    /// Gets the SQL random.
    /// </summary>
    /// <value>The SQL random.</value>
    public override string SqlRandom => "random()";

    /// <summary>
    /// Gets the drop function.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="functionName">Name of the function.</param>
    /// <returns>System.String.</returns>
    public override string GetDropFunction(string database, string functionName)
    {
        return string.Empty; // Not Supported in Sqlite
    }

    /// <summary>
    /// Gets the name of the primary key.
    /// </summary>
    /// <param name="modelDef">The model definition.</param>
    /// <returns>Returns the Primary Key Name</returns>
    public override string GetPrimaryKeyName(ModelDefinition modelDef)
    {
        return $"{this.NamingStrategy.GetTableName(modelDef).ToUpper()}_PK";
    }

    /// <summary>
    /// Gets the drop primary key constraint.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="modelDef">The model definition.</param>
    /// <param name="name">The name.</param>
    /// <param name="fieldNameA">The field name a.</param>
    /// <param name="fieldNameB">The field name b.</param>
    /// <returns>System.String.</returns>
    public override string GetDropPrimaryKeyConstraint(string database, ModelDefinition modelDef, string name, string fieldNameA, string fieldNameB)
    {
        return string.Empty; // Not Supported in Sqlite
    }

    /// <summary>
    /// Gets the create view.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="modelDef">The model definition.</param>
    /// <param name="selectSql">The select SQL.</param>
    /// <returns>System.String.</returns>
    public override string GetCreateView(string database, ModelDefinition modelDef, StringBuilder selectSql)
    {
        var sb = StringBuilderCache.Allocate();

        var tableName = $"{base.NamingStrategy.GetTableName(modelDef.ModelName)}";

        sb.AppendFormat("CREATE VIEW {0} as ", tableName);

        sb.Append(selectSql);

        sb.Append(';');

        return StringBuilderCache.ReturnAndFree(sb);
    }

    /// <summary>
    /// Gets the drop view.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="modelDef">The model definition.</param>
    /// <returns>System.String.</returns>
    public override string GetDropView(string database, ModelDefinition modelDef)
    {
        var sb = StringBuilderCache.Allocate();

        var tableName = $"{database}.{base.NamingStrategy.GetTableName(modelDef.ModelName)}";

        sb.Append("DROP VIEW IF EXISTS ");
        sb.AppendFormat("{0}", tableName);

        sb.Append(';');

        return StringBuilderCache.ReturnAndFree(sb);
    }

    /// <summary>
    /// Gets the UTC date function.
    /// </summary>
    /// <returns>System.String.</returns>
    public override string GetUtcDateFunction()
    {
        return "datetime('now')";
    }

    /// <summary>
    /// Dates the difference function.
    /// </summary>
    /// <param name="interval">The interval.</param>
    /// <param name="date1">The date1.</param>
    /// <param name="date2">The date2.</param>
    /// <returns>System.String.</returns>
    public override string DateDiffFunction(string interval, string date1, string date2)
    {
        return interval == "minute"
                   ? $"((JulianDay({date2}) - JulianDay({date1})) * 24 * 60)"
                   : $"(JulianDay({date2}) - JulianDay({date1}))";
    }

    /// <summary>
    /// Gets the SQL ISNULL Function
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <param name="alternateValue">The alternate Value.</param>
    /// <returns>The <see cref="string" />.</returns>
    public override string IsNullFunction(string expression, object alternateValue)
    {
        return $"IFNULL(({expression}), {alternateValue})";
    }

    /// <summary>
    /// Converts the flag.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns>System.String.</returns>
    public override string ConvertFlag(string expression)
    {
        // expression is always a bitwise-AND mask (e.g. "Flags&16"), which evaluates to either
        // 0 (flag not set) or the flag's own value (flag set) -- so a simple non-zero check is
        // the correct, flag-value-agnostic way to turn it into a 0/1 result.
        return $"CAST(({expression} <> 0) as integer)";
    }

    /// <summary>
    /// Databases the fragmentation information.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <returns>System.String.</returns>
    public override string DatabaseFragmentationInfo(string database)
    {
        return string.Empty;// NOT SUPPORTED
    }

    /// <summary>
    /// Databases the size.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <returns>System.String.</returns>
    public override string DatabaseSize(string database)
    {
        return "SELECT (page_count * page_size) / 1048576.0 as size FROM pragma_page_count(), pragma_page_size();";
    }

    /// <summary>
    /// SQLs the version.
    /// </summary>
    /// <returns>System.String.</returns>
    public override string SQLVersion()
    {
        return "select sqlite_version()";
    }

    /// <summary>
    /// SQLs the name of the server.
    /// </summary>
    /// <returns>System.String.</returns>
    public override string SQLServerName()
    {
        return "SQLite";
    }

    /// <summary>
    /// Shrinks the database.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <returns>System.String.</returns>
    public override string ShrinkDatabase(string database)
    {
        // VACUUM rebuilds the database file without the unused pages (the auto_vacuum pragma did nothing for an
        // existing database)
        return "VACUUM;";
    }

    /// <summary>
    /// Res the index database.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="objectQualifier">The object qualifier.</param>
    /// <returns>System.String.</returns>
    public override string ReIndexDatabase(string database, string objectQualifier)
    {
        // rebuilds all indexes (the auto_vacuum pragma changed the vacuum mode instead)
        return "REINDEX;";
    }

    /// <summary>
    /// Changes the recovery mode.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="mode">The mode.</param>
    /// <returns>System.String.</returns>
    public override string ChangeRecoveryMode(string database, string mode)
    {
        return string.Empty;// NOT SUPPORTED
    }

    /// <summary>
    /// Just runs the SQL command according to specifications.
    /// </summary>
    /// <param name="command">The command.</param>
    /// <returns>Returns the Results</returns>
    public override string InnerRunSqlExecuteReader(IDbCommand command)
    {
        var sqlCommand = command as DbCommand;

        DbDataReader? reader = null;
        var results = new StringBuilder();

        try
        {
            try
            {
                reader = sqlCommand!.ExecuteReader();

                if (reader.HasRows)
                {
                    var rowIndex = 1;
                    var columnNames = reader.GetSchemaTable()!.Rows.Cast<DataRow>()
                        .Select(r => r["ColumnName"].ToString()!).ToList();

                    results.Append("RowNumber");

                    columnNames.ForEach(
                        n =>
                            {
                                results.Append(',');
                                results.Append(n);
                            });

                    results.AppendLine();

                    while (reader.Read())
                    {
                        results.AppendFormat("{0}", rowIndex++);

                        // dump all columns...
                        columnNames.ForEach(
                            col => results.AppendFormat(
                                @",""{0}""",
                                reader[col].ToString()?.Replace("\"", "\"\"")));

                        results.AppendLine();
                    }
                }
                else if (reader.RecordsAffected > 0)
                {
                    results.AppendFormat("{0} Record(s) Affected", reader.RecordsAffected);
                    results.AppendLine();
                }
                else
                {
                    results.AppendLine("No Results Returned.");
                }

                reader.Close();

                command.Transaction?.Commit();
            }
            finally
            {
                command.Transaction?.Rollback();
            }
        }
        catch (Exception x)
        {
            reader?.Close();

            results.AppendLine();
            results.AppendFormat("SQL ERROR: {0}", x);
        }

        return results.ToString();
    }

    /// <summary>
    /// Enables the foreign keys check.
    /// </summary>
    /// <param name="cmd">The command.</param>
    public override void EnableForeignKeysCheck(IDbCommand cmd)
    {
        cmd.ExecNonQuery(SqlitePragmas.EnableForeignKeys);
    }

    /// <summary>
    /// Enables the foreign keys check asynchronous.
    /// </summary>
    /// <param name="cmd">The command.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task.</returns>
    public override Task EnableForeignKeysCheckAsync(IDbCommand cmd, CancellationToken token = default)
    {
        return cmd.ExecNonQueryAsync(SqlitePragmas.EnableForeignKeys, null, token);
    }

    /// <summary>
    /// Disables the foreign keys check.
    /// </summary>
    /// <param name="cmd">The command.</param>
    public override void DisableForeignKeysCheck(IDbCommand cmd)
    {
        cmd.ExecNonQuery(SqlitePragmas.DisableForeignKeys);
    }

    /// <summary>
    /// Disables the foreign keys check asynchronous.
    /// </summary>
    /// <param name="cmd">The command.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task.</returns>
    public override Task DisableForeignKeysCheckAsync(IDbCommand cmd, CancellationToken token = default)
    {
        return cmd.ExecNonQueryAsync(SqlitePragmas.DisableForeignKeys, null, token);
    }
}

/// <summary>
/// Class SqlitePragmas.
/// </summary>
public static class SqlitePragmas
{
    public const string JournalModeWal = "PRAGMA journal_mode=WAL;";
    /// <summary>
    /// The enable foreign keys
    /// </summary>
    public const string EnableForeignKeys = "PRAGMA foreign_keys=ON;";
    /// <summary>
    /// The disable foreign keys
    /// </summary>
    public const string DisableForeignKeys = "PRAGMA foreign_keys=OFF;";
    public static string BusyTimeout(TimeSpan timeout) => $"PRAGMA busy_timeout={(int)timeout.TotalMilliseconds};";
}

/// <summary>
/// Class SqliteExtensions.
/// </summary>
public static class SqliteExtensions
{
    /// <summary>
    /// Configures the specified password.
    /// </summary>
    /// <param name="provider">The provider.</param>
    /// <param name="password">The password.</param>
    /// <param name="parseViaFramework">if set to <c>true</c> [parse via framework].</param>
    /// <param name="utf8Encoding">if set to <c>true</c> [UTF8 encoding].</param>
    /// <returns>IOrmLiteDialectProvider.</returns>
    public static IOrmLiteDialectProvider Configure(this IOrmLiteDialectProvider provider,
                                                    string? password = null, bool parseViaFramework = false, bool utf8Encoding = false)
    {
        if (password != null)
        {
            SqliteOrmLiteDialectProviderBase.Password = password;
        }

        if (parseViaFramework)
        {
            SqliteOrmLiteDialectProviderBase.ParseViaFramework = true;
        }

        if (utf8Encoding)
        {
            SqliteOrmLiteDialectProviderBase.UTF8Encoded = true;
        }

        return provider;
    }
}
