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

using AngleSharp.Html.Parser;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// The letter bar of the members list: "All" lists all members (and is active when no letter is chosen), "#" only the
/// members whose name starts with none of the letters.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Members_List_Letters_All_And_Not_A_Letter()
    {
        await this.RegisterAsync("1LettersDigit");
        await this.RegisterAsync("LettersLetter");

        await this.RegisterAsync("LettersViewer");

        // not one of the listed members (the name of the signed in user is in the header)
        using var member = await this.SignInAsync("LettersViewer");

        async Task<(string Body, string Active)> ListAsync(string url)
        {
            var (response, body) = await HtmlForms.GetAsync(member, url);

            OkPage(response, body);

            var document = new HtmlParser().ParseDocument(body);

            return (body, document.QuerySelector(".members-letters a.active")?.TextContent.Trim());
        }

        var (all, active) = await ListAsync("/Members");

        active.Should().Be("All", "no letter is chosen");
        all.Should().Contain("1LettersDigit");

        var (hash, hashActive) = await ListAsync("/Members?letter=_");

        hashActive.Should().Be("#");
        hash.Should().Contain("1LettersDigit");
        hash.Should().NotContain("LettersLetter", "the name starts with a letter");

        var (letter, letterActive) = await ListAsync("/Members?letter=L");

        letterActive.Should().Be("L");
        letter.Should().Contain("LettersLetter").And.NotContain("1LettersDigit");
    }
}
