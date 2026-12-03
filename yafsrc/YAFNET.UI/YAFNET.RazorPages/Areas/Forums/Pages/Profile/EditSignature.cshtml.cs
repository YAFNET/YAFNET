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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using System.Threading.Tasks;

namespace YAF.Pages.Profile;

using Microsoft.Extensions.Logging;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.EventProxies;
using YAF.Types.Extensions;
using YAF.Types.Interfaces.Events;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models;

/// <summary>
/// The edit user signature page
/// </summary>
public class EditSignatureModel : ProfilePage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "EditSignatureModel" /> class.
    /// </summary>
    public EditSignatureModel()
        : base("EDIT_SIGNATURE", ForumPages.Profile_EditSignature)
    {
    }

    /// <summary>
    /// Gets or sets the signature.
    /// </summary>
    [BindProperty]
    public string Signature { get; set; }

    /// <summary>
    ///   Gets or sets the number of characters which is allowed in user signature.
    /// </summary>
    [BindProperty]
    public int AllowedNumberOfCharacters { get; set; }

    /// <summary>
    ///   Gets or sets the string with allowed BBCodes info.
    /// </summary>
    [BindProperty]
    public string AllowedBbcodes { get; set; }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.PageBoardContext.PageUser.DisplayOrUserName(),
            this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("EDIT_SIGNATURE","TITLE"), string.Empty);
    }

    /// <summary>
    /// Signatures must be enabled, admins and moderators can always edit their signature (all handlers).
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (!this.PageBoardContext.BoardSettings.AllowSignatures &&
            !(this.PageBoardContext.IsAdmin || this.PageBoardContext.IsForumModerator))
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        await this.BindDataAsync(true);

        return this.Page();
    }

    /// <summary>
    /// Preview Signature
    /// </summary>
    public async Task OnPostPreviewAsync()
    {
        await this.ValidateSignatureAsync();
    }

    /// <summary>
    /// Save the Signature.
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (this.Signature.IsSet())
        {
            // forbidden bb codes or a too long signature are not saved
            if (!await this.ValidateSignatureAsync())
            {
                return this.Page();
            }

            if (this.PageBoardContext.PageUser.NumPosts <
                this.PageBoardContext.BoardSettings.IgnoreSpamWordCheckPostCount && this.Get<ISpamWordCheck>().CheckForSpamWord(this.Signature, out var result))
            {
                // Check for spam
                switch (this.PageBoardContext.BoardSettings.BotHandlingOnRegister)
                {
                    // Log and Send Message to Admins
                    case 1:
                        this.Get<ILogger<EditSignatureModel>>().SpamBotDetected(
                            this.PageBoardContext.PageUserID,
                            $"""
                             Internal Spam Word Check detected a SPAM BOT: (
                                                                                   user name : '{this.PageBoardContext.PageUser.Name}',
                                                                                   user id : '{this.PageBoardContext.PageUserID}')
                                                                              after the user included a spam word in his/her signature: {result}
                             """);
                        break;
                    case 2:
                    {
                        this.Get<ILogger<EditSignatureModel>>().SpamBotDetected(
                            this.PageBoardContext.PageUserID,
                            $"""
                             Internal Spam Word Check detected a SPAM BOT: (
                                                                                    user name : '{this.PageBoardContext.PageUser.Name}',
                                                                                    user id : '{this.PageBoardContext.PageUserID}')
                                                                              after the user included a spam word in his/her signature: {result}, user was deleted and the name, email and IP Address are banned.
                             """);

                        await this.Get<IAspNetUsersHelper>().DeleteAndBanUserAsync(
                            this.PageBoardContext.PageUser,
                            this.PageBoardContext.MembershipUser,
                            this.PageBoardContext.PageUser.IP);

                        // the user is deleted and logged out, nothing is saved
                        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
                    }
                }
            }

            await this.GetRepository<User>().SaveSignatureAsync(
                this.PageBoardContext.PageUserID,
                this.Signature);
        }
        else
        {
            await this.GetRepository<User>().SaveSignatureAsync(this.PageBoardContext.PageUserID, null);
        }

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.PageBoardContext.PageUserID));

        // the page stays open (it went to the account without a message)
        return this.PageBoardContext.SessionNotify(
            this.GetText("EDIT_SIGNATURE", "SIGNATURE_SAVED"),
            MessageTypes.success,
            ForumPages.Profile_EditSignature);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    /// <param name="loadSignature">
    /// The load Signature.
    /// </param>
    private async Task BindDataAsync(bool loadSignature)
    {
        if (loadSignature)
        {
            this.Signature = this.PageBoardContext.PageUser.Signature;
        }

        var data = await this.GetRepository<User>().SignatureDataAsync(
            this.PageBoardContext.PageUserID,
            this.PageBoardContext.PageBoardID);

        if (data is null)
        {
            return;
        }

        this.AllowedBbcodes = (string)data.UsrSigBBCodes.Trim().Trim(',').Trim();

        this.AllowedNumberOfCharacters = (int)data.UsrSigChars;
    }

    /// <summary>
    /// The validate signature.
    /// </summary>
    /// <returns>Returns if the signature can be saved.</returns>
    private async Task<bool> ValidateSignatureAsync()
    {
        await this.BindDataAsync(false);

        this.Signature ??= string.Empty;

        var body = HtmlTagHelper.StripHtml(BBCodeHelper.EncodeCodeBlocks(this.Signature));

        // find forbidden BBCodes in signature
        var detectedBbCode = this.Get<IFormatMessage>().BBCodeForbiddenDetector(body, this.AllowedBbcodes, ',');

        if (this.AllowedBbcodes.IndexOf("ALL", StringComparison.Ordinal) < 0)
        {
            if (detectedBbCode.IsSet() && detectedBbCode != "ALL")
            {
                this.PageBoardContext.Notify(
                    this.GetTextFormatted("SIGNATURE_BBCODE_WRONG", detectedBbCode),
                    MessageTypes.warning);
                return false;
            }

            if (detectedBbCode.IsSet() && detectedBbCode == "ALL")
            {
                this.PageBoardContext.Notify(this.GetText("BBCODE_FORBIDDEN"), MessageTypes.warning);
                return false;
            }
        }

        // a new member can not add links to the signature
        if (NewMemberHelper.CheckPost(this.PageBoardContext, this.Signature, false) is { } newMemberError)
        {
            this.PageBoardContext.Notify(newMemberError, MessageTypes.warning);
            return false;
        }

        if (this.Signature.Length <= this.AllowedNumberOfCharacters)
        {
            this.Signature = this.Get<IBadWordReplace>().Replace(body);
            return true;
        }

        this.PageBoardContext.Notify(
            this.GetTextFormatted("SIGNATURE_MAX", this.AllowedNumberOfCharacters),
            MessageTypes.warning);

        return false;
    }
}