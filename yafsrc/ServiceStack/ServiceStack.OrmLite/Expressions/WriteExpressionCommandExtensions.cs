// ***********************************************************************
// <copyright file="WriteExpressionCommandExtensions.cs" company="ServiceStack, Inc.">
//     Copyright (c) ServiceStack, Inc. All Rights Reserved.
// </copyright>
// <summary>Fork for YetAnotherForum.NET, Licensed under the Apache License, Version 2.0</summary>
// ***********************************************************************

using ServiceStack.OrmLite.Base.Text;

namespace ServiceStack.OrmLite;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Linq.Expressions;

/// <summary>
/// Class WriteExpressionCommandExtensions.
/// </summary>
internal static class WriteExpressionCommandExtensions
{
    /// <param name="dbCmd">The database command.</param>
    extension(IDbCommand dbCmd)
    {
        /// <summary>
        /// Update only Fields.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="model">The model.</param>
        /// <param name="onlyFields">The only fields.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        public int UpdateOnlyFields<T>(T model,
            SqlExpression<T> onlyFields,
            Action<IDbCommand> commandFilter = null)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            UpdateOnlySql(dbCmd, model, onlyFields);
            commandFilter?.Invoke(dbCmd);
            return dbCmd.ExecNonQuery();
        }

        /// <summary>
        /// Updates the only SQL.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="model">The model.</param>
        /// <param name="onlyFields">The only fields.</param>
        internal void UpdateOnlySql<T>(T model, SqlExpression<T> onlyFields)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, model);

            var fieldsToUpdate = dbCmd.WithRuleFields<T>(onlyFields.UpdateFields.Count == 0
                    ? onlyFields.GetAllFields()
                : onlyFields.UpdateFields, forInsert: false);

            onlyFields.CopyParamsTo(dbCmd);

            dbCmd.SetUpdateRuleValues<T>(model, fieldsToUpdate);
            dbCmd.GetDialectProvider().PrepareUpdateRowStatement(dbCmd, model, fieldsToUpdate);

            if (!onlyFields.WhereExpression.IsNullOrEmpty())
            {
                dbCmd.CommandText += " " + onlyFields.WhereExpression;
            }
        }

        /// <summary>
        /// Updates the only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="obj">The object.</param>
        /// <param name="onlyFields">The only fields.</param>
        /// <param name="where">The where.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        /// <exception cref="System.ArgumentNullException">onlyFields</exception>
        internal int UpdateOnlyFields<T>(T obj,
            Expression<Func<T, object>> onlyFields = null,
            Expression<Func<T, bool>> where = null,
            Action<IDbCommand> commandFilter = null)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            ArgumentNullException.ThrowIfNull(onlyFields);

            var q = dbCmd.CreateQuery<T>();
            q.Update(onlyFields);
            q.Where(where);
            return dbCmd.UpdateOnlyFields(obj, q, commandFilter);
        }

        /// <summary>
        /// Updates the only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="obj">The object.</param>
        /// <param name="onlyFields">The only fields.</param>
        /// <param name="where">The where.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        /// <exception cref="System.ArgumentNullException">onlyFields</exception>
        internal int UpdateOnlyFields<T>(T obj,
            string[] onlyFields = null,
            Expression<Func<T, bool>> where = null,
            Action<IDbCommand> commandFilter = null)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            ArgumentNullException.ThrowIfNull(onlyFields);

            var q = dbCmd.CreateQuery<T>();
            q.Update(onlyFields);
            q.Where(where);
            return dbCmd.UpdateOnlyFields(obj, q, commandFilter);
        }

        /// <summary>
        /// Updates the only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="q">The q.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        internal int UpdateOnlyFields<T>(Expression<Func<T>> updateFields,
            SqlExpression<T> q,
            Action<IDbCommand> commandFilter = null)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            var cmd = dbCmd.InitUpdateOnly(updateFields, q);
            commandFilter?.Invoke(cmd);
            return cmd.ExecNonQuery();
        }

        /// <summary>
        /// Updates the only.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="q">The q.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        internal int UpdateOnly<T>(Expression<Func<T>> updateFields,
            SqlExpression<T> q,
            Action<IDbCommand> commandFilter = null)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            var cmd = dbCmd.InitUpdateOnly(updateFields, q);
            commandFilter?.Invoke(cmd);
            return cmd.ExecNonQuery();
        }

        /// <summary>
        /// Initializes the update only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="q">The q.</param>
        /// <returns>IDbCommand.</returns>
        /// <exception cref="System.ArgumentNullException">updateFields</exception>
        internal IDbCommand InitUpdateOnly<T>(Expression<Func<T>> updateFields, SqlExpression<T> q)
        {
            ArgumentNullException.ThrowIfNull(updateFields);

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, updateFields.EvalFactoryFn());

            q.CopyParamsTo(dbCmd);

            var updateFieldValues = dbCmd.WithUpdateRuleValues<T>(updateFields.AssignedValues());
            dbCmd.GetDialectProvider().PrepareUpdateRowStatement<T>(dbCmd, updateFieldValues, q.WhereExpression);

            return dbCmd;
        }

        /// <summary>
        /// Update the fields of the rows matching a compiled query, which reuses the SQL of its WHERE clause
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="where">The bound compiled query.</param>
        /// <returns>IDbCommand.</returns>
        internal IDbCommand InitUpdateOnly<T>(Expression<Func<T>> updateFields, BoundQuery<T> where)
        {
            ArgumentNullException.ThrowIfNull(updateFields);
            ArgumentNullException.ThrowIfNull(where);

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, updateFields.EvalFactoryFn());

            var whereExpression = where.ToWhereExpression(); // creates its db params
            dbCmd.AddParams(where.Params);

            var updateFieldValues = dbCmd.WithUpdateRuleValues<T>(updateFields.AssignedValues());
            dbCmd.GetDialectProvider().PrepareUpdateRowStatement<T>(dbCmd, updateFieldValues, whereExpression);
            return dbCmd;
        }

        /// <summary>
        /// Add to the fields of the rows matching a compiled query, which reuses the SQL of its WHERE clause
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="where">The bound compiled query.</param>
        /// <returns>IDbCommand.</returns>
        internal IDbCommand InitUpdateAdd<T>(Expression<Func<T>> updateFields, BoundQuery<T> where)
        {
            ArgumentNullException.ThrowIfNull(updateFields);
            ArgumentNullException.ThrowIfNull(where);

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, updateFields.EvalFactoryFn());

            var whereExpression = where.ToWhereExpression(); // creates its db params
            dbCmd.AddParams(where.Params);

            dbCmd.PrepareUpdateRowAddStatement<T>(updateFields.AssignedValues(), whereExpression);
            return dbCmd;
        }

        /// <summary>
        /// Updates the only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="whereExpression">The where expression.</param>
        /// <param name="dbParams">The database parameters.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        internal int UpdateOnlyFields<T>(Expression<Func<T>> updateFields,
            string whereExpression,
            IEnumerable<IDbDataParameter> dbParams,
            Action<IDbCommand> commandFilter = null)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            var cmd = dbCmd.InitUpdateOnly(updateFields, whereExpression, dbParams);
            commandFilter?.Invoke(cmd);
            return cmd.ExecNonQuery();
        }

        /// <summary>
        /// Initializes the update only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="whereExpression">The where expression.</param>
        /// <param name="sqlParams">The SQL parameters.</param>
        /// <returns>IDbCommand.</returns>
        /// <exception cref="System.ArgumentNullException">updateFields</exception>
        internal IDbCommand InitUpdateOnly<T>(Expression<Func<T>> updateFields, string whereExpression, IEnumerable<IDbDataParameter> sqlParams)
        {
            ArgumentNullException.ThrowIfNull(updateFields);

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, updateFields.EvalFactoryFn());

            dbCmd.SetParameters(sqlParams);
            whereExpression = dbCmd.AddFilterToWhereExpression(typeof(T), whereExpression);

            var updateFieldValues = dbCmd.WithUpdateRuleValues<T>(updateFields.AssignedValues());
            dbCmd.GetDialectProvider().PrepareUpdateRowStatement<T>(dbCmd, updateFieldValues, whereExpression);

            return dbCmd;
        }

        /// <summary>
        /// Updates the add.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="q">The q.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        public int UpdateAdd<T>(Expression<Func<T>> updateFields,
            SqlExpression<T> q,
            Action<IDbCommand> commandFilter)
        {
            var cmd = dbCmd.InitUpdateAdd(updateFields, q);
            commandFilter?.Invoke(cmd);
            return cmd.ExecNonQuery();
        }

        /// <summary>
        /// Initializes the update add.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="q">The q.</param>
        /// <returns>IDbCommand.</returns>
        /// <exception cref="System.ArgumentNullException">updateFields</exception>
        internal IDbCommand InitUpdateAdd<T>(Expression<Func<T>> updateFields, SqlExpression<T> q)
        {
            ArgumentNullException.ThrowIfNull(updateFields);

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, updateFields.EvalFactoryFn());

            q.CopyParamsTo(dbCmd);

            dbCmd.PrepareUpdateRowAddStatement<T>(updateFields.AssignedValues(), q.WhereExpression);

            return dbCmd;
        }

        /// <summary>
        /// Updates the only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="where">The where.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        /// <exception cref="System.ArgumentNullException">updateFields</exception>
        public int UpdateOnlyFields<T>(Dictionary<string, object> updateFields,
            Expression<Func<T, bool>> where,
            Action<IDbCommand> commandFilter = null)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            ArgumentNullException.ThrowIfNull(updateFields);

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, updateFields.ToFilterType<T>());
            updateFields = dbCmd.WithUpdateRuleValues<T>(updateFields);

            var q = dbCmd.CreateQuery<T>();
            q.Where(where);
            q.PrepareUpdateStatement(dbCmd, updateFields);
            return dbCmd.UpdateAndVerify<T>(commandFilter, updateFields.ContainsKey(ModelDefinition.RowVersionName));
        }
    }

    /// <summary>
    /// The WHERE of all fields of a composite primary key, removed from the fields to update.
    /// </summary>
    private static string GetCompositeKeyWhereExpression<T>(this IOrmLiteDialectProvider dialectProvider,
        ModelDefinition modelDef, Dictionary<string, object> updateFields, out object[] args)
    {
        // the row of a composite key is found by all its fields, each one is removed from the fields to update
        var where = new List<string>();
        var values = new List<object>();
        foreach (var fieldDef in modelDef.FieldDefinitions)
        {
            if (!fieldDef.IsPrimaryKey)
            {
                continue;
            }

            var key = updateFields.Keys.FirstOrDefault(
                k => k.Equals(fieldDef.Name, StringComparison.OrdinalIgnoreCase)
                     || fieldDef.Alias != null && k.Equals(fieldDef.Alias, StringComparison.OrdinalIgnoreCase));

            if (key == null || updateFields[key] == null)
            {
                throw new NotSupportedException(
                    $"UpdateOnly<{typeof(T).Name}> requires a '{fieldDef.Name}' Primary Key Value");
            }

            where.Add(dialectProvider.GetQuotedColumnName(fieldDef.FieldName) + " = {" + values.Count + "}");
            values.Add(updateFields[key]);
            updateFields.Remove(key);
        }

        if (modelDef.RowVersion != null && updateFields.TryGetValue(ModelDefinition.RowVersionName, out var rowVersion))
        {
            where.Add(dialectProvider.GetRowVersionColumn(modelDef.RowVersion) + " = {" + values.Count + "}");
            values.Add(rowVersion);
        }

        args = [.. values];
        return "(" + string.Join(" AND ", where) + ")";
    }

    /// <summary>
    /// Gets the update only where expression.
    /// </summary>
    /// <typeparam name="T">The Model</typeparam>
    /// <param name="dialectProvider">The dialect provider.</param>
    /// <param name="updateFields">The update fields.</param>
    /// <param name="args">The arguments.</param>
    /// <returns>System.String.</returns>
    /// <exception cref="System.NotSupportedException">'{typeof(T).Name}' does not have a primary key</exception>
    internal static string GetUpdateOnlyWhereExpression<T>(this IOrmLiteDialectProvider dialectProvider,
                                                           Dictionary<string, object> updateFields, out object[] args)
    {
        var modelDef = typeof(T).GetModelDefinition();
        var pkField = modelDef.PrimaryKey;
        if (pkField == null)
        {
            throw new NotSupportedException($"'{typeof(T).Name}' does not have a primary key");
        }

        if (modelDef.HasCompositePrimaryKey)
        {
            return dialectProvider.GetCompositeKeyWhereExpression<T>(modelDef, updateFields, out args);
        }

        var idValue = updateFields.TryRemove(pkField.Name, out var nameValue)
                          ? nameValue
                          : pkField.Alias != null && updateFields.TryRemove(pkField.Alias, out var aliasValue)
                              ? aliasValue
                              : null;

        if (idValue == null)
        {
            // the key in another case is removed from the fields (it was removed from a copy and updated too), a
            // missing key throws (the exception was the value of the key)
            var key = updateFields.Keys.FirstOrDefault(
                          k => k.Equals(pkField.Name, StringComparison.OrdinalIgnoreCase)
                               || pkField.Alias != null && k.Equals(pkField.Alias, StringComparison.OrdinalIgnoreCase));

            if (key == null || updateFields[key] == null)
            {
                throw new NotSupportedException(
                    $"UpdateOnly<{typeof(T).Name}> requires a '{pkField.Name}' Primary Key Value");
            }

            idValue = updateFields[key];
            updateFields.Remove(key);
        }

        if (modelDef.RowVersion == null || !updateFields.TryGetValue(ModelDefinition.RowVersionName, out var rowVersion))
        {
            args = [idValue];
            return "(" + dialectProvider.GetQuotedColumnName(pkField.FieldName) + " = {0})";
        }

        args = [idValue, rowVersion];
        return "(" + dialectProvider.GetQuotedColumnName(pkField.FieldName) + " = {0} AND " + dialectProvider.GetRowVersionColumn(modelDef.RowVersion) + " = {1})";
    }

    /// <param name="dbCmd">The database command.</param>
    extension(IDbCommand dbCmd)
    {
        /// <summary>
        /// Updates the only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        public int UpdateOnlyFields<T>(Dictionary<string, object> updateFields,
            Action<IDbCommand> commandFilter = null,
            bool applyRules = true)
        {
            return dbCmd.UpdateOnlyReferences<T>(updateFields, dbFields =>
            {
                var whereExpr = dbCmd.GetDialectProvider().GetUpdateOnlyWhereExpression<T>(dbFields, out var exprArgs);
                dbCmd.PrepareUpdateOnly<T>(dbFields, whereExpr, exprArgs, applyRules);
                return dbCmd.UpdateAndVerify<T>(commandFilter, dbFields.ContainsKey(ModelDefinition.RowVersionName));
            });
        }

        /// <summary>
        /// Updates the only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="whereExpression">The where expression.</param>
        /// <param name="whereParams">The where parameters.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        public int UpdateOnlyFields<T>(Dictionary<string, object> updateFields,
            string whereExpression,
            object[] whereParams,
            Action<IDbCommand> commandFilter = null)
        {
            return dbCmd.UpdateOnlyReferences<T>(updateFields, dbFields =>
            {
                dbCmd.PrepareUpdateOnly<T>(dbFields, whereExpression, whereParams);
                return dbCmd.UpdateAndVerify<T>(commandFilter, dbFields.ContainsKey(ModelDefinition.RowVersionName));
            });
        }

        /// <summary>
        /// The update only references.
        /// </summary>
        /// <typeparam name="T">#
        /// The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="fn">The fn.</param>
        /// <returns>The <see cref="int" />.</returns>
        /// <exception cref="System.ArgumentNullException">updateFields</exception>
        public int UpdateOnlyReferences<T>(Dictionary<string, object> updateFields, Func<Dictionary<string, object>, int> fn)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            ArgumentNullException.ThrowIfNull(updateFields);

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, updateFields.ToFilterType<T>());

            var dbFields = updateFields;
            var modelDef = ModelDefinition<T>.Definition;
            var hasReferences = modelDef.HasAnyReferences(updateFields.Keys);
            if (hasReferences)
            {
                dbFields = [];
                foreach (var entry in updateFields)
                {
                    if (!modelDef.IsReference(entry.Key))
                    {
                        dbFields[entry.Key] = entry.Value;
                    }
                }
            }

            var ret = fn(dbFields);

            if (hasReferences)
            {
                var instance = updateFields.FromObjectDictionary<T>();
                dbCmd.SaveAllReferences(instance);
            }
            return ret;
        }

        /// <summary>
        /// Prepares the update only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="whereExpression">The where expression.</param>
        /// <param name="whereParams">The where parameters.</param>
        /// <param name="applyRules">if set to <c>true</c> applies the connection's write rules.</param>
        /// <exception cref="System.ArgumentNullException">updateFields</exception>
        internal void PrepareUpdateOnly<T>(Dictionary<string, object> updateFields, string whereExpression, object[] whereParams,
            bool applyRules = true)
        {
            ArgumentNullException.ThrowIfNull(updateFields);

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, updateFields.ToFilterType<T>());
            if (applyRules)
            {
                updateFields = dbCmd.WithUpdateRuleValues<T>(updateFields);
            }

            var q = dbCmd.CreateQuery<T>();
            q.Where(whereExpression, whereParams);
            q.PrepareUpdateStatement(dbCmd, updateFields);
        }

        /// <summary>
        /// Updates the non defaults.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="item">The item.</param>
        /// <param name="where">The where.</param>
        /// <returns>System.Int32.</returns>
        public int UpdateNonDefaults<T>(T item, Expression<Func<T, bool>> where)
        {
            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, item);

            var q = dbCmd.CreateQuery<T>();
            q.Where(where);
            dbCmd.PrepareUpdateStatement(q, item, excludeDefaults: true);
            return dbCmd.ExecNonQuery();
        }

        /// <summary>
        /// Updates the specified item.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="item">The item.</param>
        /// <param name="expression">The expression.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        public int Update<T>(T item, Expression<Func<T, bool>> expression, Action<IDbCommand> commandFilter = null)
        {
            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, item);

            var q = dbCmd.CreateQuery<T>();
            q.Where(expression);
            dbCmd.PrepareUpdateStatement(q, item);
            commandFilter?.Invoke(dbCmd);
            return dbCmd.ExecNonQuery();
        }

        /// <summary>
        /// UPDATE statement of the object's fields, with the values of the connection's rules
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="dbCmd">The database command.</param>
        /// <param name="q">The query.</param>
        /// <param name="item">The item.</param>
        /// <param name="excludeDefaults">if set to <c>true</c> [exclude defaults].</param>
        internal void PrepareUpdateStatement<T>(SqlExpression<T> q, T item, bool excludeDefaults = false)
        {
            dbCmd.SetUpdateRuleValues<T>(item, excludeDefaults: excludeDefaults);
            q.PrepareUpdateStatement(dbCmd, item, excludeDefaults);
        }
        /// <summary>
        /// Updates the specified update only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="updateOnly">The update only.</param>
        /// <param name="where">The where.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        public int Update<T>(object updateOnly, Expression<Func<T, bool>> where = null, Action<IDbCommand> commandFilter = null)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, updateOnly.ToFilterType<T>());
            updateOnly = dbCmd.WithUpdateRuleValues<T>(updateOnly);

            var q = dbCmd.CreateQuery<T>();
            var whereSql = q.Where(where).WhereExpression;
            q.CopyParamsTo(dbCmd);
            var hadRowVersion = dbCmd.PrepareUpdateAnonSql<T>(dbCmd.GetDialectProvider(), updateOnly, whereSql);

            return dbCmd.UpdateAndVerify<T>(commandFilter, hadRowVersion);
        }

        /// <summary>
        /// Prepares the update anon SQL.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="dialectProvider">The dialect provider.</param>
        /// <param name="updateOnly">The update only.</param>
        /// <param name="whereSql">The where SQL.</param>
        /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
        internal bool PrepareUpdateAnonSql<T>(IOrmLiteDialectProvider dialectProvider, object updateOnly, string whereSql)
        {
            var sql = StringBuilderCache.Allocate();
            var modelDef = typeof(T).GetModelDefinition();
            var fields = modelDef.FieldDefinitionsArray;

            var fieldDefs = new List<FieldDefinition>();
            if (updateOnly is IDictionary d)
            {
                foreach (DictionaryEntry entry in d)
                {
                    var fieldDef = modelDef.GetFieldDefinition((string)entry.Key);
                    if (fieldDef == null || fieldDef.ShouldSkipUpdate())
                    {
                        continue;
                    }
                    fieldDefs.Add(fieldDef);
                }
            }
            else
            {
                foreach (var setField in updateOnly.GetType().GetPublicProperties())
                {
                    var fieldDef = fields.FirstOrDefault(x =>
                        string.Equals(x.Name, setField.Name, StringComparison.OrdinalIgnoreCase));
                    if (fieldDef == null || fieldDef.ShouldSkipUpdate())
                    {
                        continue;
                    }
                    fieldDefs.Add(fieldDef);
                }
            }

            var hadRowVersion = false;
            foreach (var fieldDef in fieldDefs)
            {
                var value = fieldDef.GetValue(updateOnly);
                if (fieldDef.IsPrimaryKey || fieldDef.AutoIncrement || fieldDef.IsRowVersion)
                {
                    if (fieldDef.IsRowVersion)
                    {
                        hadRowVersion = true;
                    }

                    whereSql += string.IsNullOrEmpty(whereSql) ? "WHERE " : " AND ";
                    whereSql += $"{dialectProvider.GetQuotedColumnName(fieldDef)} = {dialectProvider.AddQueryParam(dbCmd, value, fieldDef).ParameterName}";
                    continue;
                }

                if (sql.Length > 0)
                {
                    sql.Append(", ");
                }

                sql
                    .Append(dialectProvider.GetQuotedColumnName(fieldDef))
                    .Append('=')
                    .Append(dialectProvider.GetUpdateParam(dbCmd, value, fieldDef));
            }

            dbCmd.CommandText = $"UPDATE {dialectProvider.GetQuotedTableName(modelDef)} " +
                                $"SET {StringBuilderCache.ReturnAndFree(sql)} {whereSql}";

            return hadRowVersion;
        }

        /// <summary>
        /// Inserts the only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="obj">The object.</param>
        /// <param name="onlyFields">The only fields.</param>
        /// <param name="selectIdentity">if set to <c>true</c> [select identity].</param>
        /// <returns>System.Int64.</returns>
        public long InsertOnly<T>(T obj, string[] onlyFields, bool selectIdentity)
        {
            OrmLiteConfig.InsertFilter?.Invoke(dbCmd, obj);

            var dialectProvider = dbCmd.GetDialectProvider();
            var sql = dbCmd.ToInsertOnlyStatement(obj, onlyFields);

            return selectIdentity ? dbCmd.ExecLongScalar(sql + dialectProvider.GetLastInsertIdSqlSuffix<T>()) : dbCmd.ExecuteSql(sql);
        }

        /// <summary>
        /// Upserts the specified model.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="model">The model.</param>
        /// <param name="q">The q.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        internal int Upsert<T>(T model,
            SqlExpression<T> q,
            Action<IDbCommand> commandFilter = null)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            OrmLiteConfig.UpdateFilter?.Invoke(dbCmd, model);

            var cmd = dbCmd.InitUpsert(model, q);
            commandFilter?.Invoke(cmd);
            return cmd.ExecNonQuery();
        }

        /// <summary>
        /// INSERT statement of the object's fields and its params, with the values of the connection's rules
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="dbCmd">The database command.</param>
        /// <param name="obj">The object.</param>
        /// <param name="onlyFields">The only fields.</param>
        /// <returns>System.String.</returns>
        internal string ToInsertOnlyStatement<T>(T obj, ICollection<string> onlyFields)
        {
            var dialectProvider = dbCmd.GetDialectProvider();
            dbCmd.SetInsertRuleValues<T>(obj);
            var sql = dialectProvider.ToInsertRowStatement(dbCmd, obj, dbCmd.WithRuleFields<T>(onlyFields, forInsert: true));
            dialectProvider.SetParameterValues<T>(dbCmd, obj);
            return sql;
        }

        /// <summary>
        /// Inserts the only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="insertFields">The insert fields.</param>
        /// <param name="selectIdentity">if set to <c>true</c> [select identity].</param>
        /// <returns>System.Int64.</returns>
        public long InsertOnly<T>(Expression<Func<T>> insertFields, bool selectIdentity)
        {
            dbCmd.InitInsertOnly(insertFields);

            return selectIdentity ? dbCmd.ExecLongScalar(dbCmd.CommandText + dbCmd.GetDialectProvider().GetLastInsertIdSqlSuffix<T>()) : dbCmd.ExecNonQuery();
        }

        /// <summary>
        /// Initializes the upsert.
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="model">The model.</param>
        /// <param name="q">The q.</param>
        /// <returns>IDbCommand.</returns>
        internal IDbCommand InitUpsert<T>(T model, SqlExpression<T> q)
        {
            OrmLiteUtils.AssertNotAnonType<T>();

            q.CopyParamsTo(dbCmd);

            dbCmd.GetDialectProvider().PrepareUpsertRowStatement(dbCmd, model, q.WhereExpression);

            return dbCmd;
        }

        /// <summary>
        /// Initializes the insert only.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="insertFields">The insert fields.</param>
        /// <returns>IDbCommand.</returns>
        /// <exception cref="System.ArgumentNullException">insertFields</exception>
        internal IDbCommand InitInsertOnly<T>(Expression<Func<T>> insertFields)
        {
            ArgumentNullException.ThrowIfNull(insertFields);

            OrmLiteConfig.InsertFilter?.Invoke(dbCmd, insertFields.EvalFactoryFn());

            var fieldValuesMap = dbCmd.WithInsertRuleValues<T>(insertFields.AssignedValues());
            dbCmd.GetDialectProvider().PrepareInsertRowStatement<T>(dbCmd, fieldValuesMap);
            return dbCmd;
        }

        /// <summary>
        /// Deletes the specified where.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="where">The where.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        public int Delete<T>(Expression<Func<T, bool>> where, Action<IDbCommand> commandFilter = null)
        {
            var ev = dbCmd.CreateQuery<T>();
            ev.Where(where);
            return dbCmd.Delete(ev, commandFilter);
        }

        /// <summary>
        /// Deletes the specified where.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="where">The where.</param>
        /// <param name="commandFilter">The command filter.</param>
        /// <returns>System.Int32.</returns>
        public int Delete<T>(SqlExpression<T> where, Action<IDbCommand> commandFilter = null)
        {
            var sql = where.ToDeleteRowStatement();
            return dbCmd.ExecuteSql(sql, where.Params, commandFilter);
        }

        /// <summary>
        /// Deletes the where.
        /// </summary>
        /// <typeparam name="T">The Model</typeparam>
        /// <param name="whereFilter">The where filter.</param>
        /// <param name="whereParams">The where parameters.</param>
        /// <returns>System.Int32.</returns>
        public int DeleteWhere<T>(string whereFilter, object[] whereParams)
        {
            var q = dbCmd.CreateQuery<T>();
            q.Where(whereFilter, whereParams);
            var sql = q.ToDeleteRowStatement();
            return dbCmd.ExecuteSql(sql, q.Params);
        }
    }
}