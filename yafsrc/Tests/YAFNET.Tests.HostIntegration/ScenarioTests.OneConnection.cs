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

using System.Data.SQLite;
using System.Threading;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The commands of a request run on one database connection (a topic page opened a connection for each of its 33
/// commands).
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Topic_Page_Opens_One_Connection()
    {
        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "Topic of one connection", "The first post"));

        using var guest = this.Host.CreateBrowser();

        // the canonical url and the warm caches
        var url = $"/Posts/{topicId}/topic";
        for (var i = 0; i < 3; i++)
        {
            using var redirect = await guest.GetAsync(url);

            if (redirect.Headers.Location is null)
            {
                break;
            }

            url = redirect.Headers.Location.OriginalString;
        }

        var opened = 0;

        void Count(object sender, ConnectionEventArgs e)
        {
            if (e.EventType == SQLiteConnectionEventType.Opened)
            {
                Interlocked.Increment(ref opened);
            }
        }

        SQLiteConnection.Changed += Count;

        try
        {
            var (response, body) = await HtmlForms.GetAsync(guest, url);

            OkPage(response, body);
        }
        finally
        {
            SQLiteConnection.Changed -= Count;
        }

        // a background task of the host may open one too
        opened.Should().BeInRange(1, 2);
    }
}
