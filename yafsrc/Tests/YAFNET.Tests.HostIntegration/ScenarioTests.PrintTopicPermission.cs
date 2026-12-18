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
/// The view permission of the print view of a topic (Host Settings > Permissions): bots use it to read the content of
/// the forum, by default only the registered users can open it; the print link, the item to save a topic for reading
/// offline and the list of the watched topics for reading offline follow it.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Print_View_Is_Shown_By_Its_View_Permission()
    {
        await this.RegisterAsync("PrintReader");

        var first = await this.PostTopicAsync(HostApplication.AdminName, "A topic to print", "Print me on paper");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {first}");
        var topicUrl = $"/topic/{topicId}/a-topic-to-print";
        var printUrl = $"/PrintTopic/{topicId}";

        using var admin = await this.SignInAsync(HostApplication.AdminName);
        using var reader = await this.SignInAsync("PrintReader");
        using var guest = this.Host.CreateBrowser();

        // the member watches the topic (listed for reading offline)
        var (response, body) = await HtmlForms.SubmitAsync(reader, topicUrl, "TrackTopic", new Dictionary<string, string>());

        OkPage(response, body);

        async Task ExpectAsync(string permission, bool guestPrints, bool memberPrints)
        {
            foreach (var (name, browser, prints) in new[] { ("guest", guest, guestPrints), ("member", reader, memberPrints), ("admin", admin, true) })
            {
                var (topic, topicBody) = await HtmlForms.GetAsync(browser, topicUrl);

                OkPage(topic, topicBody);
                topicBody.Contains($"href=\"{printUrl}\"").Should().Be(prints, $"the {name} gets the print link ({permission})");

                var (print, printBody) = await HtmlForms.GetAsync(browser, printUrl);

                if (prints)
                {
                    OkPage(print, printBody);
                    printBody.Should().Contain("Print me on paper", $"the {name} opens the print view ({permission})");
                }
                else
                {
                    print.RequestMessage!.RequestUri!.AbsolutePath.Should()
                        .NotStartWithEquivalentOf("/PrintTopic", $"the {name} is sent away ({permission})");
                    printBody.Should().NotContain("Print me on paper", $"the {name} does not see the print view ({permission})");
                }
            }

            (response, body) = await HtmlForms.GetAsync(reader, topicUrl);

            body.Contains("id=\"OfflineSave\"").Should().Be(memberPrints, $"the member can save the topic for reading offline ({permission})");

            (response, body) = await HtmlForms.GetAsync(reader, "/api/Offline/Topics");

            response.StatusCode.Should().Be(HttpStatusCode.OK, body);
            body.Contains($"\"printUrl\":\"{printUrl}\"").Should().Be(memberPrints, $"the watched topic is listed for reading offline ({permission})");
        }

        try
        {
            // the default: the registered users
            await ExpectAsync("registered users", false, true);

            (response, body) = await HtmlForms.GetAsync(admin, "/Admin/HostSettings");

            OkPage(response, body);
            body.Should().Contain("Input_PrintTopicViewPermissions").And.Contain("Print View Permissions");

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.PrintTopicViewPermissions"] = "2" });
            await ExpectAsync("everyone", true, true);

            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.PrintTopicViewPermissions"] = "0" });
            await ExpectAsync("administrators only", false, false);
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.PrintTopicViewPermissions"] = "1" });
        }
    }
}
