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

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A search result link (parameter "highlight") opens the topic or the post with the search words marked, the
/// signature, links and code blocks are not marked.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Search_Result_Link_Highlights_The_Search_Words()
    {
        var authorId = await this.RegisterAsync("Highlighter");

        this.Scalar($"update yaf_User set Signature = 'The zebra signature' where UserID = {authorId}; select 1");

        var messageId = await this.PostTopicAsync(
            "Highlighter",
            "A topic about zebras",
            "A Zebra lives here [url=https://zebra.example.com]a link[/url] [code]zebra.run()[/code]");

        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {messageId}");

        using var member = await this.SignInAsync("Highlighter");

        const string Mark = """<mark class="highlight">Zebra</mark>""";

        var (response, body) = await HtmlForms.GetAsync(member, $"/topic/{topicId}/a-topic-about-zebras?highlight=zebra%20OR%20xy");

        OkPage(response, body);

        body.Should().Contain($"A {Mark} lives here", "the search word is marked in the post");
        body.Should().Contain("https://zebra.example.com").And.NotContain("""<mark class="highlight">zebra</mark>.run""", "links and code are not marked");
        body.Should().NotContain("""The <mark class="highlight">zebra</mark> signature""", "the signature is not marked");

        // the link to the post, also through the redirect to the current name of the topic
        (response, body) = await HtmlForms.GetAsync(member, $"/post/{messageId}/old-name?highlight=zebra");

        OkPage(response, body);

        body.Should().Contain($"A {Mark} lives here", "the post link marks the search word");

        // without the parameter nothing is marked
        (response, body) = await HtmlForms.GetAsync(member, $"/topic/{topicId}/a-topic-about-zebras");

        OkPage(response, body);

        body.Should().NotContain("""<mark class="highlight">""");
    }
}
