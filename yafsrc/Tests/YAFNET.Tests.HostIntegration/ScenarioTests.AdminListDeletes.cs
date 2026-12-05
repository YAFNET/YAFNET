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
/// The deletes of the admin lists: a rank in use and the start rank stay, an unused rank is deleted; a tag is
/// deleted with its topic links, an unknown tag is refused; a banned country is deleted.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Admin_Deletes_Ranks_Tags_And_Countries()
    {
        var userId = await this.RegisterAsync("RankedMember");
        var topicId = this.TopicOf(await this.PostTopicAsync("RankedMember", "Tagged topic for delete", "Tagged"));

        this.Scalar(
            $"""
             insert into yaf_Rank (BoardID, Name, Flags, SortOrder, UsrSigChars, UsrAlbums, UsrAlbumImages) values (1, 'Used rank', 0, 50, 0, 0, 0);
             insert into yaf_Rank (BoardID, Name, Flags, SortOrder, UsrSigChars, UsrAlbums, UsrAlbumImages) values (1, 'Unused rank', 0, 51, 0, 0, 0);
             insert into yaf_Tag (BoardID, TagName) values (1, 'deletetag');
             insert into yaf_TopicTag (TagID, TopicID) values ((select TagID from yaf_Tag where TagName = 'deletetag'), {topicId});
             insert into yaf_BannedCountry (BoardID, Country) values (1, 'KP');
             select 1
             """);

        var oldRank = this.Scalar($"select RankID from yaf_User where UserID = {userId}");
        var usedRank = this.Scalar("select RankID from yaf_Rank where Name = 'Used rank'");
        var unusedRank = this.Scalar("select RankID from yaf_Rank where Name = 'Unused rank'");
        var startRank = this.Scalar("select min(RankID) from yaf_Rank where BoardID = 1 and (Flags & 1) = 1");
        var tagId = this.Scalar("select TagID from yaf_Tag where TagName = 'deletetag'");
        var countryId = this.Scalar("select ID from yaf_BannedCountry where Country = 'KP'");

        this.Scalar($"update yaf_User set RankID = {usedRank} where UserID = {userId}; select 1");

        using var admin = await this.SignInAsync(HostApplication.AdminName);

        async Task<HttpResponseMessage> PostAsync(string page, string handler)
        {
            var form = await AntiforgeryAsync(admin, page);

            using var content = new FormUrlEncodedContent(form);

            return await admin.PostAsync($"{page}/{handler}", content);
        }

        try
        {
            using (var used = await PostAsync("/Admin/Ranks", $"Delete?id={usedRank}"))
            {
                (await used.Content.ReadAsStringAsync()).Should().Contain("You cannot delete this rank because it is in use.");
            }

            using (var start = await PostAsync("/Admin/Ranks", $"Delete?id={startRank}"))
            {
                (await start.Content.ReadAsStringAsync()).Should().Contain("You cannot delete the start rank of the new users.");
            }

            using (var unused = await PostAsync("/Admin/Ranks", $"Delete?id={unusedRank}"))
            {
                unused.StatusCode.Should().Be(HttpStatusCode.OK);
            }

            this.Scalar($"select count(*) from yaf_Rank where RankID in ({usedRank}, {startRank})").Should().Be(2);
            this.Scalar($"select count(*) from yaf_Rank where RankID = {unusedRank}").Should().Be(0, "the unused rank is deleted");

            // tags
            using (var unknown = await PostAsync("/Admin/Tags", "1/Delete?id=999999"))
            {
                unknown.Headers.Location!.OriginalString.Should().Contain("Info");
            }

            using (var tag = await PostAsync("/Admin/Tags", $"1/Delete?id={tagId}"))
            {
                tag.StatusCode.Should().Be(HttpStatusCode.Found);
            }

            this.Scalar($"select count(*) from yaf_Tag where TagID = {tagId}").Should().Be(0);
            this.Scalar($"select count(*) from yaf_TopicTag where TagID = {tagId}").Should().Be(0, "the links of the topics are deleted");

            // a banned country
            using (var country = await PostAsync("/Admin/BannedCountries", $"1/Delete?id={countryId}"))
            {
                (await country.Content.ReadAsStringAsync()).Should().Contain("The country was successfully deleted");
            }

            this.Scalar($"select count(*) from yaf_BannedCountry where ID = {countryId}").Should().Be(0);
        }
        finally
        {
            this.Scalar(
                $"""
                 update yaf_User set RankID = {oldRank} where UserID = {userId};
                 delete from yaf_Rank where Name in ('Used rank', 'Unused rank');
                 delete from yaf_TopicTag where TagID = {tagId};
                 delete from yaf_Tag where TagID = {tagId};
                 delete from yaf_BannedCountry where Country = 'KP';
                 select 1
                 """);
        }
    }
}
