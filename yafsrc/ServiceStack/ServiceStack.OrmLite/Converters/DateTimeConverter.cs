// ***********************************************************************
// <copyright file="DateTimeConverter.cs" company="ServiceStack, Inc.">
//     Copyright (c) ServiceStack, Inc. All Rights Reserved.
// </copyright>
// <summary>Fork for YetAnotherForum.NET, Licensed under the Apache License, Version 2.0</summary>
// ***********************************************************************

using System;
using System.Data;
using System.Globalization;

using ServiceStack.OrmLite.Base.Text.Common;

namespace ServiceStack.OrmLite.Converters;

/// <summary>
/// Class DateTimeConverter.
/// Implements the <see cref="ServiceStack.OrmLite.OrmLiteConverter" />
/// </summary>
/// <seealso cref="ServiceStack.OrmLite.OrmLiteConverter" />
public class DateTimeConverter : OrmLiteConverter, IOrmLiteTypedValueReader<DateTime>
{
    /// <summary>
    /// SQL Column Definition used in CREATE Table.
    /// </summary>
    /// <value>The column definition.</value>
    public override string ColumnDefinition => "DATETIME";

    /// <summary>
    /// Used in DB Params. Defaults to DbType.String
    /// </summary>
    /// <value>The type of the database.</value>
    public override DbType DbType => DbType.DateTime;

    /// <summary>
    /// Gets or sets the date style.
    /// </summary>
    /// <value>The date style.</value>
    public DateTimeKind DateStyle { get; set; }

    /// <summary>
    /// Quoted Value in SQL Statement
    /// </summary>
    /// <param name="fieldType">Type of the field.</param>
    /// <param name="value">The value.</param>
    /// <returns>System.String.</returns>
    public override string ToQuotedString(Type fieldType, object value)
    {
        var dateTime = (DateTime)value;
        return this.DateTimeFmt(dateTime, "yyyy-MM-dd HH:mm:ss.fff");
    }

    /// <summary>
    /// Dates the time FMT.
    /// </summary>
    /// <param name="dateTime">The date time.</param>
    /// <param name="dateTimeFormat">The date time format.</param>
    /// <returns>System.String.</returns>
    public virtual string DateTimeFmt(DateTime dateTime, string dateTimeFormat)
    {
        if (this.DateStyle == DateTimeKind.Utc && dateTime.Kind == DateTimeKind.Local)
        {
            dateTime = dateTime.ToUniversalTime();
        }

        if (this.DateStyle == DateTimeKind.Local && dateTime.Kind != DateTimeKind.Local)
        {
            dateTime = dateTime.ToLocalTime();
        }

        return this.DialectProvider.GetQuotedValue(dateTime.ToString(dateTimeFormat, CultureInfo.InvariantCulture), typeof(string));
    }

    /// <summary>
    /// Parameterized value in parameterized queries
    /// </summary>
    /// <param name="fieldType">Type of the field.</param>
    /// <param name="value">The value.</param>
    /// <returns>System.Object.</returns>
    public override object ToDbValue(Type fieldType, object value)
    {
        if (value == null)
        {
            return null;
        }

        var dateTime = (DateTime)value;

        if (this.DateStyle == DateTimeKind.Utc && dateTime.Kind == DateTimeKind.Local)
        {
            dateTime = dateTime.ToUniversalTime();
        }
        else if (this.DateStyle == DateTimeKind.Local && dateTime.Kind != DateTimeKind.Local)
        {
            dateTime = dateTime.Kind == DateTimeKind.Utc
                           ? dateTime.ToLocalTime()
                           : DateTime.SpecifyKind(dateTime, DateTimeKind.Utc).ToLocalTime();
        }

        return dateTime;
    }

    /// <summary>
    /// Value from DB to Populate on POCO Data Model with
    /// </summary>
    /// <param name="fieldType">Type of the field.</param>
    /// <param name="value">The value.</param>
    /// <returns>System.Object.</returns>
    public override object FromDbValue(Type fieldType, object value)
    {
        if (value is string strValue)
        {
            value = DateTimeSerializer.ParseShortestXsdDateTime(strValue);
        }

        return this.FromDbValue(value);
    }

    /// <summary>
    /// Froms the database value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>System.Object.</returns>
    public virtual object FromDbValue(object value)
    {
        return this.FromDbDateTime((DateTime)value);
    }

    /// <summary>
    /// Whether the compiled row reader can read the column with <see cref="ReadValue"/>: a column the reader gives as a DateTime.
    /// </summary>
    /// <param name="columnType">The type of the column.</param>
    /// <returns><c>true</c> for a DateTime column.</returns>
    public virtual bool CanRead(Type columnType)
    {
        return columnType == typeof(DateTime);
    }

    /// <summary>
    /// Reads a DateTime column that isn't NULL with reader.GetDateTime(), like GetValue() and FromDbValue(),
    /// without boxing it (the readers throw for NULL).
    /// </summary>
    /// <param name="reader">The reader.</param>
    /// <param name="columnIndex">The index of the column.</param>
    /// <returns>The date with the kind of <see cref="DateStyle"/>.</returns>
    public virtual DateTime ReadValue(IDataReader reader, int columnIndex)
    {
        return this.FromDbDateTime(reader.GetDateTime(columnIndex));
    }

    /// <summary>
    /// The date of the database with the kind of <see cref="DateStyle"/>, see <see cref="FromDbValue(object)"/>.
    /// </summary>
    /// <param name="dateTime">The date of the database.</param>
    /// <returns>The date.</returns>
    protected DateTime FromDbDateTime(DateTime dateTime)
    {
        if (this.DateStyle == DateTimeKind.Utc)
        {
            dateTime = DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
        }

        if (this.DateStyle == DateTimeKind.Local && dateTime.Kind != DateTimeKind.Local)
        {
            dateTime = dateTime.Kind == DateTimeKind.Utc
                           ? dateTime.ToLocalTime()
                           : DateTime.SpecifyKind(dateTime, DateTimeKind.Local);
        }

        return dateTime;
    }
}