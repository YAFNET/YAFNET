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

using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;

/// <summary>
/// The services with constructor injection are created with the container of the application, also outside of a request
/// (background tasks): everything they need is registered and nothing needs a request before it is used.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public void Services_Are_Created_Without_A_Request()
    {
        var context = BoardContext.Current;

        context.Get<IFriends>().Should().BeOfType<YAF.Core.Services.Friends>();
        context.Get<IUserDisplayName>().Should().BeOfType<YAF.Core.Services.DefaultUserDisplayName>();
        context.Get<IUserMedalService>().Should().BeOfType<YAF.Core.Services.UserMedalService>();
        context.Get<ILatestInformationService>().Should().BeOfType<YAF.Core.Services.LatestInformationService>();
        context.Get<IReactions>().Should().BeOfType<YAF.Core.Services.Reactions>();
        context.Get<IReputation>().ConvertPointsToPercentage(0).Should().BeInRange(0, 100);

        context.Get<IPermissions>().Should().BeOfType<YAF.Core.Services.Permissions>();
        context.Get<IAlbum>().Should().BeOfType<YAF.Core.Services.Album>();
        context.Get<ITwoFactorAuthService>().Should().BeOfType<YAF.Core.Services.TwoFactorAuthService>();
        context.Get<YAF.Core.Services.PollService>().Should().NotBeNull();
        context.Get<YAF.Core.Services.CommunityHealth>().Should().NotBeNull();
        context.Get<YAF.Core.Services.ForumExperts>().Should().NotBeNull();
        context.Get<YAF.Core.Services.Conversations>().Should().NotBeNull();
        context.Get<IBadWordReplace>().Replace("word").Should().NotBeNull();
        context.Get<ISpamWordCheck>().Should().BeOfType<YAF.Core.Services.SpamWordCheck>();

        // a local avatar needs no request (the url helper does)
        context.Get<IAvatars>().GetAvatarUrlForUser(1, "/images/avatars/cat.png", false)
            .Should().Be("/images/avatars/cat.png");
    }
}
