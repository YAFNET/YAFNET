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
/// The login with a password of an old version (migrated as "password|format|salt"): the member signs in and the
/// password is stored as a new hash.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Login_Replaces_A_Legacy_Password()
    {
        await this.RegisterAsync("LegacyMember");

        const string Hash = "select PasswordHash from yaf_AspNetUsers where UserName = 'LegacyMember'";

        // a clear text password of the old membership provider (format 0)
        this.Scalar($"update yaf_AspNetUsers set PasswordHash = '{HostApplication.Password}|0|salt' where UserName = 'LegacyMember'; select 1");

        using var browser = this.Host.CreateBrowser();

        var body = await this.LoginBodyAsync(browser, "LegacyMember", "Wrong-Legacy-1");

        HtmlForms.PageMessages(body).Should().Contain("password", "a wrong password is refused");
        this.Value(Hash).Should().Be($"{HostApplication.Password}|0|salt", "the old password is kept");

        await this.LoginBodyAsync(browser, "LegacyMember", HostApplication.Password);

        (await this.WhoAmIAsync(browser)).Should().Be("LegacyMember", "the old password signs in");
        this.Value(Hash).ToString().Should().NotContain("|").And.NotContain(HostApplication.Password, "the password is stored as a new hash");
    }
}
