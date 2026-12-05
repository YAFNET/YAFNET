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

using YAF.Core.Helpers;
using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// A member with the most passkeys a member can have adds no other one, the page says so.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_With_All_Passkeys_Adds_No_Other_One()
    {
        await this.RegisterAsync("PasskeyCollector");

        const string Count =
            "select count(*) from yaf_AspNetUserPasskeys p join yaf_AspNetUsers u on u.Id = p.UserId where u.UserName = 'PasskeyCollector'";

        var authenticator = new SoftwareAuthenticator();

        using var member = await this.SignInAsync("PasskeyCollector");

        async Task<string> AddAsync(string name)
        {
            var options = await PostOptionsAsync(member, "/Profile/EditSettings", "/Profile/EditSettings/PasskeyOptions");
            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditSettings",
                form: "#PasskeyAddForm",
                values: new Dictionary<string, string>
                {
                    ["PasskeyCredential"] = authenticator.Create(options),
                    ["PasskeyName"] = name,
                    ["CurrentPassword"] = HostApplication.Password
                });

            OkPage(response, body);

            return body;
        }

        (await AddAsync("First")).Should().Contain("The passkey was added.");

        try
        {
            // copies of the passkey up to the limit
            var columns = this.Value(
                    "select group_concat(name) from pragma_table_info('yaf_AspNetUserPasskeys') where name not in ('PasskeyID', 'CredentialHash', 'CredentialId')")
                .ToString();

            for (var copy = 2; copy <= PasskeyHelper.MaxPasskeys; copy++)
            {
                // the id is stored base64url encoded
                var id = System.Buffers.Text.Base64Url.EncodeToString(System.Text.Encoding.UTF8.GetBytes($"copy-{copy}"));

                this.Scalar(
                    $"""
                     insert into yaf_AspNetUserPasskeys (CredentialHash, CredentialId, {columns})
                     select 'copy-{copy}', '{id}', {columns} from yaf_AspNetUserPasskeys p
                     where p.PasskeyID = (select min(PasskeyID) from yaf_AspNetUserPasskeys x join yaf_AspNetUsers u on u.Id = x.UserId where u.UserName = 'PasskeyCollector');
                     select 1
                     """);
            }

            this.Scalar(Count).Should().Be(PasskeyHelper.MaxPasskeys);

            (await AddAsync("One too many")).Should().Contain($"You can have at most {PasskeyHelper.MaxPasskeys} passkeys.");

            this.Scalar(Count).Should().Be(PasskeyHelper.MaxPasskeys, "no other passkey is added");
        }
        finally
        {
            // other tests count all passkeys
            this.Scalar("delete from yaf_AspNetUserPasskeys where UserId = (select Id from yaf_AspNetUsers where UserName = 'PasskeyCollector'); select 1");
        }
    }
}
