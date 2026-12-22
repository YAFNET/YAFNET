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

namespace YAF.Core;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Reflection;

using Autofac.Core;

using Microsoft.Extensions.Logging;

using NamedParameter = YAF.Types.Objects.NamedParameter;
using TypedParameter = YAF.Types.Objects.TypedParameter;

/// <summary>
///     The service locator of the forum on an Autofac lifetime scope; it also injects the services into the marked
///     properties of an object.
/// </summary>
/// <remarks>
/// Initializes a new instance of the <see cref="AutoFacServiceLocatorProvider"/> class.
/// </remarks>
/// <param name="container">
/// The lifetime scope the services are resolved from.
/// </param>
public class AutoFacServiceLocatorProvider(ILifetimeScope container) : IScopeServiceLocator, IInjectServices
{
    /// <summary>
    ///     The binding flags of the properties that can be injected.
    /// </summary>
    private const BindingFlags DefaultFlags = BindingFlags.Public | BindingFlags.SetProperty | BindingFlags.Instance;

    /// <summary>
    ///     The injectable properties (type, declaring type and setter) by object type and attribute type.
    /// </summary>
    private readonly static ConcurrentDictionary<TypePair, IList<Tuple<Type, Type, Action<object, object>>>> InjectionCache = new();

    /// <summary>
    ///     Gets or sets the lifetime scope the services are resolved from.
    /// </summary>
    public ILifetimeScope Container { get; set; } = container;

    /// <summary>
    /// Gets the tag of the lifetime scope.
    /// </summary>
    public object Tag => this.Container.Tag;

    /// <summary>
    /// Creates a child lifetime scope and returns its service locator.
    /// </summary>
    /// <param name="tag">
    /// The tag of the new scope.
    /// </param>
    /// <returns>
    /// The service locator of the new scope (dispose it to end the scope).
    /// </returns>
    public IScopeServiceLocator CreateScope(object tag = null)
    {
        var newLifetime = this.Container.BeginLifetimeScope(
            tag,
            builder => builder.Register(c => c.Resolve<AutoFacServiceLocatorProvider>()).As<IScopeServiceLocator>()
                .ExternallyOwned());

        return newLifetime.Resolve<IScopeServiceLocator>();
    }

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Disposes the lifetime scope.
    /// </summary>
    /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        this.Container.Dispose();
    }

    /// <summary>
    /// Resolves a service.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <returns>
    /// The service.
    /// </returns>
    public object Get(Type serviceType)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        return this.Container.Resolve(serviceType);
    }

    /// <summary>
    /// Resolves a service with parameters for its constructor.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="parameters">
    /// The parameters (named or typed).
    /// </param>
    /// <returns>
    /// The service.
    /// </returns>
    /// <exception cref="NotSupportedException">
    /// A parameter is neither a named nor a typed parameter.
    /// </exception>
    public object Get(Type serviceType, IEnumerable<IServiceLocationParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        ArgumentNullException.ThrowIfNull(parameters);

        return this.Container.Resolve(serviceType, ConvertToAutofacParameters(parameters));
    }

    /// <summary>
    /// Resolves a named service.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="named">
    /// The name of the service.
    /// </param>
    /// <returns>
    /// The service.
    /// </returns>
    public object Get(Type serviceType, string named)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        ArgumentNullException.ThrowIfNull(named);

        return this.Container.ResolveNamed(named, serviceType);
    }

    /// <summary>
    /// Resolves a named service with parameters for its constructor.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="named">
    /// The name of the service.
    /// </param>
    /// <param name="parameters">
    /// The parameters (named or typed).
    /// </param>
    /// <returns>
    /// The service.
    /// </returns>
    public object Get(Type serviceType, string named, IEnumerable<IServiceLocationParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        ArgumentNullException.ThrowIfNull(named);
        ArgumentNullException.ThrowIfNull(parameters);

        return this.Container.ResolveNamed(named, serviceType, ConvertToAutofacParameters(parameters));
    }

    /// <summary>
    /// Gets the service object of the specified type.
    /// </summary>
    /// <returns>
    /// A service object of type <paramref name="serviceType"/>.
    ///     -or-
    ///     null if there is no service object of type <paramref name="serviceType"/>.
    /// </returns>
    /// <param name="serviceType">
    /// An object that specifies the type of service object to get.
    /// </param>
    /// <filterpriority>2</filterpriority>
    public object GetService(Type serviceType)
    {
        return this.TryGet(serviceType, out var instance) ? instance : null;
    }

    /// <summary>
    /// Injects the services into the public settable properties of an object that are marked with the attribute
    /// (an <see cref="ILogger"/> property gets a logger with the full name of the declaring type as the category).
    /// </summary>
    /// <typeparam name="TAttribute">
    /// TAttribute is the attribute that marks properties to inject to.
    /// </typeparam>
    /// <param name="instance">
    /// the object to inject
    /// </param>
    public void InjectMarked<TAttribute>(object instance)
        where TAttribute : Attribute
    {
        ArgumentNullException.ThrowIfNull(instance);

        var type = instance.GetType();
        var attributeType = typeof(TAttribute);

        var keyPair = new TypePair(type, attributeType);

        if (!InjectionCache.TryGetValue(keyPair, out var properties))
        {
            // find them...
            properties = [.. type.GetProperties(DefaultFlags)
                .Where(
                    p => p.GetSetMethod(false) != null && p.GetIndexParameters().Length == 0
                                                       && p.IsDefined(attributeType, true)).Select(
                    p => Tuple.Create(
                        p.PropertyType,
                        p.DeclaringType,
                        new Action<object, object>((i, v) => p.SetValue(i, v, null))))];

            InjectionCache.AddOrUpdate(keyPair, _ => properties, (_, _) => properties);
        }

        properties.ForEach(
            injectProp =>
                {
                    var serviceInstance = injectProp.Item1 == typeof(ILogger)
                                              ? this.CreateLogger(injectProp.Item2)
                                              : this.Container.Resolve(injectProp.Item1);

                    // set value is super slow... best not to use it very much.
                    injectProp.Item3(instance, serviceInstance);
                });
    }

    /// <summary>
    /// Creates the logger of a type: a logger of all loggers of the application (the logger factory) with the full
    /// name of the type as the category, like an <see cref="ILogger{TCategoryName}"/>; without a logger factory (e.g.
    /// a container without the services of ASP.NET Core) a logger of the registered logger provider.
    /// </summary>
    /// <param name="type">The type.</param>
    /// <returns>The logger.</returns>
    private ILogger CreateLogger(Type type)
    {
        var category = type.FullName ?? type.Name;

        return this.Container.TryResolve<ILoggerFactory>(out var factory)
                   ? factory.CreateLogger(category)
                   : this.Container.Resolve<ILoggerProvider>().CreateLogger(category);
    }

    /// <summary>
    /// Tries to resolve a service.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="instance">
    /// The service, <see langword="null"/> if it is not registered.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the service was resolved.
    /// </returns>
    public bool TryGet(Type serviceType, out object instance)
    {
        ArgumentNullException.ThrowIfNull(serviceType);

        return this.Container.TryResolve(serviceType, out instance);
    }

    /// <summary>
    /// Tries to resolve a named service.
    /// </summary>
    /// <param name="serviceType">
    /// The service type.
    /// </param>
    /// <param name="named">
    /// The name of the service.
    /// </param>
    /// <param name="instance">
    /// The service, <see langword="null"/> if it is not registered.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the service was resolved.
    /// </returns>
    public bool TryGet(Type serviceType, string named, out object instance)
    {
        ArgumentNullException.ThrowIfNull(serviceType);
        ArgumentNullException.ThrowIfNull(named);

        return this.Container.TryResolveNamed(named, serviceType, out instance);
    }

    /// <summary>
    /// Converts the service location parameters to Autofac parameters.
    /// </summary>
    /// <param name="parameters">
    /// The parameters.
    /// </param>
    /// <returns>The Autofac parameters.</returns>
    /// <exception cref="NotSupportedException">
    /// A parameter is neither a named nor a typed parameter.
    /// </exception>
    private static List<Parameter> ConvertToAutofacParameters(
        IEnumerable<IServiceLocationParameter> parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);

        var autoParams = new List<Parameter>();

        parameters.ForEach(
            parameter =>
                {
                    switch (parameter)
                    {
                        case NamedParameter param1:
                            autoParams.Add(new Autofac.NamedParameter(param1.Name, param1.Value));
                            break;
                        case TypedParameter param:
                            autoParams.Add(new Autofac.TypedParameter(param.Type, param.Value));
                            break;
                        default:
                            throw new NotSupportedException($"Parameter Type of {parameter.GetType()} is not supported.");
                    }
                });

        return autoParams;
    }
}