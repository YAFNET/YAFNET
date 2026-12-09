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
/// Renders the <c>&lt;message&gt;</c> tag: a message with all BB codes formatted. With the <c>message</c> attribute the
/// text is formatted as is (e.g. a preview), otherwise the current message is rendered with the deleted or edit note,
/// the link to the answer and the signature.
/// </summary>
[HtmlTargetElement("message")]
public class MessagePostTagHelper : TagHelper, IHaveServiceLocator, IHaveLocalization
{
    /// <summary>
    ///   Gets Localization.
    /// </summary>
    public ILocalization Localization => field ??= this.Get<ILocalization>();

    /// <summary>
    /// Gets or sets the message to render (also sets the <see cref="MessageFlags"/>).
    /// </summary>
    /// <value>
    /// The current message; an empty message if set to <c>null</c>.
    /// </value>
    public Message CurrentMessage {
        get;

        set {
            field = value ?? new Message();
            this.MessageFlags = field.MessageFlags;
        }
    }

    /// <summary>
    /// Gets the time the current message was last edited (the time it was posted if it was never edited).
    /// </summary>
    public DateTime Edited => this.CurrentMessage.Edited ?? this.CurrentMessage.Posted;

    /// <summary>
    /// Gets or sets a value indicating whether to show the edit note (when, who and why) below an edited message.
    /// </summary>
    public bool ShowEditMessage { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to show the attachments (not used by the tag helper).
    /// </summary>
    public bool ShowAttachments { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to show the link to the answer of the topic below the first post.
    /// </summary>
    public bool ShowAnswerMessageLink { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether to show the signature of the author.
    /// </summary>
    public bool ShowSignature { get; set; } = true;

    /// <summary>
    /// Gets or sets a value indicating whether the message is an advertisement (its HTML is rendered without formatting).
    /// </summary>
    /// <value><c>true</c> if the message is an advertisement; otherwise, <c>false</c>.</value>
    public bool IsAd { get; set; }

    /// <summary>
    /// Gets or sets the id of the author of the message (for the BB codes that depend on the author and the signature).
    /// </summary>
    public int? DisplayUserId { get; set; }

    /// <summary>
    ///   Gets or sets the words to highlight in this message (the search words of the search result link)
    /// </summary>
    public virtual IList<string> HighlightWords {
        get => field ?? [];
        set;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the message was edited or deleted by a moderator.
    /// </summary>
    public virtual bool IsModeratorChanged { get; set; }

    /// <summary>
    /// Gets or sets the text to format instead of the current message (e.g. a preview).
    /// </summary>
    public virtual string Message { get; set; }

    /// <summary>
    /// Gets or sets the message id (<c>0</c> if not set).
    /// </summary>
    public virtual int? MessageId {
        get => field ?? 0;
        set;
    }

    /// <summary>
    /// Gets or sets the flags of the message (how it is formatted).
    /// </summary>
    public virtual MessageFlags MessageFlags {
        get => field ?? new MessageFlags(0);
        set;
    }

    /// <summary>
    /// Gets or sets the signature of the author (BB code); if not set, the signature of the current message is shown.
    /// </summary>
    public virtual string Signature { get; set; }

    /// <summary>
    ///   Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    /// Renders the <see cref="Message"/> text, or the current message in a <c>div class="selectionQuoteable"</c> with the
    /// message id, and the signature.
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
        if (this.Message.IsSet())
        {
            output.TagName = HtmlTag.Div;

            await this.RenderSimpleMessageAsync(output);

            if (this.ShowSignature && this.Get<BoardSettings>().AllowSignatures && this.Signature.IsSet()
                && !this.Signature.Equals("<p>&nbsp;</p>", StringComparison.CurrentCultureIgnoreCase)
                && this.DisplayUserId.HasValue)
            {
                await this.RenderSignatureAsync(output);
            }
        }
        else
        {
            if (this.CurrentMessage is not null && !this.MessageFlags.IsDeleted
                                                && !this.Get<IAspNetUsersHelper>()
                                                    .IsGuestUser(this.CurrentMessage.UserID))
            {
                this.DisplayUserId = this.CurrentMessage.UserID;
            }

            output.TagName = HtmlTag.Div;

            output.Attributes.Add(HtmlAttribute.Id, this.CurrentMessage.ID.ToString());

            output.Attributes.Add(HtmlAttribute.Class, "selectionQuoteable");

            await this.RenderMessageAsync(output);

            if (this.ShowSignature && this.Get<BoardSettings>().AllowSignatures && this.CurrentMessage.Signature.IsSet()
                && !this.CurrentMessage.Signature.Equals("<p>&nbsp;</p>", StringComparison.CurrentCultureIgnoreCase)
                && this.DisplayUserId.HasValue)
            {
                await this.RenderSignatureAsync(output);
            }
        }
    }

    /// <summary>
    /// Marks the <see cref="HighlightWords"/> (the search words) in the formatted message.
    /// </summary>
    /// <param name="html">The formatted message.</param>
    /// <returns>The message with the words in a mark element with the class "highlight".</returns>
    protected virtual string HighlightMessage(string html)
    {
        return this.HighlightWords.Count > 0 ? Core.Helpers.HighlightHelper.HighlightHtml(html, this.HighlightWords) : html;
    }

    /// <summary>
    /// Renders the signature (the <see cref="Signature"/>, otherwise the signature of the current message) below the
    /// message, formatted like in all other places (see <see cref="IFormatMessage.FormatSignatureAsync"/>).
    /// </summary>
    /// <param name="output">
    ///     The output.
    /// </param>
    /// <returns>A task that completes when the signature is rendered.</returns>
    protected async virtual Task RenderSignatureAsync(TagHelperOutput output)
    {
        // the signature below the message (styled by post-card.scss)
        var signature = new TagBuilder(HtmlTag.Div);

        signature.AddCssClass("card-message-signature post-signature");

        var body = new TagBuilder(HtmlTag.Div);

        body.AddCssClass("card-body");

        var formattedMessage = await this.Get<IFormatMessage>().FormatSignatureAsync(
            this.Signature.IsSet() ? this.Signature : this.CurrentMessage?.Signature,
            this.CurrentMessage?.ID ?? 0,
            this.DisplayUserId);

        body.InnerHtml.AppendHtml(formattedMessage);

        signature.InnerHtml.AppendHtml(body);

        output.Content.AppendHtml(signature);
    }

    /// <summary>
    /// Renders the note of a deleted message (deleted by the user or a moderator) with the reason instead of the text.
    /// </summary>
    /// <param name="output">
    /// The output.
    /// </param>
    protected virtual void RenderDeletedMessage(TagHelperOutput output)
    {
        this.IsModeratorChanged = this.CurrentMessage.IsModeratorChanged ?? false;

        // the reason is stored html encoded, the output encodes it (once)
        var deleteText = HttpUtility.HtmlDecode(this.CurrentMessage.DeleteReason).IsSet()
                             ? HttpUtility.HtmlDecode(this.CurrentMessage.DeleteReason)
                             : this.GetText("EDIT_REASON_NA");

        // if message was deleted then write that instead of real body
        if (!this.MessageFlags.IsDeleted)
        {
            return;
        }

        var alert = new TagBuilder(HtmlTag.Div);

        alert.AddCssClass("alert alert-danger post-deleted-note mb-0");

        alert.MergeAttribute(HtmlAttribute.Role, "alert");

        var icon = new TagBuilder(HtmlTag.I);

        icon.AddCssClass("fa fa-trash me-2");

        alert.InnerHtml.AppendHtml(icon);

        var strong = new TagBuilder(HtmlTag.Strong);

        strong.InnerHtml.Append(
            this.GetText("POSTS", this.IsModeratorChanged ? "MESSAGEDELETED_MOD" : "MESSAGEDELETED_USER"));

        alert.InnerHtml.AppendHtml(strong);

        if (deleteText.IsSet())
        {
            var span = new TagBuilder(HtmlTag.Span);

            span.AddCssClass("ms-1");

            span.InnerHtml.AppendFormat("{0}: {1}", this.GetText("EDIT_REASON"), deleteText);

            alert.InnerHtml.AppendHtml(span);
        }

        output.Content.AppendHtml(alert);
    }

    /// <summary>
    /// Renders the edit note below an edited message: when and by whom it was edited, the reason and (for members) the
    /// link to the message history.
    /// </summary>
    /// <param name="output">
    /// The output.
    /// </param>
    /// <param name="edited">
    /// The edited date time.
    /// </param>
    /// <param name="editReason">
    /// The edit reason text.
    /// </param>
    /// <param name="msgId">
    /// The message id.
    /// </param>
    protected virtual void RenderEditedMessage(TagHelperOutput output, DateTime edited, string editReason, int? msgId)
    {
        var editedDateTime = this.Get<IHtmlHelper>().DisplayDateTime(DateTimeFormat.Both, edited);

        // message has been edited: when, who (the user or a moderator) and why
        var whoChanged = this.IsModeratorChanged
                             ? this.GetText("POSTS", "EDITED_BY_MOD")
                             : this.GetText("POSTS", "EDITED_BY_USER");

        // a wiki post edited by another member: the name of the member
        if (!this.IsModeratorChanged && this.CurrentMessage is { EditedBy: { } editedBy } current
                                     && editedBy != current.UserID && current.MessageFlags.IsWiki)
        {
            whoChanged = string.Format(
                this.GetText("POSTS", "EDITED_BY_NAME"),
                this.Get<IUserDisplayName>().GetNameById(editedBy));
        }

        var reason = HttpUtility.HtmlDecode(editReason);

        var note = new TagBuilder(HtmlTag.Div);

        note.AddCssClass("post-edited");

        var when = new TagBuilder(HtmlTag.Span);

        var icon = new TagBuilder(HtmlTag.I);

        icon.AddCssClass("fa fa-edit me-1");

        when.InnerHtml.AppendHtml(icon);

        when.InnerHtml.AppendFormat("{0} {1} ", this.GetText("EDITED"), whoChanged);

        when.InnerHtml.AppendHtml(editedDateTime);

        note.InnerHtml.AppendHtml(when);

        var em = new TagBuilder(HtmlTag.Em);

        em.AddCssClass("post-edited-reason");

        em.InnerHtml.Append($"{this.GetText("EDIT_REASON")}: {(reason.IsSet() ? reason : this.GetText("EDIT_REASON_NA"))}");

        note.InnerHtml.AppendHtml(em);

        if (!BoardContext.Current.IsGuest)
        {
            var link = new TagBuilder(HtmlTag.A);

            link.AddCssClass("post-edited-history");

            link.MergeAttribute(
                HtmlAttribute.Href,
                this.Get<ILinkBuilder>().GetLink(ForumPages.MessageHistory, new { m = msgId.ToType<int>() }));

            var iconHistory = new TagBuilder(HtmlTag.I);

            iconHistory.AddCssClass("fa fa-history me-1");

            link.InnerHtml.AppendHtml(iconHistory);

            link.InnerHtml.Append(this.GetText("MESSAGEHISTORY", "TITLE"));

            note.InnerHtml.AppendHtml(link);
        }

        output.Content.AppendHtml(note);
    }

    /// <summary>
    /// Renders the link to the message that is marked as answer of the topic.
    /// </summary>
    /// <param name="output">
    /// The output.
    /// </param>
    /// <param name="answerMessageId">
    /// The id of the answer message.
    /// </param>
    protected virtual void RenderAnswerMessage(TagHelperOutput output, int answerMessageId)
    {
        // the first post links to the answer of the topic
        var link = new TagBuilder(HtmlTag.A);

        link.AddCssClass("post-answer-link");
        link.MergeAttribute(
            HtmlAttribute.Href,
            this.Get<ILinkBuilder>().GetMessageLink(BoardContext.Current.PageTopic, answerMessageId));

        var icon = new TagBuilder(HtmlTag.I);

        icon.AddCssClass("fa fa-check me-1");

        link.InnerHtml.AppendHtml(icon);
        link.InnerHtml.Append(this.GetText("GO_TO_ANSWER"));

        var wrapper = new TagBuilder(HtmlTag.Div);

        wrapper.InnerHtml.AppendHtml(link);

        output.Content.AppendHtml(wrapper);
    }

    /// <summary>
    /// Renders the <see cref="Message"/> text: an advertisement as is, otherwise with all BB codes formatted.
    /// </summary>
    /// <param name="output">
    ///     The output.
    /// </param>
    /// <returns>A task that completes when the message is rendered.</returns>
    protected async virtual Task RenderSimpleMessageAsync(TagHelperOutput output)
    {
        if (this.IsAd)
        {
            // just write out the message with no formatting...
            output.Content.AppendHtml(this.Message);
        }
        else
        {
            var formattedMessage = this.HighlightMessage(
                await this.Get<IFormatMessage>().FormatMessageWithAllBBCodesAsync(
                    this.Message, 0, this.DisplayUserId, messageFlags: this.MessageFlags));

            output.Content.AppendHtml(formattedMessage);
        }
    }

    /// <summary>
    /// Renders the current message: the deleted note, the unformatted text or the formatted message with the edit
    /// note and the link to the answer.
    /// </summary>
    /// <param name="output">
    ///     The output.
    /// </param>
    /// <returns>A task that completes when the message is rendered.</returns>
    protected async virtual Task RenderMessageAsync(TagHelperOutput output)
    {
        if (this.MessageFlags.IsDeleted)
        {
            // deleted message text...
            this.RenderDeletedMessage(output);
        }
        else if (this.MessageFlags.NotFormatted)
        {
            // just write out the message with no formatting...
            output.Content.Append(this.CurrentMessage.MessageText);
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
                    this.CurrentMessage.MessageText,
                    this.CurrentMessage.ID,
                    this.DisplayUserId,
                    false,
                    editedMessageDateTime,
                    this.MessageFlags));

            output.Content.AppendHtml(formattedMessage);

            // Render Edit Message
            if (this.ShowEditMessage
                && this.Edited > this.CurrentMessage.Posted.AddSeconds(this.Get<BoardSettings>().EditTimeOut))
            {
                this.RenderEditedMessage(output, this.Edited, this.CurrentMessage.EditReason, this.CurrentMessage.ID);
            }

            // Render Go to Answer Message
            if (this.CurrentMessage.AnswerMessageId.HasValue && this.CurrentMessage.Position.Equals(0)
                                                             && this.ShowAnswerMessageLink)
            {
                this.RenderAnswerMessage(output, this.CurrentMessage.AnswerMessageId.Value);
            }
        }
        else
        {
            var formattedMessage = this.HighlightMessage(
                await this.Get<IFormatMessage>().FormatMessageWithAllBBCodesAsync(
                    this.CurrentMessage.MessageText, this.CurrentMessage.ID,
                    this.DisplayUserId, messageFlags: this.MessageFlags));

            output.Content.AppendHtml(formattedMessage);

            // Render Go to Answer Message
            if (this.CurrentMessage.AnswerMessageId.HasValue && this.CurrentMessage.Position.Equals(0))
            {
                this.RenderAnswerMessage(output, this.CurrentMessage.AnswerMessageId.Value);
            }
        }
    }
}