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

using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Formatters;

namespace YAF.Types.Attributes;

/// <summary>
/// Writes the <see cref="ObjectResult"/> answers of a controller or action as JSON with camel case names
/// (dictionary keys too), null values included and texts not escaped.
/// </summary>
/// <seealso cref="ActionFilterAttribute" />
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public class CamelCaseOutputAttribute : ActionFilterAttribute
{
    /// <summary>
    /// The formatter of the api answers: camel case names (dictionary keys too), null values included,
    /// texts not escaped (like the json formatter of asp.net core). An object that refers back to itself
    /// is written as null instead of failing.
    /// </summary>
    private static readonly SystemTextJsonOutputFormatter JsonOutputFormatter = new(
        new JsonSerializerOptions(JsonSerializerDefaults.Web)
        {
            // the formatter makes the options read only, that needs a resolver (the reflection based one)
            TypeInfoResolver = new DefaultJsonTypeInfoResolver(),
            DictionaryKeyPolicy = JsonNamingPolicy.CamelCase,
            ReferenceHandler = ReferenceHandler.IgnoreCycles,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        });

    /// <summary>
    /// Adds the camel case JSON formatter to the formatters of an <see cref="ObjectResult"/>.
    /// </summary>
    /// <param name="context">The context of the result filter.</param>
    /// <inheritdoc />
    public override void OnResultExecuting(ResultExecutingContext context)
    {
        if (context.Result is ObjectResult objectResult)
        {
            objectResult.Formatters.Add(JsonOutputFormatter);
        }

        base.OnResultExecuting(context);
    }
}