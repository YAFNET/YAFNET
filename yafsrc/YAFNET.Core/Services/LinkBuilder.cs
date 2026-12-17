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

namespace YAF.Core.Services;

using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

using YAF.Types.Models;
using YAF.Types.Objects;

/// <summary>
/// Builds the links of the forum pages and the redirects to them. A route value <c>name</c> is cleaned for the url
/// (the slug) and the area of the forum is added.
/// </summary>
public class LinkBuilder : IHaveServiceLocator, ILinkBuilder
{
    /// <summary>
    /// The area of the forum, see <see cref="Area"/>.
    /// </summary>
    private string area;

    /// <summary>
    /// Initializes a new instance of the <see cref="LinkBuilder"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public LinkBuilder(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets the area of the forum (of the board configuration, which does not change while the application runs).
    /// The services of the links are resolved once, a page builds hundreds of links.
    /// </summary>
    private string Area => this.area ??= this.Get<BoardConfiguration>().Area ?? string.Empty;

    /// <summary>
    /// Gets the link generator (a single instance).
    /// </summary>
    private LinkGenerator LinkGenerator => field ??= this.Get<LinkGenerator>();

    /// <summary>
    /// Gets the accessor of the current http context (a single instance).
    /// </summary>
    private IHttpContextAccessor HttpContextAccessor => field ??= this.Get<IHttpContextAccessor>();

    /// <summary>
    /// Gets the absolute url of the forum index.
    /// </summary>
    public string ForumUrl => this.Get<ILinkBuilder>().GetAbsoluteLink(ForumPages.Index);

    /// <summary>
    /// Gets the link of the profile of a user.
    /// </summary>
    /// <param name="user">
    /// The user.
    /// </param>
    /// <returns>
    /// The link of the profile page.
    /// </returns>
    public string GetUserProfileLink(User user)
    {
        return this.Get<ILinkBuilder>().GetLink(
            ForumPages.UserProfile,
            new {u = user.ID, name = user.DisplayOrUserName()});
    }

    /// <summary>
    /// Gets the link of the profile of a user.
    /// </summary>
    /// <param name="userId">
    /// The user id.
    /// </param>
    /// <param name="userName">
    /// The name of the user (for the slug of the url).
    /// </param>
    /// <returns>
    /// The link of the profile page.
    /// </returns>
    public string GetUserProfileLink(int userId, string userName)
    {
        return this.Get<ILinkBuilder>().GetLink(ForumPages.UserProfile, new {u = userId, name = userName});
    }

    /// <summary>
    /// Gets the link of a forum (its topics page).
    /// </summary>
    /// <param name="forum">
    /// The forum.
    /// </param>
    /// <returns>
    /// The link of the forum.
    /// </returns>
    public string GetForumLink(Forum forum)
    {
        return this.Get<ILinkBuilder>().GetLink(ForumPages.Topics, new {f = forum.ID, name = forum.Name});
    }

    /// <summary>
    /// Gets the link of a forum (its topics page).
    /// </summary>
    /// <param name="forumId">
    /// The forum id.
    /// </param>
    /// <param name="forumName">
    /// The forum name (for the slug of the url).
    /// </param>
    /// <returns>
    /// The link of the forum.
    /// </returns>
    public string GetForumLink(int forumId, string forumName)
    {
        return this.Get<ILinkBuilder>().GetLink(
            ForumPages.Topics,
            new {f = forumId, name = forumName});
    }

    /// <summary>
    /// Gets the link of a category (the forum index that shows only the category).
    /// </summary>
    /// <param name="categoryId">
    /// The category id.
    /// </param>
    /// <param name="categoryName">
    /// The category name (for the slug of the url).
    /// </param>
    /// <returns>
    /// The link of the category.
    /// </returns>
    public string GetCategoryLink(int categoryId, string categoryName)
    {
        return CategoryRouteHelper.BuildUrl(
            this.Get<BoardConfiguration>().Area,
            categoryId,
            categoryName,
            this.Get<IOptions<RouteOptions>>().Value);
    }

    /// <summary>
    /// Gets the link of a topic.
    /// </summary>
    /// <param name="topic">
    /// The topic.
    /// </param>
    /// <returns>
    /// The link of the topic.
    /// </returns>
    public string GetTopicLink(Topic topic)
    {
        return this.Get<ILinkBuilder>().GetTopicLink(topic.ID, topic.TopicName);
    }

    /// <summary>
    /// Gets the link of a topic.
    /// </summary>
    /// <param name="topicId">
    /// The topic id.
    /// </param>
    /// <param name="topicName">
    /// The topic name (for the slug of the url, bad words are replaced).
    /// </param>
    /// <returns>
    /// The link of the topic.
    /// </returns>
    public string GetTopicLink(int topicId, string topicName)
    {
        var topicSubject = this.Get<IBadWordReplace>().Replace(topicName);

        return this.Get<ILinkBuilder>().GetLink(
            ForumPages.Posts,
            new {t = topicId, name = topicSubject });
    }

    /// <summary>
    /// Gets the link of a message.
    /// </summary>
    /// <param name="topic">
    /// The topic of the message (its name is the slug of the url).
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// The link of the message.
    /// </returns>
    public string GetMessageLink(Topic topic, int messageId)
    {
        var topicSubject = this.Get<IBadWordReplace>().Replace(topic.TopicName);

        return this.Get<ILinkBuilder>().GetLink(
            ForumPages.Post,
            new { name = topicSubject, m = messageId });
    }

    /// <summary>
    /// Gets the link of a message.
    /// </summary>
    /// <param name="topicName">
    /// The topic name (for the slug of the url, bad words are replaced).
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// The link of the message.
    /// </returns>
    public string GetMessageLink(string topicName, int messageId)
    {
        var topicSubject = this.Get<IBadWordReplace>().Replace(topicName);

        return this.Get<ILinkBuilder>().GetLink(
            ForumPages.Post,
            new { name = topicSubject, m = messageId });
    }

    /// <summary>
    /// Gets the link of a forum page.
    /// </summary>
    /// <param name="page">
    /// Page to which to create a link.
    /// </param>
    /// <returns>
    /// The path of the page.
    /// </returns>
    public string GetLink(ForumPages page)
    {
        return this.Get<ILinkBuilder>().GetLink(page, null);
    }

    /// <summary>
    /// Gets the link of a forum page with route values. Works also outside of a request (e.g. in a background task).
    /// </summary>
    /// <param name="page">
    /// Page to which to create a link.
    /// </param>
    /// <param name="values">
    /// The route values (an anonymous object or a dictionary), or <see langword="null"/>.
    /// </param>
    /// <returns>
    /// The path of the page with the route values.
    /// </returns>
    public string GetLink(ForumPages page, object values)
    {
        var routeValues = new RouteValueDictionary(values);

        if (routeValues.ContainsKey("name"))
        {
            // the name can be missing (e.g. of a deleted user)
            routeValues["name"] = UrlRewriteHelper.CleanStringForUrl(routeValues["name"]?.ToString() ?? string.Empty);
        }

        var boardArea = this.Area;

        if (boardArea.IsSet() && !routeValues.ContainsKey("area"))
        {
            routeValues.AddOrUpdate("area", boardArea);
        }

        var pageName = page.GetPageName();
        var linkGenerator = this.LinkGenerator;

        // IUrlHelper requires a current HttpContext, which isn't available outside an
        // HTTP request (e.g. background tasks like the digest sender). LinkGenerator can
        // build the same page links without one, falling back to ambient request values
        // (area/pathbase/etc.) only when an HttpContext is actually present.
        var httpContext = this.HttpContextAccessor.HttpContext;

        return httpContext is not null
            ? linkGenerator.GetPathByPage(httpContext, pageName, values: routeValues)
            : linkGenerator.GetPathByPage(pageName, values: routeValues);
    }

    /// <summary>
    /// Gets the absolute link of a forum page.
    /// </summary>
    /// <param name="page">
    /// Page to which to create a link.
    /// </param>
    /// <returns>
    /// The absolute url of the page.
    /// </returns>
    public string GetAbsoluteLink(ForumPages page)
    {
        return this.Get<ILinkBuilder>().GetAbsoluteLink(page, null);
    }

    /// <summary>
    /// Gets the absolute link of a forum page with route values (the base url of the forum and the link).
    /// </summary>
    /// <param name="page">
    /// Page to which to create a link.
    /// </param>
    /// <param name="values">
    /// The route values, or <see langword="null"/>.
    /// </param>
    /// <returns>
    /// The absolute url of the page with the route values.
    /// </returns>
    public string GetAbsoluteLink(ForumPages page, object values)
    {
        var url = this.Get<ILinkBuilder>().GetLink(page, values);

        return $"{this.Get<BoardInfo>().ForumBaseUrl}{url}";
    }

    /// <summary>
    /// Redirects to the info page with the access denied message.
    /// </summary>
    /// <returns>The redirect.</returns>
    public IActionResult AccessDenied()
    {
        return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.AccessDenied);
    }

    /// <summary>
    /// Redirects to the given page.
    /// </summary>
    /// <param name="page">
    /// Page to which to redirect response.
    /// </param>
    /// <returns>The redirect.</returns>
    public IActionResult Redirect(ForumPages page)
    {
        return this.Get<ILinkBuilder>().Redirect(page, null);
    }

    /// <summary>
    /// Redirects to the given page with route values: the redirect of the current forum page or controller,
    /// otherwise (e.g. in a middleware) the response is redirected and an empty result returned.
    /// </summary>
    /// <param name="page">
    /// Page to which to redirect response.
    /// </param>
    /// <param name="values">
    /// The route values, or <see langword="null"/>.
    /// </param>
    /// <returns>The redirect, or an <see cref="EmptyResult"/> if the response was redirected directly.</returns>
    public IActionResult Redirect(ForumPages page, object values)
    {
        var routeValues = new RouteValueDictionary(values);

        if (routeValues.ContainsKey("name"))
        {
            // the name can be missing (e.g. of a deleted user)
            routeValues["name"] = UrlRewriteHelper.CleanStringForUrl(routeValues["name"]?.ToString() ?? string.Empty);
        }

        if (this.Get<BoardConfiguration>().Area.IsSet())
        {
            routeValues.AddOrUpdate("area", this.Get<BoardConfiguration>().Area);
        }

        if (BoardContext.Current.CurrentForumPage is not null)
        {
            return BoardContext.Current.CurrentForumPage.RedirectToPage(page.GetPageName(), null, routeValues);
        }

        if (BoardContext.Current.CurrentForumController is not null)
        {
            return BoardContext.Current.CurrentForumController.RedirectToPage(page.GetPageName(), null, routeValues);
        }

        // outside a page or controller (e.g. a middleware) redirect to the full link, including the values
        var link = this.GetLink(page, values);

        this.Get<IHttpContextAccessor>().HttpContext?.Response.Redirect(link.IsSet() ? link : page.GetPageName());

        return new EmptyResult();
    }

    /// <summary>
    /// Redirects to the info page with a message.
    /// </summary>
    /// <param name="infoMessage">
    /// The message the info page shows.
    /// </param>
    /// <returns>The redirect.</returns>
    public IActionResult RedirectInfoPage(InfoMessage infoMessage)
    {
        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.Info,
            new {info = infoMessage.ToType<int>()});
    }
}