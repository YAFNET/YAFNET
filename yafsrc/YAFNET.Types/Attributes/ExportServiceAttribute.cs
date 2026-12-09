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

namespace YAF.Types.Attributes;

/// <summary>
/// The lifetime of a service that is registered with the <see cref="ExportServiceAttribute"/>.
/// </summary>
public enum ServiceLifetimeScope
{
    /// <summary>
    ///   One instance for the whole application.
    /// </summary>
    Singleton,

    /// <summary>
    ///   Externally owned: the container doesn't dispose the instances, they are left to the garbage collection.
    /// </summary>
    Transient,

    /// <summary>
    ///   The instances are owned and disposed by the lifetime scope that created them.
    /// </summary>
    OwnedByContainer,

    /// <summary>
    ///   One instance per lifetime scope.
    /// </summary>
    InstancePerScope,

    /// <summary>
    ///   A new instance for every dependency.
    /// </summary>
    InstancePerDependency,

    /// <summary>
    ///   One instance per request.
    /// </summary>
    InstancePerContext
}

/// <summary>
/// Registers the class in the service container when the forum starts: as the interfaces it implements
/// (or only the <see cref="RegisterSpecifiedTypes"/>) with the given lifetime.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public class ExportServiceAttribute : Attribute
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ExportServiceAttribute"/> class.
    /// </summary>
    /// <param name="serviceLifetimeScope">
    /// The service lifetime scope.
    /// </param>
    /// <param name="named">
    /// The name the service is registered with, or <c>null</c> to register it without a name.
    /// </param>
    /// <param name="registerSpecifiedTypes">
    /// The types the class is registered as; none to register it as all interfaces it implements.
    /// </param>
    public ExportServiceAttribute(
        ServiceLifetimeScope serviceLifetimeScope, string named, params Type[] registerSpecifiedTypes)
    {
        this.Named = named;
        this.ServiceLifetimeScope = serviceLifetimeScope;
        this.RegisterSpecifiedTypes = registerSpecifiedTypes;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportServiceAttribute"/> class.
    /// </summary>
    /// <param name="serviceLifetimeScope">
    /// The service Lifetime Scope.
    /// </param>
    /// <param name="keyed">
    /// The key of the service (stored in <see cref="Keyed"/>, the registration doesn't use it).
    /// </param>
    /// <param name="registerSpecifiedTypes">
    /// The types the class is registered as; none to register it as all interfaces it implements.
    /// </param>
    public ExportServiceAttribute(
        ServiceLifetimeScope serviceLifetimeScope, object keyed, params Type[] registerSpecifiedTypes)
    {
        this.ServiceLifetimeScope = serviceLifetimeScope;
        this.Keyed = keyed;
        this.RegisterSpecifiedTypes = registerSpecifiedTypes;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ExportServiceAttribute"/> class.
    /// </summary>
    /// <param name="serviceLifetimeScope">
    /// The service lifetime scope.
    /// </param>
    public ExportServiceAttribute(ServiceLifetimeScope serviceLifetimeScope)
        : this(serviceLifetimeScope, null)
    {
    }

    /// <summary>
    ///   Gets or sets the name the service is registered with (not set: registered without a name).
    /// </summary>
    public string Named { get; set; }

    /// <summary>
    ///   Gets or sets the types the class is registered as (empty: all interfaces it implements).
    /// </summary>
    public Type[] RegisterSpecifiedTypes { get; set; }

    /// <summary>
    ///   Gets or sets the lifetime of the service.
    /// </summary>
    public ServiceLifetimeScope ServiceLifetimeScope { get; protected set; }

    /// <summary>
    /// Gets or sets the key of the service. The registration doesn't use it.
    /// </summary>
    public object Keyed { get; set; }
}