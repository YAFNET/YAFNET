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

namespace YAF.Core.Extensions;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Data;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

using YAF.Types.Interfaces.Data;

/// <summary>
///     The generic queries of the repositories (select, insert, update, delete); the write methods raise the
///     repository events.
/// </summary>
public static class IRepositoryExtensions
{
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, new()
    {
        /// <summary>
        /// Deletes all rows of the table.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if rows were deleted.
        /// </returns>
        public bool DeleteAll()
        {
            var success = repository.DbAccess.Execute(db => db.Connection.DeleteAll<T>()) > 0;

            if (success)
            {
                repository.FireDeleted();
            }

            return success;
        }

        /// <summary>
        /// Deletes the rows that match the criteria.
        /// </summary>
        /// <param name="criteria">
        /// The criteria.
        /// </param>
        /// <returns>
        /// The number of deleted rows.
        /// </returns>
        public int Delete(Expression<Func<T, bool>> criteria)
        {
            var deleted = repository.DbAccess.Execute(db => db.Connection.Delete(criteria));

            if (deleted > 0)
            {
                repository.FireDeleted();
            }

            return deleted;
        }

        /// <summary>
        /// Deletes the rows that match the criteria.
        /// </summary>
        /// <param name="criteria">
        /// The criteria.
        /// </param>
        /// <param name="token">
        /// The cancellation token
        /// </param>
        /// <returns>
        /// The number of deleted rows.
        /// </returns>
        public async Task<int> DeleteAsync(Expression<Func<T, bool>> criteria,
            CancellationToken token = default)
        {
            var deleted = await repository.DbAccess.ExecuteAsync(db => db.DeleteAsync(criteria, token: token));

            if (deleted > 0)
            {
                repository.FireDeleted();
            }

            return deleted;
        }
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, IHaveID, new()
    {
        /// <summary>
        /// Deletes the entity with the id.
        /// </summary>
        /// <param name="id">
        /// The id.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if one row was deleted.
        /// </returns>
        public bool DeleteById(int id)
        {
            var success = repository.DbAccess.Execute(db => db.Connection.DeleteById<T>(id)) == 1;
            if (success)
            {
                repository.FireDeleted();
            }

            return success;
        }

        /// <summary>
        /// Deletes the entity with the id.
        /// </summary>
        /// <param name="id">
        /// The id.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if one row was deleted.
        /// </returns>
        public async Task<bool> DeleteByIdAsync(int id)
        {
            var success = await repository.DbAccess.ExecuteAsync(db => db.DeleteByIdAsync<T>(id)) == 1;
            if (success)
            {
                repository.FireDeleted();
            }

            return success;
        }

        /// <summary>
        /// Deletes the entities with the ids.
        /// </summary>
        /// <param name="ids">The ids.</param>
        /// <param name="token">the cancellation token.</param>
        /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
        public async Task DeleteByIdsAsync(IEnumerable<int> ids,
            CancellationToken token = default)
        {
            var enumerable = ids.ToList();

            await repository.DbAccess.ExecuteAsync(db => db.DeleteByIdsAsync<T>(enumerable, token: token));

            repository.FireDeleted();
        }
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : IEntity, IHaveBoardID, new()
    {
        /// <summary>
        /// Gets all entities of the board, or of the current board if none is specified.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <returns>
        /// The entities of the board.
        /// </returns>
        public IList<T> GetByBoardId(int? boardId = null)
        {
            var newBoardId = boardId ?? repository.BoardID;

            return repository.DbAccess.Execute(db => db.Connection.Where<T>(new { BoardID = newBoardId }));
        }

        /// <summary>
        /// Gets all entities of the board, or of the current board if none is specified.
        /// </summary>
        /// <param name="boardId">
        /// The board id.
        /// </param>
        /// <returns>
        /// The entities of the board.
        /// </returns>
        public Task<List<T>> GetByBoardIdAsync(int? boardId = null)
        {
            var newBoardId = boardId ?? repository.BoardID;

            return repository.DbAccess.ExecuteAsync(db => db.WhereAsync<T>(new { BoardID = newBoardId }));
        }
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, new()
    {
        /// <summary>
        /// Inserts the entity.
        /// </summary>
        /// <param name="entity">
        /// The entity.
        /// </param>
        /// <param name="selectIdentity">
        /// If set to <see langword="true"/>, the id of the new row is returned.
        /// </param>
        /// <returns>
        /// The id of the new row, or the number of inserted rows when <paramref name="selectIdentity"/> is
        /// <see langword="false"/>.
        /// </returns>
        public int Insert(T entity,
            bool selectIdentity = true)
        {
            ArgumentNullException.ThrowIfNull(entity);

            var newId = repository.DbAccess.Execute(db => db.Connection.Insert(entity, selectIdentity));

            repository.FireNew();

            return newId.ToType<int>();
        }

        /// <summary>
        /// Inserts the entity.
        /// </summary>
        /// <param name="entity">
        /// The entity.
        /// </param>
        /// <param name="selectIdentity">
        /// If set to <see langword="true"/>, the id of the new row is returned.
        /// </param>
        /// <param name="token">The cancellation token.</param>
        /// <returns>
        /// The id of the new row, or the number of inserted rows when <paramref name="selectIdentity"/> is
        /// <see langword="false"/>.
        /// </returns>
        public async Task<int> InsertAsync(T entity,
            bool selectIdentity = true,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(entity);

            var newId = await repository.DbAccess.ExecuteAsync(db => db.InsertAsync(entity, selectIdentity, token: token));

            repository.FireNew();

            return newId.ToType<int>();
        }
    }

    /// <param name="repository">The repository.</param>
    /// <typeparam name="T">The Model.</typeparam>
    extension<T>(IRepository<T> repository) where T : IEntity
    {
        /// <summary>
        /// Uses the most optimal approach to bulk insert multiple rows for each RDBMS provider.
        /// </summary>
        /// <param name="inserts">The inserts.</param>
        public void BulkInsert(IEnumerable<T> inserts)
        {
            var insertList = inserts.ToList();

            repository.DbAccess.Execute(
                db =>
                {
                    db.Connection.BulkInsert(insertList, new BulkInsertConfig
                    {
                        Mode = BulkInsertMode.Sql
                    });
                    return insertList.Count;
                });
        }

        /// <summary>
        /// Uses the most optimal approach to bulk insert multiple rows for each RDBMS provider.
        /// </summary>
        /// <param name="inserts">The inserts.</param>
        public async Task BulkInsertAsync(IEnumerable<T> inserts)
        {
            var insertList = inserts.ToList();

            await repository.DbAccess.ExecuteAsync(
                async db =>
                {
                    await db.BulkInsertAsync(insertList, new BulkInsertConfig
                    {
                        Mode = BulkInsertMode.Sql
                    });
                    return insertList.Count;
                });
        }
    }

    /// <summary>
    /// Updates the row that matches the condition with the entity, or inserts the entity if no row matches.
    /// </summary>
    /// <typeparam name="T">The entity type.</typeparam>
    /// <param name="repository">The repository.</param>
    /// <param name="entity">The entity.</param>
    /// <param name="where">The condition that finds the existing row.</param>
    public static void Upsert<T>(
        this IRepository<T> repository,
        T entity,
        Expression<Func<T, bool>> where)
        where T : class, IEntity
    {
        ArgumentNullException.ThrowIfNull(entity);

        repository.DbAccess.Upsert(entity, where);
    }


    /// <summary>
    /// Updates the entity when it has an id, otherwise inserts it.
    /// </summary>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <param name="entity">
    /// The entity.
    /// </param>
    /// <returns>
    /// The id of the entity (of the new row when it was inserted).
    /// </returns>
    public async static Task<int> UpsertAsync<T>(
        this IRepository<T> repository,
        T entity)
        where T : class, IEntity, IHaveID, new()
    {
        ArgumentNullException.ThrowIfNull(entity);

        var newId = entity.ID;

        if (entity.ID > 0)
        {
            await repository.UpdateAsync(entity);
        }
        else
        {
            newId = await repository.InsertAsync(entity, selectIdentity: true);
        }

        return newId;
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, new()
    {
        /// <summary>
        /// Updates all fields of the entity (the row is found by its primary key).
        /// </summary>
        /// <param name="entity">
        /// The entity.
        /// </param>
        /// <returns>
        /// <see langword="true"/> if a row was updated.
        /// </returns>
        public bool Update(T entity)
        {
            ArgumentNullException.ThrowIfNull(entity);

            var success = repository.DbAccess.Update(entity) > 0;

            repository.FireUpdated();

            return success;
        }

        /// <summary>
        /// Updates all fields of the entity (the row is found by its primary key).
        /// </summary>
        /// <param name="entity">
        /// The entity.
        /// </param>
        /// <param name="token">
        /// The cancellation token
        /// </param>
        /// <returns>
        /// The number of updated rows.
        /// </returns>
        public async Task<int> UpdateAsync(T entity,
            CancellationToken token = default)
        {
            ArgumentNullException.ThrowIfNull(entity);

            var updated = await repository.DbAccess.UpdateAsync(entity, token);

            repository.FireUpdated();

            return updated;
        }
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, IHaveID, new()
    {
        /// <summary>
        /// Adds the values of the fields in <paramref name="updateFields"/> to the fields of the rows that match the
        /// where condition (if any): numeric fields get an increment sql, which is useful to change counters without
        /// concurrency conflicts, e.g.
        /// <c>UpdateAdd(() =&gt; new Person { Age = 5 }, p =&gt; p.LastName == "Hendrix")</c> runs
        /// <c>UPDATE "Person" SET "Age" = "Age" + 5 WHERE ("LastName" = 'Hendrix')</c>.
        /// </summary>
        /// <param name="updateFields">
        /// The fields and the values to add.
        /// </param>
        /// <param name="where">
        /// The where condition (optional).
        /// </param>
        /// <param name="commandFilter">
        /// The command Filter.
        /// </param>
        /// <returns>
        /// The number of updated rows.
        /// </returns>
        public int UpdateAdd(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null,
            Action<IDbCommand> commandFilter = null)
        {
            return repository.DbAccess.UpdateAdd(updateFields, where, commandFilter);
        }

        /// <summary>
        /// Adds the values of the fields in <paramref name="updateFields"/> to the fields of the rows that match the
        /// where condition (if any): numeric fields get an increment sql, which is useful to change counters without
        /// concurrency conflicts, e.g.
        /// <c>UpdateAdd(() =&gt; new Person { Age = 5 }, p =&gt; p.LastName == "Hendrix")</c> runs
        /// <c>UPDATE "Person" SET "Age" = "Age" + 5 WHERE ("LastName" = 'Hendrix')</c>.
        /// </summary>
        /// <param name="updateFields">
        /// The fields and the values to add.
        /// </param>
        /// <param name="where">
        /// The where condition (optional).
        /// </param>
        /// <param name="commandFilter">
        /// The command Filter.
        /// </param>
        /// <returns>
        /// The number of updated rows.
        /// </returns>
        public Task<int> UpdateAddAsync(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null,
            Action<IDbCommand> commandFilter = null)
        {
            return repository.DbAccess.UpdateAddAsync(updateFields, where, commandFilter);
        }
    }

    /// <param name="repository">The repository.</param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, new()
    {
        /// <summary>
        /// Updates only the fields in <paramref name="updateFields"/> of the rows that match the where condition (if any),
        /// e.g. <c>UpdateOnly(() =&gt; new Person { FirstName = "JJ" }, p =&gt; p.LastName == "Hendrix")</c> runs
        /// <c>UPDATE "Person" SET "FirstName" = 'JJ' WHERE ("LastName" = 'Hendrix')</c>.
        /// </summary>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="where">The where condition (optional; without it all rows are updated).</param>
        /// <returns>The number of updated rows.</returns>
        public int UpdateOnly(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null)
        {
            return repository.DbAccess.UpdateOnly(updateFields, where);
        }

        /// <summary>
        /// Updates only the fields in <paramref name="updateFields"/> of the rows that match the where condition (if any),
        /// e.g. <c>UpdateOnly(() =&gt; new Person { FirstName = "JJ" }, p =&gt; p.LastName == "Hendrix")</c> runs
        /// <c>UPDATE "Person" SET "FirstName" = 'JJ' WHERE ("LastName" = 'Hendrix')</c>.
        /// </summary>
        /// <param name="updateFields">The update fields.</param>
        /// <param name="where">The where condition (optional; without it all rows are updated).</param>
        /// <returns>The number of updated rows.</returns>
        public Task<int> UpdateOnlyAsync(Expression<Func<T>> updateFields,
            Expression<Func<T, bool>> where = null)
        {
            return repository.DbAccess.UpdateOnlyAsync(updateFields, where);
        }

        /// <summary>
        /// Checks whether the table of the entity exists.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if the table exists.
        /// </returns>
        public bool TableExists()
        {
            return repository.DbAccess.TableExists<T>();
        }

        /// <summary>
        /// Checks whether the table of the entity exists.
        /// </summary>
        /// <returns>
        /// <see langword="true"/> if the table exists.
        /// </returns>
        public Task<bool> TableExistsAsync()
        {
            return repository.DbAccess.TableExistsAsync<T>();
        }

        /// <summary>
        /// Checks whether any row matches the where condition.
        /// </summary>
        /// <param name="where">
        /// The where condition (optional; without it: whether the table has any row).
        /// </param>
        /// <returns>
        /// <see langword="true"/> if a row matches.
        /// </returns>
        public bool Exists(Expression<Func<T, bool>> where = null)
        {
            return repository.DbAccess.Exists(where);
        }

        /// <summary>
        /// Checks whether any row matches the where condition.
        /// </summary>
        /// <param name="where">
        /// The where condition (optional; without it: whether the table has any row).
        /// </param>
        /// <returns>
        /// <see langword="true"/> if a row matches.
        /// </returns>
        public Task<bool> ExistsAsync(Expression<Func<T, bool>> where = null)
        {
            return repository.DbAccess.ExistsAsync(where);
        }

        /// <summary>
        /// Counts the rows that match the criteria.
        /// </summary>
        /// <param name="criteria">The criteria.</param>
        /// <returns>The number of rows.</returns>
        public long Count(Expression<Func<T, bool>> criteria)
        {
            return repository.DbAccess.Execute(db => db.Connection.Count(criteria));
        }

        /// <summary>
        /// Counts the rows that match the criteria.
        /// </summary>
        /// <param name="criteria">The criteria.</param>
        /// <returns>The number of rows.</returns>
        public Task<long> CountAsync(Expression<Func<T, bool>> criteria)
        {
            return repository.DbAccess.ExecuteAsync(db => db.CountAsync(criteria));
        }
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : IEntity, IHaveID, new()
    {
        /// <summary>
        /// Gets a single entity by its ID.
        /// </summary>
        /// <param name="id">
        /// The id.
        /// </param>
        /// <param name="includeReference">
        /// If set to <see langword="true"/>, the references of the entity are loaded too.
        /// </param>
        /// <returns>
        /// The entity, or <see langword="null"/> if there is none with this id.
        /// </returns>
        public T GetById(int id, bool includeReference = false)
        {
            return repository.DbAccess.Execute(
                db => includeReference ? db.Connection.LoadSingleById<T>(id) : db.Connection.SingleById<T>(id));
        }

        /// <summary>
        /// Gets a single entity by its ID.
        /// </summary>
        /// <param name="id">
        /// The id.
        /// </param>
        /// <param name="includeReference">
        /// If set to <see langword="true"/>, the references of the entity are loaded too.
        /// </param>
        /// <returns>
        /// The entity, or <see langword="null"/> if there is none with this id.
        /// </returns>
        public Task<T> GetByIdAsync(int id, bool includeReference = false)
        {
            return repository.DbAccess.ExecuteAsync(
                db => includeReference ? db.LoadSingleByIdAsync<T>(id) : db.SingleByIdAsync<T>(id));
        }
    }

    /// <param name="repository">
    /// The repository.
    /// </param>
    /// <typeparam name="T">
    /// The type parameter.
    /// </typeparam>
    extension<T>(IRepository<T> repository) where T : IEntity, new()
    {
        /// <summary>
        /// Gets the entities with the primary key ids.
        /// </summary>
        /// <param name="idValues">
        /// The id Values.
        /// </param>
        /// <returns>
        /// The entities.
        /// </returns>
        public List<T> GetByIds(IEnumerable idValues)
        {
            return repository.DbAccess.Execute(db => db.Connection.SelectByIds<T>(idValues));
        }

        /// <summary>
        /// Gets the first entity that matches the criteria.
        /// </summary>
        /// <param name="criteria">The criteria.</param>
        /// <returns>
        /// The entity, or <see langword="null"/> if none matches.
        /// </returns>
        public T GetSingle(Expression<Func<T, bool>> criteria)
        {
            return repository.DbAccess.Execute(db => db.Connection.Single(criteria));
        }

        /// <summary>
        /// Gets the first entity that matches the criteria.
        /// </summary>
        /// <param name="criteria">The criteria.</param>
        /// <param name="cancellationToken">The Cancellation token</param>
        /// <returns>
        /// The entity, or <see langword="null"/> if none matches.
        /// </returns>
        public Task<T> GetSingleAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default)
        {
            return repository.DbAccess.ExecuteAsync(db => db.SingleAsync(criteria, token: cancellationToken));
        }
    }

    /// <param name="repository">The repository.</param>
    /// <typeparam name="T">The type parameter.</typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, new()
    {
        /// <summary>
        /// Gets the entities that match the criteria.
        /// </summary>
        /// <param name="criteria">The criteria.</param>
        /// <returns>The entities.</returns>
        public List<T> Get(Expression<Func<T, bool>> criteria)
        {
            ArgumentNullException.ThrowIfNull(criteria);

            return repository.DbAccess.Execute(db => db.Connection.Select(criteria));
        }

        /// <summary>
        /// Gets the entities that match the criteria.
        /// </summary>
        /// <param name="criteria">The criteria.</param>
        /// <param name="cancellationToken">The Cancellation token</param>
        /// <returns>The entities.</returns>
        public Task<List<T>> GetAsync(Expression<Func<T, bool>> criteria, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(criteria);

            return repository.DbAccess.ExecuteAsync(db => db.SelectAsync(criteria, token: cancellationToken));
        }

        /// <summary>
        /// Gets all entities of the table.
        /// </summary>
        /// <returns>
        /// The entities.
        /// </returns>
        public List<T> GetAll()
        {
            return repository.DbAccess.Execute(db => db.Connection.Select<T>());
        }

        /// <summary>
        /// Gets all entities of the table.
        /// </summary>
        /// <returns>
        /// The entities.
        /// </returns>
        public Task<List<T>> GetAllAsync()
        {
            return repository.DbAccess.ExecuteAsync(db => db.SelectAsync<T>());
        }
    }

    /// <param name="repository">The repository.</param>
    /// <typeparam name="T">The type parameter.</typeparam>
    extension<T>(IRepository<T> repository) where T : class, IEntity, IHaveID, new()
    {
        /// <summary>
        /// Gets a page of the entities that match the criteria, the highest id first.
        /// </summary>
        /// <param name="criteria">The criteria.</param>
        /// <param name="pageIndex">The index of the page (0 based).</param>
        /// <param name="pageSize">Size of the page.</param>
        /// <returns>
        /// The entities of the page.
        /// </returns>
        public List<T> GetPaged(Expression<Func<T, bool>> criteria,
            int? pageIndex = 0,
            int? pageSize = 10000000)
        {
            ArgumentNullException.ThrowIfNull(criteria);

            var expression = OrmLiteConfig.DialectProvider.SqlExpression<T>();

            expression.Where(criteria).OrderByDescending(item => item.ID).Page(pageIndex + 1, pageSize);

            return repository.DbAccess.Execute(db => db.Connection.Select(expression));
        }

        /// <summary>
        /// Gets a page of the entities that match the criteria, the highest id first.
        /// </summary>
        /// <param name="criteria">The criteria.</param>
        /// <param name="pageIndex">The index of the page (0 based).</param>
        /// <param name="pageSize">Size of the page.</param>
        /// <returns>
        /// The entities of the page.
        /// </returns>
        public Task<List<T>> GetPagedAsync(Expression<Func<T, bool>> criteria,
            int? pageIndex = 0,
            int? pageSize = 10000000)
        {
            ArgumentNullException.ThrowIfNull(criteria);

            var expression = OrmLiteConfig.DialectProvider.SqlExpression<T>();

            expression.Where(criteria).OrderByDescending(item => item.ID).Page(pageIndex + 1, pageSize);

            return repository.DbAccess.ExecuteAsync(db => db.SelectAsync(expression));
        }
    }
}