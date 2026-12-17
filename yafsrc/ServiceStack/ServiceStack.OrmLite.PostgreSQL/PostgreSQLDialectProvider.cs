// ***********************************************************************
// <copyright file="PostgreSQLDialectProvider.cs" company="ServiceStack, Inc.">
//     Copyright (c) ServiceStack, Inc. All Rights Reserved.
// </copyright>
// <summary>Fork for YetAnotherForum.NET, Licensed under the Apache License, Version 2.0</summary>
// ***********************************************************************

using System.Data.Common;

using ServiceStack.Logging;
using ServiceStack.OrmLite.Base.Common;
using ServiceStack.OrmLite.Base.Text;

// NpgsqlDbType.Array is combined with the type of the items, this is how Npgsql defines the array types
#pragma warning disable S3265

namespace ServiceStack.OrmLite.PostgreSQL;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

using Npgsql;

using NpgsqlTypes;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite.Converters;
using ServiceStack.OrmLite.PostgreSQL.Converters;

/// <summary>
/// Class PostgreSqlDialectProvider.
/// </summary>
public class PostgreSqlDialectProvider : OrmLiteDialectProviderBase<PostgreSqlDialectProvider>
{
    public override DbKind Kind => DbKind.PostgreSql;

    /// <summary>
    /// The instance
    /// </summary>
    public static readonly PostgreSqlDialectProvider Instance = new();

    /// <summary>
    /// Gets or sets a value indicating whether [use returning for last insert identifier].
    /// </summary>
    /// <value><c>true</c> if [use returning for last insert identifier]; otherwise, <c>false</c>.</value>
    public bool UseReturningForLastInsertId { get; set; } = true;

    /// <summary>
    /// Gets or sets the automatic identifier unique identifier function.
    /// </summary>
    /// <value>The automatic identifier unique identifier function.</value>
    public string AutoIdGuidFunction { get; set; } = "uuid_generate_v4()";

    /// <summary>
    /// ILIKE: LIKE of PostgreSQL is case sensitive, Contains("admin") didn't find "Admin" as on the other databases.
    /// </summary>
    public override string LikeIgnoringCase => "ilike";

    /// <summary>
    /// Whether the default of a bool column is true: 1 or true (a default of "true" was FALSE).
    /// </summary>
    /// <param name="defaultValue">The default value.</param>
    /// <returns><see langword="true"/> for a default of true.</returns>
    private static bool IsTrueDefault(string defaultValue)
    {
        var value = defaultValue.Trim().Trim('\'');
        return value == "1" || value.Equals("true", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="PostgreSqlDialectProvider" /> class.
    /// </summary>
    public PostgreSqlDialectProvider()
    {
        this.VectorConverter = new VectorTextConverter();
        this.AutoIncrementDefinition = string.Empty;
        this.ParamString = ":";
        base.SelectIdentitySql = "SELECT LASTVAL()";
        this.NamingStrategy = new PostgreSqlNamingStrategy();
        this.StringSerializer = new JsonStringSerializer();

        this.InitColumnTypeMap();

        this.RowVersionConverter = new PostgreSqlRowVersionConverter();

        this.RegisterConverter<string>(new PostgreSqlStringConverter());
        this.RegisterConverter<char[]>(new PostgreSqlCharArrayConverter());

        this.RegisterConverter<bool>(new PostgreSqlBoolConverter());
        this.RegisterConverter<Guid>(new PostgreSqlGuidConverter());

        this.RegisterConverter<DateTime>(new PostgreSqlDateTimeConverter());
        this.RegisterConverter<DateTimeOffset>(new PostgreSqlDateTimeOffsetConverter());

        this.RegisterConverter<sbyte>(new PostrgreSqlSByteConverter());
        this.RegisterConverter<ushort>(new PostrgreSqlUInt16Converter());
        this.RegisterConverter<uint>(new PostrgreSqlUInt32Converter());
        this.RegisterConverter<ulong>(new PostrgreSqlUInt64Converter());

        this.RegisterConverter<float>(new PostrgreSqlFloatConverter());
        this.RegisterConverter<double>(new PostrgreSqlDoubleConverter());
        this.RegisterConverter<decimal>(new PostrgreSqlDecimalConverter());

        this.RegisterConverter<byte[]>(new PostrgreSqlByteArrayConverter());

        // the native data structures of pgsql
        this.RegisterConverter<string[]>(new PostgreSqlStringArrayConverter());
        this.RegisterConverter<short[]>(new PostgreSqlShortArrayConverter());
        this.RegisterConverter<int[]>(new PostgreSqlIntArrayConverter());
        this.RegisterConverter<long[]>(new PostgreSqlLongArrayConverter());
        this.RegisterConverter<float[]>(new PostgreSqlFloatArrayConverter());
        this.RegisterConverter<double[]>(new PostgreSqlDoubleArrayConverter());
        this.RegisterConverter<decimal[]>(new PostgreSqlDecimalArrayConverter());
        this.RegisterConverter<DateTime[]>(new PostgreSqlDateTimeTimeStampArrayConverter());
        this.RegisterConverter<DateTimeOffset[]>(new PostgreSqlDateTimeOffsetTimeStampTzArrayConverter());

        this.RegisterConverter<XmlValue>(new PostgreSqlXmlConverter());

        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        AppContext.SetSwitch("Npgsql.EnableLegacyCaseInsensitiveDbParameters", true);

        this.RegisterConverter<DateOnly>(new PostgreSqlDateOnlyConverter());

        this.Variables = new Dictionary<string, string> {
            { OrmLiteVariables.SystemUtc, "now() at time zone 'utc'" },
            { OrmLiteVariables.MaxText, "TEXT" },
            { OrmLiteVariables.MaxTextUnicode, "TEXT" },
            { OrmLiteVariables.True, base.SqlBool(true) },
            { OrmLiteVariables.False, base.SqlBool(false) }
        };
    }

    /// <summary>
    /// Gets or sets a value indicating whether [use hstore].
    /// </summary>
    /// <value><c>true</c> if [use hstore]; otherwise, <c>false</c>.</value>
    public bool UseHstore
    {
        get;
        set
        {
            field = value;

            if (value)
            {
                this.RegisterConverter<IDictionary<string, string>>(new PostgreSqlHstoreConverter());
                this.RegisterConverter<Dictionary<string, string>>(new PostgreSqlHstoreConverter());
            }
            else
            {
                this.RemoveConverter<IDictionary<string, string>>();
                this.RemoveConverter<Dictionary<string, string>>();
            }
        }
    }

    /// <summary>
    /// Gets or sets a value indicating whether this <see cref="PostgreSqlDialectProvider" /> is normalize.
    /// </summary>
    /// <value><c>true</c> if normalize; otherwise, <c>false</c>.</value>
    public bool Normalize
    {
        get;
        set
        {
            field = value;
            this.NamingStrategy = field
                ? new OrmLiteNamingStrategyBase()
                : new PostgreSqlNamingStrategy();
        }
    }

    // https://www.postgresql.org/docs/7.3/static/sql-keywords-appendix.html
    /// <summary>
    /// The reserved words
    /// </summary>
    private readonly static HashSet<string> ReservedWords = new([
        "ALL",
        "ANALYSE",
        "ANALYZE",
        "AND",
        "ANY",
        "AS",
        "ASC",
        "AUTHORIZATION",
        "BETWEEN",
        "BINARY",
        "BOTH",
        "CASE",
        "CAST",
        "CHECK",
        "COLLATE",
        "COLUMN",
        "CONSTRAINT",
        "CURRENT_DATE",
        "CURRENT_TIME",
        "CURRENT_TIMESTAMP",
        "CURRENT_USER",
        "DEFAULT",
        "DEFERRABLE",
        "DISTINCT",
        "DO",
        "ELSE",
        "END",
        "EXCEPT",
        "FOR",
        "FOREIGN",
        "FREEZE",
        "FROM",
        "FULL",
        "HAVING",
        "ILIKE",
        "IN",
        "INITIALLY",
        "INNER",
        "INTERSECT",
        "INTO",
        "IS",
        "ISNULL",
        "JOIN",
        "LEADING",
        "LEFT",
        "LIKE",
        "LIMIT",
        "LOCALTIME",
        "LOCALTIMESTAMP",
        "NEW",
        "NOT",
        "NOTNULL",
        "NULL",
        "OFF",
        "OFFSET",
        "OLD",
        "ON",
        "ONLY",
        "OR",
        "ORDER",
        "OUTER",
        "OVERLAPS",
        "PLACING",
        "PRIMARY",
        "REFERENCES",
        "RIGHT",
        "SELECT",
        "SESSION_USER",
        "SIMILAR",
        "SOME",
        "TABLE",
        "THEN",
        "TO",
        "TRAILING",
        "TRUE",
        "UNION",
        "UNIQUE",
        "USER",
        "USING",
        "VERBOSE",
        "WHEN",
        "WHERE"
    ], StringComparer.OrdinalIgnoreCase);

    protected override bool SupportsIndexInclude => true;

    // PostgreSQL only has virtual generated columns from v18, so they're always stored
    protected override string GetGeneratedColumnDefinition(FieldDefinition fieldDef)
    {
        var columnType = this.GetFieldTypeDefinition(fieldDef);
        return $"{this.GetQuotedColumnName(fieldDef)} {columnType} GENERATED ALWAYS AS " +
               $"({this.ResolveColumnRefs(fieldDef.ModelDef, fieldDef.ComputeExpression)}) STORED";
    }

    public override List<string> ToCreateCommentStatements(Type tableType)
    {
        var to = new List<string>();
        var modelDef = GetModel(tableType);
        var table = this.GetQuotedTableName(modelDef);
        if (!string.IsNullOrEmpty(modelDef.Description))
        {
            to.Add($"COMMENT ON TABLE {table} IS {this.GetQuotedValue(modelDef.Description)}");
        }

        foreach (var fieldDef in modelDef.FieldDefinitions)
        {
            if (string.IsNullOrEmpty(fieldDef.Description) || fieldDef.ShouldSkipCreate() || fieldDef.IsRowVersion)
            {
                continue;
            }

            to.Add($"COMMENT ON COLUMN {table}.{this.GetQuotedColumnName(fieldDef)} IS {this.GetQuotedValue(fieldDef.Description)}");
        }
        return to;
    }

    /// <summary>
    /// Gets the column definition.
    /// </summary>
    /// <param name="fieldDef">The field definition.</param>
    /// <returns>System.String.</returns>
    public override string GetColumnDefinition(FieldDefinition fieldDef)
    {
        if (fieldDef.IsRowVersion)
        {
            return null;
        }

        if (fieldDef.IsGenerated)
        {
            return this.GetGeneratedColumnDefinition(fieldDef);
        }

        string fieldDefinition = null;

        if (fieldDef.CustomFieldDefinition != null)
        {
            fieldDefinition = this.ResolveFragment(fieldDef.CustomFieldDefinition);
        }
        else
        {
            if (fieldDef.AutoIncrement)
            {
                if (fieldDef.ColumnType == typeof(long))
                {
                    fieldDefinition = "bigserial";
                }
                else if (fieldDef.ColumnType == typeof(int))
                {
                    fieldDefinition = "serial";
                }
            }
            else
            {
                fieldDefinition = this.GetFieldTypeDefinition(fieldDef);
            }
        }

        var sql = StringBuilderCache.Allocate();
        sql.Append($"{this.GetQuotedColumnName(fieldDef)} {fieldDefinition}");

        if (fieldDef.IsSinglePrimaryKey)
        {
            sql.Append(" PRIMARY KEY");
        }
        else
        {
            sql.Append(fieldDef.IsNullable ? " NULL" : " NOT NULL");
        }

        if (fieldDef.IsUniqueConstraint)
        {
            sql.Append(" UNIQUE");
        }

        var defaultValue = this.GetDefaultValue(fieldDef);
        if (!string.IsNullOrEmpty(defaultValue))
        {
            if (fieldDef.ColumnType == typeof(bool))
            {
                sql.AppendFormat(this.DefaultValueFormat, IsTrueDefault(defaultValue) ? "TRUE" : "FALSE");
            }
            else
            {
                sql.AppendFormat(this.DefaultValueFormat, defaultValue);
            }
        }

        var definition = StringBuilderCache.ReturnAndFree(sql);
        return definition;
    }

    /// <summary>
    /// Gets the column definition.
    /// </summary>
    /// <param name="fieldDef">The field definition.</param>
    /// <param name="modelDef">The model definition.</param>
    /// <returns>System.String.</returns>
    public override string GetColumnDefinition(FieldDefinition fieldDef, ModelDefinition modelDef)
    {
        if (fieldDef.IsGenerated)
        {
            return this.GetGeneratedColumnDefinition(fieldDef);
        }

        string fieldDefinition = null;

        if (fieldDef.CustomFieldDefinition != null)
        {
            fieldDefinition = this.ResolveFragment(fieldDef.CustomFieldDefinition);
        }
        else
        {
            if (fieldDef.AutoIncrement)
            {
                if (fieldDef.ColumnType == typeof(long))
                {
                    fieldDefinition = "bigserial";
                }
                else if (fieldDef.ColumnType == typeof(int))
                {
                    fieldDefinition = "serial";
                }
            }
            else
            {
                fieldDefinition = this.GetFieldTypeDefinition(fieldDef);
            }
        }

        var sql = StringBuilderCache.Allocate();
        sql.Append($"{this.GetQuotedColumnName(fieldDef)} {fieldDefinition}");

        // Check for Composite PrimaryKey First
        if (modelDef.CompositePrimaryKeys.Count != 0)
        {
            sql.Append(fieldDef.IsNullable ? " NULL" : " NOT NULL");
        }
        else
        {
            if (fieldDef.IsPrimaryKey)
            {
                sql.Append(" PRIMARY KEY");
                if (fieldDef.AutoIncrement)
                {
                    sql.Append(' ').Append(this.AutoIncrementDefinition);
                }
            }
            else
            {
                sql.Append(fieldDef.IsNullable ? " NULL" : " NOT NULL");
            }
        }

        if (fieldDef.IsUniqueConstraint)
        {
            sql.Append(" UNIQUE");
        }

        var defaultValue = this.GetDefaultValue(fieldDef);
        if (!string.IsNullOrEmpty(defaultValue))
        {
            if (fieldDef.ColumnType == typeof(bool))
            {
                sql.AppendFormat(this.DefaultValueFormat, IsTrueDefault(defaultValue) ? "TRUE" : "FALSE");
            }
            else
            {
                sql.AppendFormat(this.DefaultValueFormat, defaultValue);
            }
        }

        return StringBuilderCache.ReturnAndFree(sql);
    }

    /// <summary>
    /// Converts to createtablestatement.
    /// </summary>
    /// <param name="tableType">Type of the table.</param>
    /// <returns>System.String.</returns>
    public override string ToCreateTableStatement(Type tableType)
    {
        var sbColumns = StringBuilderCache.Allocate();
        var sbConstraints = StringBuilderCacheAlt.Allocate();

        var modelDef = GetModel(tableType);

        foreach (var fieldDef in this.CreateTableFieldsStrategy(modelDef))
        {
            if (fieldDef.ShouldSkipCreate())
            {
                continue;
            }

            var columnDefinition = this.GetColumnDefinition(fieldDef, modelDef);

            if (columnDefinition == null)
            {
                continue;
            }

            if (sbColumns.Length != 0)
            {
                sbColumns.Append(", \n  ");
            }

            sbColumns.Append(columnDefinition);

            var sqlConstraint = this.GetCheckConstraint(modelDef, fieldDef);
            if (sqlConstraint != null)
            {
                sbConstraints.Append(",\n" + sqlConstraint);
            }

            if (fieldDef.ForeignKey == null || OrmLiteConfig.SkipForeignKeys)
            {
                continue;
            }

            var refModelDef = GetModel(fieldDef.ForeignKey.ReferenceType);
            sbConstraints.Append(
                $", \n\n  CONSTRAINT {this.GetQuotedName(fieldDef.ForeignKey.GetForeignKeyName(modelDef, refModelDef, this.NamingStrategy, fieldDef))} " +
                $"FOREIGN KEY ({this.GetQuotedColumnName(fieldDef)}) " +
                $"REFERENCES {this.GetQuotedTableName(refModelDef)} ({this.GetQuotedColumnName(refModelDef.PrimaryKey)})");

            sbConstraints.Append(this.GetForeignKeyOnDeleteClause(fieldDef.ForeignKey));
            sbConstraints.Append(this.GetForeignKeyOnUpdateClause(fieldDef.ForeignKey));
        }

        var uniqueConstraints = this.GetUniqueConstraints(modelDef);
        if (uniqueConstraints != null)
        {
            sbConstraints.Append(",\n" + uniqueConstraints);
        }

        if (modelDef.CompositePrimaryKeys.Count != 0)
        {
            sbConstraints.Append(",\n");

            var primaryKeyName = $"{this.NamingStrategy.GetTableName(modelDef)}_pkey";

            sbConstraints.Append($" CONSTRAINT {primaryKeyName} PRIMARY KEY (");

            sbConstraints.Append(
                modelDef.CompositePrimaryKeys[0].FieldNames.Map(f => modelDef.GetQuotedName(f, this))
                    .Join(","));

            sbConstraints.Append(") ");
        }

        var sql =
            $"CREATE TABLE {this.GetQuotedTableName(modelDef)} \n(\n  {StringBuilderCache.ReturnAndFree(sbColumns)}{StringBuilderCacheAlt.ReturnAndFree(sbConstraints)} \n); \n";

        return sql;
    }

    /// <summary>
    /// Gets the automatic identifier default value.
    /// </summary>
    /// <param name="fieldDef">The field definition.</param>
    /// <returns>System.String.</returns>
    public override string GetAutoIdDefaultValue(FieldDefinition fieldDef)
    {
        return fieldDef.FieldType == typeof(Guid)
            ? this.AutoIdGuidFunction
            : null;
    }

    /// <summary>
    /// The query that returns the query plan of the SQL
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="sql">The SQL.</param>
    /// <param name="analyze">if set to <c>true</c> [analyze].</param>
    /// <returns>ExplainQuery.</returns>
    public override ExplainQuery ToExplainQuery(IDbConnection db, string sql, bool analyze) =>
        new() { Sql = (analyze ? "EXPLAIN ANALYZE " : "EXPLAIN ") + sql };

    /// <summary>
    /// Converts to returning statement.
    /// </summary>
    /// <param name="sql">The SQL.</param>
    /// <param name="modelDef">The model definition.</param>
    /// <param name="isDelete">if set to <c>true</c> [is delete].</param>
    /// <param name="returnFields">The fields to return, or null for all fields.</param>
    /// <returns>System.String.</returns>
    public override string ToReturningStatement(string sql, ModelDefinition modelDef, bool isDelete, ICollection<FieldDefinition> returnFields = null) =>
        sql.TrimEnd().TrimEnd(';') + " RETURNING " + this.GetReturningColumns(modelDef, returnFields);

    /// <summary>
    /// Determines whether [is full select statement] [the specified SQL].
    /// </summary>
    /// <param name="sql">The SQL.</param>
    /// <returns><c>true</c> if [is full select statement] [the specified SQL]; otherwise, <c>false</c>.</returns>
    public override bool IsFullSelectStatement(string sql)
    {
        sql = sql?.TrimStart();
        if (string.IsNullOrEmpty(sql))
        {
            return false;
        }

        return sql.StartsWith("SELECT", StringComparison.OrdinalIgnoreCase) ||
               sql.StartsWith("WITH ", StringComparison.OrdinalIgnoreCase);
    }

    public override void BulkInsert<T>(IDbConnection db, IEnumerable<T> objs, BulkInsertConfig config = null)
    {
        config ??= new();
        if (config.Mode == BulkInsertMode.Sql)
        {
            base.BulkInsert(db, objs, config);
            return;
        }

        var pgConn = (NpgsqlConnection)db.ToDbConnection();
        var fieldDefs = this.GetBinaryImportFieldDefinitions<T>(config);
        using var writer = pgConn.BeginBinaryImport(this.ToBinaryImportCommand<T>(fieldDefs));

        foreach (var obj in objs)
        {
            writer.StartRow();
            foreach (var fieldDef in fieldDefs)
            {
                var dbValue = this.ToBinaryImportValue(fieldDef, obj, out var dbType);
                try
                {
                    if (dbValue == null)
                    {
                        writer.WriteNull();
                    }
                    else
                    {
                        writer.Write(dbValue, dbType);
                    }
                }
                catch (Exception e)
                {
                    LogManager.GetLogger(this.GetType()).Error(e.Message, e);
                    throw;
                }
            }
        }
        writer.Complete();
    }

    public async override Task BulkInsertAsync<T>(IDbConnection db, IEnumerable<T> objs, BulkInsertConfig config = null, CancellationToken token = default)
    {
        config ??= new();
        if (config.Mode == BulkInsertMode.Sql)
        {
            await base.BulkInsertAsync(db, objs, config, token).ConfigAwait();
            return;
        }

        var pgConn = (NpgsqlConnection)db.ToDbConnection();
        var fieldDefs = this.GetBinaryImportFieldDefinitions<T>(config);
        await using var writer = await pgConn.BeginBinaryImportAsync(this.ToBinaryImportCommand<T>(fieldDefs), token).ConfigAwait();

        foreach (var obj in objs)
        {
            await writer.StartRowAsync(token).ConfigAwait();
            foreach (var fieldDef in fieldDefs)
            {
                var dbValue = this.ToBinaryImportValue(fieldDef, obj, out var dbType);
                try
                {
                    if (dbValue == null)
                    {
                        await writer.WriteNullAsync(token).ConfigAwait();
                    }
                    else
                    {
                        await writer.WriteAsync(dbValue, dbType, token).ConfigAwait();
                    }
                }
                catch (Exception e)
                {
                    LogManager.GetLogger(this.GetType()).Error(e.Message, e);
                    throw;
                }
            }
        }
        await writer.CompleteAsync(token).ConfigureAwait(false);
    }

    protected override string ToBulkUpsertStatement(ModelDefinition modelDef, string stagingTable,
        List<FieldDefinition> insertFieldDefs, List<FieldDefinition> updateFieldDefs)
    {
        var conflictAction = updateFieldDefs.Count == 0
            ? "DO NOTHING"
            : "DO UPDATE SET " + updateFieldDefs.Map(x =>
                GetQuotedColumnName(x) + "=" + GetBulkUpsertValue(x.CustomUpdate, "EXCLUDED." + GetQuotedColumnName(x))).Join(", ");

        return $"{this.GetBulkUpsertInsertSql(modelDef, stagingTable, insertFieldDefs)} " +
               $"ON CONFLICT ({this.GetQuotedColumnName(modelDef.PrimaryKey)}) {conflictAction}";
    }

    // Rows are loaded with COPY
    protected override void BulkLoad<T>(IDbConnection db, string quotedTable, List<FieldDefinition> fieldDefs, IEnumerable<T> rows, BulkInsertConfig config)
    {
        if (config.Mode == BulkInsertMode.Sql)
        {
            base.BulkLoad(db, quotedTable, fieldDefs, rows, config);
            return;
        }

        var pgConn = (NpgsqlConnection)db.ToDbConnection();
        using var writer = pgConn.BeginBinaryImport(this.ToBinaryImportCommand(quotedTable, fieldDefs));
        foreach (var row in rows)
        {
            writer.StartRow();
            foreach (var fieldDef in fieldDefs)
            {
                var dbValue = this.ToBinaryImportDbValue(fieldDef, this.GetBulkLoadValue(fieldDef, row), out var dbType);
                if (dbValue == null)
                {
                    writer.WriteNull();
                }
                else
                {
                    writer.Write(dbValue, dbType);
                }
            }
        }
        writer.Complete();
    }

    protected async override Task BulkLoadAsync<T>(IDbConnection db, string quotedTable, List<FieldDefinition> fieldDefs, IEnumerable<T> rows, BulkInsertConfig config, CancellationToken token)
    {
        if (config.Mode == BulkInsertMode.Sql)
        {
            await base.BulkLoadAsync(db, quotedTable, fieldDefs, rows, config, token).ConfigAwait();
            return;
        }

        var pgConn = (NpgsqlConnection)db.ToDbConnection();
        await using var writer = await pgConn.BeginBinaryImportAsync(this.ToBinaryImportCommand(quotedTable, fieldDefs), token).ConfigAwait();
        foreach (var row in rows)
        {
            await writer.StartRowAsync(token).ConfigAwait();
            foreach (var fieldDef in fieldDefs)
            {
                var dbValue = this.ToBinaryImportDbValue(fieldDef, this.GetBulkLoadValue(fieldDef, row), out var dbType);
                if (dbValue == null)
                {
                    await writer.WriteNullAsync(token).ConfigAwait();
                }
                else
                {
                    await writer.WriteAsync(dbValue, dbType, token).ConfigAwait();
                }
            }
        }
        await writer.CompleteAsync(token).ConfigureAwait(false);
    }

    private List<FieldDefinition> GetBinaryImportFieldDefinitions<T>(BulkInsertConfig config) =>
    [
        .. this.GetInsertFieldDefinitions(ModelDefinition<T>.Definition, insertFields: config.InsertFields)
            .Where(x => !this.ShouldSkipInsert(x) || x.AutoId)
    ];

    private string ToBinaryImportCommand<T>(List<FieldDefinition> fieldDefs) =>
        this.ToBinaryImportCommand(this.GetQuotedTableName(ModelDefinition<T>.Definition), fieldDefs);

    private string ToBinaryImportCommand(string quotedTable, List<FieldDefinition> fieldDefs) =>
        $"COPY {quotedTable} ({string.Join(",", fieldDefs.Select(x => this.GetQuotedColumnName(x)))}) FROM STDIN (FORMAT BINARY)";

    private object ToBinaryImportValue(FieldDefinition fieldDef, object obj, out NpgsqlDbType dbType)
    {
        var value = fieldDef.AutoId
            ? this.GetInsertDefaultValue(fieldDef)
            : fieldDef.GetValue(obj);
        return this.ToBinaryImportDbValue(fieldDef, value, out dbType);
    }

    private object ToBinaryImportDbValue(FieldDefinition fieldDef, object value, out NpgsqlDbType dbType)
    {
        dbType = default;

        var converter = this.GetConverterBestMatch(fieldDef)
            ?? throw new NotSupportedException($"No converter found for {fieldDef.FieldType.Name}");
        var dbValue = converter.ToDbValue(fieldDef.FieldType, value);
        if (dbValue is null or DBNull)
        {
            return null;
        }

        if (dbValue is float f)
        {
            dbValue = (double)f;
        }

        dbType = this.GetNpgsqlDbType(fieldDef);
        if (dbType == NpgsqlDbType.Text && dbValue is not string && dbValue is not char)
        {
            dbValue = this.StringSerializer.SerializeToString(dbValue);
        }

        return dbValue;
    }

    /// <summary>
    /// Gets the type of the NPGSQL database.
    /// </summary>
    /// <param name="fieldDef">The field definition.</param>
    /// <returns>NpgsqlTypes.NpgsqlDbType.</returns>
    public NpgsqlDbType GetNpgsqlDbType(FieldDefinition fieldDef)
    {
        var converter = this.GetConverterBestMatch(fieldDef);

        var columnDef = fieldDef.CustomFieldDefinition ?? converter.ColumnDefinition;
        var dbType = converter.DbType;
        if (converter is ServiceStack.OrmLite.Converters.EnumConverter)
        {
            dbType = DbType.String;

            if (fieldDef.TreatAsType == typeof(int))
            {
                dbType = DbType.Int32;
            }
            else if (fieldDef.TreatAsType == typeof(long))
            {
                dbType = DbType.Int64;
            }
        }
        return columnDef switch
        {
            "json" => NpgsqlDbType.Json,
            "jsonb" => NpgsqlDbType.Jsonb,
            "hstore" => NpgsqlDbType.Hstore,
            "text[]" => NpgsqlDbType.Array | NpgsqlDbType.Text,
            "short[]" => NpgsqlDbType.Array | NpgsqlDbType.Smallint,
            "integer[]" => NpgsqlDbType.Array | NpgsqlDbType.Integer,
            "bigint[]" => NpgsqlDbType.Array | NpgsqlDbType.Bigint,
            "real[]" => NpgsqlDbType.Array | NpgsqlDbType.Real,
            "double precision[]" => NpgsqlDbType.Array | NpgsqlDbType.Double,
            "double numeric[]" => NpgsqlDbType.Array | NpgsqlDbType.Numeric,
            "timestamp[]" => NpgsqlDbType.Array | NpgsqlDbType.Timestamp,
            "timestamp with time zone[]" => NpgsqlDbType.Array | NpgsqlDbType.TimestampTz,
            _ => dbType switch
            {
                DbType.Boolean => NpgsqlDbType.Boolean,
                DbType.SByte => NpgsqlDbType.Smallint,
                DbType.UInt16 => NpgsqlDbType.Smallint,
                DbType.Byte => NpgsqlDbType.Integer,
                DbType.Int16 => NpgsqlDbType.Integer,
                DbType.Int32 => NpgsqlDbType.Integer,
                DbType.UInt32 => NpgsqlDbType.Integer,
                DbType.Int64 => NpgsqlDbType.Bigint,
                DbType.UInt64 => NpgsqlDbType.Bigint,
                DbType.Single => NpgsqlDbType.Double,
                DbType.Double => NpgsqlDbType.Double,
                DbType.Decimal => NpgsqlDbType.Numeric,
                DbType.VarNumeric => NpgsqlDbType.Numeric,
                DbType.Currency => NpgsqlDbType.Money,
                DbType.Guid => NpgsqlDbType.Uuid,
                DbType.String => NpgsqlDbType.Text,
                DbType.AnsiString => NpgsqlDbType.Text,
                DbType.StringFixedLength => NpgsqlDbType.Text,
                DbType.AnsiStringFixedLength => NpgsqlDbType.Text,
                DbType.Xml => NpgsqlDbType.Text,
                DbType.Object => NpgsqlDbType.Text,
                DbType.Binary => NpgsqlDbType.Bytea,
                DbType.DateTime => NpgsqlDbType.TimestampTz,
                DbType.DateTimeOffset => NpgsqlDbType.TimestampTz,
                DbType.DateTime2 => NpgsqlDbType.Timestamp,
                DbType.Date => NpgsqlDbType.Date,
                DbType.Time => NpgsqlDbType.Time,
                _ => throw new AggregateException($"Unknown NpgsqlDbType for {fieldDef.FieldType} {fieldDef.Name}")
            }
        };
    }

    /// <summary>
    /// Shoulds the skip insert.
    /// </summary>
    /// <param name="fieldDef">The field definition.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    protected override bool ShouldSkipInsert(FieldDefinition fieldDef)
    {
        return fieldDef.ShouldSkipInsert() || fieldDef.AutoId;
    }

    /// <summary>
    /// Shoulds the return on insert.
    /// </summary>
    /// <param name="modelDef">The model definition.</param>
    /// <param name="fieldDef">The field definition.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    protected virtual bool ShouldReturnOnInsert(ModelDefinition modelDef, FieldDefinition fieldDef)
    {
        return fieldDef.ReturnOnInsert ||
               fieldDef.IsPrimaryKey && fieldDef.AutoIncrement && this.HasInsertReturnValues(modelDef) ||
               fieldDef.AutoId;
    }

    /// <summary>
    /// Determines whether [has insert return values] [the specified model definition].
    /// </summary>
    /// <param name="modelDef">The model definition.</param>
    /// <returns><c>true</c> if [has insert return values] [the specified model definition]; otherwise, <c>false</c>.</returns>
    public override bool HasInsertReturnValues(ModelDefinition modelDef)
    {
        return modelDef.FieldDefinitions.Any(x => x.ReturnOnInsert || x.AutoId && x.FieldType == typeof(Guid));
    }

    /// <summary>
    /// Prepares the parameterized insert statement.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="cmd">The command.</param>
    /// <param name="insertFields">The insert fields.</param>
    /// <param name="shouldInclude">The should include.</param>
    public override void PrepareParameterizedInsertStatement<T>(IDbCommand cmd, ICollection<string> insertFields = null,
        Func<FieldDefinition, bool> shouldInclude = null)
    {
        var sbColumnNames = StringBuilderCache.Allocate();
        var sbColumnValues = StringBuilderCacheAlt.Allocate();
        var sbReturningColumns = StringBuilderCacheAlt.Allocate();
        var modelDef = OrmLiteUtils.GetModelDefinition(typeof(T));

        cmd.Parameters.Clear();

        var fieldDefs = this.GetInsertFieldDefinitions(modelDef, insertFields);
        foreach (var fieldDef in fieldDefs)
        {
            if (this.ShouldReturnOnInsert(modelDef, fieldDef))
            {
                sbReturningColumns.Append(sbReturningColumns.Length == 0 ? " RETURNING " : ",");
                var colName = fieldDef.IsRowVersion ? $"{RowVersionColumnName} AS {this.GetQuotedColumnName(fieldDef)}" : this.GetQuotedColumnName(fieldDef);
                sbReturningColumns.Append(colName);
            }

            if (this.ShouldSkipInsert(fieldDef) && !fieldDef.AutoId
                                                && shouldInclude?.Invoke(fieldDef) != true)
            {
                continue;
            }

            if (sbColumnNames.Length > 0)
            {
                sbColumnNames.Append(',');
            }

            if (sbColumnValues.Length > 0)
            {
                sbColumnValues.Append(',');
            }

            try
            {
                sbColumnNames.Append(this.GetQuotedColumnName(fieldDef));

                sbColumnValues.Append(this.GetParam(this.SanitizeFieldNameForParamName(fieldDef.FieldName),
                    fieldDef.CustomInsert));
                this.AddParameter(cmd, fieldDef);
            }
            catch (Exception ex)
            {
                Log.Error("ERROR in PrepareParameterizedInsertStatement(): " + ex.Message, ex);
                throw;
            }
        }

        foreach (var fieldDef in modelDef.AutoIdFields)
        {
            // need to include any AutoId fields that weren't included
            if (fieldDefs.Contains(fieldDef))
            {
                continue;
            }

            sbReturningColumns.Append(sbReturningColumns.Length == 0 ? " RETURNING " : ",");
            sbReturningColumns.Append(this.GetQuotedColumnName(fieldDef));
        }

        var strReturning = StringBuilderCacheAlt.ReturnAndFree(sbReturningColumns);
        cmd.CommandText = sbColumnNames.Length > 0
            ? $"INSERT INTO {this.GetQuotedTableName(modelDef)} ({StringBuilderCache.ReturnAndFree(sbColumnNames)}) " +
              $"VALUES ({StringBuilderCacheAlt.ReturnAndFree(sbColumnValues)}){strReturning}"
            : $"INSERT INTO {this.GetQuotedTableName(modelDef)} DEFAULT VALUES{strReturning}";
    }

    public override bool SupportsUpsert => true;

    public override string ToUpsertReturningStatement(string sql, ModelDefinition modelDef, ICollection<FieldDefinition> returnFields = null) =>
        this.ToReturningStatement(sql, modelDef, isDelete: false, returnFields);

    public override void PrepareParameterizedUpsertStatement<T>(IDbCommand cmd,
        ICollection<string> insertFields = null, ICollection<string> updateOnly = null)
    {
        this.PrepareUpsertFields<T>(cmd, insertFields, updateOnly,
            out var modelDef, out var insertFieldDefs, out var updateFieldDefs);

        var conflictTarget = this.GetQuotedColumnName(modelDef.PrimaryKey);
        var conflictAction = updateFieldDefs.Count == 0
            ? "DO NOTHING"
            : "DO UPDATE SET " + this.GetUpsertUpdateSql(updateFieldDefs);

        // the values are parameters, only the quoted names of the table and columns are part of the statement
#pragma warning disable S2077
        cmd.CommandText = $"{this.GetUpsertInsertSql(modelDef, insertFieldDefs)} " +
                          $"ON CONFLICT ({conflictTarget}) {conflictAction}";
#pragma warning restore S2077
    }

    // Convert xmin into an integer so it can be used in comparisons
    /// <summary>
    /// The row version field comparer
    /// </summary>
    public const string RowVersionFieldComparer = "int8in(xidout(xmin))";

    public const string RowVersionColumnName = "xmin";

    /// <summary>
    /// Gets the row version select column.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <param name="tablePrefix">The table prefix.</param>
    /// <returns>SelectItem.</returns>
    public override SelectItem GetRowVersionSelectColumn(FieldDefinition field, string tablePrefix = null)
    {
        return new SelectItemColumn(this, RowVersionColumnName, field.FieldName, tablePrefix);
    }

    /// <summary>
    /// Gets the row version column.
    /// </summary>
    /// <param name="field">The field.</param>
    /// <param name="tablePrefix">The table prefix.</param>
    /// <returns>System.String.</returns>
    public override string GetRowVersionColumn(FieldDefinition field, string tablePrefix = null)
    {
        return RowVersionFieldComparer;
    }

    /// <summary>
    /// Appends the field condition.
    /// </summary>
    /// <param name="sqlFilter">The SQL filter.</param>
    /// <param name="fieldDef">The field definition.</param>
    /// <param name="cmd">The command.</param>
    public override void AppendFieldCondition(StringBuilder sqlFilter, FieldDefinition fieldDef, IDbCommand cmd)
    {
        var columnName = fieldDef.IsRowVersion
            ? RowVersionFieldComparer
            : this.GetQuotedColumnName(fieldDef);

        sqlFilter
            .Append(columnName)
            .Append('=')
            .Append(this.GetParam(this.SanitizeFieldNameForParamName(fieldDef.FieldName)));

        this.AddParameter(cmd, fieldDef);
    }

    /// <summary>
    /// Creates the connection.
    /// </summary>
    /// <param name="connectionString">The connection string.</param>
    /// <param name="options">The options.</param>
    /// <returns>IDbConnection.</returns>
    public override IDbConnection CreateConnection(string connectionString, Dictionary<string, string> options)
    {
        return new NpgsqlConnection(connectionString);
    }

    /// <summary>
    /// SQLs the expression.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns>SqlExpression&lt;T&gt;.</returns>
    public override SqlExpression<T> SqlExpression<T>()
    {
        return new PostgreSqlExpression<T>(this);
    }

    /// <summary>
    /// Creates the parameter.
    /// </summary>
    /// <returns>IDbDataParameter.</returns>
    public override IDbDataParameter CreateParam()
    {
        return new NpgsqlParameter();
    }

    /// <summary>
    /// Converts to tablenamesstatement.
    /// </summary>
    /// <param name="schema">The schema.</param>
    /// <returns>System.String.</returns>
    public override string ToTableNamesStatement(string schema)
    {
        var sql = "SELECT TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE='BASE TABLE'";

        var schemaName = schema != null
            ? this.NamingStrategy.GetSchemaName(schema)
            : "public";
        return sql + " AND table_schema = {0}".SqlFmt(this, schemaName);
    }

    /// <summary>
    /// Return table, row count SQL for listing all tables with their row counts
    /// </summary>
    /// <param name="live">If true returns live current row counts of each table (slower), otherwise returns cached row counts from RDBMS table stats</param>
    /// <param name="schema">The table schema if any</param>
    /// <returns>System.String.</returns>
    public override string ToTableNamesWithRowCountsStatement(bool live, string schema)
    {
        var schemaName = schema != null
            ? this.NamingStrategy.GetSchemaName(schema)
            : "public";
        return live
            ? null
            : "SELECT relname, reltuples FROM pg_class JOIN pg_catalog.pg_namespace n ON n.oid = pg_class.relnamespace WHERE relkind = 'r' AND nspname = {0}"
                .SqlFmt(this, schemaName);
    }

    public override List<string> GetTableIndexNames(IDbConnection db, TableRef tableRef)
    {
        var schema = this.GetSchemaName(tableRef);
        var sql = "SELECT indexname FROM pg_indexes WHERE lower(tablename) = {0}".SqlFmt(this, this.GetTableNameOnly(tableRef).ToLower())
            + (schema != null
                ? " AND lower(schemaname) = {0}".SqlFmt(this, schema.ToLower())
                : " AND schemaname = current_schema()");
        return db.Column<string>(sql);
    }

    // The key columns of indexes are the first indnkeyatts of their columns, the others are INCLUDE columns
    public override List<IndexSchema> GetTableIndexes(IDbConnection db, TableRef tableRef)
    {
        var schema = this.GetSchemaName(tableRef);
        static string Columns(string where) =>
            "array_to_string(ARRAY(SELECT COALESCE(a.attname, '?') FROM unnest(ix.indkey) WITH ORDINALITY AS k(attnum, ord) " +
            "LEFT JOIN pg_attribute a ON a.attrelid = t.oid AND a.attnum = k.attnum " +
            $"WHERE {where} ORDER BY k.ord), ',')";
        var sql = "SELECT i.relname AS name, ix.indisunique AS is_unique, (ix.indisprimary OR c.oid IS NOT NULL) AS is_constraint, " +
            $"ix.indisprimary AS is_primary_key, {Columns("k.ord <= ix.indnkeyatts")} AS columns, " +
            $"{Columns("k.ord > ix.indnkeyatts")} AS include, pg_get_expr(ix.indpred, ix.indrelid) AS where_condition " +
            "FROM pg_index ix JOIN pg_class i ON i.oid = ix.indexrelid JOIN pg_class t ON t.oid = ix.indrelid " +
            "JOIN pg_namespace n ON n.oid = t.relnamespace " +
            "LEFT JOIN pg_constraint c ON c.conindid = ix.indexrelid AND c.contype IN ('p','u','x') " +
            "WHERE lower(t.relname) = {0}".SqlFmt(this, this.GetTableNameOnly(tableRef).ToLower())
            + (schema != null
                ? " AND lower(n.nspname) = {0}".SqlFmt(this, schema.ToLower())
                : " AND n.nspname = current_schema()");
        return ToIndexSchemas(db.SqlList<Dictionary<string, object>>(sql));
    }

    // Strings are cast to their column's type, e.g. 'a'::character varying, which isn't a difference from text
    private readonly static Regex StringCastRegex = new(@"'::(character varying|text|bpchar|character)\b",
        RegexOptions.Compiled, TimeSpan.FromSeconds(1));

    /// <summary>
    /// The columns of a table: Npgsql reads the nullability and the keys of the KeyInfo of GetTableColumns() with a
    /// second connection (a clone of this one), which waits for the locks of this connection's transaction until the
    /// command times out, e.g. after an ALTER TABLE of the table in a migration. They are read from the catalog with
    /// this connection instead.
    /// </summary>
    /// <param name="db">The connection, its transaction is used.</param>
    /// <param name="quotedTable">The quoted name of the table.</param>
    /// <returns>The columns.</returns>
    public override ColumnSchema[] GetSchemaColumns(IDbConnection db, string quotedTable)
    {
        var columns = ReadSchemaColumns(db, $"SELECT * FROM {quotedTable} WHERE 1=0", CommandBehavior.SchemaOnly);
        var info = db.SqlList<Dictionary<string, object>>(
            ("SELECT a.attname AS name, a.attnotnull AS not_null, EXISTS (SELECT 1 FROM pg_index i " +
             "WHERE i.indrelid = a.attrelid AND i.indisprimary AND a.attnum = ANY(i.indkey)) AS is_key " +
             "FROM pg_attribute a WHERE a.attrelid = {0}::regclass AND a.attnum > 0 AND NOT a.attisdropped")
            .SqlFmt(this, quotedTable))
            .ToDictionary(row => (string)row["name"], StringComparer.Ordinal);
        foreach (var column in columns)
        {
            if (info.TryGetValue(column.ColumnName, out var row))
            {
                column.AllowDBNull = !(bool)row["not_null"];
                column.IsKey = (bool)row["is_key"];
            }
        }
        return columns;
    }

    public override Dictionary<string, string> GetColumnDefaults(IDbConnection db, string quotedTable)
    {
        var defaults = ToColumnDefaults(db.SqlList<Dictionary<string, object>>(
            ("SELECT a.attname AS name, pg_get_expr(d.adbin, d.adrelid) AS value FROM pg_attribute a " +
             "LEFT JOIN pg_attrdef d ON d.adrelid = a.attrelid AND d.adnum = a.attnum " +
             "WHERE a.attrelid = {0}::regclass AND a.attnum > 0 AND NOT a.attisdropped").SqlFmt(this, quotedTable)));
        foreach (var name in defaults.Keys.ToList())
        {
            if (defaults[name] != null)
            {
                defaults[name] = StringCastRegex.Replace(defaults[name], "'");
            }
        }
        return defaults;
    }

    private readonly static Regex TextSearchConfigRegex = new(@"^[A-Za-z_][A-Za-z0-9_]*$", RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    // The text search configuration, 'simple' by default, which indexes words as they're written
    private string FullTextConfig(ModelDefinition modelDef)
    {
        var language = modelDef.FullTextIndex?.Language ?? "simple";
        if (!TextSearchConfigRegex.IsMatch(language))
        {
            throw new ArgumentException($"'{language}' isn't the name of a PostgreSQL text search configuration");
        }

        return this.GetQuotedValue(language.ToLowerInvariant());
    }

    // The tsvector of the columns, which queries use the same expression as the index for it to be used
    private string ToTsVector(ModelDefinition modelDef, List<string> columns) =>
        $"to_tsvector({this.FullTextConfig(modelDef)}, {columns.Map(x => $"coalesce({x},'')").Join(" || ' ' || ")})";

    public override List<string> ToCreateFullTextIndexStatements(ModelDefinition modelDef) => [
        $"CREATE INDEX IF NOT EXISTS {this.GetQuotedName(this.GetFullTextIndexName(modelDef))} ON {this.GetQuotedTableName(modelDef)} " +
        $"USING GIN ({this.ToTsVector(modelDef, this.GetFullTextColumnNames(modelDef))});",
    ];

    public override List<string> ToDropFullTextIndexStatements(ModelDefinition modelDef)
    {
        var schema = this.GetSchemaName(new TableRef(modelDef));
        var name = this.GetQuotedName(this.GetFullTextIndexName(modelDef));
        return [$"DROP INDEX IF EXISTS {(schema != null ? this.GetQuotedName(schema) + "." : "")}{name};"];
    }

    public override bool SupportsFullTextSearch(IDbConnection db) => true;

    public override bool HasFullTextIndex(IDbConnection db, ModelDefinition modelDef) =>
        this.GetTableIndexNames(db, new TableRef(modelDef)).Any(x => x.EqualsIgnoreCase(this.GetFullTextIndexName(modelDef)));

    // Words are prefixes of the words they match, e.g. data:*, and a phrase's words follow each other
    public override List<string> ToFullTextSearch(List<FullTextTerm> terms) => [
        terms.Map(x => x.IsPhrase ? "(" + x.Words.Join(" <-> ") + ")" : x.Words[0] + ":*").Join(" & "),
    ];

    public override string ToFullTextMatch(FullTextColumns columns, List<string> parameters) =>
        $"{this.ToTsVector(columns.ModelDef, columns.Columns)} @@ to_tsquery({this.FullTextConfig(columns.ModelDef)}, {parameters[0]})";

    public override string ToFullTextRank(FullTextColumns columns, List<string> parameters) =>
        $"ts_rank_cd({this.ToTsVector(columns.ModelDef, columns.Columns)}, to_tsquery({this.FullTextConfig(columns.ModelDef)}, {parameters[0]}))";

    public override List<string> GetModelIndexConditions(IDbConnection db, List<FieldDefinition> fieldDefs,
        List<IndexSchema> indexes) => this.ReadModelIndexConditions(db, fieldDefs, indexes, tempTable => ToColumnDefaults(
            db.SqlList<Dictionary<string, object>>(
                ("SELECT i.relname AS name, pg_get_expr(ix.indpred, ix.indrelid) AS value FROM pg_index ix " +
                 "JOIN pg_class i ON i.oid = ix.indexrelid WHERE ix.indrelid = {0}::regclass").SqlFmt(this, tempTable))));

    public override List<CheckConstraintSchema> GetCheckConstraints(IDbConnection db, string quotedTable)
    {
        var checks = ToCheckConstraintSchemas(db.SqlList<Dictionary<string, object>>(
            ("SELECT conname AS name, pg_get_constraintdef(oid) AS condition FROM pg_constraint " +
             "WHERE conrelid = {0}::regclass AND contype = 'c'").SqlFmt(this, quotedTable)));
        foreach (var check in checks)
        {
            // CHECK ((qty > 0))
            var condition = check.Condition?.Trim() ?? "";
            if (condition.StartsWith("CHECK", StringComparison.OrdinalIgnoreCase))
            {
                condition = condition.Substring("CHECK".Length).Trim();
            }

            check.Condition = condition;
        }
        return checks;
    }

    public override List<ForeignKeySchema> GetTableForeignKeys(IDbConnection db, TableRef tableRef)
    {
        static string Columns(string keys, string table) =>
            $"array_to_string(ARRAY(SELECT a.attname FROM unnest(c.{keys}) WITH ORDINALITY AS k(attnum, ord) " +
            $"JOIN pg_attribute a ON a.attrelid = c.{table} AND a.attnum = k.attnum ORDER BY k.ord), ',')";
        static string Action(string type) =>
            $"CASE c.{type} WHEN 'c' THEN 'CASCADE' WHEN 'n' THEN 'SET NULL' WHEN 'd' THEN 'SET DEFAULT' " +
            "WHEN 'r' THEN 'RESTRICT' ELSE 'NO ACTION' END";

        var schema = this.GetSchemaName(tableRef);
        var sql = $"SELECT c.conname AS name, {Columns("conkey", "conrelid")} AS columns, rt.relname AS ref_table, " +
            $"{Columns("confkey", "confrelid")} AS ref_columns, {Action("confdeltype")} AS on_delete, " +
            $"{Action("confupdtype")} AS on_update " +
            "FROM pg_constraint c JOIN pg_class t ON t.oid = c.conrelid JOIN pg_namespace n ON n.oid = t.relnamespace " +
            "JOIN pg_class rt ON rt.oid = c.confrelid " +
            "WHERE c.contype = 'f' AND lower(t.relname) = {0}".SqlFmt(this, this.GetTableNameOnly(tableRef).ToLower())
            + (schema != null
                ? " AND lower(n.nspname) = {0}".SqlFmt(this, schema.ToLower())
                : " AND n.nspname = current_schema()");
        return ToForeignKeySchemas(db.SqlList<Dictionary<string, object>>(sql));
    }

    /// <summary>
    /// Doeses the table exist.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <param name="tableName">Name of the table.</param>
    /// <param name="schema">The schema.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    public override bool DoesTableExist(IDbCommand dbCmd, TableRef tableRef)
    {
        var sql = this.DoesTableExistSql(dbCmd, tableRef);
        var result = dbCmd.ExecLongScalar(sql);
        return result > 0;
    }

    /// <summary>
    /// Does table exist as an asynchronous operation.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <param name="tableName">Name of the table.</param>
    /// <param name="schema">The schema.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>A Task&lt;System.Boolean&gt; representing the asynchronous operation.</returns>
    public async override Task<bool> DoesTableExistAsync(IDbCommand dbCmd, TableRef tableRef,
        CancellationToken token = default)
    {
        var sql = this.DoesTableExistSql(dbCmd, tableRef);
        var result = await dbCmd.ExecLongScalarAsync(sql, token);
        return result > 0;
    }

    /// <summary>
    /// Doeses the table exist SQL.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <param name="tableName">Name of the table.</param>
    /// <param name="schema">The schema.</param>
    /// <returns>System.String.</returns>
    private string DoesTableExistSql(IDbCommand dbCmd, TableRef tableRef)
    {
        var tableName = this.GetTableNameOnly(tableRef);
        var schema = this.GetSchemaName(tableRef);

        var sql = !this.Normalize || ReservedWords.Contains(tableName)
            ? "SELECT COUNT(*) FROM pg_class WHERE relname = {0} AND relkind = 'r'".SqlFmt(this, tableName)
            : "SELECT COUNT(*) FROM pg_class WHERE lower(relname) = {0} AND relkind = 'r'".SqlFmt(this, tableName.ToLower());

        var conn = dbCmd.Connection;
        if (conn != null)
        {
            var builder = new NpgsqlConnectionStringBuilder(conn.ConnectionString);
            schema ??= builder.SearchPath ?? "public";

            // If a search path (schema) is specified, and there is only one, then assume the CREATE TABLE directive should apply to that schema.
            if (!string.IsNullOrEmpty(schema) && !schema.Contains(','))
            {
                sql = !this.Normalize || ReservedWords.Contains(schema)
                    ? "SELECT COUNT(*) FROM pg_class JOIN pg_catalog.pg_namespace n ON n.oid = pg_class.relnamespace WHERE relname = {0} AND relkind = 'r' AND nspname = {1}"
                        .SqlFmt(this, tableName, schema)
                    : "SELECT COUNT(*) FROM pg_class JOIN pg_catalog.pg_namespace n ON n.oid = pg_class.relnamespace WHERE lower(relname) = {0} AND relkind = 'r' AND lower(nspname) = {1}"
                        .SqlFmt(this, tableName.ToLower(), schema.ToLower());
            }
        }

        return sql;
    }

    /// <summary>
    /// Gets the schemas.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <returns>List&lt;System.String&gt;.</returns>
    public override List<string> GetSchemas(IDbCommand dbCmd)
    {
        var sql =
            "SELECT DISTINCT TABLE_SCHEMA FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA NOT IN ('information_schema', 'pg_catalog')";
        return dbCmd.SqlColumn<string>(sql);
    }

    /// <summary>
    /// Gets the schema tables.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <returns>Dictionary&lt;System.String, List&lt;System.String&gt;&gt;.</returns>
    public override Dictionary<string, List<string>> GetSchemaTables(IDbCommand dbCmd)
    {
        var sql =
            "SELECT TABLE_SCHEMA, TABLE_NAME FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_SCHEMA NOT IN ('information_schema', 'pg_catalog')";
        return dbCmd.Lookup<string, string>(sql);
    }

    /// <summary>
    /// Doeses the schema exist.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <param name="schemaName">Name of the schema.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    public override bool DoesSchemaExist(IDbCommand dbCmd, string schemaName)
    {
        // the name is escaped by SqlParam
#pragma warning disable S2077
        dbCmd.CommandText =
            $"SELECT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = '{this.NamingStrategy.GetSchemaName(schemaName).SqlParam()}');";
#pragma warning restore S2077
        var query = dbCmd.ExecuteScalar();
        return query as bool? ?? false;
    }

    /// <summary>
    /// Does schema exist as an asynchronous operation.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <param name="schema">Name of the schema.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>A Task&lt;System.Boolean&gt; representing the asynchronous operation.</returns>
    public async override Task<bool> DoesSchemaExistAsync(IDbCommand dbCmd, string schema,
        CancellationToken token = default)
    {
        // the name is escaped by SqlParam
#pragma warning disable S2077
        dbCmd.CommandText =
            $"SELECT EXISTS(SELECT 1 FROM pg_namespace WHERE nspname = '{this.NamingStrategy.GetSchemaName(schema).SqlParam()}');";
#pragma warning restore S2077
        var query = await dbCmd.ScalarAsync();
        return query as bool? ?? false;
    }

    /// <summary>
    /// Converts to createschemastatement.
    /// </summary>
    /// <param name="schemaName">Name of the schema.</param>
    /// <returns>System.String.</returns>
    public override string ToCreateSchemaStatement(string schemaName)
    {
        var sql = $"CREATE SCHEMA {this.GetQuotedName(this.NamingStrategy.GetSchemaName(schemaName))}";
        return sql;
    }

    /// <summary>
    /// Doeses the column exist.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="columnName">Name of the column.</param>
    /// <param name="tableRef">The table reference.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    public override bool DoesColumnExist(IDbConnection db, string columnName, TableRef tableRef)
    {
        var tableName = this.GetTableNameOnly(tableRef);
        var schema = this.GetSchemaName(tableRef);
        var sql = this.DoesColumnExistSql(columnName, tableName, ref schema);
        var result = db.SqlScalar<long>(sql, new { tableName, columnName, schema });
        return result > 0;
    }

    /// <summary>
    /// Does column exist as an asynchronous operation.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="columnName">Name of the column.</param>
    /// <param name="tableRef">The table reference.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>A Task&lt;System.Boolean&gt; representing the asynchronous operation.</returns>
    public async override Task<bool> DoesColumnExistAsync(IDbConnection db, string columnName, TableRef tableRef,
        CancellationToken token = default)
    {
        var tableName = this.GetTableNameOnly(tableRef);
        var schema = this.GetSchemaName(tableRef);
        var sql = this.DoesColumnExistSql(columnName, tableName, ref schema);
        var result = await db.SqlScalarAsync<long>(sql, new { tableName, columnName, schema }, token);
        return result > 0;
    }

    /// <summary>
    /// Doeses the column exist SQL.
    /// </summary>
    /// <param name="columnName">Name of the column.</param>
    /// <param name="tableName">Name of the table.</param>
    /// <param name="schema">The schema.</param>
    /// <returns>System.String.</returns>
    private string DoesColumnExistSql(string columnName, string tableName, ref string schema)
    {
        var sql = !this.Normalize || ReservedWords.Contains(tableName)
            ? "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @tableName".SqlFmt(this, tableName)
            : "SELECT COUNT(*) FROM INFORMATION_SCHEMA.COLUMNS WHERE lower(TABLE_NAME) = @tableName".SqlFmt(
                this, tableName.ToLower());

        sql += !this.Normalize || ReservedWords.Contains(columnName)
            ? " AND COLUMN_NAME = @columnName".SqlFmt(this, columnName)
            : " AND lower(COLUMN_NAME) = @columnName".SqlFmt(this, columnName.ToLower());

        if (schema != null)
        {
            sql += !this.Normalize || ReservedWords.Contains(schema)
                ? " AND TABLE_SCHEMA = @schema"
                : " AND lower(TABLE_SCHEMA) = @schema";

            if (this.Normalize)
            {
                schema = schema.ToLower();
            }
        }

        return sql;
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
            "SELECT DATA_TYPE FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @tableName AND COLUMN_NAME = @columnName"
                .SqlFmt(this, tableName, columnName);

        var schema = this.GetSchemaName(tableRef);
        if (schema != null)
        {
            sql += " AND TABLE_SCHEMA = @schema";
        }

        return db.SqlScalar<string>(sql, new { tableName, columnName, schema });
    }

    /// <summary>
    /// Gets the maximum length of the column.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="columnName">Name of the column.</param>
    /// <param name="tableRef">The table reference.</param>
    /// <returns>System.Int64.</returns>
    public override long GetColumnMaxLength(
        IDbConnection db,
        string columnName,
        TableRef tableRef)
    {
        var tableName = this.UnquotedTable(tableRef);
        var sql =
            "SELECT character_maximum_length FROM INFORMATION_SCHEMA.COLUMNS WHERE TABLE_NAME = @tableName AND COLUMN_NAME = @columnName"
                .SqlFmt(this, tableName, columnName);

        var schema = this.GetSchemaName(tableRef);
        if (schema != null)
        {
            sql += " AND TABLE_SCHEMA = @schema";
        }

        return db.SqlScalar<long>(sql, new { tableName, columnName, schema });
    }

    /// <summary>
    /// Converts to executeprocedurestatement.
    /// </summary>
    /// <param name="objWithProperties">The object with properties.</param>
    /// <returns>System.String.</returns>
    public override string ToExecuteProcedureStatement(object objWithProperties)
    {
        var sbColumnValues = StringBuilderCache.Allocate();

        var tableType = objWithProperties.GetType();
        var modelDef = GetModel(tableType);

        foreach (var fieldDef in modelDef.FieldDefinitions)
        {
            if (sbColumnValues.Length > 0)
            {
                sbColumnValues.Append(',');
            }

            sbColumnValues.Append(fieldDef.GetQuotedValue(objWithProperties));
        }

        var colValues = StringBuilderCache.ReturnAndFree(sbColumnValues);
        var sql =
            $"{this.GetQuotedTableName(modelDef)} {(colValues.Length > 0 ? "(" : string.Empty)}{colValues}{(colValues.Length > 0 ? ")" : string.Empty)};";

        return sql;
    }

    /// <summary>
    /// Converts to altercolumnstatement.
    /// </summary>
    /// <param name="schema">The schema.</param>
    /// <param name="table">The table.</param>
    /// <param name="fieldDef">The field definition.</param>
    /// <returns>System.String.</returns>
    public override string ToAlterColumnStatement(TableRef tableRef, FieldDefinition fieldDef)
    {
        var modelName = this.QuoteTable(tableRef);

        // the type of the column only: the DEFAULT or PRIMARY KEY of its definition was in TYPE, an error, and an
        // [AutoIncrement] column is serial, which isn't a type
        var columnName = this.GetQuotedColumnName(fieldDef);
        var columnType = this.GetFieldTypeDefinition(fieldDef);

        var notNull = !fieldDef.IsNullable || fieldDef.IsPrimaryKey;

        var nullSql = notNull
            ? "SET NOT NULL"
            : "DROP NOT NULL";

        var sql = $"ALTER TABLE {modelName}\n"
                  + $"  ALTER COLUMN {columnName} TYPE {columnType},\n"
                  + $"  ALTER COLUMN {columnName} {nullSql}";

        return sql;
    }

    /// <summary>
    /// Shoulds the quote.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    public override bool ShouldQuote(string name)
    {
        return !string.IsNullOrEmpty(name) &&
               (this.Normalize || ReservedWords.Contains(name) ||
                name.Contains(' ') || name.Contains('.'));
    }

    /// <summary>
    /// Gets the name of the quoted.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <returns>System.String.</returns>
    public override string GetQuotedName(string name)
    {
        if (name == null)
        {
            return null;
        }

        return name.Contains('.')
            ? string.Join(".", name.Split('.').Map(part => base.GetQuotedName(part)))
            : base.GetQuotedName(name);
    }

    /// <summary>
    /// Gets the name of the quoted table.
    /// </summary>
    /// <param name="modelDef">The model definition.</param>
    /// <returns>System.String.</returns>
    public override string GetQuotedTableName(ModelDefinition modelDef)
    {
        if (modelDef == null)
        {
            return null;
        }

        return !modelDef.IsInSchema
            ? base.GetQuotedTableName(modelDef)
            : $"{this.GetQuotedName(this.NamingStrategy.GetSchemaName(modelDef.Schema))}.{this.GetQuotedName(this.NamingStrategy.GetTableName(modelDef))}";
    }

    /// <summary>
    /// Gets the last insert identifier SQL suffix.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns>System.String.</returns>
    /// <exception cref="System.NotImplementedException">Returning last inserted identity is not implemented on this DB Provider.</exception>
    public override string GetLastInsertIdSqlSuffix<T>()
    {
        if (this.SelectIdentitySql == null)
        {
            throw new NotImplementedException(
                "Returning last inserted identity is not implemented on this DB Provider.");
        }

        if (this.UseReturningForLastInsertId)
        {
            var modelDef = GetModel(typeof(T));
            var pkName = this.GetQuotedColumnName(modelDef.PrimaryKey);
            return " RETURNING " + pkName;
        }

        return "; " + this.SelectIdentitySql;
    }

    /// <summary>
    /// Gets the types map.
    /// </summary>
    /// <value>The types map.</value>
    public Dictionary<Type, NpgsqlDbType> TypesMap { get; } = new()
    {
        [typeof(bool)] = NpgsqlDbType.Boolean,
        [typeof(short)] = NpgsqlDbType.Smallint,
        [typeof(int)] = NpgsqlDbType.Integer,
        [typeof(long)] = NpgsqlDbType.Bigint,
        [typeof(float)] = NpgsqlDbType.Real,
        [typeof(double)] = NpgsqlDbType.Double,
        [typeof(decimal)] = NpgsqlDbType.Numeric,
        [typeof(string)] = NpgsqlDbType.Text,
        [typeof(char[])] = NpgsqlDbType.Varchar,
        [typeof(char)] = NpgsqlDbType.Char,
        [typeof(NpgsqlPoint)] = NpgsqlDbType.Point,
        [typeof(NpgsqlLSeg)] = NpgsqlDbType.LSeg,
        [typeof(NpgsqlPath)] = NpgsqlDbType.Path,
        [typeof(NpgsqlPolygon)] = NpgsqlDbType.Polygon,
        [typeof(NpgsqlLine)] = NpgsqlDbType.Line,
        [typeof(NpgsqlCircle)] = NpgsqlDbType.Circle,
        [typeof(NpgsqlBox)] = NpgsqlDbType.Box,
        [typeof(BitArray)] = NpgsqlDbType.Varbit,
        [typeof(IDictionary<string, string>)] =
            NpgsqlDbType.Hstore,
        [typeof(Guid)] = NpgsqlDbType.Uuid,
        [typeof(ValueTuple<IPAddress, int>)] =
            NpgsqlDbType.Cidr,
        [typeof(ValueTuple<IPAddress, int>)] =
            NpgsqlDbType.Inet,
        [typeof(IPAddress)] = NpgsqlDbType.Inet,
        [typeof(PhysicalAddress)] = NpgsqlDbType.MacAddr,
        [typeof(NpgsqlTsQuery)] = NpgsqlDbType.TsQuery,
        [typeof(NpgsqlTsVector)] = NpgsqlDbType.TsVector,
#if NET10_0_OR_GREATER
        [typeof(DateOnly)] = NpgsqlDbType.Date,
        [typeof(TimeOnly)] = NpgsqlDbType.Time,
#endif
        [typeof(DateTime)] = NpgsqlDbType.Timestamp,
        [typeof(DateTimeOffset)] =
            NpgsqlDbType.TimestampTz,
        [typeof(TimeSpan)] = NpgsqlDbType.Time,
        [typeof(byte[])] = NpgsqlDbType.Bytea,
        [typeof(uint)] = NpgsqlDbType.Oid,
        [typeof(uint[])] = NpgsqlDbType.Oidvector
    };

    /// <summary>
    /// Gets the type of the database.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <returns>NpgsqlDbType.</returns>
    public NpgsqlDbType GetDbType<T>()
    {
        return this.GetDbType(typeof(T));
    }

    /// <summary>
    /// Gets the type of the database.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>NpgsqlDbType.</returns>
    /// <exception cref="System.NotSupportedException">Type '{type.Name}' not found in 'TypesMap'</exception>
    public NpgsqlDbType GetDbType(Type type)
    {
        if (this.TypesMap.TryGetValue(type, out var paramType))
        {
            return paramType;
        }

        var genericEnum = type.GetTypeWithGenericTypeDefinitionOf(typeof(IEnumerable<>));
        if (genericEnum != null)
        {
            return this.GetDbType(genericEnum.GenericTypeArguments[0]) | NpgsqlDbType.Array;
        }

        throw new NotSupportedException($"Type '{type.Name}' not found in 'TypesMap'");
    }

    /// <summary>
    /// The native types
    /// </summary>
    private readonly Dictionary<string, NpgsqlDbType> NativeTypes = new() {
        { "json", NpgsqlDbType.Json },
        { "jsonb", NpgsqlDbType.Jsonb },
        { "hstore", NpgsqlDbType.Hstore },
        { "text[]", NpgsqlDbType.Array | NpgsqlDbType.Text },
        { "short[]", NpgsqlDbType.Array | NpgsqlDbType.Smallint },
        { "int[]", NpgsqlDbType.Array | NpgsqlDbType.Integer },
        { "integer[]", NpgsqlDbType.Array | NpgsqlDbType.Integer },
        { "bigint[]", NpgsqlDbType.Array | NpgsqlDbType.Bigint },
        { "real[]", NpgsqlDbType.Array | NpgsqlDbType.Real },
        { "double precision[]", NpgsqlDbType.Array | NpgsqlDbType.Double },
        { "numeric[]", NpgsqlDbType.Array | NpgsqlDbType.Numeric },
        { "timestamp[]", NpgsqlDbType.Array | NpgsqlDbType.Timestamp },
        { "timestamp with time zone[]", NpgsqlDbType.Array | NpgsqlDbType.TimestampTz },
        { "bool[]", NpgsqlDbType.Array | NpgsqlDbType.Boolean },
        { "boolean[]", NpgsqlDbType.Array | NpgsqlDbType.Boolean }
    };

    // Vectors use the vector type of the pgvector extension: CREATE EXTENSION vector
    public override string GetVectorColumnDefinition(int dimensions) => $"vector({dimensions})";

    // Half-precision vectors use pgvector's halfvec type
    public override string GetVectorColumnDefinition(int dimensions, VectorPrecision precision) =>
        precision == VectorPrecision.Half ? $"halfvec({dimensions})" : this.GetVectorColumnDefinition(dimensions);

    public override string ToVectorParam(string param, int dimensions) => param + "::vector";

    public override string ToVectorParam(string param, int dimensions, VectorPrecision precision) =>
        precision == VectorPrecision.Half ? param + "::halfvec" : this.ToVectorParam(param, dimensions);

    public override List<string> ToVectorSearchStatements(VectorSearchOptions options)
    {
        var to = new List<string>();
        if (options.EfSearch != null)
        {
            to.Add($"SET hnsw.ef_search = {options.EfSearch.Value}");
        }

        if (options.Probes != null)
        {
            to.Add($"SET ivfflat.probes = {options.Probes.Value}");
        }

        if (options.IterativeScan != null)
        {
            // HNSW returns the rows in order of their distance, IVFFlat only has relaxed_order (pgvector 0.8+)
            to.Add($"SET hnsw.iterative_scan = {(options.IterativeScan.Value ? "strict_order" : "off")}");
            to.Add($"SET ivfflat.iterative_scan = {(options.IterativeScan.Value ? "relaxed_order" : "off")}");
        }
        return to;
    }

    public override string ToVectorDistance(VectorDistance distance, string vector, string other) =>
        $"({vector} {VectorOperator(distance)} {other})";

    private static string VectorOperator(VectorDistance distance) => distance switch
    {
        VectorDistance.Cosine => "<=>",
        VectorDistance.L2 => "<->",
        _ => "<#>",
    };

    // Npgsql can't read the vector type without a plugin, so it's read as text
    protected override string GetVectorSelectExpression(string quotedColumn) => quotedColumn + "::text";

    protected override string ToCreateVectorIndexStatement(ModelDefinition modelDef, FieldDefinition fieldDef, string indexName)
    {
        var type = fieldDef.VectorPrecision == VectorPrecision.Half ? "halfvec" : "vector";
        var operatorClass = type + fieldDef.VectorDistance switch
        {
            VectorDistance.Cosine => "_cosine_ops",
            VectorDistance.L2 => "_l2_ops",
            _ => "_ip_ops",
        };

        var options = fieldDef.VectorIndex;
        var with = new List<string>();
        string method;
        if (options?.IndexType == VectorIndexType.IvfFlat)
        {
            method = "ivfflat";
            if (options.Lists > 0)
            {
                with.Add($"lists = {options.Lists}");
            }
        }
        else
        {
            method = "hnsw";
            if (options?.M > 0)
            {
                with.Add($"m = {options.M}");
            }

            if (options?.EfConstruction > 0)
            {
                with.Add($"ef_construction = {options.EfConstruction}");
            }
        }
        var withSql = with.Count > 0 ? $" WITH ({string.Join(", ", with)})" : "";
        return $"CREATE INDEX {indexName} ON {this.GetQuotedTableName(modelDef)} USING {method} ({this.GetQuotedColumnName(fieldDef)} {operatorClass}){withSql}; \n";
    }

    /// <summary>
    /// Sets the parameter.
    /// </summary>
    /// <param name="fieldDef">The field definition.</param>
    /// <param name="p">The p.</param>
    public override void SetParameter(FieldDefinition fieldDef, IDbDataParameter p)
    {
        if (fieldDef.VectorDimensions != null)
        {
            // Sent as text without a type, which PostgreSQL converts to the type of its column
            p.ParameterName = this.GetParam(this.SanitizeFieldNameForParamName(fieldDef.FieldName));
            ((NpgsqlParameter)p).NpgsqlDbType = NpgsqlDbType.Unknown;
        }
        else if (fieldDef.CustomFieldDefinition != null &&
            this.NativeTypes.TryGetValue(fieldDef.CustomFieldDefinition, out var npgsqlDbType))
        {
            p.ParameterName = this.GetParam(this.SanitizeFieldNameForParamName(fieldDef.FieldName));
            ((NpgsqlParameter)p).NpgsqlDbType = npgsqlDbType;
        }
        else
        {
            base.SetParameter(fieldDef, p);
        }
    }

    /// <summary>
    /// Uses the raw value.
    /// </summary>
    /// <param name="columnDef">The column definition.</param>
    /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
    public virtual bool UseRawValue(string columnDef)
    {
        return columnDef?.EndsWith("[]") == true;
    }

    /// <summary>
    /// Gets the value.
    /// </summary>
    /// <param name="fieldDef">The field definition.</param>
    /// <param name="obj">The object.</param>
    /// <returns>System.Object.</returns>
    protected override object GetValue(FieldDefinition fieldDef, object obj)
    {
        if (fieldDef.CustomFieldDefinition != null && this.NativeTypes.ContainsKey(fieldDef.CustomFieldDefinition)
                                                   && this.UseRawValue(fieldDef.CustomFieldDefinition))
        {
            return fieldDef.GetValue(obj);
        }

        return base.GetValue(fieldDef, obj);
    }

    /// <summary>
    /// Prepares the stored procedure statement.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="cmd">The command.</param>
    /// <param name="obj">The object.</param>
    public override void PrepareStoredProcedureStatement<T>(IDbCommand cmd, T obj)
    {
        var tableType = obj.GetType();
        var modelDef = GetModel(tableType);

        cmd.CommandText = this.GetQuotedTableName(modelDef);
        cmd.CommandType = CommandType.StoredProcedure;

        foreach (var fieldDef in modelDef.FieldDefinitions)
        {
            var p = cmd.CreateParameter();
            this.SetParameter(fieldDef, p);
            cmd.Parameters.Add(p);
        }

        this.SetParameterValues<T>(cmd, obj);
    }

    /// <summary>
    /// Converts to changecolumnnamestatement.
    /// </summary>
    /// <param name="schema">The schema.</param>
    /// <param name="table">The table.</param>
    /// <param name="fieldDef">The field definition.</param>
    /// <param name="oldColumn">The old column.</param>
    /// <returns>System.String.</returns>
    public override string ToChangeColumnNameStatement(TableRef tableRef, FieldDefinition fieldDef,
        string oldColumn)
    {
        var columnType = this.GetColumnTypeDefinition(fieldDef.ColumnType, fieldDef.FieldLength, fieldDef.Scale);
        var newColumnName = this.NamingStrategy.GetColumnName(fieldDef.FieldName);

        var table = this.QuoteTable(tableRef);
        var sql = $"ALTER TABLE {table} ALTER COLUMN {this.GetQuotedColumnName(oldColumn)} TYPE {columnType};";

        // RENAME can't be combined with other actions of an ALTER TABLE, it's a statement of its own
        return newColumnName != oldColumn
            ? $"{sql} ALTER TABLE {table} RENAME COLUMN {this.GetQuotedColumnName(oldColumn)} TO {this.GetQuotedColumnName(newColumnName)};"
            : sql;
    }

    public override string ToResetSequenceStatement(Type tableType, string columnName, int value)
    {
        base.ToResetSequenceStatement(tableType, columnName, value);
        var modelDef = GetModel(tableType);
        var fieldDef = modelDef.GetFieldDefinition(columnName);
        // Table needs to be quoted but not column
        var useTable = this.GetQuotedTableName(modelDef);
        var useColumn = fieldDef != null ? this.NamingStrategy.GetColumnName(fieldDef.FieldName) : columnName;

        return $"SELECT setval(pg_get_serial_sequence('{useTable.SqlParam()}', '{useColumn.SqlParam()}'), {value}, false);";
    }

    /// <summary>
    /// SQLs the conflict.
    /// </summary>
    /// <param name="sql">The SQL.</param>
    /// <param name="conflictResolution">The conflict resolution.</param>
    /// <returns>System.String.</returns>
    public override string SqlConflict(string sql, string conflictResolution)
    {
        // https://www.postgresql.org/docs/current/static/sql-insert.html
        return sql + " ON CONFLICT " + (conflictResolution == ConflictResolution.Ignore
            ? " DO NOTHING"
            : conflictResolution);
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
        return currencySymbol == "$"
            ? fieldOrValue + "::text::money::text"
            : "replace(" + fieldOrValue + "::text::money::text,'$'," + GetQuotedValue(currencySymbol) + ")";
    }

    /// <summary>
    /// SQLs the cast.
    /// </summary>
    /// <param name="fieldOrValue">The field or value.</param>
    /// <param name="castAs">The cast as.</param>
    /// <returns>System.String.</returns>
    public override string SqlCast(object fieldOrValue, string castAs)
    {
        return $"({fieldOrValue})::{castAs}";
    }

    /// <summary>
    /// Gets the SQL random.
    /// </summary>
    /// <value>The SQL random.</value>
    public override string SqlRandom => "RANDOM()";

    // strftime('%Y-%m-%d %H:%M:%S', 'now')
    private readonly Dictionary<string, string> DateFormatMap = new() {
        {"%Y", "YYYY"},
        {"%m", "MM"},
        {"%d", "DD"},
        {"%H", "HH24"},
        {"%M", "MI"},
        {"%S", "SS"}
    };

    public override string SqlDateFormat(string quotedColumn, string format)
    {
        var fmt = format.Contains('\'')
            ? format.Replace("'", "")
            : format;
        foreach (var entry in this.DateFormatMap)
        {
            fmt = fmt.Replace(entry.Key, entry.Value);
        }
        return $"TO_CHAR({quotedColumn}, '{fmt}')";
    }

    public override string SqlChar(int charCode)
    {
        return $"CHR({charCode})";
    }

    /// <summary>
    /// SQLSTATEs where PostgreSQL confirmed the statement wasn't applied: serialization failures, deadlocks, locks
    /// that weren't available and connections that couldn't be made
    /// </summary>
    public static HashSet<string> NotAppliedErrors { get; } = [
        "40001", "40P01", "55P03", "53300", "53400", "57P03", "08001", "08004",
    ];

    /// <summary>
    /// SQLSTATEs where the connection was lost, so the statement may have been applied
    /// </summary>
    public static HashSet<string> ConnectionLostErrors { get; } = [
        "08000", "08003", "08006", "57P01", "57P02",
    ];

    public override TransientError GetTransientError(Exception ex)
    {
        if (ex is PostgresException pgEx)
        {
            if (NotAppliedErrors.Contains(pgEx.SqlState))
            {
                return TransientError.NotApplied;
            }

            if (ConnectionLostErrors.Contains(pgEx.SqlState))
            {
                return TransientError.MaybeApplied;
            }

            return TransientError.None;
        }
        return base.GetTransientError(ex);
    }

    /// <summary>
    /// Unwraps the specified database.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <returns>NpgsqlConnection.</returns>
    protected static DbConnection Unwrap(IDbConnection db)
    {
        return (DbConnection)db.ToDbConnection();
    }

    /// <summary>
    /// Unwraps the specified command.
    /// </summary>
    /// <param name="cmd">The command.</param>
    /// <returns>NpgsqlCommand.</returns>
    protected static DbCommand Unwrap(IDbCommand cmd)
    {
        return (DbCommand)cmd.ToDbCommand();
    }

    /// <summary>
    /// Unwraps the specified reader.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <returns>NpgsqlDataReader.</returns>
    protected static DbDataReader Unwrap(IDataReader reader)
    {
        return (DbDataReader)reader;
    }

    /// <summary>
    /// Gets a value indicating whether [supports asynchronous].
    /// </summary>
    /// <value><c>true</c> if [supports asynchronous]; otherwise, <c>false</c>.</value>
    public override bool SupportsAsync => true;

    /// <summary>
    /// Opens the asynchronous.
    /// </summary>
    /// <param name="db">The database.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task.</returns>
    public override Task OpenAsync(IDbConnection db, CancellationToken token = default)
    {
        return Unwrap(db).OpenAsync(token);
    }

    public override string ToReadOnlySessionStatement(bool readOnly) => readOnly
        ? "SET SESSION CHARACTERISTICS AS TRANSACTION READ ONLY"
        : "SET SESSION CHARACTERISTICS AS TRANSACTION READ WRITE";

    /// <summary>
    /// Executes the reader asynchronous.
    /// </summary>
    /// <param name="cmd">The command.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task&lt;IDataReader&gt;.</returns>
    public override Task<IDataReader> ExecuteReaderAsync(IDbCommand cmd, CancellationToken token = default)
    {
        return Unwrap(cmd).ExecuteReaderAsync(token).Then(x => (IDataReader)x);
    }

    /// <summary>
    /// Executes the non query asynchronous.
    /// </summary>
    /// <param name="cmd">The command.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task&lt;System.Int32&gt;.</returns>
    public override Task<int> ExecuteNonQueryAsync(IDbCommand cmd, CancellationToken token = default)
    {
        return Unwrap(cmd).ExecuteNonQueryAsync(token);
    }

    /// <summary>
    /// Executes the scalar asynchronous.
    /// </summary>
    /// <param name="cmd">The command.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task&lt;System.Object&gt;.</returns>
    public override Task<object> ExecuteScalarAsync(IDbCommand cmd, CancellationToken token = default)
    {
        return Unwrap(cmd).ExecuteScalarAsync(token);
    }

    /// <summary>
    /// Reads the asynchronous.
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task&lt;System.Boolean&gt;.</returns>
    public override Task<bool> ReadAsync(IDataReader reader, CancellationToken token = default)
    {
        return Unwrap(reader).ReadAsync(token);
    }

    /// <summary>
    /// Readers the each.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="reader">The reader.</param>
    /// <param name="fn">The function.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task&lt;List&lt;T&gt;&gt;.</returns>
    public async override Task<List<T>> ReaderEach<T>(IDataReader reader, Func<T> fn, CancellationToken token = default)
    {
        try
        {
            var to = new List<T>();
            while (await this.ReadAsync(reader, token).ConfigureAwait(false))
            {
                var row = fn();
                to.Add(row);
            }

            return to;
        }
        finally
        {
            reader.Dispose();
        }
    }

    /// <summary>
    /// Readers the each.
    /// </summary>
    /// <typeparam name="Return">The type of the return.</typeparam>
    /// <param name="reader">The reader.</param>
    /// <param name="fn">The function.</param>
    /// <param name="source">The source.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task&lt;Return&gt;.</returns>
    public async override Task<Return> ReaderEach<Return>(IDataReader reader, Action fn, Return source,
        CancellationToken token = default)
    {
        try
        {
            while (await this.ReadAsync(reader, token).ConfigureAwait(false))
            {
                fn();
            }

            return source;
        }
        finally
        {
            reader.Dispose();
        }
    }

    /// <summary>
    /// Readers the read.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="reader">The reader.</param>
    /// <param name="fn">The function.</param>
    /// <param name="token">The cancellation token that can be used by other objects or threads to receive notice of cancellation.</param>
    /// <returns>Task&lt;T&gt;.</returns>
    public async override Task<T> ReaderRead<T>(IDataReader reader, Func<T> fn, CancellationToken token = default)
    {
        try
        {
            if (await this.ReadAsync(reader, token).ConfigureAwait(false))
            {
                return fn();
            }

            return default;
        }
        finally
        {
            reader.Dispose();
        }
    }

    /// <summary>
    /// Gets the drop function.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="functionName">Name of the function.</param>
    /// <returns>System.String.</returns>
    public override string GetDropFunction(string database, string functionName)
    {
        var sb = StringBuilderCache.Allocate();

        var tableName = $"{database}.{this.NamingStrategy.GetTableName(functionName)}";

        sb.Append("DROP FUNCTION IF EXISTS ");
        sb.Append($"{tableName}");

        sb.Append(';');

        return StringBuilderCache.ReturnAndFree(sb);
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

        var tableName = $"{this.NamingStrategy.GetTableName(modelDef.ModelName)}";

        sb.Append($"CREATE VIEW {tableName} as ");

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

        var tableName = $"{database}.{this.NamingStrategy.GetTableName(modelDef.ModelName)}";

        sb.Append("DROP VIEW IF EXISTS ");
        sb.Append($"{tableName}");

        sb.Append(';');

        return StringBuilderCache.ReturnAndFree(sb);
    }

    /// <summary>
    /// Gets the add composite primary key sql command.
    /// </summary>
    /// <param name="database">The database name.</param>
    /// <param name="modelDef">The model definition.</param>
    /// <param name="fieldNameA">The field name a.</param>
    /// <param name="fieldNameB">The field name b.</param>
    /// <returns>Returns the SQL Command</returns>
    public override string GetAddCompositePrimaryKey(string database, ModelDefinition modelDef, string fieldNameA,
        string fieldNameB)
    {
        var sb = StringBuilderCache.Allocate();

        var tableName = this.GetQuotedTableName(modelDef);

        sb.Append(
            $"ALTER TABLE {tableName} ADD PRIMARY KEY ({this.GetQuotedColumnName(fieldNameA)},{this.GetQuotedColumnName(fieldNameB)})");

        return StringBuilderCache.ReturnAndFree(sb);
    }

    /// <summary>
    /// Gets the name of the primary key.
    /// </summary>
    /// <param name="modelDef">The model definition.</param>
    /// <returns>Returns the Primary Key Name</returns>
    public override string GetPrimaryKeyName(ModelDefinition modelDef)
    {
        return $"{this.NamingStrategy.GetTableName(modelDef)}_pkey";
    }

    /// <summary>
    /// Gets the drop primary key constraint.
    /// </summary>
    /// <param name="database">The database name.</param>
    /// <param name="modelDef">The model definition.</param>
    /// <param name="name">The name.</param>
    /// <returns>System.String.</returns>
    public override string GetDropPrimaryKeyConstraint(string database, ModelDefinition modelDef, string name)
    {
        var sb = StringBuilderCache.Allocate();

        var tableName = this.GetQuotedTableName(modelDef);

        sb.AppendFormat("ALTER TABLE {1} DROP constraint {0}", this.GetQuotedName(name), tableName);

        return StringBuilderCache.ReturnAndFree(sb);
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
    public override string GetDropPrimaryKeyConstraint(string database, ModelDefinition modelDef, string name,
        string fieldNameA, string fieldNameB)
    {
        var sb = StringBuilderCache.Allocate();

        var tableName = this.GetQuotedTableName(modelDef);

        sb.AppendFormat("ALTER TABLE {1} DROP constraint {0}", this.GetQuotedName(name), tableName);

        return StringBuilderCache.ReturnAndFree(sb);
    }

    /// <summary>
    /// Gets the UTC date function.
    /// </summary>
    /// <returns>System.String.</returns>
    public override string GetUtcDateFunction()
    {
        return "(now() at time zone 'utc')";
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
        // Matches the SqlServer/Sqlite convention of computing date2 - date1.
        // The minutes are the whole difference: EXTRACT(Minute) is only the minutes part of the interval
        // (2:05 hours are 5), the days part of the difference of two timestamps are the whole days;
        // no CAST: the expressions are used in where fragments, SqlVerifyFragment refuses "cast"
        return interval == "minute"
            ? $"FLOOR(EXTRACT(EPOCH FROM ({date2}::timestamp - {date1}::timestamp)) / 60)::integer"
            : $"EXTRACT(Day from ({date2}::timestamp - {date1}::timestamp))";
    }

    /// <summary>
    /// Gets the SQL ISNULL Function
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <param name="alternateValue">The alternate Value.</param>
    /// <returns>The <see cref="string" />.</returns>
    public override string IsNullFunction(string expression, object alternateValue)
    {
        return $"COALESCE(({expression}), {alternateValue})";
    }

    /// <summary>
    /// Converts the flag.
    /// </summary>
    /// <param name="expression">The expression.</param>
    /// <returns>System.String.</returns>
    public override string ConvertFlag(string expression)
    {
        return $"CAST(CAST(SIGN({expression}) AS char(1)) AS boolean)";
    }

    /// <summary>
    /// Databases the fragmentation information.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <returns>System.String.</returns>
    public override string DatabaseFragmentationInfo(string database)
    {
        var sb = new StringBuilder();

        // Code From https://github.com/ioguix/pgsql-bloat-estimation/tree/master/table
        sb.Append(@"SELECT current_database(), schemaname, tblname, bs*tblpages AS real_size,
  (tblpages-est_tblpages)*bs AS extra_size,
  CASE WHEN tblpages - est_tblpages > 0
    THEN 100 * (tblpages - est_tblpages)/tblpages::float
    ELSE 0
  END AS extra_ratio, fillfactor,
  CASE WHEN tblpages - est_tblpages_ff > 0
    THEN (tblpages-est_tblpages_ff)*bs
    ELSE 0
  END AS bloat_size,
  CASE WHEN tblpages - est_tblpages_ff > 0
    THEN 100 * (tblpages - est_tblpages_ff)/tblpages::float
    ELSE 0
  END AS bloat_ratio, is_na
  -- , tpl_hdr_size, tpl_data_size, (pst).free_percent + (pst).dead_tuple_percent AS real_frag -- (DEBUG INFO)
FROM (
  SELECT ceil( reltuples / ( (bs-page_hdr)/tpl_size ) ) + ceil( toasttuples / 4 ) AS est_tblpages,
    ceil( reltuples / ( (bs-page_hdr)*fillfactor/(tpl_size*100) ) ) + ceil( toasttuples / 4 ) AS est_tblpages_ff,
    tblpages, fillfactor, bs, tblid, schemaname, tblname, heappages, toastpages, is_na
    -- , tpl_hdr_size, tpl_data_size, pgstattuple(tblid) AS pst -- (DEBUG INFO)
  FROM (
    SELECT
      ( 4 + tpl_hdr_size + tpl_data_size + (2*ma)
        - CASE WHEN tpl_hdr_size%ma = 0 THEN ma ELSE tpl_hdr_size%ma END
        - CASE WHEN ceil(tpl_data_size)::int%ma = 0 THEN ma ELSE ceil(tpl_data_size)::int%ma END
      ) AS tpl_size, bs - page_hdr AS size_per_block, (heappages + toastpages) AS tblpages, heappages,
      toastpages, reltuples, toasttuples, bs, page_hdr, tblid, schemaname, tblname, fillfactor, is_na
      -- , tpl_hdr_size, tpl_data_size
    FROM (
      SELECT
        tbl.oid AS tblid, ns.nspname AS schemaname, tbl.relname AS tblname, tbl.reltuples,
        tbl.relpages AS heappages, coalesce(toast.relpages, 0) AS toastpages,
        coalesce(toast.reltuples, 0) AS toasttuples,
        coalesce(substring(
          array_to_string(tbl.reloptions, ' ')
          FROM 'fillfactor=([0-9]+)')::smallint, 100) AS fillfactor,
        current_setting('block_size')::numeric AS bs,
        CASE WHEN version()~'mingw32' OR version()~'64-bit|x86_64|ppc64|ia64|amd64' THEN 8 ELSE 4 END AS ma,
        24 AS page_hdr,
        23 + CASE WHEN MAX(coalesce(s.null_frac,0)) > 0 THEN ( 7 + count(s.attname) ) / 8 ELSE 0::int END
           + CASE WHEN bool_or(att.attname = 'oid' and att.attnum < 0) THEN 4 ELSE 0 END AS tpl_hdr_size,
        sum( (1-coalesce(s.null_frac, 0)) * coalesce(s.avg_width, 0) ) AS tpl_data_size,
        bool_or(att.atttypid = 'pg_catalog.name'::regtype)
          OR sum(CASE WHEN att.attnum > 0 THEN 1 ELSE 0 END) <> count(s.attname) AS is_na
      FROM pg_attribute AS att
        JOIN pg_class AS tbl ON att.attrelid = tbl.oid
        JOIN pg_namespace AS ns ON ns.oid = tbl.relnamespace
        LEFT JOIN pg_stats AS s ON s.schemaname=ns.nspname
          AND s.tablename = tbl.relname AND s.inherited=false AND s.attname=att.attname
        LEFT JOIN pg_class AS toast ON tbl.reltoastrelid = toast.oid
      WHERE NOT att.attisdropped
        AND tbl.relkind in ('r','m')
      GROUP BY 1,2,3,4,5,6,7,8,9,10
      ORDER BY 2,3
    ) AS s
  ) AS s2
) AS s3
-- WHERE NOT is_na
--   AND tblpages*((pst).free_percent + (pst).dead_tuple_percent)::float4/100 >= 1
ORDER BY schemaname, tblname;");

        return sb.ToString();
    }

    /// <summary>
    /// Databases the size.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <returns>System.String.</returns>
    public override string DatabaseSize(string database)
    {
        return "select pg_database_size(current_database()) / 1024 / 1024";
    }

    /// <summary>
    /// SQLs the version.
    /// </summary>
    /// <returns>System.String.</returns>
    public override string SQLVersion()
    {
        return "select version()";
    }

    /// <summary>
    /// SQLs the name of the server.
    /// </summary>
    /// <returns>System.String.</returns>
    public override string SQLServerName()
    {
        return "PostgreSQL";
    }

    /// <summary>
    /// Shrinks the database.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <returns>System.String.</returns>
    public override string ShrinkDatabase(string database)
    {
        return "VACUUM";
    }

    /// <summary>
    /// Res the index database.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="objectQualifier">The object qualifier.</param>
    /// <returns>System.String.</returns>
    public override string ReIndexDatabase(string database, string objectQualifier)
    {
        return $"REINDEX DATABASE {database};";
    }

    /// <summary>
    /// Changes the recovery mode.
    /// </summary>
    /// <param name="database">The database.</param>
    /// <param name="mode">The mode.</param>
    /// <returns>System.String.</returns>
    public override string ChangeRecoveryMode(string database, string mode)
    {
        return string.Empty;
    }
}
