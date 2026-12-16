// ***********************************************************************
// <copyright file="RowMaterializer.cs" company="ServiceStack, Inc.">
//     Copyright (c) ServiceStack, Inc. All Rights Reserved.
// </copyright>
// <summary>Fork for YetAnotherForum.NET, Licensed under the Apache License, Version 2.0</summary>
// ***********************************************************************

namespace ServiceStack.OrmLite;

using System;
using System.Collections.Generic;
using System.Data;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

using ServiceStack.Logging;
using ServiceStack.OrmLite.Converters;

/// <summary>
/// Reads the plain columns of a row (numbers, strings, bools, Guids) with the typed getters of the reader
/// (GetInt32(), GetString()...) and assigns them to the properties without boxing, in one compiled delegate
/// for each cached column mapping, and the dates with the typed read of their converters (IOrmLiteTypedValueReader).
/// A field whose converter reads or converts the value itself (enums, JSON, dialect specific converters...)
/// is read like before by its converter.
/// The column types of each result set are checked against the plan once (on SQLite for each row, its columns have
/// the type of the value of the row), a result set or row with other column types, or a row that fails, is read the generic way.
/// </summary>
internal static class RowMaterializer
{
    /// <summary>
    /// The plans of the cached column mappings (the index caches of OrmLiteUtils.GetIndexFieldsCache)
    /// </summary>
    private static readonly ConditionalWeakTable<Tuple<FieldDefinition, int, IOrmLiteConverter>[], PlanHolder> Plans = new();

    /// <summary>
    /// The plan last checked against a result set on this thread (the values buffer of a result set is unique to it).
    /// </summary>
    [ThreadStatic]
    private static LastCheck last;

    /// <summary>
    /// Makes a cached column mapping eligible for the fast path, called when GetIndexFieldsCache caches it.
    /// </summary>
    /// <param name="indexCache">The index cache.</param>
    /// <param name="modelDef">The model definition.</param>
    internal static void Register(Tuple<FieldDefinition, int, IOrmLiteConverter>[] indexCache, ModelDefinition modelDef)
    {
        if (OrmLiteConfig.DisableRowMaterializer || modelDef.ModelType is not { IsValueType: false } || indexCache.Length == 0)
        {
            return;
        }

        Plans.AddOrUpdate(indexCache, new PlanHolder(modelDef.ModelType, indexCache));
    }

    /// <summary>
    /// Populates the row with the fast path, if its column mapping has one that fits the result set.
    /// </summary>
    /// <param name="dialectProvider">The dialect provider.</param>
    /// <param name="obj">The row.</param>
    /// <param name="reader">The reader.</param>
    /// <param name="indexCache">The index cache.</param>
    /// <param name="values">The values buffer of the result set or <c>null</c>.</param>
    /// <returns><c>true</c> if the row is populated.</returns>
    internal static bool TryPopulate(
        IOrmLiteDialectProvider dialectProvider,
        object obj,
        IDataReader reader,
        Tuple<FieldDefinition, int, IOrmLiteConverter>[] indexCache,
        object[] values)
    {
        if (OrmLiteConfig.DisableRowMaterializer || OrmLiteConfig.OnDbNullFilter != null || OrmLiteConfig.StringFilter != null
            || obj is null || obj is System.Collections.IDictionary)
        {
            return false;
        }

        Plan plan;
        var check = last;
        if (check != null && values != null && ReferenceEquals(check.Values, values) && ReferenceEquals(check.IndexCache, indexCache)
            && ReferenceEquals(check.Reader, reader))
        {
            plan = check.Plan;

            if (check.EachRow && plan != null && !plan.Fits(reader))
            {
                return false;
            }
        }
        else
        {
            if (!Plans.TryGetValue(indexCache, out var holder))
            {
                return false;
            }

            plan = holder.Get(reader);

            // a SQLite column has the type of the value of each row (5 is an INTEGER, 5.5 a REAL in a DECIMAL column)
            var eachRow = dialectProvider.Kind == DbKind.Sqlite;
            var fits = plan != null && plan.Fits(reader);

            if (values != null)
            {
                last = new LastCheck(values, indexCache, reader, fits || eachRow ? plan : null, eachRow);
            }

            if (!fits)
            {
                return false;
            }
        }

        if (plan == null || plan.ModelType != obj.GetType())
        {
            return false;
        }

        try
        {
            plan.Read(obj, reader);
        }
        catch (Exception ex)
        {
            // a NULL in a column of a non-nullable property: check every column from now on,
            // the generic way reads the whole row again and reports a field that fails
            plan.CheckAllNulls();
            OrmLiteLog.Log.Debug($"The compiled reader of {plan.ModelType.Name} failed, the row is read field by field: {ex.Message}");
            return false;
        }

        if (plan.SlowFields.Length > 0)
        {
            PopulateSlowFields(dialectProvider, obj, reader, plan.SlowFields);
        }

        return true;
    }

    /// <summary>
    /// Reads the fields that have no typed read with their converters, like PopulateObjectWithSqlReader().
    /// </summary>
    private static void PopulateSlowFields(
        IOrmLiteDialectProvider dialectProvider,
        object obj,
        IDataReader reader,
        Tuple<FieldDefinition, int, IOrmLiteConverter>[] fields)
    {
        foreach (var (fieldDef, index, converter) in fields)
        {
            object value = null;
            try
            {
                value = converter.GetValue(reader, index, null);
                fieldDef.SetValue(obj, value == null ? fieldDef.FieldTypeDefaultValue : converter.FromDbValue(fieldDef.FieldType, value));
            }
            catch (Exception ex)
            {
                OrmLiteLog.Log.Error(ex, "Could not populate {0}.{1} with {2}: {3}", obj.GetType().Name, fieldDef.Name, value, ex.Message);

                if (OrmLiteConfig.ThrowOnError)
                {
                    throw;
                }
            }
        }
    }

    /// <summary>
    /// The last plan check of a thread.
    /// </summary>
    private sealed class LastCheck(object[] values, object indexCache, IDataReader reader, Plan plan, bool eachRow)
    {
        public readonly object[] Values = values;

        public readonly object IndexCache = indexCache;

        public readonly IDataReader Reader = reader;

        public readonly Plan Plan = plan;

        /// <summary>
        /// Whether the column types are checked for each row (SQLite).
        /// </summary>
        public readonly bool EachRow = eachRow;
    }

    /// <summary>
    /// Builds the plan of a column mapping with the column types of the first result set that uses it.
    /// </summary>
    private sealed class PlanHolder(Type modelType, Tuple<FieldDefinition, int, IOrmLiteConverter>[] indexCache)
    {
        private Plan plan;

        private bool built;

        public Plan Get(IDataReader reader)
        {
            if (this.built)
            {
                return this.plan;
            }

            lock (this)
            {
                if (!this.built)
                {
                    try
                    {
                        this.plan = Plan.Build(modelType, indexCache, reader);
                    }
                    catch (Exception ex)
                    {
                        OrmLiteLog.Log.Debug($"No compiled reader for {modelType.Name}: {ex.Message}");
                        this.plan = null;
                    }

                    this.built = true;
                }
            }

            return this.plan;
        }
    }

    /// <summary>
    /// The compiled reader of a column mapping.
    /// </summary>
    private sealed class Plan
    {
        private static readonly MethodInfo IsDBNullMethod = typeof(IDataRecord).GetMethod(nameof(IDataRecord.IsDBNull));

        private readonly Action<object, IDataReader> checkedRead;

        private Plan(
            Type modelType,
            int[] fastIndexes,
            Type[] columnTypes,
            Action<object, IDataReader> leanRead,
            Action<object, IDataReader> checkedRead,
            Tuple<FieldDefinition, int, IOrmLiteConverter>[] slowFields)
        {
            this.ModelType = modelType;
            this.FastIndexes = fastIndexes;
            this.ColumnTypes = columnTypes;
            this.Read = leanRead;
            this.checkedRead = checkedRead;
            this.SlowFields = slowFields;
        }

        public Type ModelType { get; }

        public int[] FastIndexes { get; }

        public Type[] ColumnTypes { get; }

        /// <summary>
        /// Reads the row, first without the IsDBNull() check of the non-nullable value type properties
        /// (the typed getters of the readers give 0 for NULL or throw), after a failure with all checks
        /// </summary>
        public Action<object, IDataReader> Read { get; private set; }

        public Tuple<FieldDefinition, int, IOrmLiteConverter>[] SlowFields { get; }

        /// <summary>
        /// Checks every column for NULL from now on.
        /// </summary>
        public void CheckAllNulls() => this.Read = this.checkedRead;

        /// <summary>
        /// Whether the columns of the result set have the types the plan reads.
        /// </summary>
        public bool Fits(IDataReader reader)
        {
            for (var i = 0; i < this.FastIndexes.Length; i++)
            {
                if (reader.GetFieldType(this.FastIndexes[i]) != this.ColumnTypes[i])
                {
                    return false;
                }
            }

            return true;
        }

        public static Plan Build(Type modelType, Tuple<FieldDefinition, int, IOrmLiteConverter>[] indexCache, IDataReader reader)
        {
            var objParam = Expression.Parameter(typeof(object), "obj");
            var readerParam = Expression.Parameter(typeof(IDataReader), "reader");
            var row = Expression.Variable(modelType, "row");

            var leanBody = new List<Expression> { Expression.Assign(row, Expression.Convert(objParam, modelType)) };
            var checkedBody = new List<Expression>(leanBody);
            var fastIndexes = new List<int>();
            var columnTypes = new List<Type>();
            var slowFields = new List<Tuple<FieldDefinition, int, IOrmLiteConverter>>();
            var anyLean = false;

            foreach (var entry in indexCache)
            {
                var (fieldDef, index, converter) = entry;
                var columnType = reader.GetFieldType(index);
                var assign = TypedAssign(fieldDef, converter, columnType, row, readerParam, index, lean: false);
                if (assign == null)
                {
                    slowFields.Add(entry);
                    continue;
                }

                checkedBody.Add(assign);
                var leanAssign = TypedAssign(fieldDef, converter, columnType, row, readerParam, index, lean: true);
                leanBody.Add(leanAssign);
                anyLean |= leanAssign is BinaryExpression { Right: not ConditionalExpression };
                fastIndexes.Add(index);
                columnTypes.Add(columnType);
            }

            if (fastIndexes.Count == 0)
            {
                return null;
            }

            Action<object, IDataReader> Compile(List<Expression> body) =>
                Expression.Lambda<Action<object, IDataReader>>(Expression.Block([row], body), objParam, readerParam).Compile();

            var checkedRead = Compile(checkedBody);
            var leanRead = !anyLean ? checkedRead : Compile(leanBody);

            return new Plan(modelType, [.. fastIndexes], [.. columnTypes], leanRead, checkedRead, [.. slowFields]);
        }

        /// <summary>
        /// row.Property = reader.IsDBNull(index) ? FieldTypeDefaultValue : (typed read), or null if the field has no typed read.
        /// A lean read of a non-nullable value type property has no IsDBNull() check: the typed getters
        /// give its default (0, false) for NULL or throw.
        /// </summary>
        private static Expression TypedAssign(
            FieldDefinition fieldDef,
            IOrmLiteConverter converter,
            Type columnType,
            ParameterExpression row,
            ParameterExpression reader,
            int index,
            bool lean)
        {
            var property = fieldDef.PropertyInfo;
            if (property is not { CanWrite: true } || property.GetIndexParameters().Length > 0 || fieldDef.TreatAsType != null
                || converter is not OrmLiteConverter || columnType == null)
            {
                return null;
            }

            var propertyType = property.PropertyType;
            var underlying = Nullable.GetUnderlyingType(propertyType) ?? propertyType;
            if (underlying != fieldDef.FieldType || underlying.IsEnum
                || !property.DeclaringType!.IsAssignableFrom(row.Type))
            {
                return null;
            }

            var read = ConverterRead(converter, underlying, columnType, reader, index);
            if (read == null)
            {
                // the converter must only read the value with reader.GetValue() and convert it like the core converters
                var converterType = converter.GetType();
                if (DeclaringType(converterType, nameof(OrmLiteConverter.GetValue), typeof(IDataReader), typeof(int), typeof(object[])) != typeof(OrmLiteConverter))
                {
                    return null;
                }

                var fromDbValue = DeclaringType(converterType, nameof(OrmLiteConverter.FromDbValue), typeof(Type), typeof(object));

                read = TypedRead(underlying, columnType, fromDbValue, reader, index);
                if (read == null)
                {
                    return null;
                }
            }

            if (read.Type != propertyType)
            {
                read = Expression.Convert(read, propertyType);
            }

            var target = Expression.Property(row, property);
            var nullValue = Expression.Constant(fieldDef.FieldTypeDefaultValue, propertyType);

            if (lean && propertyType.IsValueType && Nullable.GetUnderlyingType(propertyType) == null
                && Equals(fieldDef.FieldTypeDefaultValue, Activator.CreateInstance(propertyType)))
            {
                return Expression.Assign(target, read);
            }

            var isNull = Expression.Call(reader, IsDBNullMethod, Expression.Constant(index));

            return Expression.Assign(target, Expression.Condition(isNull, nullValue, read));
        }

        /// <summary>
        /// converter.ReadValue(reader, index) of a converter that reads the values of the field typed (dates),
        /// see <see cref="IOrmLiteTypedValueReader{T}"/>, or null.
        /// </summary>
        private static Expression ConverterRead(IOrmLiteConverter converter, Type fieldType, Type columnType, ParameterExpression reader, int index)
        {
            var readerType = typeof(IOrmLiteTypedValueReader<>).MakeGenericType(fieldType);
            if (!readerType.IsInstanceOfType(converter))
            {
                return null;
            }

            var converterType = converter.GetType();
            var readValue = converterType.GetMethod(
                nameof(IOrmLiteTypedValueReader<int>.ReadValue),
                BindingFlags.Public | BindingFlags.Instance,
                [typeof(IDataReader), typeof(int)]);
            if (readValue == null || readValue.ReturnType != fieldType)
            {
                return null;
            }

            // ReadValue() reads what GetValue() and FromDbValue() of its class read: a subclass must not override them
            foreach (var method in converterType.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                if (method.Name is nameof(OrmLiteConverter.GetValue) or nameof(OrmLiteConverter.FromDbValue)
                    && !method.DeclaringType!.IsAssignableFrom(readValue.DeclaringType))
                {
                    return null;
                }
            }

            var canRead = readerType.GetMethod(nameof(IOrmLiteTypedValueReader<int>.CanRead))!;
            if (!(bool)canRead.Invoke(converter, [columnType])!)
            {
                return null;
            }

            return Expression.Call(Expression.Constant(converter, converterType), readValue, reader, Expression.Constant(index));
        }

        /// <summary>
        /// The typed read of a column that gives the same value as converter.FromDbValue(reader.GetValue(index)).
        /// </summary>
        private static Expression TypedRead(Type fieldType, Type columnType, Type fromDbValue, ParameterExpression reader, int index)
        {
            Expression Get(string method) =>
                Expression.Call(reader, typeof(IDataRecord).GetMethod(method)!, Expression.Constant(index));

            var integerColumn = IntegerGetter(columnType);

            if (fromDbValue == typeof(IntegerConverter) && IsInteger(fieldType) && integerColumn != null)
            {
                // Convert.ToInt32() and the other conversions of ConvertNumber() throw on an overflow
                return columnType == fieldType ? Get(integerColumn) : Expression.ConvertChecked(Get(integerColumn), fieldType);
            }

            if (fromDbValue == typeof(FloatConverter))
            {
                if (fieldType == typeof(double) && columnType == typeof(double))
                {
                    return Get(nameof(IDataRecord.GetDouble));
                }

                if (fieldType == typeof(float) && columnType == typeof(float))
                {
                    return Get(nameof(IDataRecord.GetFloat));
                }

                if (fieldType == typeof(decimal) && columnType == typeof(decimal))
                {
                    return Get(nameof(IDataRecord.GetDecimal));
                }

                // Convert.ToDouble(long) etc. are plain conversions
                if (integerColumn != null && (fieldType == typeof(double) || fieldType == typeof(float) || fieldType == typeof(decimal)))
                {
                    return Expression.Convert(Get(integerColumn), fieldType);
                }

                return null;
            }

            if (fromDbValue == typeof(StringConverter) && fieldType == typeof(string) && columnType == typeof(string))
            {
                return Get(nameof(IDataRecord.GetString));
            }

            if (fromDbValue == typeof(BoolConverter) && fieldType == typeof(bool))
            {
                if (columnType == typeof(bool))
                {
                    return Get(nameof(IDataRecord.GetBoolean));
                }

                // 0 != Convert.ToInt64(value)
                return integerColumn != null
                    ? Expression.NotEqual(Expression.Convert(Get(integerColumn), typeof(long)), Expression.Constant(0L))
                    : null;
            }

            if (fromDbValue == typeof(GuidConverter) && fieldType == typeof(Guid) && columnType == typeof(Guid))
            {
                return Get(nameof(IDataRecord.GetGuid));
            }

            return null;
        }

        private static string IntegerGetter(Type columnType) =>
            columnType == typeof(int) ? nameof(IDataRecord.GetInt32)
            : columnType == typeof(long) ? nameof(IDataRecord.GetInt64)
            : columnType == typeof(short) ? nameof(IDataRecord.GetInt16)
            : columnType == typeof(byte) ? nameof(IDataRecord.GetByte)
            : null;

        private static bool IsInteger(Type type) =>
            type == typeof(int) || type == typeof(long) || type == typeof(short) || type == typeof(byte)
            || type == typeof(sbyte) || type == typeof(ushort) || type == typeof(uint) || type == typeof(ulong);

        /// <summary>
        /// The class that declares the override of a converter method, by its parameters: a name alone is ambiguous
        /// for converters with overloads, e.g. FromDbValue(object) of DateTimeConverter.
        /// </summary>
        private static Type DeclaringType(Type converterType, string method, params Type[] parameterTypes) =>
            converterType.GetMethod(method, BindingFlags.Public | BindingFlags.Instance, parameterTypes)?.DeclaringType;
    }
}
