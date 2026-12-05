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

using System.Globalization;
using System.Text.RegularExpressions;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The birthday of a member with the persian language: the date of the date field (yyyy-MM-dd) is saved as it is
/// (the persian culture read it as a persian date, 1990 became 2611), with the persian calendar the persian date
/// of the date picker is read too.
/// </summary>
public partial class ScenarioTests
{
    [TestCase(false)]
    [TestCase(true)]
    public async Task Persian_Member_Saves_The_Birthday(bool persianCalendar)
    {
        var name = persianCalendar ? "PersianCalendarBirthday" : "PersianBirthday";
        var userId = await this.RegisterAsync(name);

        this.Scalar($"update yaf_User set Culture = 'fa-IR', LanguageFile = 'persian.json' where UserID = {userId}; select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(
            admin,
            new Dictionary<string, string>
            {
                ["Input.UseFarsiCalender"] = persianCalendar.ToString().ToLowerInvariant(), ["Input.AllowUserLanguage"] = "true"
            });

        try
        {
            using var member = await this.SignInAsync(name);

            var birthday = $"select Profile_Birthday from yaf_AspNetUsers where UserName = '{name}'";

            async Task SaveAsync(string value)
            {
                var (response, body) = await HtmlForms.SubmitAsync(
                    member,
                    "/Profile/EditProfile",
                    "UpdateProfile",
                    new Dictionary<string, string> { ["Input.DisplayName"] = $"{name} Person", ["Input.Birthday"] = value });

                OkPage(response, body);
            }

            await SaveAsync("1990-05-17");

            this.Value(birthday).ToString().Should().StartWith("1990-05-17", "the date of the date field is a gregorian date");

            // the field shows the date as yyyy-MM-dd again
            var (_, page) = await HtmlForms.GetAsync(member, "/Profile/EditProfile");

            Regex.Match(page, @"<input[^>]*name=""Input\.Birthday""[^>]*>").Value.Should().Contain("value=\"1990-05-17\"");

            if (persianCalendar)
            {
                // the persian date of the date picker
                var calendar = new PersianCalendar();
                var date = new DateTime(1985, 2, 3);

                await SaveAsync($"{calendar.GetYear(date)}/{calendar.GetMonth(date):00}/{calendar.GetDayOfMonth(date):00}");

                this.Value(birthday).ToString().Should().StartWith("1985-02-03", "the persian date is read");
            }
        }
        finally
        {
            await this.HostSettingsAsync(
                admin,
                new Dictionary<string, string> { ["Input.UseFarsiCalender"] = "false", ["Input.AllowUserLanguage"] = "false" });
        }
    }
}
