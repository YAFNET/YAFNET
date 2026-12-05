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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The conversations of My Messages: the last message of each conversation as a short text without BB codes ("You:"
/// before an own message), the number of unread messages, the unread conversations first, a filter from 6
/// conversations on.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task My_Messages_Lists_The_Conversations()
    {
        var readerId = await this.RegisterAsync("PmReader");
        var senders = new List<int>();

        for (var i = 1; i <= 6; i++)
        {
            senders.Add(await this.RegisterAsync($"PmSender{i}"));
        }

        string Insert(int from, int to, string body, int flags, int minutes) =>
            $"insert into yaf_PrivateMessage (FromUserId, ToUserId, Created, Body, Flags) values ({from}, {to}, '{DateTime.UtcNow.AddMinutes(-minutes):yyyy-MM-dd HH:mm:ss}', '{body}', {flags});";

        var sql = new System.Text.StringBuilder();

        // read conversations with senders 1-4, two unread messages of sender 5, an own message to sender 6 (the latest)
        for (var i = 0; i < 4; i++)
        {
            sql.AppendLine(Insert(senders[i], readerId, $"Old message {i}", 1, 100 - i));
        }

        sql.AppendLine(Insert(senders[4], readerId, "[b]Hello[/b] there", 0, 20));
        sql.AppendLine(Insert(senders[4], readerId, "[i]Second[/i] unread message", 0, 10));
        sql.AppendLine(Insert(readerId, senders[5], "My own question", 0, 1));
        sql.AppendLine("select 1");

        this.Scalar(sql.ToString());

        try
        {
            using var reader = await this.SignInAsync("PmReader");

            var (response, body) = await HtmlForms.GetAsync(reader, $"/MyMessages?u={senders[5]}");

            OkPage(response, body);

            var document = await new HtmlParser().ParseDocumentAsync(body);

            document.QuerySelector("#FilterConversations").Should().NotBeNull("the filter is shown from 6 conversations on");

            var items = document.QuerySelectorAll("li.chat-list-user").ToList();

            items.Should().HaveCount(6);

            var unread = items.Single(li => li.Id == senders[4].ToString());

            unread.QuerySelector(".chat-unread")!.TextContent.Trim().Should().Be("2", "two unread messages");
            unread.QuerySelector(".chat-preview")!.TextContent.Trim().Should().Be("Second unread message", "the last message without BB codes");

            var own = items.Single(li => li.Id == senders[5].ToString());

            own.QuerySelector(".chat-preview")!.TextContent.Trim().Should().Be("You: My own question");
            own.QuerySelector(".chat-time").Should().NotBeNull();

            items.IndexOf(unread).Should().BeLessThan(items.IndexOf(items.Single(li => li.Id == senders[0].ToString())), "the unread conversations first");
        }
        finally
        {
            this.Scalar($"delete from yaf_PrivateMessage where FromUserId = {readerId} or ToUserId = {readerId}; select 1");
        }
    }
}
