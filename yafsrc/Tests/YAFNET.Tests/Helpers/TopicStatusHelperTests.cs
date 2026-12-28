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

namespace YAF.Tests.Helpers;

using YAF.Core.Helpers;
using YAF.Types.Constants;

/// <summary>
/// The colors and icons of the topic statuses.
/// </summary>
[TestFixture]
public class TopicStatusHelperTests
{
    [TestCase("#198754", "#fff")]
    [TestCase("#000000", "#fff")]
    [TestCase("#ffffff", "#000")]
    [TestCase("#FFC107", "#000")]
    [Description("The text is black when white can not be read on the color")]
    public void Text_Color_Test(string color, string text)
    {
        TopicStatusHelper.GetStyle(color).Should().Be($"background-color:{color};color:{text}");
    }

    [TestCase(null)]
    [TestCase("")]
    [TestCase("red")]
    [TestCase("#fff")]
    [TestCase("#198754\n")]
    [TestCase("#198754;position:fixed")]
    [Description("Only a color code gets into the style")]
    public void Invalid_Color_Test(string color)
    {
        TopicStatusHelper.IsValidColor(color).Should().BeFalse();
        TopicStatusHelper.GetStyle(color).Should().Be("background-color:#6c757d;color:#fff");
    }

    [Test]
    public void Icons_Test()
    {
        TopicStatusIcons.All.Should().OnlyHaveUniqueItems();
        TopicStatusIcons.IsValid(TopicStatusIcons.Default).Should().BeTrue();
        TopicStatusIcons.IsValid("no-icon").Should().BeFalse();
        TopicStatusIcons.IsValid(null).Should().BeFalse();
    }
}
