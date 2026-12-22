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
/// The error page of the published forum (the exception handler of Program.cs outside of development): a guest
/// sees a general message and a link to try the page again (only for a GET), the host admin also the message and the
/// stack trace of the error, the error is in the event log.
/// </summary>
[TestFixture]
[NonParallelizable]
public class ProductionErrorTests : ForumHostTests
{
    /// <inheritdoc />
    protected override bool ProductionErrors => true;

    [Test]
    public async Task Error_Page_Shows_The_Details_Only_To_The_Host_Admin()
    {
        const string General = "Something went wrong while processing your request.";

        using var guest = this.Host.CreateBrowser();

        string reference;

        using (var response = await guest.GetAsync(HostApplication.ThrowPage))
        {
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            body.Should().Contain(General).And.NotContain(HostApplication.ThrowMessage, "a guest sees no internals");

            // the reference (trace id of the request) the guest tells the administrator
            reference = System.Text.RegularExpressions.Regex.Match(body, "class=\"user-select-all error-reference\">([^<]+)</code>").Groups[1].Value;
            reference.Should().MatchRegex("^[0-9a-f]{32}$", "the reference is the trace id of the request");
            body.Should().Contain($"href=\"{HostApplication.ThrowPage}\"", "the page can be loaded again");
            body.Should().NotContain("class=\"stacktrace");
        }

        // a post is not sent again by a link
        using (var response = await guest.PostAsync(HostApplication.ThrowPage, null))
        {
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            body.Should().Contain(General).And.NotContain($"href=\"{HostApplication.ThrowPage}\"");
        }

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        using (var response = await admin.GetAsync(HostApplication.ThrowPage))
        {
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.InternalServerError);
            body.Should().Contain(HostApplication.ThrowMessage, "the host admin sees the message");
            body.Should().Contain("class=\"stacktrace").And.Contain("HostApplication", "and the stack trace");
        }

        // the same error is saved once, with the number of occurrences
        Convert.ToInt64(this.Scalar($"select sum(Occurrences) from yaf_EventLog where Description like '%{HostApplication.ThrowMessage}%'"))
            .Should().Be(3, "every error is logged");

        // the administrator finds the error of the guest by its reference: only the entries of that request are listed
        using (var response = await admin.GetAsync($"/Admin/EventLog?trace={reference}"))
        {
            var body = await response.Content.ReadAsStringAsync();

            response.StatusCode.Should().Be(HttpStatusCode.OK);
            // the repeated error is one entry with the trace id of its last occurrence, the reference of the guest
            // (an earlier occurrence) still finds it
            body.Should().Contain(HostApplication.ThrowMessage).And.Contain("event-occurrences", "the error occurred three times");

            // the error can be copied as an issue report, without the IP address of the guest
            var report = WebUtility.HtmlDecode(
                System.Text.RegularExpressions.Regex.Match(body, "event-issue-report\"\\s+data-report=\"([^\"]*)\"").Groups[1].Value);

            report.Should().Contain("**Error** in the event log").And.Contain("| YAF.NET |").And.Contain(HostApplication.ThrowMessage);
            report.Should().NotContain("127.0.0.1");
            System.Text.RegularExpressions.Regex.Matches(body, "class=\"list-group-item list-group-item-menu event-row\"").Count
                .Should().Be(1, "only the entry of the request is listed");
        }
    }
}
