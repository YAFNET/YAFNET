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
/// Profile > Signature checks every BB code against the BB codes the roles of the member allow (the registered users:
/// URL, IMG, SPOILER, QUOTE): allowed codes and text in brackets are saved, the forbidden codes are named.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Member_Signature_Allows_Only_The_BBCodes_Of_The_Roles()
    {
        var userId = await this.RegisterAsync("SignatureCoder");

        using var member = await this.SignInAsync("SignatureCoder");

        async Task<string> SaveAsync(string signature)
        {
            var (response, body) = await HtmlForms.SubmitAsync(
                member,
                "/Profile/EditSignature",
                "Save",
                new Dictionary<string, string> { ["Signature"] = signature });

            OkPage(response, body);

            return body;
        }

        const string Allowed = "[quote]Carpe diem[/quote] [spoiler]x[/spoiler] see [1]";

        (await SaveAsync(Allowed)).Should().NotContain("Your signature contains forbidden");
        this.Value($"select Signature from yaf_User where UserID = {userId}").Should().Be(Allowed);

        (await SaveAsync("[b]Bold[/b] [i]x[/i] [quote]y[/quote]")).Should().Contain("Your signature contains forbidden B,I BBCode.");
        this.Value($"select Signature from yaf_User where UserID = {userId}").Should().Be(Allowed, "the forbidden codes are not saved");
    }
}
