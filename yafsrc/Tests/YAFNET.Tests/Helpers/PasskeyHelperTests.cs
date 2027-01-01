/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

namespace YAF.Tests.Helpers;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;

using YAF.Core.Helpers;

/// <summary>
/// The check of the page a passkey was used on.
/// </summary>
[TestFixture]
public class PasskeyHelperTests
{
    [TestCase("https://forum.example.com", "null", true, TestName = "The header is hidden by the referrer policy")]
    [TestCase("https://forum.example.com", null, true, TestName = "No header")]
    [TestCase("https://forum.example.com:8443", "null", true, TestName = "The port of a proxy")]
    [TestCase("https://forum.example.com", "https://forum.example.com", true, TestName = "The same header")]
    [TestCase("https://forum.example.com", "https://evil.example.com", false, TestName = "Another header")]
    [TestCase("https://evil.example.com", "null", false, TestName = "Another page")]
    [TestCase("https://forum.example.com.evil.com", "null", false, TestName = "A page that starts like the forum")]
    [TestCase("https://evil.example.com", "https://evil.example.com:444", false, TestName = "Another port in the header")]
    [TestCase("nonsense", "null", false, TestName = "No address")]
    [TestCase(null, null, false, TestName = "Nothing")]
    public void Origin_Test(string origin, string header, bool expected)
    {
        PasskeyHelper.IsOwnOrigin(CreateContext(origin, header)).Should().Be(expected);
    }

    [Test]
    [Description("A passkey that is used in a frame of another site is refused")]
    public void Cross_Origin_Test()
    {
        var context = CreateContext("https://forum.example.com", "null", true);

        PasskeyHelper.IsOwnOrigin(context).Should().BeFalse();
    }

    private static PasskeyOriginValidationContext CreateContext(string origin, string header, bool crossOrigin = false)
    {
        var http = new DefaultHttpContext();

        http.Request.Host = new HostString("forum.example.com");

        if (header is not null)
        {
            http.Request.Headers.Origin = header;
        }

        return new PasskeyOriginValidationContext { HttpContext = http, Origin = origin, CrossOrigin = crossOrigin };
    }
}
