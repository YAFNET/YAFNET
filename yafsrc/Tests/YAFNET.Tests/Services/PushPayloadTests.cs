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

namespace YAF.Tests.Services;

using System.Text.Json;

using YAF.Types.Extensions;
using YAF.Types.Objects;

/// <summary>
/// The json of a push notification (read by the service worker) and the encoder of the json the forum writes
/// to files and the database.
/// </summary>
[TestFixture]
public class PushPayloadTests
{
    [Test]
    [Description("The payload has the names the service worker reads and the format Newtonsoft.Json wrote (null values included, texts not escaped)")]
    public void Payload_Json_Test()
    {
        var notification = new PushNotification
        {
            Body = "Neue Antwort: Grüße",
            Title = "<Forum>",
            UnreadCount = 2,
            Actions = new PushNotificationAction { Url = "https://forum.example/Posts/5", Action = "open" }
        };

        var options = new JsonSerializerOptions { WriteIndented = true, Encoder = MinimalJsonEncoder.Instance };

        // the output of Newtonsoft.Json (Formatting.Indented) for the same object, with \n as line break
        const string Newtonsoft = """
                                  {
                                    "body": "Neue Antwort: Grüße",
                                    "title": "<Forum>",
                                    "image": null,
                                    "icon": null,
                                    "badge": null,
                                    "unreadCount": 2,
                                    "data": {
                                      "url": "https://forum.example/Posts/5",
                                      "action": "open",
                                      "close": null
                                    }
                                  }
                                  """;

        JsonSerializer.Serialize(notification, options).ReplaceLineEndings("\n")
            .Should().Be(Newtonsoft.ReplaceLineEndings("\n"));
    }

    [TestCase("plain text ü é ß 中文 😀 <b>&amp;</b> '", "\"plain text ü é ß 中文 😀 <b>&amp;</b> '\"")]
    [TestCase("quote \" backslash \\ slash /", "\"quote \\\" backslash \\\\ slash /\"")]
    [TestCase("tab\tnew\nline\rret\bback\fform", "\"tab\\tnew\\nline\\rret\\bback\\fform\"")]
    [TestCase("\u0001\u001f\u0085\u2028\u2029", "\"\\u0001\\u001f\\u0085\\u2028\\u2029\"")]
    [TestCase("\u00a0\u200b\ufeff\u007f", "\"\u00a0\u200b\ufeff\u007f\"")]
    [Description("The encoder escapes only what Newtonsoft.Json escaped (quote, backslash, control characters, line separators)")]
    public void Minimal_Encoder_Test(string text, string expected)
    {
        JsonSerializer.Serialize(text, new JsonSerializerOptions { Encoder = MinimalJsonEncoder.Instance })
            .Should().Be(expected);
    }

    [Test]
    [Description("The encoder encodes a text without the serializer, also into a buffer that is too small")]
    public void Minimal_Encoder_Without_Serializer_Test()
    {
        MinimalJsonEncoder.Instance.Encode("a \"b\" ü 😀\n").Should().Be("a \\\"b\\\" ü 😀\\n");

        var small = new char[3];

        MinimalJsonEncoder.Instance.Encode("ab\n", small, out var read, out var written)
            .Should().Be(System.Buffers.OperationStatus.DestinationTooSmall);
        read.Should().Be(2);
        new string(small, 0, written).Should().Be("ab");
    }

    [Test]
    [Description("A long text with characters to escape at the end of the buffers is encoded completely")]
    public void Minimal_Encoder_Long_Text_Test()
    {
        var text = string.Concat(Enumerable.Repeat("äöü \"x\"\n😀", 5000));

        var json = JsonSerializer.Serialize(text, new JsonSerializerOptions { Encoder = MinimalJsonEncoder.Instance });

        JsonSerializer.Deserialize<string>(json).Should().Be(text);
        json.Should().NotContain("\\u00", "umlauts are not escaped");
    }
}
