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

using System;

using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Logging;

using YAF.Types.Modals;
using YAF.Types.Objects;

using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;

using YAF.Core.BasePages;

/// <summary>
/// The login dialog of the forum (not used when the host application manages the accounts).
/// </summary>
[EnableRateLimiting("fixed")]
[Route("api/[controller]")]
public class LoginBox : ForumBaseController
{
    /// <summary>
    /// Gets the content of the login dialog.
    /// </summary>
    /// <returns>The partial view of the login dialog, or not found when the host application manages the accounts.</returns>
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PartialViewResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpGet("ShowModal")]
    public IActionResult ShowModal()
    {
        // the host application manages the accounts (its login page is used)
        if (this.Get<BoardConfiguration>().HostManagesAccounts)
        {
            return this.NotFound();
        }

        return new PartialViewResult
                   {
                       ViewName = "_LoginBox",
                       ViewData = new ViewDataDictionary<LoginModal>(this.ViewData, new LoginModal())
                   };
    }

    /// <summary>
    /// Signs the user in with the user name and the password of the login dialog. Ten failed attempts lock the account
    /// for 15 minutes; a user with two factor authentication is sent to the page of the code.
    /// </summary>
    /// <param name="model">The user name, the password and the "remember me" choice.</param>
    /// <returns>The result of the sign in, or a redirect to the start page with an error message; not found when the
    /// host application manages the accounts.</returns>
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(PartialViewResult))]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [HttpPost("SignIn")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SignInAsync(LoginModal model)
    {
        // the host application manages the accounts (its login page is used)
        if (this.Get<BoardConfiguration>().HostManagesAccounts)
        {
            return this.NotFound();
        }

        // user name and password are required (like on the login page)
        if (!this.ModelState.IsValid)
        {
            this.PageBoardContext.SessionNotify(this.GetText("PASSWORD_ERROR"), MessageTypes.danger);
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }

        // the user name is trimmed like on the login page (autocomplete can add a space)
        model.UserName = model.UserName.Trim();

        var user = await this.Get<IAspNetUsersHelper>().ValidateUserAsync(model.UserName);

        if (user == null)
        {
            this.PageBoardContext.SessionNotify(this.GetText("PASSWORD_ERROR"), MessageTypes.danger);
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }

        if (!user.IsApproved)
        {
            // the state of the account is only shown with the right password
            if (user.PasswordHash.IsNotSet() || this.Get<IAspNetUsersHelper>().PasswordHasher
                    .VerifyHashedPassword(user, user.PasswordHash, model.Password) == PasswordVerificationResult.Failed)
            {
                this.PageBoardContext.SessionNotify(this.GetText("PASSWORD_ERROR"), MessageTypes.danger);
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
            }

            var yafUser = await this.Get<IAspNetUsersHelper>().GetUserFromProviderUserKeyAsync(user.Id);

            // Ignore Deleted User
            if (yafUser is null || yafUser.UserFlags.IsDeleted)
            {
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
            }

            this.PageBoardContext.SessionNotify(this.GetText("LOGIN", "ACCOUNT_NOT_APPROVED"), MessageTypes.warning);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }

        // Locked out after too many failed attempts, don't even check the password
        if (user.LockoutEndDateUtc > DateTime.UtcNow)
        {
            this.PageBoardContext.SessionNotify(this.GetText("LOGIN", "ERROR_LOCKEDOUT"), MessageTypes.danger);

            return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
        }

        // Valid user, verify password
        var result = this.Get<IAspNetUsersHelper>().PasswordHasher
            .VerifyHashedPassword(user, user.PasswordHash, model.Password);

        switch (result)
        {
            case PasswordVerificationResult.Success:
                return await this.SignInAsync(user, model);

            case PasswordVerificationResult.SuccessRehashNeeded:
                user.PasswordHash = this.Get<IAspNetUsersHelper>().PasswordHasher
                    .HashPassword(user, model.Password);

                return await this.SignInAsync(user, model);

            default:
                {
                    // Lockout for 15 minutes if more than 10 failed attempts
                    user.AccessFailedCount++;
                    if (user.AccessFailedCount >= 10)
                    {
                        user.LockoutEndDateUtc = DateTime.UtcNow.AddMinutes(15);

                        this.Get<ILogger<LoginBox>>().Info(
                            $"User: {user.UserName} has reached the Limit of 10 failed login attempts and is locked out until {user.LockoutEndDateUtc}");

                        this.PageBoardContext.SessionNotify(this.GetText("LOGIN", "ERROR_LOCKEDOUT"), MessageTypes.danger);
                    }

                    await this.Get<IAspNetUsersHelper>().UpdateUserAsync(user);

                    this.Get<ILogger<LoginBox>>().Log(
                        null,
                        $"Login Failure: {model.UserName}",
                        $"Login Failure for User: {model.UserName} with the IP Address: {this.Request.GetUserRealIPAddress()}",
                        EventLogTypes.LoginFailure);

                    this.PageBoardContext.SessionNotify(this.GetText("PASSWORD_ERROR"), MessageTypes.danger);

                    return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
                }
        }
    }

    /// <summary>
    /// Signs in a user whose password was verified, or sends a user with two factor authentication to the page of the code.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="modal">The login data (the "remember me" choice).</param>
    /// <returns>The result of the sign in, or a redirect to the two factor page.</returns>
    private async Task<IActionResult> SignInAsync(AspNetUsers user, LoginModal modal)
    {
        if (!user.TwoFactorEnabled)
        {
            return await this.Get<IAspNetUsersHelper>().SignInAsync(user, modal.RememberMe);
        }

        this.Get<ISessionService>().SetPageData(user);

        // the "remember me" choice is used after the two factor code
        this.HttpContext.Session.SetData(Constants.TwoFactorRememberMeSessionKey, modal.RememberMe);

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Account_Authorize);
    }
}