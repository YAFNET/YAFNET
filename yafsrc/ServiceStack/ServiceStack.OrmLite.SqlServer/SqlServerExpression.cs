// ***********************************************************************
// <copyright file="SqlServerExpression.cs" company="ServiceStack, Inc.">
//     Copyright (c) ServiceStack, Inc. All Rights Reserved.
// </copyright>
// <summary>Fork for YetAnotherForum.NET, Licensed under the Apache License, Version 2.0</summary>
// ***********************************************************************

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq.Expressions;
using System.Text;

using ServiceStack.OrmLite.Base.Text;
using ServiceStack.OrmLite.SqlServer.Converters;

namespace ServiceStack.OrmLite.SqlServer;

/// <summary>
/// Class SqlServerExpression.
/// Implements the <see cref="ServiceStack.OrmLite.SqlExpression{T}" />
/// </summary>
/// <typeparam name="T"></typeparam>
/// <seealso cref="ServiceStack.OrmLite.SqlExpression{T}" />
public class SqlServerExpression<T> : SqlExpression<T>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="SqlServerExpression{T}" /> class.
    /// </summary>
    /// <param name="dialectProvider">The dialect provider.</param>
    public SqlServerExpression(IOrmLiteDialectProvider dialectProvider)
        : base(dialectProvider) { }

    /// <summary>
    /// SQL Server doesn't use the RECURSIVE keyword
    /// </summary>
    /// <value>The with recursive keyword.</value>
    protected override string WithRecursiveKeyword => "WITH";

    /// <summary>
    /// Converts to update from statement, e.g:
    /// UPDATE t SET a = c.A FROM t INNER JOIN c ON ... WHERE ...
    /// </summary>
    /// <param name="values">The values.</param>
    /// <returns>System.String.</returns>
    protected override string ToUpdateFromStatement(List<KeyValuePair<FieldDefinition, string>> values)
    {
        var target = TableAlias != null ? DialectProvider.GetQuotedName(TableAlias) : DialectProvider.GetQuotedTableName(modelDef);
        var set = new StringBuilder();
        foreach (var entry in values)
        {
            set.Append(set.Length > 0 ? ", " : "").Append(DialectProvider.GetQuotedColumnName(entry.Key)).Append(" = ").Append(entry.Value);
        }

        return $"UPDATE {target} SET {set}{FromExpression}\n{WhereExpression}".TrimEnd();
    }

    /// <summary>
    /// Prepares the update statement.
    /// </summary>
    /// <param name="dbCmd">The database command.</param>
    /// <param name="item">The item.</param>
    /// <param name="excludeDefaults">The exclude defaults.</param>
    public override void PrepareUpdateStatement(IDbCommand dbCmd, T item, bool excludeDefaults = false)
    {
        SqlServerExpressionUtils.PrepareSqlServerUpdateStatement(dbCmd, this, item, excludeDefaults);
    }

    /// <summary>
    /// Creates the SQL of an IN list: a list of more integers than MaxInListParams has the numbers in the SQL.
    /// </summary>
    /// <param name="quotedColName">The quoted column name.</param>
    /// <param name="values">The values.</param>
    /// <returns>System.String.</returns>
    protected override string CreateInListSql(object quotedColName, List<object> values)
    {
        var max = this.DialectProvider.MaxInListParams;
        if (max <= 0 || values.Count <= max || !values.TrueForAll(IsInteger))
        {
            return base.CreateInListSql(quotedColName, values);
        }

        // more integers than the params of a command (SQL Server allows 2100) are numbers in the SQL, as params
        // in chunks of MaxInListParams were still more params than allowed
        var sb = StringBuilderCache.Allocate().Append(quotedColName).Append(" IN (");
        for (var i = 0; i < values.Count; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }

            sb.Append(Convert.ToString(values[i], System.Globalization.CultureInfo.InvariantCulture));
        }

        return StringBuilderCache.ReturnAndFree(sb.Append(')'));

        static bool IsInteger(object value) => value is short or int or long or byte or sbyte or ushort or uint or ulong;
    }

    /// <summary>
    /// Gets the modulo (%) of two numbers.
    /// </summary>
    /// <param name="b">The b.</param>
    /// <param name="left">The left.</param>
    /// <param name="right">The right.</param>
    /// <returns>System.String.</returns>
    protected override string GetModExpression(BinaryExpression b, object left, object right)
    {
        // SQL Server has no MOD()
        return $"({left} % {right})";
    }

    /// <summary>
    /// Gets the coalesce expression.
    /// </summary>
    /// <param name="b">The b.</param>
    /// <param name="left">The left.</param>
    /// <param name="right">The right.</param>
    /// <returns>System.String.</returns>
    protected override string GetCoalesceExpression(BinaryExpression b, object left, object right)
    {
        return b.Type == typeof(bool) ? $"COALESCE({left},{right}) = 1" : $"COALESCE({left},{right})";
    }

    /// <summary>
    /// Gets the substring SQL.
    /// </summary>
    /// <param name="quotedColumn">The quoted column.</param>
    /// <param name="startIndex">The start index.</param>
    /// <param name="length">The length.</param>
    /// <returns>string.</returns>
    public override string GetSubstringSql(object quotedColumn, int startIndex, int? length = null)
    {
        return length != null
                   ? $"substring({quotedColumn}, {startIndex}, {length.Value})"
                   : $"substring({quotedColumn}, {startIndex}, LEN({quotedColumn}) - {startIndex} + 1)";
    }

    /// <summary>
    /// Converts to lengthpartialstring.
    /// </summary>
    /// <param name="arg">The argument.</param>
    /// <returns>ServiceStack.OrmLite.PartialSqlString.</returns>
    protected override PartialSqlString ToLengthPartialString(object arg)
    {
        return new PartialSqlString($"LEN({arg})");
    }

    /// <summary>
    /// Converts to placeholder and parameter.
    /// </summary>
    /// <param name="right">The right.</param>
    protected override void ConvertToPlaceholderAndParameter(ref object right)
    {
        var parameter = this.AddParam(right);

        // Prevents a new plan cache for each different string length. Every string is parameterized as NVARCHAR(max)
        if (parameter.DbType == DbType.String)
        {
            parameter.Size = -1;
        }

        right = parameter.ParameterName;
    }

    /// <summary>
    /// Visits the filter.
    /// </summary>
    /// <param name="operand">The operand.</param>
    /// <param name="originalLeft">The original left.</param>
    /// <param name="originalRight">The original right.</param>
    /// <param name="left">The left.</param>
    /// <param name="right">The right.</param>
    protected override void VisitFilter(string operand, object originalLeft, object originalRight, ref object left, ref object right)
    {
        base.VisitFilter(operand, originalLeft, originalRight, ref left, ref right);

        if (originalRight is TimeSpan && this.DialectProvider.GetConverter<TimeSpan>() is SqlServerTimeConverter)
        {
            right = $"CAST({right} AS TIME)";
        }
    }

    /// <summary>
    /// Converts to deleterowstatement.
    /// </summary>
    /// <returns>string.</returns>
    public override string ToDeleteRowStatement()
    {
        return base.tableDefs.Count > 1
                   ? $"DELETE {this.DialectProvider.GetQuotedTableName(this.modelDef)} {this.FromExpression} {this.WhereExpression}"
                   : base.ToDeleteRowStatement();
    }
}

/// <summary>
/// Class SqlServerExpressionUtils.
/// </summary>
internal static class SqlServerExpressionUtils
{
    /// <summary>
    /// Prepares the SQL server update statement.
    /// </summary>
    /// <typeparam name="T"></typeparam>
    /// <param name="dbCmd">The database command.</param>
    /// <param name="q">The q.</param>
    /// <param name="item">The item.</param>
    /// <param name="excludeDefaults">if set to <c>true</c> [exclude defaults].</param>
    /// <exception cref="System.ArgumentException">No non-null or non-default values were provided for type: {typeof(T).Name}</exception>
    internal static void PrepareSqlServerUpdateStatement<T>(IDbCommand dbCmd, SqlExpression<T> q, T item, bool excludeDefaults = false)
    {
        q.CopyParamsTo(dbCmd);

        var modelDef = q.ModelDef;
        var dialectProvider = q.DialectProvider;

        var setFields = StringBuilderCache.Allocate();

        foreach (var fieldDef in modelDef.FieldDefinitions)
        {
            if (fieldDef.ShouldSkipUpdate())
            {
                continue;
            }

            if (fieldDef.IsRowVersion)
            {
                continue;
            }

            if (q.UpdateFields.Count > 0
                && !q.UpdateFields.Contains(fieldDef.Name)
                || fieldDef.AutoIncrement)
            {
                continue; // added
            }

            var value = fieldDef.GetValue(item);
            if (excludeDefaults
                && (value == null || !fieldDef.IsNullable && value.Equals(value.GetType().GetDefaultValue())))
            {
                continue;
            }

            if (setFields.Length > 0)
            {
                setFields.Append(", ");
            }

            setFields
                .Append(dialectProvider.GetQuotedColumnName(fieldDef))
                .Append('=')
                .Append(dialectProvider.GetUpdateParam(dbCmd, value, fieldDef));
        }

        var strFields = StringBuilderCache.ReturnAndFree(setFields);
        if (strFields.Length == 0)
        {
            throw new ArgumentException($"No non-null or non-default values were provided for type: {typeof(T).Name}");
        }

        // the values are parameters, only the quoted names of the table and columns are part of the statement
#pragma warning disable S2077
        dbCmd.CommandText = $"UPDATE {dialectProvider.GetQuotedTableName(modelDef)} SET {strFields} {q.WhereExpression}";
#pragma warning restore S2077
    }
}