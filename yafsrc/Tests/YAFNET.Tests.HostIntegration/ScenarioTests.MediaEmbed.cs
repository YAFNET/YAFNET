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

using OEmbed.Core;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The [media] BB code in a topic: the media of a provider is embedded; a response of the provider that can not be
/// shown (no type, no html) leaves the media out, the topic is shown.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_With_Media_Is_Shown()
    {
        const string Video = "https://media.example.com/watch/video";
        const string Broken = "https://media.example.com/watch/broken";

        this.OEmbed.Respond = url => url switch
            {
                Video => new Response { Type = "video", Title = "The video", Html = "<iframe src=\"https://media.example.com/embed/video\"></iframe>" },
                Broken => new Response { Type = "error" },
                _ => null
            };

        try
        {
            await this.PostTopicAsync(HostApplication.AdminName, "Topic with media", $"See [media]{Video}[/media] and [media]{Broken}[/media] here");

            var topicId = this.Scalar("select max(TopicID) from yaf_Topic where Topic = 'Topic with media'");

            using var browser = this.Host.CreateBrowser();

            var (response, body) = await HtmlForms.GetAsync(browser, $"/topic/{topicId}/topic-with-media");

            OkPage(response, body);
            body.Should().Contain("<iframe title=\"The video\" src=\"https://media.example.com/embed/video\"></iframe>");
            body.Should().NotContain($"data-oembed-url=\"{Broken}\"", "the broken media is left out");
            body.Should().Contain("here");
        }
        finally
        {
            this.OEmbed.Respond = null;
        }
    }
}
