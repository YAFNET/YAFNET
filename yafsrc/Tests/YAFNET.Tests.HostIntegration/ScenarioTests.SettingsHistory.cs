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
/// The settings history: a save of the host settings keeps only the changed value, the history shows it with the
/// value before and after, the admin undoes the save and the setting has its old value again.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Undoes_A_Change_Of_The_Host_Settings()
    {
        const string Page = "/Admin/SettingsHistory";
        const string Setting = "select Value from yaf_Registry where Name = 'appealdays' and BoardID is null";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        var (response, body) = await HtmlForms.GetAsync(admin, "/Admin/HostSettings");

        OkPage(response, body);
        body.Should().Contain("id=\"SettingsHistoryLink\"");

        // save the host settings with one changed value
        (response, body) = await HtmlForms.SubmitAsync(
                               admin,
                               "/Admin/HostSettings",
                               "Save",
                               new Dictionary<string, string> { ["Input.AppealDays"] = "21" });

        OkPage(response, body);
        this.Scalar(Setting).Should().Be(21);

        var versionId = this.Scalar("select max(SettingsVersionID) from yaf_SettingsChange where Name = 'appealdays' and NewValue = '21'");

        versionId.Should().BePositive();
        this.Scalar($"select count(*) from yaf_SettingsChange where SettingsVersionID = {versionId}")
            .Should().Be(1, "only the changed value is in the history (the other values of the form are the saved values)");

        var oldValue = this.Scalar($"select OldValue from yaf_SettingsChange where SettingsVersionID = {versionId}");

        // the history
        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?q=appeal");

        OkPage(response, body);
        body.Should().Contain($"id=\"Version{versionId}\"").And.Contain("data-setting=\"appealdays\"").And.Contain("Appeal Days")
            .And.Contain("<code class=\"settings-value\">21</code>");

        (response, body) = await HtmlForms.GetAsync(admin, $"{Page}?q=nosuchsetting");

        OkPage(response, body);
        body.Should().Contain("id=\"NoVersions\"");

        // undo
        (response, body) = await HtmlForms.SubmitAsync(
                               admin,
                               $"{Page}?q=appeal",
                               "Revert",
                               button: b => b.Id == $"Undo{versionId}");

        OkPage(response, body);
        this.Scalar(Setting).Should().Be(oldValue, "the setting has its old value again");

        var rollback = this.Scalar($"select max(SettingsVersionID) from yaf_SettingsVersion where RevertOf = {versionId}");

        rollback.Should().BePositive();
        body.Should().Contain($"id=\"RevertOf{rollback}\"");

        // undo again: the value was changed later (by the rollback), nothing is restored
        (response, body) = await HtmlForms.SubmitAsync(
                               admin,
                               $"{Page}?q=appeal",
                               "Revert",
                               button: b => b.Id == $"Undo{versionId}");

        OkPage(response, body);
        this.Scalar(Setting).Should().Be(oldValue);
        this.Scalar($"select count(*) from yaf_SettingsVersion where RevertOf = {versionId}").Should().Be(1);

        // members can't see the history
        await this.RegisterAsync("SettingsSnooper");

        using var member = await this.SignInAsync("SettingsSnooper");

        (response, _) = await HtmlForms.GetAsync(member, Page);

        response.RequestMessage!.RequestUri!.AbsolutePath.Should().NotStartWithEquivalentOf(Page);
    }
}
