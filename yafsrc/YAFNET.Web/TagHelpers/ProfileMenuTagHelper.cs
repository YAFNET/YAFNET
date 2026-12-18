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
/// Renders the <c>&lt;profileMenu&gt;</c> tag: the navigation of the account pages and the own content (messages,
/// friends, topics, drafts, ...) of the current user.
/// </summary>
[HtmlTargetElement("profileMenu")]
public class ProfileMenuTagHelper : TagHelper, IHaveServiceLocator, IHaveLocalization
{
    /// <summary>
    /// The id of the menu, the button on small screens opens it.
    /// </summary>
    private const string MenuId = "ProfileMenu";

    /// <summary>
    ///   Gets Localization.
    /// </summary>
    public ILocalization Localization => field ??= this.Get<ILocalization>();

    /// <summary>
    ///   Gets PageContext.
    /// </summary>
    public BoardContext PageContext => BoardContext.Current;

    /// <summary>
    ///   Gets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator => this.PageContext.ServiceLocator;

    /// <summary>
    /// Renders the links in groups (account, content, settings), only the pages the board settings and the
    /// permissions of the user allow. On small screens the menu is closed, a button with the current page opens it.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <param name="output">
    /// The output.
    /// </param>
    /// <returns>A completed task.</returns>
    public override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = HtmlTag.Div;
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute(HtmlAttribute.Class, "profile-menu");

        var accountTitle = this.GetText("TOOLBAR", "MYPROFILE");
        var account = this.GetAccountItems();
        var content = this.GetContentItems();
        var settings = this.GetSettingsItems();

        var activePage = GetActivePage();
        var current = account.Concat(content).Concat(settings).FirstOrDefault(item => item.Page == activePage);

        output.Content.AppendHtml(
            RenderToggle(current?.Icon ?? "address-card", current?.Text ?? accountTitle));

        var nav = new TagBuilder("nav");

        nav.AddCssClass("collapse d-lg-block");
        nav.MergeAttribute(HtmlAttribute.Id, MenuId);
        nav.MergeAttribute("aria-label", accountTitle);

        nav.InnerHtml.AppendHtml(this.RenderGroup("Account", accountTitle, account, activePage));
        nav.InnerHtml.AppendHtml(
            this.RenderGroup("Content", this.GetText("ACCOUNT", "MENU_CONTENT"), content, activePage));
        nav.InnerHtml.AppendHtml(
            this.RenderGroup("Settings", this.GetText("TOOLBAR", "MYSETTINGS"), settings, activePage));

        output.Content.AppendHtml(nav);

        return Task.CompletedTask;
    }

    /// <summary>
    /// Gets the page whose link is active: the album pages belong to the albums.
    /// </summary>
    /// <returns>The page.</returns>
    private static ForumPages GetActivePage()
    {
        var page = BoardContext.Current.CurrentForumPage.PageName;

        return page is ForumPages.Album or ForumPages.EditAlbumImages ? ForumPages.Albums : page;
    }

    /// <summary>
    /// Renders the button that opens the menu on small screens, with the icon and the name of the current page.
    /// </summary>
    /// <param name="iconName">
    /// The name of the icon without the <c>fa-</c> prefix.
    /// </param>
    /// <param name="text">
    /// The name of the current page.
    /// </param>
    /// <returns>The button.</returns>
    private static TagBuilder RenderToggle(string iconName, string text)
    {
        var button = new TagBuilder(HtmlTag.Button);

        button.AddCssClass("profile-menu-toggle btn btn-outline-secondary d-lg-none collapsed");
        button.MergeAttribute(HtmlAttribute.Type, "button");
        button.MergeAttribute("data-bs-toggle", "collapse");
        button.MergeAttribute("data-bs-target", $"#{MenuId}");
        button.MergeAttribute("aria-controls", MenuId);
        button.MergeAttribute("aria-expanded", "false");

        button.InnerHtml.AppendHtml(RenderIcon(iconName));

        var span = new TagBuilder(HtmlTag.Span);
        span.AddCssClass("profile-menu-text");
        span.InnerHtml.Append(text);

        button.InnerHtml.AppendHtml(span);
        button.InnerHtml.AppendHtml(RenderIcon("chevron-down"));

        return button;
    }

    /// <summary>
    /// Renders an icon.
    /// </summary>
    /// <param name="iconName">
    /// The name of the icon without the <c>fa-</c> prefix.
    /// </param>
    /// <returns>The icon.</returns>
    private static TagBuilder RenderIcon(string iconName)
    {
        var icon = new TagBuilder(HtmlTag.I);

        icon.AddCssClass($"fas fa-{iconName} fa-fw");
        icon.MergeAttribute("aria-hidden", "true");

        return icon;
    }

    /// <summary>
    /// Gets the links to the account, the public profile and the notifications.
    /// </summary>
    /// <returns>The links.</returns>
    private List<MenuItem> GetAccountItems()
    {
        var items = new List<MenuItem>
                        {
                            new(ForumPages.MyAccount, this.GetText("ACCOUNT", "YOUR_ACCOUNT"), "address-card"),
                            new(ForumPages.UserProfile, this.GetText("ACCOUNT", "VIEW_PROFILE"), "user")
                                {
                                    Parameter = new
                                                    {
                                                        u = this.PageContext.PageUserID,
                                                        name = this.PageContext.MembershipUser.UserName
                                                    }
                                }
                        };

        if (this.PageContext.PageUser.Activity)
        {
            items.Add(
                new MenuItem(ForumPages.Notification, this.GetText("ACCOUNT", "YOUR_NOTIFIY"), "bell")
                    {
                        Count = this.PageContext.Mention + this.PageContext.Quoted + this.PageContext.ReceivedThanks +
                                this.PageContext.WatchTopic + this.PageContext.UnlockedAchievements +
                                this.PageContext.Moderation,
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
    private List<MenuItem> GetContentItems()
    {
        var boardSettings = this.PageContext.BoardSettings;
        var items = new List<MenuItem>();

        if (boardSettings.AllowPrivateMessages && !this.PageContext.IsSuspended)
        {
            items.Add(
                new MenuItem(ForumPages.MyMessages, this.GetText("TOOLBAR", "INBOX"), "inbox")
                    {
                        Count = this.PageContext.UnreadPrivate, CountText = this.GetText("TOOLBAR", "NEWPM")
                    });
        }

        if (boardSettings.EnableBuddyList && !this.PageContext.IsSuspended)
        {
            items.Add(
                new MenuItem(ForumPages.MyFriends, this.GetText("TOOLBAR", "BUDDIES"), "users")
                    {
                        Count = this.PageContext.PendingBuddies, CountText = this.GetText("TOOLBAR", "BUDDYREQUEST")
                    });
        }

        items.Add(new MenuItem(ForumPages.MyTopics, this.GetText("TOOLBAR", "MYTOPICS"), "comment"));
        items.Add(new MenuItem(ForumPages.MyDrafts, this.GetText("TOOLBAR", "MYDRAFTS"), "floppy-disk"));
        items.Add(new MenuItem(ForumPages.MyBookmarks, this.GetText("TOOLBAR", "MYBOOKMARKS"), "bookmark"));

        if (boardSettings.EnableAlbum && !this.PageContext.IsSuspended)
        {
            items.Add(
                new MenuItem(ForumPages.Albums, this.GetText("TOOLBAR", "MYALBUMS"), "images")
                    {
                        Parameter = new { u = this.PageContext.PageUserID }
                    });
        }

        if (boardSettings.EnableAchievements)
        {
            items.Add(new MenuItem(ForumPages.MyAchievements, this.GetText("TOOLBAR", "MYACHIEVEMENTS"), "trophy"));
        }

        if (this.PageContext.UploadAccess)
        {
            items.Add(new MenuItem(ForumPages.Profile_Attachments, this.GetText("ATTACHMENTS", "TITLE"), "paperclip"));
        }

        return items;
    }

    /// <summary>
    /// Gets the links to the settings of the profile and the account.
    /// </summary>
    /// <returns>The links.</returns>
    private List<MenuItem> GetSettingsItems()
    {
        var boardSettings = this.PageContext.BoardSettings;

        var items = new List<MenuItem>
                        {
                            new(ForumPages.Profile_EditProfile, this.GetText("ACCOUNT", "EDIT_PROFILE"), "user-edit"),
                            new(ForumPages.Profile_EditSettings, this.GetText("ACCOUNT", "EDIT_SETTINGS"), "user-cog")
                        };

        if (boardSettings.AvatarUpload || boardSettings.AvatarGallery)
        {
            items.Add(new MenuItem(ForumPages.Profile_EditAvatar, this.GetText("ACCOUNT", "EDIT_AVATAR"), "user-tie"));
        }

        if (boardSettings.AllowSignatures)
        {
            items.Add(
                new MenuItem(ForumPages.Profile_EditSignature, this.GetText("ACCOUNT", "SIGNATURE"), "signature"));
        }

        items.Add(
            new MenuItem(ForumPages.Profile_Subscriptions, this.GetText("ACCOUNT", "SUBSCRIPTIONS"), "envelope"));
        items.Add(new MenuItem(ForumPages.Profile_BlockOptions, this.GetText("BLOCK_OPTIONS", "TITLE"), "user-lock"));

        // the host application manages the accounts: no password change and account deletion in the forum
        if (this.Get<BoardConfiguration>().HostManagesAccounts)
        {
            return items;
        }

        items.Add(
            new MenuItem(ForumPages.Profile_ChangePassword, this.GetText("ACCOUNT", "CHANGE_PASSWORD"), "lock"));

        if (!this.PageContext.PageUser.UserFlags.IsHostAdmin)
        {
            items.Add(
                new MenuItem(
                    ForumPages.Profile_DeleteAccount,
                    this.GetText("ACCOUNT", "DELETE_ACCOUNT"),
                    "user-alt-slash") { IsDanger = true });
        }

        return items;
    }

    /// <summary>
    /// Renders a group of links with its heading.
    /// </summary>
    /// <param name="name">
    /// The name of the group (the id of the heading).
    /// </param>
    /// <param name="title">
    /// The heading.
    /// </param>
    /// <param name="items">
    /// The links.
    /// </param>
    /// <param name="activePage">
    /// The page whose link is active.
    /// </param>
    /// <returns>The group.</returns>
    private TagBuilder RenderGroup(string name, string title, List<MenuItem> items, ForumPages activePage)
    {
        var headerId = $"{MenuId}{name}";

        var group = new TagBuilder(HtmlTag.Div);
        group.AddCssClass("profile-menu-group");

        var header = new TagBuilder(HtmlTag.Div);
        header.AddCssClass("profile-menu-header");
        header.MergeAttribute(HtmlAttribute.Id, headerId);
        header.InnerHtml.Append(title);

        var list = new TagBuilder(HtmlTag.Ul);
        list.AddCssClass("nav nav-pills flex-column");
        list.MergeAttribute("aria-labelledby", headerId);

        items.ForEach(
            item =>
                {
                    var listItem = new TagBuilder(HtmlTag.Li);

                    listItem.AddCssClass("nav-item");
                    listItem.InnerHtml.AppendHtml(this.RenderLink(item, item.Page == activePage));

                    list.InnerHtml.AppendHtml(listItem);
                });

        group.InnerHtml.AppendHtml(header);
        group.InnerHtml.AppendHtml(list);

        return group;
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
    /// <returns>The link.</returns>
    private TagBuilder RenderLink(MenuItem item, bool isActive)
    {
        var link = new TagBuilder(HtmlTag.A);

        link.AddCssClass("nav-link");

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

    /// <summary>
    /// A link of the menu.
    /// </summary>
    /// <param name="Page">The page.</param>
    /// <param name="Text">The text.</param>
    /// <param name="Icon">The name of the icon without the <c>fa-</c> prefix.</param>
    private sealed record MenuItem(ForumPages Page, string Text, string Icon)
    {
        /// <summary>
        /// Gets the route values of the link, or <c>null</c>.
        /// </summary>
        public object Parameter { get; init; }

        /// <summary>
        /// Gets the number of the new items (shown as badge).
        /// </summary>
        public int Count { get; init; }

        /// <summary>
        /// Gets the description of the number, with the placeholder <c>{0}</c>.
        /// </summary>
        public string CountText { get; init; }

        /// <summary>
        /// Gets a value indicating whether the link is a dangerous action (delete account).
        /// </summary>
        public bool IsDanger { get; init; }
    }
}