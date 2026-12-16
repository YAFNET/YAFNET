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

using System.Collections.Generic;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Reading offline: the watched topics of a member are listed for the browser (it saves their print views), the
/// pages have the settings of the offline reading and the topic the item to save it.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Watched_Topics_Are_Listed_For_Reading_Offline()
    {
        await this.RegisterAsync("OfflineReader");

        var first = await this.PostTopicAsync(HostApplication.AdminName, "A topic to read offline", "Read me on the train");
        var topicId = this.Scalar($"select TopicID from yaf_Message where MessageID = {first}");
        var topicUrl = $"/topic/{topicId}/a-topic-to-read-offline";

        using var reader = await this.SignInAsync("OfflineReader");

        // not watched yet: not listed
        var (response, body) = await HtmlForms.GetAsync(reader, "/api/Offline/Topics");

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().NotContain($"\"id\":{topicId},");

        // the topic page has the settings and the item to save the topic
        (response, body) = await HtmlForms.GetAsync(reader, topicUrl);

        OkPage(response, body);
        body.Should().Contain("id=\"OfflineReading\"").And.Contain("data-topics-url=\"/api/Offline/Topics\"")
            .And.Contain("id=\"OfflineSave\"").And.Contain($"data-offline-print-url=\"/PrintTopic/{topicId}\"");

        // the member watches the topic: it is listed with its print view
        (response, body) = await HtmlForms.SubmitAsync(reader, topicUrl, "TrackTopic", new Dictionary<string, string>());

        OkPage(response, body);

        (response, body) = await HtmlForms.GetAsync(reader, "/api/Offline/Topics");

        response.StatusCode.Should().Be(HttpStatusCode.OK, body);
        body.Should().Contain($"\"id\":{topicId},").And.Contain("\"name\":\"A topic to read offline\"")
            .And.Contain($"\"printUrl\":\"/PrintTopic/{topicId}\"");

        // the print view (the saved copy) opens
        (response, body) = await HtmlForms.GetAsync(reader, $"/PrintTopic/{topicId}");

        OkPage(response, body);
        body.Should().Contain("Read me on the train");

        // a guest has no offline reading
        using var guest = this.Host.CreateBrowser();

        (response, body) = await HtmlForms.GetAsync(guest, topicUrl);

        body.Should().NotContain("id=\"OfflineReading\"").And.NotContain("id=\"OfflineSave\"");

        using var apiResponse = await guest.GetAsync("/api/Offline/Topics");

        apiResponse.StatusCode.Should().NotBe(HttpStatusCode.OK);
    }
}
