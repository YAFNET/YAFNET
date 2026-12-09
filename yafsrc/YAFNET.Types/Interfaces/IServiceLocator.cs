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

namespace YAF.Types.Interfaces;

using System.Collections.Generic;

/// <summary>
/// A service locator of a lifetime scope, disposing it ends the scope.
/// </summary>
public interface IScopeServiceLocator : IServiceLocator, IDisposable;

/// <summary>
///     Resolves the services of the dependency injection container. Use the generic extension methods
///     (e.g. <c>Get&lt;TService&gt;()</c>) of <see cref="IServiceLocatorExtensions"/>.
/// </summary>
public interface IServiceLocator : IServiceProvider
{
    /// <summary>
    /// Gets the tag of the lifetime scope.
    /// </summary>
    object Tag { get; }

    /// <summary>
    /// Creates a new lifetime scope.
    /// </summary>
    /// <param name="tag">
    /// The tag of the scope, or <c>null</c>.
    /// </param>
    /// <returns>
    /// The service locator of the new scope, dispose it to end the scope.
    /// </returns>
    IScopeServiceLocator CreateScope(object tag = null);

    /// <summary>
    /// Gets the service of a type. An exception is thrown if it is not registered.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <returns>
    /// The service.
    /// </returns>
    object Get(Type serviceType);

    /// <summary>
    /// Gets the service of a type, created with the parameters. An exception is thrown if it is not registered.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="parameters">
    /// The parameters for the constructor of the service.
    /// </param>
    /// <returns>
    /// The service.
    /// </returns>
    object Get(Type serviceType, IEnumerable<IServiceLocationParameter> parameters);

    /// <summary>
    /// Gets the service of a type that is registered with a name. An exception is thrown if it is not registered.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="named">
    /// The name the service is registered with.
    /// </param>
    /// <returns>
    /// The service.
    /// </returns>
    object Get(Type serviceType, string named);

    /// <summary>
    /// Gets the service of a type that is registered with a name, created with the parameters. An exception is thrown if it is not registered.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="named">
    /// The name the service is registered with.
    /// </param>
    /// <param name="parameters">
    /// The parameters for the constructor of the service.
    /// </param>
    /// <returns>
    /// The service.
    /// </returns>
    object Get(Type serviceType, string named, IEnumerable<IServiceLocationParameter> parameters);

    /// <summary>
    /// Tries to get the service of a type.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="instance">
    /// Returns the service, or <c>null</c> if it is not registered.
    /// </param>
    /// <returns>
    /// <c>true</c> if the service is registered.
    /// </returns>
    bool TryGet(Type serviceType, out object instance);

    /// <summary>
    /// Tries to get the service of a type that is registered with a name.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="named">
    /// The name the service is registered with.
    /// </param>
    /// <param name="instance">
    /// Returns the service, or <c>null</c> if it is not registered.
    /// </param>
    /// <returns>
    /// <c>true</c> if the service is registered.
    /// </returns>
    bool TryGet(Type serviceType, string named, out object instance);
}