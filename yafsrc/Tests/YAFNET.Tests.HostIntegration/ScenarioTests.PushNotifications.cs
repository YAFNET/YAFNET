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

using System.Buffers.Text;
using System.Security.Cryptography;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using YAF.Core.WebPush;
using YAF.Types.Objects;

using YAF.Tests.HostIntegration.TestInfrastructure;

/// <summary>
/// Web push with the VAPID keys of the forum: the subscribed device is listed, a reply in a watched topic is sent to it,
/// a device the push service does not know any more is removed.
/// </summary>
public partial class ScenarioTests
{
    [Test]
    public async Task Watched_Topic_Is_Pushed_To_The_Device()
    {
        const string Page = "/Profile/Subscriptions";

        var userId = await this.RegisterAsync("PushReader");
        var topicId = this.TopicOf(await this.PostTopicAsync(HostApplication.AdminName, "A pushed topic", "The first post"));

        this.Scalar($"insert into yaf_WatchTopic (UserID, TopicID, Created) values ({userId}, {topicId}, '2026-01-01'); update yaf_User set NotificationType = 20 where UserID = {userId}; select 1");

        var vapid = this.Host.App.Services.GetRequiredService<IOptions<VapidConfiguration>>().Value;
        var keys = VapidHelper.GenerateVapidKeys();

        using var member = await this.SignInAsync("PushReader");

        var (response, body) = await HtmlForms.GetAsync(member, Page);
        using var device = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var point = device.ExportParameters(false).Q;

        // the push service of the test host does not know any device
        var subscription = new
            {
                EndPoint = "https://fcm.googleapis.com/fcm/send/unknown-device",
                P256dh = Base64Url.EncodeToString([4, .. point.X!, .. point.Y!]),
                Auth = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16))
            };

        var devices = $"select count(*) from yaf_DeviceSubscription where UserID = {userId}";

        // without keys there are no push notifications
        using (var off = await PostJsonAsync(member, body, "/api/Subscription/SubscribeDevice", subscription))
        {
            off.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        this.Scalar(devices).Should().Be(0);

        try
        {
            vapid.PublicKey = keys.PublicKey;
            vapid.PrivateKey = keys.PrivateKey;

            using (var saved = await PostJsonAsync(member, body, "/api/Subscription/SubscribeDevice", subscription))
            {
                saved.StatusCode.Should().Be(HttpStatusCode.OK, await saved.Content.ReadAsStringAsync());
            }

            this.Scalar(devices).Should().Be(1);

            (response, body) = await HtmlForms.GetAsync(member, Page);

            OkPage(response, body);
            body.Should().Contain("id=\"activeSubscriptions\"").And.Contain("Chrome", "the browser of the device is listed");

            await this.ReplyAsync(HostApplication.AdminName, topicId, "The pushed reply");

            this.Scalar(devices).Should().Be(0, "the push service answered that the device is gone");
        }
        finally
        {
            vapid.PublicKey = null;
            vapid.PrivateKey = null;
        }
    }
}
