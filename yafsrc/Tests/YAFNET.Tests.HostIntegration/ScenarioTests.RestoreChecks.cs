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
/// Admin > Restore: a topic or post that does not exist is refused by every handler, the page size form shows the
/// lists again.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Restore_Refuses_Unknown_Topics_And_Posts()
    {
        const string Page = "/Admin/Restore";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var form = await AntiforgeryAsync(admin, Page);

        foreach (var handler in new[]
                 {
                     "RestoreTopic?topicId=987654&forumId=1",
                     "DeleteTopic?topicId=987654&forumId=1",
                     "RestorePost?topicId=987654&forumId=1&messageId=987654",
                     "DeletePost?topicId=987654&forumId=1&messageId=987654"
                 })
        {
            using var content = new FormUrlEncodedContent(form);
            using var response = await admin.PostAsync($"{Page}/1/1/{handler}", content);

            response.StatusCode.Should().Be(HttpStatusCode.Redirect, handler);
            response.Headers.Location!.OriginalString.Should().StartWith("/Info", handler);
        }

        // the form without a handler (the page size) shows the lists
        using (var content = new FormUrlEncodedContent(form))
        {
            using var response = await admin.PostAsync(Page, content);
            var body = await response.Content.ReadAsStringAsync();

            OkPage(response, body);
        }
    }
}
