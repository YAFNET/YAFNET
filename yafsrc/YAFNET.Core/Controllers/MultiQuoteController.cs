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

namespace YAF.Core.Controllers;

using YAF.Core.BasePages;
using YAF.Types.Attributes;
using YAF.Types.Objects;

/// <summary>
/// The multi quote button of the posts: collects the posts that are quoted together in the next reply.
/// </summary>
[EnableRateLimiting("fixed")]
[CamelCaseOutput]
[Produces(MediaTypeNames.Application.Json)]
[Route("api/[controller]")]
[ApiController]
public class MultiQuoteController : ForumBaseController
{
    /// <summary>
    /// Adds a post to the multi quote list of the session, or removes it from the list.
    /// </summary>
    /// <param name="quoteButton">
    /// The button that was clicked: its id, the post and its topic, and whether the post is added (checked) or removed.
    /// </param>
    /// <returns>
    /// Returns the button id, the button shows the selection itself (checked state)
    /// </returns>
    [ValidateAntiForgeryToken]
    [HttpPost("HandleMultiQuote")]
    public IActionResult HandleMultiQuote([FromBody] MultiQuoteButton quoteButton)
    {
        var buttonId = quoteButton.ButtonId;
        var isMultiQuoteButton = quoteButton.IsMultiQuoteButton;
        var messageId = quoteButton.MessageId;
        var topicId = quoteButton.TopicId;

        var yafSession = this.Get<ISessionService>();

        var multiQuoteIds = yafSession.MultiQuoteIds ?? [];

        var multiQuote = new MultiQuote { MessageID = messageId, TopicID = topicId };

        if (isMultiQuoteButton)
        {
            if (!multiQuoteIds.Exists(m => m.MessageID.Equals(messageId)))
            {
                multiQuoteIds.Add(multiQuote);
            }
        }
        else
        {
            multiQuoteIds.RemoveAll(m => m.MessageID == messageId);
        }

        yafSession.MultiQuoteIds = multiQuoteIds;

        return this.Ok(new ReturnClass { Id = buttonId });
    }
}