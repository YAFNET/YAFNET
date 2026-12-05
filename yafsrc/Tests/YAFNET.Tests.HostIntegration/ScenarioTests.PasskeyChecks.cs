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
/// A passkey that is added without a started registration (the options of another browser, e.g. expired options;
/// it failed with an error) is not added, the page says so.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Passkey_Without_A_Started_Registration_Is_Not_Added()
    {
        await this.RegisterAsync("PasskeyLate");

        var authenticator = new SoftwareAuthenticator();

        using var started = await this.SignInAsync("PasskeyLate");
        using var other = await this.SignInAsync("PasskeyLate");

        var options = await PostOptionsAsync(started, "/Profile/EditSettings", "/Profile/EditSettings/PasskeyOptions");

        other.DefaultRequestHeaders.Add("Origin", "https://localhost");

        var (response, body) = await HtmlForms.SubmitAsync(
            other,
            "/Profile/EditSettings",
            form: "#PasskeyAddForm",
            values: new Dictionary<string, string>
            {
                ["PasskeyCredential"] = authenticator.Create(options),
                ["PasskeyName"] = "Late",
                ["CurrentPassword"] = HostApplication.Password
            });

        OkPage(response, body);

        body.Should().Contain("The passkey could not be added.");
        this.Scalar("select count(*) from yaf_AspNetUserPasskeys p join yaf_AspNetUsers u on u.Id = p.UserId where u.UserName = 'PasskeyLate'")
            .Should().Be(0);
    }
}
