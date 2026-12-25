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

namespace YAF.Tests.Utilities;

using YAF.Core.WebPush;
using YAF.Types.Objects;

/// <summary>
/// The VAPID keys of the web push: url safe base64, usually without padding.
/// </summary>
[TestFixture]
public class WebPushKeyTests
{
    [Test]
    [Description("Generated keys (url safe base64 without padding) are valid")]
    public void Generated_Keys_Are_Valid_Test()
    {
        var keys = VapidHelper.GenerateVapidKeys();

        keys.PublicKey.Should().HaveLength(87).And.NotContain("=");
        keys.PrivateKey.Should().HaveLength(43).And.NotContain("=");

        FluentActions.Invoking(() => Authorize(keys.PublicKey, keys.PrivateKey)).Should().NotThrow();
        VapidHelper.GenerateVapidKeys().PrivateKey.Should().NotBe(keys.PrivateKey);
    }

    [Test]
    [Description("Keys with padding are valid too, the push service gets the public key without it")]
    public void Padded_Keys_Are_Valid_Test()
    {
        var keys = VapidHelper.GenerateVapidKeys();

        Authorize(keys.PublicKey + "=", keys.PrivateKey + "=").Should().EndWith($", k={keys.PublicKey}");
    }

    [Test]
    [Description("Keys of the wrong length, empty keys and keys that are no base64 are refused")]
    public void Wrong_Keys_Test()
    {
        var keys = VapidHelper.GenerateVapidKeys();

        FluentActions.Invoking(() => Authorize(keys.PrivateKey, keys.PrivateKey)).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => Authorize(keys.PublicKey, keys.PublicKey)).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => Authorize(null, null)).Should().Throw<ArgumentException>();
        FluentActions.Invoking(() => Authorize("not base64!", keys.PrivateKey)).Should().Throw<ArgumentException>();
    }

    private static string Authorize(string publicKey, string privateKey)
    {
        return VapidHelper.CreateAuthorization(
            new VapidConfiguration { PublicKey = publicKey, PrivateKey = privateKey },
            new Uri("https://push.example.com/1"),
            "mailto:forum@example.com",
            DateTimeOffset.UtcNow).ToString();
    }
}
