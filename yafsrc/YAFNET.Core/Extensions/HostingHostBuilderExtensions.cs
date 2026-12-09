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

using Autofac.Extensions.DependencyInjection;

using Microsoft.Extensions.Hosting;

namespace YAF.Core.Extensions;

/// <summary>
///     Extensions for the <see cref="IHostBuilder"/>.
/// </summary>
public static class HostingHostBuilderExtensions
{
    /// <param name="hostBuilder">The <see cref="IHostBuilder"/> to configure.</param>
    extension(IHostBuilder hostBuilder)
    {
        /// <summary>
        /// Uses Autofac as the service provider of the host.
        /// </summary>
        /// <returns>The host builder.</returns>
        public IHostBuilder UseAutofacServiceProviderFactory()
        {
            return hostBuilder.UseServiceProviderFactory(new AutofacServiceProviderFactory());
        }

        /// <summary>
        /// Adds the logger that writes to the event log table of the forum.
        /// </summary>
        /// <returns>The host builder.</returns>
        public IHostBuilder ConfigureYafLogging()
        {
            return hostBuilder.ConfigureLogging(logging =>
            {
                logging.AddDbLogger();
            });
        }
    }
}