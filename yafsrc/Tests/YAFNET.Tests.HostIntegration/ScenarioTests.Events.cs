/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */
namespace YAF.Tests.HostIntegration;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A member starts a topic with an event, another member goes to it; the calendar and the iCalendar file show it.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Starts_An_Event_And_Another_Member_Goes()
    {
        await this.RegisterAsync("EventHost");
        await this.RegisterAsync("EventGuest");

        var forumId = this.Scalar("select min(ForumID) from yaf_Forum");
        var day = DateTime.UtcNow.AddDays(10).Date;

        using (var host = await this.SignInAsync("EventHost"))
        {
            // the end before the start is refused
            var (response, body) = await HtmlForms.SubmitAsync(
                host,
                $"/PostTopic/{forumId}",
                "PostReply",
                new Dictionary<string, string>
                {
                    ["Input.TopicSubject"] = "Forum meetup",
                    ["Input.Editor"] = "Let us meet",
                    ["Input.Event.AddEvent"] = "true",
                    ["Input.Event.Start"] = day.AddHours(19).ToString("yyyy-MM-ddTHH:mm"),
                    ["Input.Event.End"] = day.AddHours(18).ToString("yyyy-MM-ddTHH:mm")
                });

            OkPage(response, body);
            body.Should().Contain("The end of the event is before its start.");
            this.Scalar("select count(*) from yaf_Topic where Topic = 'Forum meetup'").Should().Be(0);

            (response, body) = await HtmlForms.SubmitAsync(
                host,
                $"/PostTopic/{forumId}",
                "PostReply",
                new Dictionary<string, string>
                {
                    ["Input.TopicSubject"] = "Forum meetup",
                    ["Input.Editor"] = "Let us meet",
                    ["Input.Event.AddEvent"] = "true",
                    ["Input.Event.Start"] = day.AddHours(19).ToString("yyyy-MM-ddTHH:mm"),
                    ["Input.Event.End"] = day.AddHours(22).ToString("yyyy-MM-ddTHH:mm"),
                    ["Input.Event.Location"] = "Town hall"
                });

            OkPage(response, body);
            body.Should().Contain("topic-event").And.Contain("Town hall");
        }

        var topicId = this.Scalar("select TopicID from yaf_Topic where Topic = 'Forum meetup'");
        var topicUrl = $"/topic/{topicId}/forum-meetup";

        this.Scalar($"select count(*) from yaf_TopicEvent where TopicID = {topicId}").Should().Be(1);

        var eventMessageId = this.Scalar($"select min(MessageID) from yaf_Message where TopicID = {topicId}");

        // the member edits the topic: the end before the start is refused, the event is not changed
        using (var host = await this.SignInAsync("EventHost"))
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                host,
                $"/EditMessage/{eventMessageId}",
                "PostReply",
                new Dictionary<string, string>
                {
                    ["Input.Editor"] = "Let us meet earlier",
                    ["Input.Event.End"] = day.AddHours(18).ToString("yyyy-MM-ddTHH:mm")
                });

            OkPage(response, body);
            body.Should().Contain("The end of the event is before its start.");
            this.Scalar($"select count(*) from yaf_Message where MessageID = {eventMessageId} and Message like '%earlier%'").Should().Be(0);
        }

        // the other member goes
        using (var guest = await this.SignInAsync("EventGuest"))
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                guest,
                topicUrl,
                button: b => b.GetAttribute("formaction")?.Contains("/Event/Attend") == true);

            OkPage(response, body);
            body.Should().Contain("You are on the list of the members who are going.").And.Contain("EventGuest");
            this.Scalar("select count(*) from yaf_EventAttendee").Should().Be(1);
        }

        // a visitor sees the event in the calendar of its month and downloads the iCalendar file
        using var visitor = this.Host.CreateBrowser();

        var (calendarResponse, calendar) = await HtmlForms.GetAsync(visitor, $"/Calendar?y={day.Year}&m={day.Month}");

        OkPage(calendarResponse, calendar);
        calendar.Should().Contain("Forum meetup").And.Contain("calendar-event");

        var ics = await visitor.GetAsync($"/Event/Ics?t={topicId}");

        ics.StatusCode.Should().Be(HttpStatusCode.OK);
        ics.Content.Headers.ContentType!.MediaType.Should().Be("text/calendar");

        var file = await ics.Content.ReadAsStringAsync();

        file.Should().Contain("SUMMARY:Forum meetup").And.Contain("LOCATION:Town hall").And.Contain($"UID:topic-{topicId}@");

        (await visitor.GetAsync("/Event/Ics?t=999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
