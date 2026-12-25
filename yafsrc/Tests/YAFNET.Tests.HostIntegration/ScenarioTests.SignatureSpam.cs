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
/// A signature with a spam word of a member with few posts: the bot handling of the host settings logs it (and saves
/// the signature) or deletes the member; the signature the admin saves for a member is logged, never deleted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Signature_With_A_Spam_Word_Is_Handled_Like_A_Bot()
    {
        const string Spam = "Visit sportschoenenoutletonlinenl today";
        const string Detected = "select count(*) from yaf_EventLog where Type = 2001 and Description like '%signature%'";

        var spammerId = await this.RegisterAsync("SigSpammer");
        await this.RegisterAsync("SigBot");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = "1" });

        try
        {
            // logged, the signature is saved
            using (var spammer = await this.SignInAsync("SigSpammer"))
            {
                var before = this.Scalar(Detected);

                var (response, body) = await HtmlForms.SubmitAsync(
                    spammer,
                    "/Profile/EditSignature",
                    "Save",
                    new Dictionary<string, string> { ["Signature"] = Spam });

                OkPage(response, body);

                this.Scalar(Detected).Should().Be(before + 1, $"the spam bot is logged: {Shorten(body)}");
                this.Value($"select Signature from yaf_User where UserID = {spammerId}").Should().Be(Spam, "the signature is saved");
            }

            // the admin saves the signature for the member: logged with both handlings, saved
            foreach (var handling in new[] { "1", "2" })
            {
                await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = handling });

                var before = this.Scalar(Detected);

                await this.OpenEditUserAsync(spammerId, admin);

                var (response, body) = await HtmlForms.SubmitAsync(
                    admin,
                    $"/Admin/EditUser/UsersSignature?userId={spammerId}",
                    "Save",
                    new Dictionary<string, string> { ["Signature"] = $"{Spam} {handling}" });

                OkPage(response, body);

                this.Scalar(Detected).Should().Be(before + 1, $"the spam word is logged: {Shorten(body)}");
                this.Value($"select Signature from yaf_User where UserID = {spammerId}").Should().Be($"{Spam} {handling}");
                this.Scalar($"{Detected} and Description like '%was deleted%'").Should().Be(0, "the member is not deleted, the log does not claim it");
            }

            // deleted, nothing is saved
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.LogUserDeleted"] = "true" });

            using (var bot = await this.SignInAsync("SigBot"))
            {
                var (response, body) = await HtmlForms.SubmitAsync(
                    bot,
                    "/Profile/EditSignature",
                    "Save",
                    new Dictionary<string, string> { ["Signature"] = Spam });

                OkPage(response, body);

                this.Scalar("select count(*) from yaf_User where Name = 'SigBot'").Should().Be(0, $"the bot is deleted: {Shorten(body)}");

                // the entry is written after the bot was deleted
                var (logResponse, log) = await HtmlForms.GetAsync(admin, "/Admin/AuditLog");

                OkPage(logResponse, log);
                log.Should().Contain("User SigBot was deleted by the automatic spam check system.", "the entry is listed without its user");
            }
        }
        finally
        {
            await this.HostSettingsAsync(admin, new Dictionary<string, string> { ["Input.BotHandlingOnRegister"] = "0", ["Input.LogUserDeleted"] = "false" });
        }
    }
}
