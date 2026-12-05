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

using YAF.Core.Helpers;

/// <summary>
/// The search words of a search result link, highlighted in the formatted post.
/// </summary>
[TestFixture]
public class HighlightHelperTests
{
    private const string Mark = """<mark class="highlight">""";

    [Test]
    [Description("The words of the search input: without operators, quotes, wildcards, short and repeated words, the longest first")]
    public void GetWords_Test()
    {
        HighlightHelper.GetWords("\"install guide\" AND forum* OR to -spam Forum").Should()
            .Equal("install", "guide", "forum", "spam");

        HighlightHelper.GetWords(null).Should().BeEmpty();
        HighlightHelper.GetWords("a an").Should().BeEmpty();
        HighlightHelper.GetWords("Größe café").Should().Equal("Größe", "café");
        HighlightHelper.GetWords(string.Join(" ", Enumerable.Range(100, 20))).Should().HaveCount(10);
    }

    [Test]
    [Description("A word is marked in the text, case-insensitively, keeping its case")]
    public void HighlightHtml_Marks_Words_In_The_Text_Test()
    {
        HighlightHelper.HighlightHtml("<p>The Forum and the forum</p>", ["forum"]).Should()
            .Be($"<p>The {Mark}Forum</mark> and the {Mark}forum</mark></p>");
    }

    [Test]
    [Description("Tags, attributes and entities stay as they are")]
    public void HighlightHtml_Keeps_Tags_And_Entities_Test()
    {
        HighlightHelper.HighlightHtml("""<a href="https://forum.test/" title="forum">a forum</a> &amp; amp""", ["forum", "amp"])
            .Should().Be($"""<a href="https://forum.test/" title="forum">a {Mark}forum</mark></a> &amp; {Mark}amp</mark>""");
    }

    [Test]
    [Description("The text of code blocks is not marked")]
    public void HighlightHtml_Skips_Code_Test()
    {
        HighlightHelper.HighlightHtml("<pre><code>forum()</code></pre> forum <code>forum</code>", ["forum"])
            .Should().Be($"<pre><code>forum()</code></pre> {Mark}forum</mark> <code>forum</code>");
    }

    [Test]
    [Description("A longer word wins over a shorter word that is a part of it")]
    public void HighlightHtml_Prefers_Longer_Words_Test()
    {
        HighlightHelper.HighlightHtml("forums", ["forum", "forums"]).Should().Be($"{Mark}forums</mark>");
    }

    [Test]
    [Description("Without (valid) words the post stays as it is, words with markup characters are ignored")]
    public void HighlightHtml_Without_Words_Test()
    {
        HighlightHelper.HighlightHtml("<b>forum</b>", []).Should().Be("<b>forum</b>");
        HighlightHelper.HighlightHtml("<b>forum</b>", ["fo", "<b>", "x&y"]).Should().Be("<b>forum</b>");
        HighlightHelper.HighlightHtml(null, ["forum"]).Should().BeNull();
        HighlightHelper.HighlightHtml("a < forum", ["forum"]).Should().Be($"a < {Mark}forum</mark>");
    }
}
