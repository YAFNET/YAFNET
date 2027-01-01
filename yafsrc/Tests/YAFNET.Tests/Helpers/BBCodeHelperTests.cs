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

/// <summary>
/// YAF.Utils BBCodeHelper Tests
/// </summary>
[TestFixture]
public class BBCodeHelperTests
{
    /// <summary>
    /// Strips all BBCodes from a string.
    /// </summary>
    [Test]
    [Description("Strips all BBCodes from a string.")]
    public void StripBBCodeTest()
    {
        const string testMessage =
            "This is a test text containing [b]bold[/b] and [i]italic[i] text and other bbcodes [img]http://test.com/testimage.jpg[/img]";

        BBCodeHelper.StripBBCode(testMessage).Should()
            .Be("This is a test text containing bold and italic text and other bbcodes http://test.com/testimage.jpg");
    }

    /// <summary>
    /// The address of a link and an image is kept, an address that is the text too only once.
    /// </summary>
    [Test]
    public void StripBBCodeKeepLinksTest()
    {
        BBCodeHelper.StripBBCodeKeepLinks("[b]see[/b] [url=https://a.example.com]this[/url] [img=https://b.example.com/x.png]pic[/img]")
            .Should().Contain("see").And.Contain("https://a.example.com this").And.Contain("https://b.example.com/x.png pic").And.NotContain("[");

        BBCodeHelper.StripBBCodeKeepLinks("[url=\"https://a.example.com\"]https://a.example.com[/url]").Trim()
            .Should().Be("https://a.example.com");
    }
}
