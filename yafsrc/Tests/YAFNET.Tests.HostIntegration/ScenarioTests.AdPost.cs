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
/// The ad post (Host Settings > Ad Post) after the first post of a topic: it is shown to a guest with the badge "Sponsor", without a signature.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_Shows_The_Ad_Post_Without_A_Signature()
    {
        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Topic with the ad post", "The first post"));

        try
        {
            this.Scalar("delete from yaf_Registry where Name = 'adpost' and BoardID = 1; insert into yaf_Registry (Name, Value, BoardID) values ('adpost', 'Visit our sponsor', 1); select 1");

            // the settings of the board are cached in the process of the host
            System.Runtime.Caching.MemoryCache.Default.Remove("BoardSettings$1");

            using var guest = this.Host.CreateBrowser();

            var (response, body) = await HtmlForms.GetAsync(guest, $"/Posts/{topicId}/topic");

            OkPage(response, body);

            var end = body.IndexOf("Visit our sponsor", StringComparison.Ordinal);

            end.Should().BeGreaterThan(-1, $"the ad is shown: {Shorten(body)}");

            // the card of the ad: the yellow badge "Sponsor" is its only label, no signature below the text
            var start = body.LastIndexOf("card bg-light-subtle", end, StringComparison.Ordinal);

            start.Should().BeGreaterThan(-1, "the text of the ad is in the ad card");

            var ad = body[start..(end + 200)];

            ad.Should().MatchRegex(@"<span class=""badge text-bg-warning"">\s*Sponsor\s*</span>");
            ad.Split("class=\"badge").Length.Should().Be(2, "the ad has one badge");
            ad.Should().NotContain("post-signature", "the ad post has no signature");
            body.Should().NotContain(">Ads<", "the old signature text of the ad isn't shown");
        }
        finally
        {
            this.Scalar("delete from yaf_Registry where Name = 'adpost' and BoardID = 1; select 1");
            System.Runtime.Caching.MemoryCache.Default.Remove("BoardSettings$1");
        }
    }
}
