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

using YAF.Core.Model;

namespace YAF.Core.BasePages;

using System;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Routing;

using YAF.Core.Handlers;
using YAF.Core.Helpers;
using YAF.Types.Attributes;
using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// The class that all YAF forum pages are derived from.
/// </summary>
[EnableRateLimiting("fixed")]
public abstract class ForumPage : PageModel,
                                  IHaveServiceLocator,
                                  ILocatablePage,
                                  IHaveLocalization
{
    /// <summary>
    /// The Unicode Encoder
    /// </summary>
    private readonly UnicodeEncoder unicodeEncoder;

    /// <summary>
    /// Called asynchronously before the handler method is invoked, after model binding is complete.
    /// Raises the page events and runs the access checks of the forum (account management of the host
    /// application, closed registrations, required login, suspension, registered, admin and host admin pages,
    /// view permissions of some pages), then calls <see cref="PageModel.OnPageHandlerExecuting"/> of the page.
    /// A failed check sets the result of <paramref name="context"/> and the handler is not invoked.
    /// </summary>
    /// <param name="context">The <see cref="T:Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext" />.</param>
    /// <param name="next">The <see cref="T:Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutionDelegate" />. Invoked to execute the next page filter or the handler method itself.</param>
    public async override Task OnPageHandlerExecutionAsync(PageHandlerExecutingContext context, PageHandlerExecutionDelegate next)
    {
        this.Get<IRaiseEvent>().Raise(new ForumPageInitEvent());

        if (this.NoDataBase)
        {
            return;
        }

        // fire preload event...
        this.Get<IRaiseEvent>().Raise(new ForumPagePreLoadEvent());

        // the host application manages the accounts, the forum pages of the account management are not available
        if (this.Get<BoardConfiguration>().HostManagesAccounts &&
            BoardContext.Current.CurrentForumPage.PageName is ForumPages.Account_ForgotPassword
                or ForumPages.Account_ResetPassword or ForumPages.Account_Approve or ForumPages.Account_Authorize
                or ForumPages.Profile_ChangePassword or ForumPages.Profile_DeleteAccount or ForumPages.Admin_RegisterUser)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
            return;
        }

        // registrations are closed: also the post of the register page (an account page, it skips the checks below)
        if (BoardContext.Current.CurrentForumPage.PageName == ForumPages.Account_Register &&
            BoardContext.Current.BoardSettings.DisableRegistrations)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
            return;
        }

        // no security features for login/logout pages
        if (BoardContext.Current.CurrentForumPage.IsAccountPage)
        {
            await next.Invoke();
            return;
        }

        // check if login is required
        if (BoardContext.Current.BoardSettings.RequireLogin && BoardContext.Current.IsGuest &&
            BoardContext.Current.CurrentForumPage.IsProtected)
        {
            // redirect to login page if login is required
            var result = this.Get<IPermissions>().HandleRequest(ViewPermissions.RegisteredUsers);

            if (result != null)
            {
                context.Result = result;
                return;
            }
        }

        // check for suspension if enabled...
        if (BoardContext.Current.Globals.IsSuspendCheckEnabled && BoardContext.Current.IsSuspended)
        {
            if (this.Get<IDateTimeService>().GetUserDateTime(BoardContext.Current.SuspendedUntil)
                <= this.Get<IDateTimeService>().GetUserDateTime(DateTime.UtcNow))
            {
                await this.GetRepository<User>().SuspendAsync(BoardContext.Current.PageUserID);

                await this.Get<ISendNotification>().SendUserSuspensionEndedNotificationAsync(BoardContext.Current.PageUser);

                this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(BoardContext.Current.PageUserID));
            }
            else
            {
                context.Result = this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Suspended);
                return;
            }
        }

        // check if it's a "registered user only page" and check permissions.
        if (BoardContext.Current.CurrentForumPage.IsRegisteredPage &&
            BoardContext.Current.CurrentForumPage.AspNetUser == null)
        {
            var result = this.Get<IPermissions>().HandleRequest(ViewPermissions.RegisteredUsers);

            if (result != null)
            {
                context.Result = result;

                return;
            }
        }

        // Handle admin pages
        if (BoardContext.Current.CurrentForumPage.IsAdminPage)
        {
            if (!BoardContext.Current.IsAdmin)
            {
                context.Result = this.Get<ILinkBuilder>().AccessDenied();
                return;
            }

            // Load the page access list.
            var hasAccess = this.GetRepository<AdminPageUserAccess>().HasAccess(
                BoardContext.Current.PageUserID,
                BoardContext.Current.CurrentForumPage.PageName.ToString());

            // every admin can open the admin index (the page access editor shows it as always allowed,
            // a new admin got "Host Admin permissions required" until the host admin saved the access once),
            // its actions check the access to the users and banned IPs pages
            hasAccess = hasAccess || BoardContext.Current.CurrentForumPage.PageName == ForumPages.Admin_Admin;

            // Check access rights to the page (the host pages can't be granted, also not by an access stored before).
            if (!BoardContext.Current.PageUser.UserFlags.IsHostAdmin &&
                (!BoardContext.Current.CurrentForumPage.PageName.ToString().IsSet() || !hasAccess
                 || BoardContext.Current.CurrentForumPage.PageName.IsHostAdminPage()))
            {
                context.Result = this.Get<ILinkBuilder>()
                    .RedirectInfoPage(InfoMessage.HostAdminPermissionsAreRequired);

                return;
            }
        }

        // check access permissions for specific pages...
        var resultPermission = BoardContext.Current.CurrentForumPage.PageName switch
        {
            ForumPages.ActiveUsers => this.Get<IPermissions>()
                .HandleRequest((ViewPermissions)BoardContext.Current.BoardSettings.ActiveUsersViewPermissions),
            ForumPages.Members => this.Get<IPermissions>()
                .HandleRequest((ViewPermissions)BoardContext.Current.BoardSettings.MembersListViewPermissions),
            ForumPages.PrintTopic => this.Get<IPermissions>()
                .HandleRequest((ViewPermissions)BoardContext.Current.BoardSettings.PrintTopicViewPermissions),
            ForumPages.UserProfile or ForumPages.Albums or ForumPages.Album => this.Get<IPermissions>()
                .HandleRequest((ViewPermissions)BoardContext.Current.BoardSettings.ProfileViewPermissions),
            ForumPages.Search => this.Get<IPermissions>()
                .HandleRequest((ViewPermissions)BoardContext.Current.BoardSettings.SearchPermissions),
            _ => null
        };

        if (resultPermission != null)
        {
            context.Result = resultPermission;

            return;
        }

        // the checks of the page itself (e.g. moderator pages); the base class of PageModel calls it
        // from OnPageHandlerExecutionAsync, which is replaced here
        this.OnPageHandlerExecuting(context);

        if (context.Result != null)
        {
            return;
        }

        // fire preload event...
        this.Get<IRaiseEvent>().Raise(new ForumPagePostLoadEvent());

        await next.Invoke();
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ForumPage"/> class for a page of a plugin
    /// (<see cref="PageName"/> is <see cref="ForumPages.Custom"/>). The page title is the text TITLE of the
    /// language page, if the language files have it, otherwise set <see cref="PageTitle"/> in the constructor.
    /// </summary>
    /// <param name="transPage">
    /// The language page of the texts of the page (optional, e.g. a page of the language files the plugin uses).
    /// </param>
    protected ForumPage(string transPage = null)
        : this(transPage.IsSet() ? transPage : "DEFAULT", ForumPages.Custom)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ForumPage"/> class.
    /// </summary>
    /// <param name="transPage">
    /// The language page of the texts of the page (its text TITLE is the page title).
    /// </param>
    /// <param name="page">
    /// The forum page this page is (<see cref="PageName"/>).
    /// </param>
    protected ForumPage(string transPage, ForumPages page)
    {
        this.PageName = page;

        this.Get<IInjectServices>().Inject(this);

        // set the BoardContext ForumPage...
        BoardContext.Current.CurrentForumPage = this;

        // set the current translation page...
        this.Get<LocalizationProvider>().TranslationPage = transPage;

        this.Size = BoardContext.Current.PageUser.PageSize;

        // a page of a plugin has no title text in the language files (a missing text is logged on every request)
        this.PageTitle = page != ForumPages.Custom || this.Localization.GetTextExists(transPage, "TITLE")
                             ? this.Localization.GetText(transPage, "TITLE")
                             : string.Empty;

        this.unicodeEncoder = new UnicodeEncoder();

        this.PageBoardContext.PageLinks.AddRoot();

#pragma warning disable S1699
        // ReSharper disable once VirtualMemberCallInConstructor
        this.CreatePageLinks();
#pragma warning restore S1699
    }

    /// <summary>
    ///   Gets or sets the data cache (injected).
    /// </summary>
    [Inject]
    public IDataCache DataCache { get; set; }

    /// <summary>
    /// Creates the page links (the breadcrumb) of the page. Called from the constructor after the root link
    /// was added; override it to add the links of the page with <c>PageBoardContext.PageLinks</c>.
    /// </summary>
    public virtual void CreatePageLinks()
    {
        // Page link creation goes to this method (overloads in descendant classes)
    }

    /// <summary>
    /// Gets or sets a value indicating whether the page is an account page (login, register, password...).
    /// The access checks of the forum are skipped for account pages.
    /// </summary>
    public virtual bool IsAccountPage { get; protected set; }

    /// <summary>
    ///   Gets or sets a value indicating whether the page is an admin page, only admins with access to the page can open it.
    /// </summary>
    public virtual bool IsAdminPage { get; protected set; }

    /// <summary>
    ///   Gets or sets a value indicating whether the page is only for host admins.
    /// </summary>
    public virtual bool IsHostAdminOnly { get; protected set; }

    /// <summary>
    ///   Gets or sets a value indicating whether guests are sent to the login when the board requires a login
    ///   (default <see langword="true"/>).
    /// </summary>
    public virtual bool IsProtected { get; protected set; } = true;

    /// <summary>
    ///   Gets or sets a value indicating whether the page is only for registered users, guests are sent to the login.
    /// </summary>
    public bool IsRegisteredPage { get; protected set; }

    /// <summary>
    /// Redirects permanently to the current url if the slug of the url is outdated or wrong (e.g. the
    /// name was changed). Only call this after the access checks, the url contains the name.
    /// </summary>
    /// <param name="name">The current name (of the topic, forum...) the slug is made of.</param>
    /// <param name="pageInPath">Whether the page number belongs in the path, an old url has it in the query.</param>
    /// <returns>The permanent redirect, or <see langword="null"/> if the url is correct.</returns>
    protected IActionResult RedirectToCurrentSlug(string name, bool pageInPath = false)
    {
        var slug = UrlRewriteHelper.CleanStringForUrl(name ?? string.Empty);

        // only a valid page number can be moved, anything else would stay in the query and redirect forever
        var movePage = pageInPath && int.TryParse(this.Request.Query["p"], out var pageNumber) && pageNumber > 0;

        if (!movePage && string.Equals(this.RouteData.Values["name"]?.ToString(), slug, StringComparison.Ordinal))
        {
            return null;
        }

        var values = new RouteValueDictionary(this.RouteData.Values) { ["name"] = slug };

        // the routed page, the PageName can differ from it (the page Post has the PageName Posts)
        var page = values["page"]?.ToString();

        values.Remove("page");

        foreach (var (key, value) in this.Request.Query)
        {
            values.TryAdd(key, value.ToString());
        }

        return this.RedirectToPagePermanent(page, values);
    }

    /// <summary>
    ///   Gets or sets the forum page this page is (<see cref="ForumPages.Custom"/> for the pages of plugins).
    /// </summary>
    public ForumPages PageName { get; set; }

    /// <summary>
    /// Gets or sets the page size of the lists of the page, the page size of the user by default.
    /// The value is sent by the client (the lists offer at most 50 entries), a value outside 1 - 100 is replaced by 5.
    /// </summary>
    [BindProperty]
    public int Size
    {
        get => this.size;
        set => this.size = value is >= 1 and <= 100 ? value : 5;
    }

    /// <summary>
    /// The page size.
    /// </summary>
    private int size;

    /// <summary>
    /// Gets or sets the page sizes the page size selection of the page offers.
    /// </summary>
    public SelectList PageSizeList { get; set; }

    /// <summary>
    ///   Gets the localization (the texts of the current language).
    /// </summary>
    public ILocalization Localization => this.Get<ILocalization>();

    /// <summary>
    ///   Gets the board context of the current request (<see cref="BoardContext.Current"/>).
    /// </summary>
    public BoardContext PageBoardContext => BoardContext.Current;

    /// <summary>
    /// Gets or sets the page title.
    /// </summary>
    /// <value>The page title.</value>
    public string PageTitle { get; set; }

    /// <summary>
    ///   Gets the service locator of the current request.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    ///   Gets the ASP.NET Identity user of the current user, <see langword="null"/> for guests.
    /// </summary>
    public AspNetUsers AspNetUser => this.PageBoardContext.MembershipUser;

    /// <summary>
    /// Gets or sets a value indicating whether there is no database yet: the page events after the init event and
    /// all access checks are skipped. Should only be set by the page that initializes the database.
    /// </summary>
    protected bool NoDataBase { get; set; }

    /// <summary>
    /// Encodes a string against XSS (HTML encoding of the unsafe characters).
    /// </summary>
    /// <param name="data">The value to encode.</param>
    /// <returns>The encoded string, or <see langword="null"/> if <paramref name="data"/> is not a string.</returns>
    public string HtmlEncode(object data)
    {
        return data is not string ? null : this.unicodeEncoder.XSSEncode(data.ToString());
    }
}