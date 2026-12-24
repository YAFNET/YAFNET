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

namespace YAF.Tests.Data;

using YAF.Data.SqlServer;
using YAF.Orm;
using YAF.Orm.SqlServer;
using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// The table names on SQL Server.
/// </summary>
[TestFixture]
public class SqlServerNamingStrategyTests
{
    private readonly static SqlServerDialect Dialect = new(new DialectOptions { Naming = new SqlServerNamingStrategy() });

    [Test]
    [Description("The models of the DNN module for the roles of DNN use the tables of DNN, not tables of the forum")]
    public void Roles_Of_Dnn_Have_No_Object_Qualifier_Test()
    {
        Dialect.QuoteTable<Roles>().Should().Be("[dbo].[Roles]");
        Dialect.QuoteTable<UserRoles>().Should().Be("[dbo].[UserRoles]");
    }

    [Test]
    [Description("All other tables have the object qualifier of the forum")]
    public void Tables_Of_The_Forum_Have_The_Object_Qualifier_Test()
    {
        Dialect.QuoteTable<User>().Should().Be("[dbo].[yaf_User]");
        Dialect.QuoteTable<AspNetRoles>().Should().Be("[dbo].[yaf_AspNetRoles]");
        Dialect.QuoteTable<AspNetUserRoles>().Should().Be("[dbo].[yaf_AspNetUserRoles]");
    }

    /// <summary>
    /// Like the model of the DNN module.
    /// </summary>
    private class Roles
    {
        public int Id { get; set; }
    }

    /// <summary>
    /// Like the model of the DNN module.
    /// </summary>
    private class UserRoles
    {
        public int UserRoleID { get; set; }
    }
}
