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

namespace YAF.Core.BBCode;

using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using YAF.Core.Context;
using YAF.Types.Models;

/// <summary>
/// The base class of the BB code modules: a module renders a BB code whose <c>ModuleClass</c> is set
/// (see <c>BBCodeExtensions.xml</c> and the custom BB codes) instead of a replace expression.
/// </summary>
public class BBCodeControl : IHaveServiceLocator, IHaveLocalization
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BBCodeControl"/> class.
    /// </summary>
    public BBCodeControl()
    {
        this.Get<IInjectServices>().Inject(this);
    }

    /// <summary>
    /// Gets or sets the id of the message that contains the BB code (<c>null</c> or <c>0</c> e.g. for a preview or a signature).
    /// </summary>
    public int? MessageID { get; set; }

    /// <summary>
    /// Gets or sets the id of the author of the message or signature.
    /// </summary>
    public int? DisplayUserID { get; set; }

    /// <summary>
    /// Gets or sets the values of the BB code: the named groups of the search expression (e.g. <c>inner</c>, the text
    /// between the tags).
    /// </summary>
    public Dictionary<string, string> Parameters { get; set; } = [];

    /// <summary>
    ///   Gets Localization.
    /// </summary>
    public ILocalization Localization => field ??= this.Get<ILocalization>();

    /// <summary>
    ///   Gets PageContext.
    /// </summary>
    public static BoardContext PageContext => BoardContext.Current;

    /// <summary>
    ///   Gets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator => PageContext.ServiceLocator;

    /// <summary>
    /// Creates a random id for an HTML element.
    /// </summary>
    /// <param name="prefix">
    /// The prefix.
    /// </param>
    /// <returns>
    /// The prefix followed by five random characters, or ten random characters without a prefix.
    /// </returns>
    public static string GetUniqueId(string prefix)
    {
        return prefix.IsSet()
                   ? $"{prefix}{Guid.NewGuid().ToString()[..5]}"
                   : Guid.NewGuid().ToString()[..10];
    }

    /// <summary>
    /// HTML-encodes a value (with the encoder of the current page).
    /// </summary>
    /// <param name="data">
    /// The data.
    /// </param>
    /// <returns>
    /// The encoded string, or <c>null</c> if <paramref name="data"/> is <c>null</c>.
    /// </returns>
    public static string HtmlEncode(object data)
    {
        if (data == null)
        {
            return null;
        }

        return BoardContext.Current.CurrentForumPage != null
                   ? BoardContext.Current.CurrentForumPage.HtmlEncode(data.ToString())
                   : new UnicodeEncoder().XSSEncode(data.ToString());
    }

    /// <summary>
    /// Gets the localized text of the tag on the page <c>BBCODEMODULE</c>.
    /// </summary>
    /// <param name="tag">
    /// The tag.
    /// </param>
    /// <param name="defaultString">
    /// The default string.
    /// </param>
    /// <returns>
    /// The localized text, or <paramref name="defaultString"/> if the language has no such text.
    /// </returns>
    protected string LocalizedString(string tag, string defaultString)
    {
        return this.Get<ILocalization>().GetTextExists("BBCODEMODULE", tag)
                   ? this.GetText("BBCODEMODULE", tag)
                   : defaultString;
    }

    /// <summary>
    /// Gets the topic of the message (<see cref="MessageID"/>): a message is also shown outside its topic
    /// (e.g. in the search results or the last posts of a profile). Without a message (e.g. the preview of a
    /// new post) it is the topic of the current page.
    /// </summary>
    /// <returns>
    /// Returns the topic id, 0 if there is no topic.
    /// </returns>
    protected int MessageTopicId()
    {
        return this.MessageID is > 0
                   ? this.GetRepository<Message>().GetById(this.MessageID.Value)?.TopicID ?? PageContext.PageTopicID
                   : PageContext.PageTopicID;
    }

    /// <summary>
    /// Renders the BB code (the base class renders nothing).
    /// </summary>
    /// <param name="stringBuilder">
    ///     The string builder the HTML is appended to.
    /// </param>
    /// <returns>A task that completes when the BB code is rendered.</returns>
    public virtual Task RenderAsync(StringBuilder stringBuilder)
    {
        return Task.CompletedTask;
    }
}