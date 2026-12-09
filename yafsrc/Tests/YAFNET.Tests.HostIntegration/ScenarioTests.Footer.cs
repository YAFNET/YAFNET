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
namespace YAF.Tests.HostIntegration;

using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The footer of the pages: its html is complete (the debug information of a debug build closed one element more).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task The_Footer_Closes_Its_Own_Elements()
    {
        using var guest = this.Host.CreateBrowser();

        var (response, body) = await HtmlForms.GetAsync(guest, "/");

        OkPage(response, body);

        var start = body.IndexOf("<footer class=\"footer\">", StringComparison.Ordinal);

        start.Should().BeGreaterThan(-1);

        var end = body.IndexOf("</footer>", start, StringComparison.Ordinal);

        end.Should().BeGreaterThan(start);

        var footer = body[start..end];

        Regex.Matches(footer, "<div[ >]").Count.Should().Be(Regex.Matches(footer, "</div>").Count, footer);
    }
}
