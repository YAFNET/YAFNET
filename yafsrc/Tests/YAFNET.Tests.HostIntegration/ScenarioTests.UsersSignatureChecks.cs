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
/// Admin > Edit User > Signature keeps the limits of the user (its rank): a BB code the rank does not allow, any BB
/// code when the rank allows none and a too long signature are not saved; an allowed signature (also the items of an
/// allowed list and text in brackets) is saved, an empty one removes the signature.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Signature_Of_A_User_Keeps_The_Limits_Of_The_User()
    {
        var userId = await this.RegisterAsync("SignedUser");

        // only the limits of an own rank (the limits of the roles are the largest of all)
        this.Scalar(
            $"""
             insert into yaf_Rank (BoardID, Name, Flags, SortOrder, UsrSigChars, UsrSigBBCodes, UsrAlbums, UsrAlbumImages)
             values (1, 'Signature rank', 0, 0, 40, 'B, LIST', 0, 0);
             update yaf_User set RankID = (select RankID from yaf_Rank where Name = 'Signature rank') where UserID = {userId};
             delete from yaf_UserGroup where UserID = {userId};
             select 1
             """);

        const string Signature = "select Signature from yaf_User where UserID = ";

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task<string> SaveAsync(string signature)
        {
            await this.OpenEditUserAsync(userId, admin);

            var (response, body) = await HtmlForms.SubmitAsync(
                admin,
                $"/Admin/EditUser/UsersSignature?userId={userId}",
                "Save",
                new Dictionary<string, string> { ["Signature"] = signature });

            OkPage(response, body);

            return body;
        }

        try
        {
            (await SaveAsync("[b]Bold[/b]")).Should().NotContain("Your signature");
            this.Value($"{Signature}{userId}").Should().Be("[b]Bold[/b]", "the bb code is allowed");

            // the items of an allowed list, text in brackets (no BB code)
            (await SaveAsync("[list][*]One[/list] see [1]")).Should().NotContain("Your signature");
            this.Value($"{Signature}{userId}").Should().Be("[list][*]One[/list] see [1]");

            (await SaveAsync("[u]Underlined[/u]")).Should().Contain("Your signature contains forbidden U BBCode.");
            (await SaveAsync("A signature that is far too long for the rank")).Should().Contain("It can have no more than 40 characters.");
            this.Value($"{Signature}{userId}").Should().Be("[list][*]One[/list] see [1]", "the refused signatures are not saved");

            // no bb codes at all
            this.Scalar("update yaf_Rank set UsrSigBBCodes = null where Name = 'Signature rank'; select 1");

            (await SaveAsync("[b]Bold[/b]")).Should().Contain("Your signature should not contain BBCodes.");

            // removed
            await SaveAsync(string.Empty);

            this.Value($"{Signature}{userId}").Should().BeOfType<DBNull>("the empty signature removes it");
        }
        finally
        {
            this.Scalar(
                $"update yaf_User set RankID = (select min(RankID) from yaf_Rank where BoardID = 1 and Name <> 'Signature rank') where UserID = {userId}; delete from yaf_Rank where Name = 'Signature rank'; select 1");
        }
    }
}
