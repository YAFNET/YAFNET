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
///     The generic shortcuts of <see cref="IServiceLocator"/> and <see cref="IHaveServiceLocator"/>.
/// </summary>
public static class IServiceLocatorExtensions
{
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    extension(IServiceLocator serviceLocator)
    {
        /// <summary>
        /// Gets the service of the type <typeparamref name="TService"/>. An exception is thrown if it is not registered.
        /// </summary>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// The service.
        /// </returns>
        public TService Get<TService>()
        {
            return (TService)serviceLocator.Get(typeof(TService));
        }

        /// <summary>
        /// Gets the service of the type <typeparamref name="TService"/> that is registered with a name. An exception is thrown if it is not registered.
        /// </summary>
        /// <param name="named">
        /// The name the service is registered with.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// The service.
        /// </returns>
        public TService Get<TService>(string named)
        {
            return (TService)serviceLocator.Get(typeof(TService), named);
        }

        /// <summary>
        /// Gets the service of the type <typeparamref name="TService"/>, created with the parameters. An exception is thrown if it is not registered.
        /// </summary>
        /// <param name="parameters">
        /// The parameters for the constructor of the service.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// The service.
        /// </returns>
        public TService Get<TService>(IEnumerable<IServiceLocationParameter> parameters)
        {
            return (TService)serviceLocator.Get(typeof(TService), parameters);
        }

        /// <summary>
        /// Gets the service of the type <typeparamref name="TService"/> that is registered with a name, created with the parameters. An exception is thrown if it is not registered.
        /// </summary>
        /// <param name="named">
        /// The name the service is registered with.
        /// </param>
        /// <param name="parameters">
        /// The parameters for the constructor of the service.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// The service.
        /// </returns>
        public TService Get<TService>(string named,
            IEnumerable<IServiceLocationParameter> parameters)
        {
            return (TService)serviceLocator.Get(typeof(TService), named, parameters);
        }
    }

    /// <param name="haveLocator">
    /// The have locator.
    /// </param>
    extension(IHaveServiceLocator haveLocator)
    {
        /// <summary>
        /// Gets the service of the type <typeparamref name="TService"/>. An exception is thrown if it is not registered.
        /// </summary>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// The service.
        /// </returns>
        public TService Get<TService>()
        {
            return haveLocator.ServiceLocator.Get<TService>();
        }

        /// <summary>
        /// Gets the service of the type <typeparamref name="TService"/> that is registered with a name. An exception is thrown if it is not registered.
        /// </summary>
        /// <param name="named">
        /// The name the service is registered with.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// The service.
        /// </returns>
        public TService Get<TService>(string named)
        {
            return haveLocator.ServiceLocator.Get<TService>(named);
        }

        /// <summary>
        /// Gets the service of the type <typeparamref name="TService"/>, created with the parameters. An exception is thrown if it is not registered.
        /// </summary>
        /// <param name="parameters">
        /// The parameters for the constructor of the service.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// The service.
        /// </returns>
        public TService Get<TService>(IEnumerable<IServiceLocationParameter> parameters)
        {
            return haveLocator.ServiceLocator.Get<TService>(parameters);
        }

        /// <summary>
        /// Gets the service of the type <typeparamref name="TService"/> that is registered with a name, created with the parameters. An exception is thrown if it is not registered.
        /// </summary>
        /// <param name="named">
        /// The name the service is registered with.
        /// </param>
        /// <param name="parameters">
        /// The parameters for the constructor of the service.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// The service.
        /// </returns>
        public TService Get<TService>(string named,
            IEnumerable<IServiceLocationParameter> parameters)
        {
            return haveLocator.ServiceLocator.Get<TService>(named, parameters);
        }

        /// <summary>
        /// Gets the repository of an entity.
        /// </summary>
        /// <typeparam name="T">
        /// The type of the entity.
        /// </typeparam>
        /// <returns>
        /// The repository.
        /// </returns>
        public IRepository<T> GetRepository<T>()
            where T : IEntity
        {
            return haveLocator.Get<IRepository<T>>();
        }
    }

    // "serviceLocator" is documented on the first block of this declaration (the compiler merges the comments of the blocks)
    extension(IServiceLocator serviceLocator)
    {
        /// <summary>
        /// Tries to get the service of the type <typeparamref name="TService"/>.
        /// </summary>
        /// <param name="instance">
        /// Returns the service, or the default of <typeparamref name="TService"/> if it is not registered.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// <c>true</c> if the service is registered.
        /// </returns>
        public bool TryGet<TService>(out TService instance)
        {
            instance = default;

            if (!serviceLocator.TryGet(typeof(TService), out var tempInstance))
            {
                return false;
            }

            instance = (TService)tempInstance;

            return true;
        }

        /// <summary>
        /// Tries to get the service of the type <typeparamref name="TService"/> that is registered with a name.
        /// </summary>
        /// <param name="named">
        /// The name the service is registered with.
        /// </param>
        /// <param name="instance">
        /// Returns the service, or the default of <typeparamref name="TService"/> if it is not registered.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// <c>true</c> if the service is registered.
        /// </returns>
        public bool TryGet<TService>(string named, out TService instance)
        {
            instance = default;

            if (!serviceLocator.TryGet(typeof(TService), named, out var tempInstance))
            {
                return false;
            }

            instance = (TService)tempInstance;

            return true;
        }
    }

    // "haveLocator" is documented on the first block of this declaration (the compiler merges the comments of the blocks)
    extension(IHaveServiceLocator haveLocator)
    {
        /// <summary>
        /// Tries to get the service of the type <typeparamref name="TService"/>.
        /// </summary>
        /// <param name="instance">
        /// Returns the service, or the default of <typeparamref name="TService"/> if it is not registered.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// <c>true</c> if the service is registered.
        /// </returns>
        public bool TryGet<TService>(out TService instance)
        {
            return haveLocator.ServiceLocator.TryGet(out instance);
        }

        /// <summary>
        /// Tries to get the service of the type <typeparamref name="TService"/> that is registered with a name.
        /// </summary>
        /// <param name="named">
        /// The name the service is registered with.
        /// </param>
        /// <param name="instance">
        /// Returns the service, or the default of <typeparamref name="TService"/> if it is not registered.
        /// </param>
        /// <typeparam name="TService">
        /// The type of the service.
        /// </typeparam>
        /// <returns>
        /// <c>true</c> if the service is registered.
        /// </returns>
        public bool TryGet<TService>(string named, out TService instance)
        {
            return haveLocator.ServiceLocator.TryGet(named, out instance);
        }
    }
}