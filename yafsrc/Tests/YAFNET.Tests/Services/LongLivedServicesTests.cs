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

namespace YAF.Tests.Services;

using System;
using System.Collections.Generic;
using System.Linq;

using YAF.Core.Context;
using YAF.Core.Hubs;
using YAF.Core.Middleware;
using YAF.Core.Services;

/// <summary>
/// The middleware and the services that exist once live longer than a request, a hub is created before the request of its
/// connection is set (long polling): the board context they get with their constructor would be the one of another user.
/// </summary>
[TestFixture]
public class LongLivedServicesTests
{
    private static IEnumerable<Type> LongLivedTypes()
    {
        Type[] singletons =
        [
            typeof(ActivityStream), typeof(BadWordReplace), typeof(MailQueueProcessor), typeof(MailService),
            typeof(SendPushNotification), typeof(SpamWordCheck)
        ];

        return typeof(BoardContext).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsNested: false }
                        && (t.Namespace == typeof(InitializeDb).Namespace || t.Namespace == typeof(ChatHub).Namespace))
            .Concat(singletons);
    }

    [Test]
    [Description("No direct board context, and no service that gets the board context with its constructor")]
    public void Board_Context_Is_A_Function_Test()
    {
        var types = LongLivedTypes().ToList();

        types.Should().Contain([typeof(ChatHub), typeof(NotificationHub), typeof(CheckBannedIps), typeof(InitializeDb)]);

        // the check finds them: the avatars get the board context with their constructor
        UsesBoardContext(typeof(YAF.Types.Interfaces.Services.IAvatars)).Should().BeTrue();

        types.Where(t => Parameters(t).Any(UsesBoardContext)).Should().BeEmpty();
    }

    private static IEnumerable<Type> Parameters(Type type)
    {
        return type.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType);
    }

    private static bool UsesBoardContext(Type parameter)
    {
        if (parameter == typeof(BoardContext))
        {
            return true;
        }

        // the service itself or, for an interface, its class in YAF.Core
        return parameter.Assembly.GetName().Name!.StartsWith("YAF", StringComparison.Ordinal) && !parameter.IsGenericType
               && typeof(BoardContext).Assembly.GetTypes()
                   .Where(t => t is { IsClass: true, IsAbstract: false } && parameter.IsAssignableFrom(t))
                   .Any(t => Parameters(t).Contains(typeof(BoardContext)));
    }
}
