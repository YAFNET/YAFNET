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

namespace YAF.Core.Helpers;

using System;
using System.Globalization;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Binders;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

/// <summary>
/// Binds the dates of the date fields of the browser (date, datetime-local): they always send the gregorian date
/// as yyyy-MM-dd or yyyy-MM-ddTHH:mm, the culture of the request read them as dates of its calendar (the persian
/// culture read 2026-12-20 as the year 2648). Other values are bound with the culture of the request.
/// </summary>
public class HtmlDateTimeModelBinderProvider : IModelBinderProvider
{
    /// <summary>
    /// Gets the binder of the DateTime and DateTime? values.
    /// </summary>
    /// <param name="context">The context.</param>
    /// <returns>The binder or null for other types.</returns>
    public IModelBinder GetBinder(ModelBinderProviderContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var type = context.Metadata.UnderlyingOrModelType;

        if (type != typeof(DateTime))
        {
            return null;
        }

        // the binder of asp.net core (DateTimeModelBinderProvider) for the other values
        var fallback = new DateTimeModelBinder(
            DateTimeStyles.AdjustToUniversal | DateTimeStyles.AllowWhiteSpaces,
            context.Services.GetRequiredService<ILoggerFactory>());

        return new HtmlDateTimeModelBinder(fallback);
    }
}

/// <summary>
/// Binds a date of a date field of the browser with the gregorian calendar.
/// </summary>
/// <param name="fallback">The binder of the other values.</param>
public class HtmlDateTimeModelBinder(IModelBinder fallback) : IModelBinder
{
    /// <summary>
    /// The formats of the date fields (date, datetime-local with and without seconds).
    /// </summary>
    private static readonly string[] Formats =
    [
        "yyyy-MM-dd", "yyyy-MM-dd'T'HH:mm", "yyyy-MM-dd'T'HH:mm:ss", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF"
    ];

    /// <summary>
    /// Binds the value.
    /// </summary>
    /// <param name="bindingContext">The binding context.</param>
    /// <returns>The task.</returns>
    public Task BindModelAsync(ModelBindingContext bindingContext)
    {
        ArgumentNullException.ThrowIfNull(bindingContext);

        var result = bindingContext.ValueProvider.GetValue(bindingContext.ModelName);

        if (result != ValueProviderResult.None && DateTime.TryParseExact(
                result.FirstValue?.Trim(),
                Formats,
                CultureInfo.InvariantCulture,
                DateTimeStyles.None,
                out var date))
        {
            bindingContext.ModelState.SetModelValue(bindingContext.ModelName, result);
            bindingContext.Result = ModelBindingResult.Success(date);

            return Task.CompletedTask;
        }

        return fallback.BindModelAsync(bindingContext);
    }
}
