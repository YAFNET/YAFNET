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

namespace YAF.Tests.HostIntegration;

using System.Collections.Generic;
using System.Linq;

using Autofac;
using Autofac.Core;

using YAF.Core;
using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;

/// <summary>
/// The services and event handlers with constructor injection are created with the container of the application, also outside of a request
/// (background tasks): everything they need is registered and nothing needs a request before it is used.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public void Services_Are_Created_Without_A_Request()
    {
        var context = BoardContext.Current;

        var container = ((AutoFacServiceLocatorProvider)context.ServiceLocator).Container;

        // they need the session of a request (the last visit is only read while a page is loaded)
        Type[] needRequest =
        [
            typeof(YAF.Core.Services.SessionService),
            typeof(YAF.Core.Services.UserIgnored),
            typeof(YAF.Core.Events.LastVisitEventHandler)
        ];

        var services = container.ComponentRegistry.Registrations
            .Where(r => (r.Activator.LimitType.Namespace?.StartsWith("YAF.Core.Services", StringComparison.Ordinal) == true
                         || r.Activator.LimitType.Namespace?.StartsWith("YAF.Core.Events", StringComparison.Ordinal) == true
                         || r.Activator.LimitType.Namespace == "YAF.Core.Hubs")
                        && !r.Activator.LimitType.IsGenericType
                        && !needRequest.Contains(r.Activator.LimitType))
            .Select(r => (Type: r.Activator.LimitType, Service: r.Services.OfType<TypedService>().FirstOrDefault()))
            .Where(x => x.Service is not null)
            .ToList();

        services.Select(x => x.Type.Name).Should().Contain(["Friends", "Reactions", "MailService", "BoardSettingsService", "UpdateSearchIndex", "ChatHub"]);

        var errors = new List<string>();

        foreach (var (type, service) in services)
        {
            try
            {
                container.ResolveService(service);
            }
            catch (DependencyResolutionException ex)
            {
                errors.Add($"{type.Name}: {ex.GetBaseException().Message}");
            }
        }

        errors.Should().BeEmpty();

        context.Get<IReputation>().ConvertPointsToPercentage(0).Should().BeInRange(0, 100);

        // a local avatar needs no request (the url helper does)
        context.Get<IAvatars>().GetAvatarUrlForUser(1, "/images/avatars/cat.png", false)
            .Should().Be("/images/avatars/cat.png");
    }
}
