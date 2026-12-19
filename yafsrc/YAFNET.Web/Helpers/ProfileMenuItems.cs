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

namespace YAF.Web.Helpers;

using Microsoft.AspNetCore.Http;

/// <summary>
/// The links to the account pages and the own content of the current user, for the menu of the account pages
/// (<c>&lt;profileMenu&gt;</c>) and the user menu in the header: only the pages the board settings and the
/// permissions of the user allow.
/// </summary>
/// <param name="context">
/// The board context.
/// </param>
internal sealed class ProfileMenuItems(BoardContext context) : IHaveServiceLocator, IHaveLocalization
{
    /// <summary>
    /// The board context.
    /// </summary>
    private readonly BoardContext context = context;

    /// <summary>
    ///   Gets Localization.
    /// </summary>
    public ILocalization Localization => field ??= this.Get<ILocalization>();

    /// <summary>
    ///   Gets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator => this.context.ServiceLocator;

    /// <summary>
    /// Renders an icon.
    /// </summary>
    /// <param name="iconName">
    /// The name of the icon without the <c>fa-</c> prefix.
    /// </param>
    /// <returns>The icon.</returns>
    public static TagBuilder RenderIcon(string iconName)
    {
        var icon = new TagBuilder(HtmlTag.I);

        icon.AddCssClass($"fas fa-{iconName} fa-fw");
        icon.MergeAttribute("aria-hidden", "true");

        return icon;
    }

    /// <summary>
    /// Gets the page whose link is active: the album pages belong to the albums; the profile and the albums of
    /// another member are not a page of the user.
    /// </summary>
    /// <returns>The page, or <c>null</c>.</returns>
    public ForumPages? GetActivePage()
    {
        var page = this.context.CurrentForumPage.PageName;

        if (page == ForumPages.EditAlbumImages)
        {
            return ForumPages.Albums;
        }

        if (page is not (ForumPages.UserProfile or ForumPages.Albums or ForumPages.Album))
        {
            return page;
        }

        var userId = this.Get<IHttpContextAccessor>().HttpContext?.Request.RouteValues["u"]?.ToString();

        if (userId != this.context.PageUserID.ToString(CultureInfo.InvariantCulture))
        {
            return null;
        }

        return page == ForumPages.Album ? ForumPages.Albums : page;
    }

    /// <summary>
    /// Gets the links to the account, the public profile and the notifications.
    /// </summary>
    /// <returns>The links.</returns>
    public List<ProfileMenuItem> GetAccountItems()
    {
        var items = new List<ProfileMenuItem>
                        {
                            new(ForumPages.MyAccount, this.GetText("ACCOUNT", "YOUR_ACCOUNT"), "address-card"),
                            new(ForumPages.UserProfile, this.GetText("ACCOUNT", "VIEW_PROFILE"), "user")
                                {
                                    Parameter = new
                                                    {
                                                        u = this.context.PageUserID,
                                                        name = this.context.MembershipUser.UserName
                                                    }
                                }
                        };

        if (this.context.PageUser.Activity)
        {
            items.Add(
                new ProfileMenuItem(ForumPages.Notification, this.GetText("ACCOUNT", "YOUR_NOTIFIY"), "bell")
                    {
                        Count = this.context.Mention + this.context.Quoted + this.context.ReceivedThanks +
                                this.context.WatchTopic + this.context.UnlockedAchievements +
                                this.context.Moderation,
                        CountText = this.GetText("TOOLBAR", "NEWPM")
                    });
        }

        return items;
    }

    /// <summary>
    /// Gets the links to the content of the user: messages, friends, topics, drafts, bookmarks, albums,
    /// achievements and attachments.
    /// </summary>
    /// <returns>The links.</returns>
    public List<ProfileMenuItem> GetContentItems()
    {
        var boardSettings = this.context.BoardSettings;
        var items = new List<ProfileMenuItem>();

        if (boardSettings.AllowPrivateMessages && !this.context.IsSuspended)
        {
            items.Add(
                new ProfileMenuItem(ForumPages.MyMessages, this.GetText("TOOLBAR", "INBOX"), "inbox")
                    {
                        Count = this.context.UnreadPrivate, CountText = this.GetText("TOOLBAR", "NEWPM")
                    });
        }

        if (boardSettings.EnableBuddyList && !this.context.IsSuspended)
        {
            items.Add(
                new ProfileMenuItem(ForumPages.MyFriends, this.GetText("TOOLBAR", "BUDDIES"), "users")
                    {
                        Count = this.context.PendingBuddies, CountText = this.GetText("TOOLBAR", "BUDDYREQUEST")
                    });
        }

        items.Add(new ProfileMenuItem(ForumPages.MyTopics, this.GetText("TOOLBAR", "MYTOPICS"), "comments"));
        items.Add(new ProfileMenuItem(ForumPages.MyDrafts, this.GetText("TOOLBAR", "MYDRAFTS"), "floppy-disk"));
        items.Add(new ProfileMenuItem(ForumPages.MyBookmarks, this.GetText("TOOLBAR", "MYBOOKMARKS"), "bookmark"));

        if (boardSettings.EnableAlbum && !this.context.IsSuspended)
        {
            items.Add(
                new ProfileMenuItem(ForumPages.Albums, this.GetText("TOOLBAR", "MYALBUMS"), "images")
                    {
                        Parameter = new { u = this.context.PageUserID }
                    });
        }

        if (boardSettings.EnableAchievements)
        {
            items.Add(new ProfileMenuItem(ForumPages.MyAchievements, this.GetText("TOOLBAR", "MYACHIEVEMENTS"), "trophy"));
        }

        if (this.context.UploadAccess)
        {
            items.Add(new ProfileMenuItem(ForumPages.Profile_Attachments, this.GetText("ATTACHMENTS", "TITLE"), "paperclip"));
        }

        return items;
    }

    /// <summary>
    /// Gets the links to the settings of the profile and the account.
    /// </summary>
    /// <returns>The links.</returns>
    public List<ProfileMenuItem> GetSettingsItems()
    {
        var boardSettings = this.context.BoardSettings;

        var items = new List<ProfileMenuItem>
                        {
                            new(ForumPages.Profile_EditProfile, this.GetText("ACCOUNT", "EDIT_PROFILE"), "user-edit"),
                            new(ForumPages.Profile_EditSettings, this.GetText("ACCOUNT", "EDIT_SETTINGS"), "user-cog")
                        };

        if (boardSettings.AvatarUpload || boardSettings.AvatarGallery)
        {
            items.Add(new ProfileMenuItem(ForumPages.Profile_EditAvatar, this.GetText("ACCOUNT", "EDIT_AVATAR"), "user-tie"));
        }

        if (boardSettings.AllowSignatures)
        {
            items.Add(
                new ProfileMenuItem(ForumPages.Profile_EditSignature, this.GetText("ACCOUNT", "SIGNATURE"), "signature"));
        }

        items.Add(
            new ProfileMenuItem(ForumPages.Profile_Subscriptions, this.GetText("ACCOUNT", "SUBSCRIPTIONS"), "envelope"));
        items.Add(new ProfileMenuItem(ForumPages.Profile_BlockOptions, this.GetText("BLOCK_OPTIONS", "TITLE"), "user-lock"));

        // the host application manages the accounts: no password change and account deletion in the forum
        if (this.Get<BoardConfiguration>().HostManagesAccounts)
        {
            return items;
        }

        items.Add(
            new ProfileMenuItem(ForumPages.Profile_ChangePassword, this.GetText("ACCOUNT", "CHANGE_PASSWORD"), "lock"));

        if (!this.context.PageUser.UserFlags.IsHostAdmin)
        {
            items.Add(
                new ProfileMenuItem(
                    ForumPages.Profile_DeleteAccount,
                    this.GetText("ACCOUNT", "DELETE_ACCOUNT"),
                    "user-alt-slash") { IsDanger = true });
        }

        return items;
    }

    /// <summary>
    /// Renders a link with its icon, the text and the number of the new items.
    /// </summary>
    /// <param name="item">
    /// The link.
    /// </param>
    /// <param name="isActive">
    /// <c>true</c> if it is the link of the current page.
    /// </param>
    /// <param name="cssClass">
    /// The CSS class of the link, e.g. <c>nav-link</c> or <c>dropdown-item</c>.
    /// </param>
    /// <returns>The link.</returns>
    public TagBuilder RenderLink(ProfileMenuItem item, bool isActive, string cssClass)
    {
        var link = new TagBuilder(HtmlTag.A);

        link.AddCssClass(cssClass);

        if (item.IsDanger)
        {
            link.AddCssClass("profile-menu-danger");
        }

        if (isActive)
        {
            link.AddCssClass("active");
            link.MergeAttribute("aria-current", "page");
        }

        link.MergeAttribute(
            HtmlAttribute.Href,
            item.Parameter is not null
                ? this.Get<ILinkBuilder>().GetLink(item.Page, item.Parameter)
                : this.Get<ILinkBuilder>().GetLink(item.Page));

        link.InnerHtml.AppendHtml(RenderIcon(item.Icon));

        var text = new TagBuilder(HtmlTag.Span);
        text.AddCssClass("profile-menu-text");
        text.InnerHtml.Append(item.Text);

        link.InnerHtml.AppendHtml(text);

        if (item.Count <= 0)
        {
            return link;
        }

        var countText = string.Format(item.CountText, item.Count);

        var badge = new TagBuilder(HtmlTag.Span);
        badge.AddCssClass("badge rounded-pill text-bg-danger");
        badge.MergeAttribute(HtmlAttribute.Title, countText);

        var number = new TagBuilder(HtmlTag.Span);
        number.MergeAttribute("aria-hidden", "true");
        number.InnerHtml.Append(item.Count.ToString());

        var label = new TagBuilder(HtmlTag.Span);
        label.AddCssClass("visually-hidden");
        label.InnerHtml.Append(countText);

        badge.InnerHtml.AppendHtml(number);
        badge.InnerHtml.AppendHtml(label);

        link.InnerHtml.AppendHtml(badge);

        return link;
    }
}
