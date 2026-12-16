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

namespace YAF.Tests.Services;

using YAF.Core.Helpers;

/// <summary>
/// The versions of the product of a forum and the version of a topic (<see cref="ProductVersions"/>).
/// </summary>
[TestFixture]
public class ProductVersionsTests
{
    [Test]
    [Description("The versions are separated by commas, semicolons or lines, without empty, repeated and too long versions")]
    public void Parse_Test()
    {
        ProductVersions.Parse(" 3.2, 4.0 ;4.1\n4.0\r\n , 4.1, " + new string('x', 51)).Should().Equal("3.2", "4.0", "4.1");
        ProductVersions.Parse(null).Should().BeEmpty();
        ProductVersions.Parse(" , ").Should().BeEmpty();
    }

    [Test]
    [Description("The saved versions: separated by ', ', the oldest left out when they are too long, null without a version")]
    public void Normalize_Test()
    {
        ProductVersions.Normalize("3.2;4.0\n4.1").Should().Be("3.2, 4.0, 4.1");
        ProductVersions.Normalize(" ").Should().BeNull();

        var many = string.Join(",", Enumerable.Range(1, 60).Select(i => $"v{i}.0"));
        var normalized = ProductVersions.Normalize(many);

        normalized.Length.Should().BeLessThanOrEqualTo(ProductVersions.MaxLength);
        normalized.Should().EndWith("v60.0", "the newest versions are kept");
    }

    [Test]
    [Description("The current version is the last one, a topic about another version is outdated, a topic without a version is not")]
    public void Current_And_Outdated_Test()
    {
        const string Versions = "4.0, 4.1";

        ProductVersions.Current(Versions).Should().Be("4.1");
        ProductVersions.Current(null).Should().BeNull();

        ProductVersions.IsOutdated("4.0", Versions).Should().BeTrue();
        ProductVersions.IsOutdated("4.1", Versions).Should().BeFalse();
        ProductVersions.IsOutdated("4.1", "4.0, 4.1, 5.0").Should().BeTrue();
        ProductVersions.IsOutdated("3.0", Versions).Should().BeTrue("a version the forum no longer has is outdated");
        ProductVersions.IsOutdated(null, Versions).Should().BeFalse();
        ProductVersions.IsOutdated("4.0", null).Should().BeFalse("a forum without versions has no outdated topics");
    }

    [Test]
    [Description("A chosen version must be one of the forum, as the forum writes it")]
    public void Find_Test()
    {
        ProductVersions.Find(" 4.1-RC ", "4.0, 4.1-rc").Should().Be("4.1-rc");
        ProductVersions.Find("5.0", "4.0, 4.1").Should().BeNull();
        ProductVersions.Find("", "4.0").Should().BeNull();
    }
}
