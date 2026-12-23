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

namespace YAF.Data.Sqlite;

using System.Web;
using System.Web.Hosting;

using Autofac;

using YAF.Types.Extensions;

/// <summary>
/// The Sqlite module.
/// </summary>
public class SqliteModule : Module
{
    /// <summary>
    /// The load.
    /// </summary>
    /// <param name="builder">
    /// The builder.
    /// </param>
    protected override void Load(ContainerBuilder builder)
    {
        SetNativeLibraryFolder();

        builder.RegisterInstance<DbProviderFactory>(SQLiteFactory.Instance);

        builder.RegisterType<SqliteDbAccess>()
            .Named<IDbAccess>(SqliteDbAccess.ProviderTypeName)
            .InstancePerLifetimeScope();
    }

    /// <summary>
    /// The driver searches its native library (runtimes\win-x64\native\e_sqlite3.dll) next to its assembly. ASP.NET runs
    /// a copy of the assembly in a temporary folder: the native library is in the bin folder of the site.
    /// </summary>
    private static void SetNativeLibraryFolder()
    {
        const string Variable = "PreLoadSQLite_BaseDirectory";

        if (HostingEnvironment.IsHosted && Environment.GetEnvironmentVariable(Variable).IsNotSet())
        {
            Environment.SetEnvironmentVariable(Variable, HttpRuntime.BinDirectory);
        }
    }
}