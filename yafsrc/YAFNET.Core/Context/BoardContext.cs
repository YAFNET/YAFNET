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

using System.Collections.Generic;


namespace YAF.Core.Context;

using System;

using Microsoft.AspNetCore.Mvc.RazorPages;

using YAF.Configuration.Pattern;
using YAF.Core.BasePages;
using YAF.Types.Models;

/// <summary>
/// The context of the current request: the board, the current user and their permissions, the current page,
/// forum and topic. One instance per request, get it with <see cref="Current"/> (or <c>PageBoardContext</c> of a
/// <see cref="ForumPage"/>).
/// </summary>
public class BoardContext : UserPageBase, IDisposable, IHaveServiceLocator
{
    /// <summary>
    /// The metadata of the registration of <see cref="BoardContext"/> that returns the instance of
    /// <see cref="BoardContextPageProvider"/>: <see cref="Current"/> gets it from the provider then, without the
    /// three resolves of the registration (it is used more than a thousand times on a page).
    /// </summary>
    public const string PageProviderMetadata = "YAF.BoardContextPageProvider";

    /// <summary>
    /// The metadata of the registration of <see cref="Configuration.BoardSettings"/> that returns the instance of
    /// <see cref="CurrentBoardSettings"/>: <see cref="BoardSettings"/> gets it from the provider then, without the
    /// resolves of the registration (it is read hundreds of times on a page).
    /// </summary>
    public const string CurrentBoardSettingsMetadata = "YAF.CurrentBoardSettings";

    /// <summary>
    /// The provider of <see cref="Current"/> for the current container.
    /// </summary>
    private static CurrentProvider currentProvider;

    /// <summary>
    /// The context lifetime container.
    /// </summary>
    private readonly ILifetimeScope contextLifetimeContainer;

    /// <summary>
    /// The service locator of the request, see <see cref="ServiceLocator"/>.
    /// </summary>
    private IServiceLocator serviceLocator;

    /// <summary>
    /// The provider of the board settings of the request, see <see cref="BoardSettings"/>.
    /// </summary>
    private CurrentBoardSettings boardSettingsProvider;

    /// <summary>
    /// Whether the registration of the board settings was checked for <see cref="CurrentBoardSettingsMetadata"/>.
    /// </summary>
    private bool boardSettingsProviderChecked;

    /// <summary>
    /// Initializes a new instance of the <see cref="BoardContext"/> class.
    /// </summary>
    /// <param name="contextLifetimeContainer">
    /// The lifetime scope of the request, it is disposed with the context.
    /// </param>
    internal BoardContext(ILifetimeScope contextLifetimeContainer)
    {
        this.contextLifetimeContainer = contextLifetimeContainer;

        // init the repository
        this.Globals = new ContextVariableRepository(this.Vars);
    }

    /// <summary>
    /// Occurs after the user and page data of the request were loaded.
    /// </summary>
    public event EventHandler<EventArgs> AfterInit;

    /// <summary>
    /// Occurs before the user and page data of the request are loaded.
    /// </summary>
    public event EventHandler<EventArgs> BeforeInit;

    /// <summary>
    /// Occurs when the context is disposed at the end of the request.
    /// </summary>
    public event EventHandler<EventArgs> Unload;

    /// <summary>
    /// Gets the board context of the current request.
    /// </summary>
    public static BoardContext Current
    {
        get
        {
            var container = GlobalContainer.AutoFacContainer;
            var provider = currentProvider;

            if (provider is null || !ReferenceEquals(provider.Container, container))
            {
                provider = new CurrentProvider(container, FindPageProvider(container));
                currentProvider = provider;
            }

            return provider.PageProvider?.Instance ?? container.Resolve<BoardContext>();
        }
    }

    /// <summary>
    /// Gets or sets the settings of the current board.
    /// </summary>
    public BoardSettings BoardSettings
    {
        get
        {
            if (!this.boardSettingsProviderChecked)
            {
                // the instance of the provider is read every time: the settings are cached, a reset loads them again
                this.boardSettingsProvider = HasMetadata<BoardSettings>(this.contextLifetimeContainer, CurrentBoardSettingsMetadata)
                                                 ? this.contextLifetimeContainer.Resolve<CurrentBoardSettings>()
                                                 : null;
                this.boardSettingsProviderChecked = true;
            }

            return this.boardSettingsProvider?.Instance ?? this.Get<BoardSettings>();
        }

        set => this.Get<CurrentBoardSettings>().Instance = value;
    }

    /// <summary>
    /// Gets or sets the current forum page (set by the constructor of <see cref="ForumPage"/>). It is
    /// <see langword="null"/> outside of a forum page, e.g. in an api request.
    /// </summary>
    public ForumPage CurrentForumPage { get; set; }

    /// <summary>
    /// Gets or sets the current forum controller (set by the constructor of <see cref="ForumBaseController"/>).
    /// </summary>
    /// <value>The current forum controller.</value>
    public ForumBaseController CurrentForumController { get; set; }

    /// <summary>
    /// Gets the repository of the global variables of the request, a helper that accesses <see cref="Vars"/> with
    /// strongly typed properties.
    /// </summary>
    public ContextVariableRepository Globals { get; }

    /// <summary>
    /// Gets the service of the messages that are shown on the next page load (kept in the session).
    /// </summary>
    public SessionMessageService SessionMessageService => field ??= new SessionMessageService();

    /// <summary>
    /// Gets the inline elements (scripts and styles) that are added to the current page.
    /// </summary>
    /// <value>The inline elements.</value>
    public InlineElements InlineElements => field ??= new InlineElements();

    /// <summary>
    /// Gets the service locator of the request (resolved once, its registration has the lifetime of the scope).
    /// </summary>
    public IServiceLocator ServiceLocator => this.serviceLocator ??= this.contextLifetimeContainer.Resolve<IServiceLocator>();

    /// <summary>
    /// Gets the control settings of the request (the id of the board, the only category the forum index shows).
    /// </summary>
    public ControlSettings Settings => this.Get<ControlSettings>();

    /// <summary>
    /// Gets or sets the ASP.NET Identity user of the current user, <see langword="null"/> for guests.
    /// </summary>
    public AspNetUsers MembershipUser { get; set; }

    /// <summary>
    ///   Gets the forum user of the current user (the guest user of the board for guests).
    /// </summary>
    public User PageUser => this.PageData.Item2.Item2;

    /// <summary>
    /// Gets a value indicating whether the uploads of the user are blocked (a new member).
    /// </summary>
    /// <returns><see langword="true"/> if the user can't upload.</returns>
    protected override bool IsUploadBlocked()
    {
        return NewMemberHelper.UploadsBlocked(this);
    }

    /// <summary>
    /// Gets a value indicating whether the current user is a host admin or an admin of the board.
    /// </summary>
    public bool IsAdmin => this.PageUser.UserFlags.IsHostAdmin || Current.IsForumAdmin;

    /// <summary>
    /// Gets the variables of the request. Use it in plugins or other places where a value is needed per request.
    /// </summary>
    public TypeDictionary Vars { get; } = [];

    /// <summary>
    /// Gets or sets a variable of the request (<see cref="Vars"/>).
    /// </summary>
    /// <param name="varName">The name of the variable.</param>
    /// <returns>
    /// The value, or <see langword="null"/> if the variable doesn't exist.
    /// </returns>
    public object this[string varName]
    {
        get => this.Vars.GetValueOrDefault(varName);

        set => this.Vars[varName] = value;
    }

    /// <summary>
    /// Registers a JavaScript block that the current forum page runs (stored in the temp data).
    /// </summary>
    /// <param name="block">The script.</param>
    /// <returns>The result that shows the current page.</returns>
    public PageResult RegisterJsBlock(string block)
    {
        return this.CurrentForumPage.RegisterJsBlock(block).Page();
    }

    /// <summary>
    /// Shows a toast message on the current forum page (stored in the temp data).
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="messageType">
    /// The message type.
    /// </param>
    /// <returns>The result that shows the current page.</returns>
    public PageResult Notify(string message, MessageTypes messageType)
    {
        return this.CurrentForumPage.ToastMessage(messageType.ToString(), message).Page();
    }

    /// <summary>
    /// Adds a message to the session, it is shown on the next page load.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="messageType">Type of the message.</param>
    public void SessionNotify(string message, MessageTypes messageType)
    {
        this.SessionMessageService.AddSession(message, messageType);
    }

    /// <summary>
    /// Adds a message to the session and redirects to a forum page that shows it.
    /// </summary>
    /// <param name="message">The message.</param>
    /// <param name="messageType">Type of the message.</param>
    /// <param name="redirectPage">The page to redirect to.</param>
    /// <returns>The redirect to <paramref name="redirectPage"/>.</returns>
    public IActionResult SessionNotify(string message, MessageTypes messageType, ForumPages redirectPage)
    {
        this.SessionMessageService.AddSession(message, messageType);

        return this.CurrentForumPage.Get<ILinkBuilder>().Redirect(redirectPage);
    }

    /// <summary>
    /// Shows a confirm dialog on the current forum page (stored in the temp data), the yes button opens a link.
    /// </summary>
    /// <param name="title">The title of the dialog.</param>
    /// <param name="text">The text of the dialog.</param>
    /// <param name="yes">The text of the yes button.</param>
    /// <param name="no">The text of the no button.</param>
    /// <param name="link">The link the yes button opens.</param>
    public void ShowConfirmModal(string title, string text,
                                 string yes,
                                 string no,
                                 string link)
    {
        this.CurrentForumPage.ConfirmModal(title, text, yes, no, link).Page();
    }

    /// <summary>
    /// Performs application-defined tasks associated with freeing, releasing, or resetting unmanaged resources.
    /// </summary>
    public void Dispose()
    {
        this.Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Raises <see cref="Unload"/> and releases unmanaged and - optionally - managed resources.
    /// </summary>
    /// <param name="disposing"><c>true</c> to release both managed and unmanaged resources; <c>false</c> to release only unmanaged resources.</param>
    protected virtual void Dispose(bool disposing)
    {
        this.Unload?.Invoke(this, EventArgs.Empty);

        if (disposing)
        {
            // the service locator of a disposed context throws, like the one of its scope
            this.serviceLocator = null;
            this.contextLifetimeContainer.Dispose();
        }
    }

    /// <summary>
    /// Loads the user and page data of the request once: gets the ASP.NET Identity user and raises
    /// <see cref="BeforeInit"/>, the <see cref="InitPageLoadEvent"/> and <see cref="AfterInit"/>.
    /// </summary>
    protected override void InitUserAndPage()
    {
        if (this.UserPageDataLoaded)
        {
            return;
        }

        this.MembershipUser = this.Get<IAspNetUsersHelper>().GetUser();

        this.PageLinks = [];

        this.BeforeInit?.Invoke(this, EventArgs.Empty);

        var pageLoadEvent = new InitPageLoadEvent();

        this.Get<IRaiseEvent>().Raise(pageLoadEvent);

        this.PageData = pageLoadEvent.PageData;

        this.AfterInit?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Gets the provider of the board context if the registration of <see cref="BoardContext"/> is the one of the
    /// provider (<see cref="PageProviderMetadata"/>).
    /// </summary>
    /// <param name="container">The container.</param>
    /// <returns>The provider, or <see langword="null"/> if the board context is registered otherwise.</returns>
    private static BoardContextPageProvider FindPageProvider(ILifetimeScope container)
    {
        return container != null && HasMetadata<BoardContext>(container, PageProviderMetadata)
                   ? container.Resolve<BoardContextPageProvider>()
                   : null;
    }

    /// <summary>
    /// Checks if the default registration of a service has metadata.
    /// </summary>
    /// <typeparam name="TService">The service.</typeparam>
    /// <param name="container">The container.</param>
    /// <param name="metadata">The key of the metadata.</param>
    /// <returns>Whether the registration of the service has the metadata.</returns>
    private static bool HasMetadata<TService>(ILifetimeScope container, string metadata)
    {
        return container.ComponentRegistry.TryGetRegistration(new Autofac.Core.TypedService(typeof(TService)), out var registration)
               && registration.Metadata.ContainsKey(metadata);
    }

    /// <summary>
    /// The provider of the board context of a container.
    /// </summary>
    /// <param name="Container">The container.</param>
    /// <param name="PageProvider">The provider, <see langword="null"/> if the board context is resolved.</param>
    private sealed record CurrentProvider(ILifetimeScope Container, BoardContextPageProvider PageProvider);
}