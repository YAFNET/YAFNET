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

namespace YAF.Web.TagHelpers;

/// <summary>
/// Renders the <c>&lt;messagePostData&gt;</c> tag: a post of a topic (from <c>current-message</c> or <c>paged-message</c>)
/// with the formatted message, the edit note, the link to the answer and the signature.
/// </summary>
[HtmlTargetElement("messagePostData")]
public class MessagePostDataTagHelper : MessagePostTagHelper
{
    /// <summary>
    /// Gets or sets the message of a paged message list; if set, it replaces the current message.
    /// </summary>
    /// <value>The paged message.</value>
    public PagedMessage PagedMessage { get; set; }

    /// <summary>
    /// Gets the text of the current message, truncated to the maximum post size.
    /// </summary>
    public override string Message => TruncateMessage(this.CurrentMessage.MessageText ?? string.Empty);

    /// <summary>
    /// Gets the id of the current message.
    /// </summary>
    public override int? MessageId => this.CurrentMessage.ID;

    /// <summary>
    /// Gets the signature of the author of the current message, or <c>null</c> if signatures are not shown or empty.
    /// </summary>
    public override string Signature
    {
        get
        {
            if (this.ShowSignature && BoardContext.Current.BoardSettings.AllowSignatures
                                   && this.CurrentMessage.Signature.IsSet()
                                   && this.CurrentMessage.Signature.ToLowerInvariant() != "<p>&nbsp;</p>")
            {
                return this.CurrentMessage.Signature;
            }

            return null;
        }
    }

    /// <summary>
    /// Truncates the message to the maximum post size of the board settings (0 means unlimited).
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>
    /// The message, truncated if it is longer than the maximum post size.
    /// </returns>
    public static string TruncateMessage(string message)
    {
        var maxPostSize = Math.Max(BoardContext.Current.BoardSettings.MaxPostSize, 0);

        // 0 == unlimited
        return maxPostSize == 0 || message.Length <= maxPostSize ? message : message.Truncate(maxPostSize);
    }

    /// <summary>
    /// Renders the message in a <c>div class="selectionQuoteable"</c> with the message id: the deleted note, the
    /// unformatted text or the formatted message (with the edit note and the link to the answer), then the signature.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <param name="output">
    /// The output.
    /// </param>
    /// <returns>
    /// A task that completes when the message is rendered.
    /// </returns>
    public async override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        if (this.PagedMessage is not null)
        {
            this.CurrentMessage = new Message(this.PagedMessage);
            this.MessageFlags = this.CurrentMessage.MessageFlags;
        }

        output.TagName = HtmlTag.Div;

        output.Attributes.Add(HtmlAttribute.Id, this.CurrentMessage.ID.ToString());

        output.Attributes.Add(HtmlAttribute.Class, "selectionQuoteable");

        if (!this.MessageFlags.IsDeleted && !this.Get<IAspNetUsersHelper>().IsGuestUser(this.CurrentMessage.UserID))
        {
            this.DisplayUserId = this.CurrentMessage.UserID;
        }

        if (this.MessageFlags.IsDeleted)
        {
            // deleted message text...
            this.RenderDeletedMessage(output);
        }
        else if (this.MessageFlags.NotFormatted)
        {
            // just write out the message with no formatting...
            output.Content.Append(this.Message);
        }
        else if (this.CurrentMessage.Edited > this.CurrentMessage.Posted)
        {
            this.IsModeratorChanged = this.CurrentMessage.IsModeratorChanged ?? false;

            // handle a message that's been edited...
            var editedMessageDateTime = this.CurrentMessage.Posted;

            if (this.Edited > this.CurrentMessage.Posted)
            {
                editedMessageDateTime = this.Edited;
            }

            var formattedMessage = this.HighlightMessage(
                await this.Get<IFormatMessage>().FormatMessageWithAllBBCodesAsync(
                    this.Message, this.CurrentMessage.ID, this.DisplayUserId, false,
                    editedMessageDateTime, this.MessageFlags));

            output.Content.AppendHtml(formattedMessage);

            // Render Edit Message
            if (this.ShowEditMessage
                && this.Edited > this.CurrentMessage.Posted.AddSeconds(this.Get<BoardSettings>().EditTimeOut))
            {
                this.RenderEditedMessage(output, this.Edited, this.CurrentMessage.EditReason, this.MessageId);
            }

            // Render Go to Answer Message
            if (this.CurrentMessage.AnswerMessageId.HasValue && this.CurrentMessage.Position.Equals(0))
            {
                this.RenderAnswerMessage(output, this.CurrentMessage.AnswerMessageId.Value);
            }
        }
        else
        {
            var formattedMessage = this.HighlightMessage(
                await this.Get<IFormatMessage>().FormatMessageWithAllBBCodesAsync(
                    this.Message, this.CurrentMessage.ID, this.DisplayUserId, messageFlags: this.MessageFlags));

            output.Content.AppendHtml(formattedMessage);

            // Render Go to Answer Message
            if (this.CurrentMessage.AnswerMessageId.HasValue && this.CurrentMessage.Position.Equals(0))
            {
                this.RenderAnswerMessage(output, this.CurrentMessage.AnswerMessageId.Value);
            }
        }

        if (this.ShowSignature && this.Get<BoardSettings>().AllowSignatures && this.CurrentMessage.Signature.IsSet()
            && !this.CurrentMessage.Signature.Equals("<p>&nbsp;</p>", StringComparison.CurrentCultureIgnoreCase)
            && this.DisplayUserId.HasValue)
        {
            await this.RenderSignatureAsync(output);
        }
    }
}