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

namespace YAF.Tests.Helpers;

using System.Reflection;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.SignalR;

using YAF.Core.Controllers;
using YAF.Core.Hubs;

/// <summary>
/// Which requests of a host application are requests of the forum: the path of its area, and the pages, controllers
/// and hubs of the forum.
/// </summary>
[TestFixture]
public class YafRequestMatcherTests
{
    [TestCase("/Forums", "Forums", true)]
    [TestCase("/forums/topic/1", "Forums", true)]
    [TestCase("/ForumsOther", "Forums", false)]
    [TestCase("/", "Forums", false)]
    [TestCase("/Forums", null, false)]
    [Description("The path of the area is a path of the forum")]
    public void IsForumPath_Test(string path, string area, bool expected)
    {
        YafRequestMatcher.IsForumPath(path, area).Should().Be(expected);

        var context = new DefaultHttpContext();
        context.Request.Path = path;

        YafRequestMatcher.IsYafRequest(context, area).Should().Be(expected, "without an endpoint only the path decides");
    }

    [Test]
    [Description("The controllers and hubs of the forum are recognized, the ones of the host application are not")]
    public void Controllers_And_Hubs_Test()
    {
        IsYafRequest(new ControllerActionDescriptor { ControllerTypeInfo = typeof(PollController).GetTypeInfo() }).Should().BeTrue();
        IsYafRequest(new ControllerActionDescriptor { ControllerTypeInfo = typeof(HostController).GetTypeInfo() }).Should().BeFalse();

        IsYafRequest(new HubMetadata(typeof(NotificationHub))).Should().BeTrue();
        IsYafRequest(new HubMetadata(typeof(HostHub))).Should().BeFalse();

        IsYafRequest(new object()).Should().BeFalse("an endpoint of something else");
    }

    [Test]
    [Description("The pages in the area of the forum are recognized, also before they are compiled")]
    public void Pages_Test()
    {
        IsYafRequest(new PageActionDescriptor { AreaName = "Forums" }).Should().BeTrue();
        IsYafRequest(new PageActionDescriptor { AreaName = "Shop" }).Should().BeFalse();
        IsYafRequest(new PageActionDescriptor()).Should().BeFalse();

        IsYafRequest(Compiled("forums", typeof(HostPage))).Should().BeTrue("a page a host application adds to the area");
        IsYafRequest(Compiled(null, typeof(HostPage))).Should().BeFalse();
        IsYafRequest(Compiled(null, typeof(PluginPage))).Should().BeTrue("a page of the forum");
    }

    private static CompiledPageActionDescriptor Compiled(string area, Type page)
    {
        return new CompiledPageActionDescriptor { AreaName = area, HandlerTypeInfo = page.GetTypeInfo() };
    }

    private static bool IsYafRequest(object metadata)
    {
        var context = new DefaultHttpContext();

        context.Request.Path = "/somewhere";
        context.SetEndpoint(new Endpoint(null, new EndpointMetadataCollection(metadata), "test"));

        return YafRequestMatcher.IsYafRequest(context, "Forums");
    }

    private sealed class HostController : Controller;

    private sealed class HostHub : Hub;

    private sealed class HostPage : PageModel;

    private sealed class PluginPage : PageModel, YAF.Types.Interfaces.IHaveServiceLocator
    {
        public YAF.Types.Interfaces.IServiceLocator ServiceLocator => null;
    }
}
