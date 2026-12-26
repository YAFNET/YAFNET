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

namespace YAF.Tests.HostIntegration.TestInfrastructure;

using Microsoft.AspNetCore.Mvc.ApplicationModels;
using Microsoft.AspNetCore.Mvc.Routing;

/// <summary>
/// Puts the pages of the forum into an area, as if they were in the folder Areas/{area}/Pages: that is how the
/// package YAFNET.RazorPages has them (the same files, compiled a second time).
/// </summary>
/// <param name="area">The name of the area.</param>
public class AreaPageRouteModelProvider(string area) : IPageRouteModelProvider
{
    /// <summary>
    /// Gets the order: after the provider that finds the compiled pages (-1000).
    /// </summary>
    public int Order => -900;

    /// <inheritdoc />
    public void OnProvidersExecuting(PageRouteModelProviderContext context)
    {
        for (var i = 0; i < context.RouteModels.Count; i++)
        {
            var page = context.RouteModels[i];

            var areaPage = new PageRouteModel(page.RelativePath, page.ViewEnginePath, area);

            foreach (var (key, value) in page.RouteValues)
            {
                areaPage.RouteValues[key] = value;
            }

            areaPage.RouteValues["area"] = area;

            foreach (var selector in page.Selectors)
            {
                var areaSelector = new SelectorModel(selector);

                areaSelector.AttributeRouteModel.Template = AttributeRouteModel.CombineTemplates(
                    area,
                    selector.AttributeRouteModel.Template);

                var metadata = areaSelector.EndpointMetadata.OfType<PageRouteMetadata>().FirstOrDefault();

                if (metadata != null)
                {
                    areaSelector.EndpointMetadata[areaSelector.EndpointMetadata.IndexOf(metadata)] =
                        new PageRouteMetadata($"/{area}{metadata.PageRoute}", metadata.RouteTemplate);
                }

                areaPage.Selectors.Add(areaSelector);
            }

            context.RouteModels[i] = areaPage;
        }
    }

    /// <inheritdoc />
    public void OnProvidersExecuted(PageRouteModelProviderContext context)
    {
    }
}
