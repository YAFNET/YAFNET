/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
 * https://www.yetanotherforum.net/
 * 
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Pages;

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc.Rendering;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Interfaces.Services;
using YAF.Types.Objects;
using YAF.Types.Models;
using YAF.Types.Models.Identity;
using YAF.Types.Objects.Model;

/// <summary>
/// The User Profile Page.
/// </summary>
public class UserProfileModel : ForumPage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "UserProfileModel" /> class.
    /// </summary>
    public UserProfileModel()
        : base("PROFILE", ForumPages.UserProfile)
    {
    }

    /// <summary>
    /// Gets or sets the combined user.
    /// </summary>
    /// <value>The combined user.</value>
    public Tuple<User, AspNetUsers, Rank, VAccess> CombinedUser { get; set; }

    /// <summary>
    /// Gets or sets the custom profile.
    /// </summary>
    /// <value>The custom profile.</value>
    public List<Tuple<ProfileCustom, ProfileDefinition>> CustomProfile { get; set; }

    /// <summary>
    /// Gets or sets the groups.
    /// </summary>
    /// <value>The groups.</value>
    public List<Group> Groups { get; set; }

    /// <summary>
    /// Gets or sets the last posts.
    /// </summary>
    /// <value>The last posts.</value>
    public List<Tuple<Message, Topic, User>> LastPosts { get; set; }

    /// <summary>
    /// Gets or sets the friends.
    /// </summary>
    /// <value>The friends.</value>
    public List<BuddyUser> Friends { get; set; }

    /// <summary>
    /// Gets or sets the thanks.
    /// </summary>
    /// <value>The thanks.</value>
    public (int Posts, string ThanksReceived) Thanks { get; set; }

    /// <summary>
    /// Gets or sets the stats.
    /// </summary>
    /// <value>The stats.</value>
    [BindProperty] public string Stats { get; set; }

    /// <summary>
    /// Gets or sets the medals.
    /// </summary>
    /// <value>The medals.</value>
    [BindProperty] public string Medals { get; set; }

    /// <summary>
    /// Gets or sets the achievements the user has unlocked (the shown ones first).
    /// </summary>
    public List<AchievementInfo> Achievements { get; set; } = [];

    /// <summary>
    /// Gets or sets the blog URL.
    /// </summary>
    /// <value>The blog URL.</value>
    [BindProperty] public string BlogUrl { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show add buddy link].
    /// </summary>
    /// <value><c>true</c> if [show add buddy link]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowAddBuddyLink { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show remove buddy link].
    /// </summary>
    /// <value><c>true</c> if [show remove buddy link]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowRemoveBuddyLink { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show pm link].
    /// </summary>
    /// <value><c>true</c> if [show pm link]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowPmLink { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show email link].
    /// </summary>
    /// <value><c>true</c> if [show email link]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowEmailLink { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether [show social media card].
    /// </summary>
    /// <value><c>true</c> if [show social media card]; otherwise, <c>false</c>.</value>
    [BindProperty] public bool ShowSocialMediaCard { get; set; }

    /// <summary>
    /// Gets or sets the suspend reason.
    /// </summary>
    /// <value>The suspend reason.</value>
    [BindProperty] public string SuspendReason { get; set; }

    /// <summary>
    /// Gets or sets the suspend count.
    /// </summary>
    /// <value>The suspend count.</value>
    [BindProperty] public int SuspendCount { get; set; }

    /// <summary>
    /// Gets or sets the suspend unit.
    /// </summary>
    /// <value>The suspend unit.</value>
    [BindProperty] public string SuspendUnit { get; set; }

    /// <summary>
    /// Gets or sets the albums.
    /// </summary>
    [BindProperty]
    public List<UserAlbum> Albums { get; set; }

    /// <summary>
    /// Gets or sets the notes of the moderators about the user (null: the current user can not see them).
    /// </summary>
    public List<(UserNote Note, User Author)> Notes { get; set; }

    /// <summary>
    /// Gets or sets the forums the user is known for: the accepted answers and reactions in the forums the reader can
    /// read, and whether the user is one of the experts of the forum.
    /// </summary>
    public List<(Forum Forum, ForumExpertise Expertise, bool IsExpert)> KnownFor { get; set; } = [];

    /// <summary>
    /// Gets or sets the new note.
    /// </summary>
    [BindProperty]
    public string NewNote { get; set; }

    /// <summary>
    /// Adds a note of the moderator about the user.
    /// </summary>
    /// <param name="u">The user id.</param>
    /// <returns>The profile.</returns>
    public async Task<IActionResult> OnPostAddNoteAsync(int u)
    {
        if (!UserNoteHelper.CanUse(this.PageBoardContext))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var user = await this.GetRepository<User>().GetByIdAsync(u);

        if (user is null || user.BoardID != this.PageBoardContext.PageBoardID)
        {
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var note = this.NewNote?.Trim();

        if (note.IsSet())
        {
            await this.GetRepository<UserNote>().InsertAsync(
                new UserNote
                {
                    UserID = user.ID,
                    AuthorID = this.PageBoardContext.PageUserID,
                    Note = note.Truncate(UserNoteHelper.MaxLength),
                    Created = DateTime.UtcNow
                });

            this.PageBoardContext.SessionNotify(this.GetText("PROFILE", "NOTE_ADDED"), MessageTypes.success);
        }

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.UserProfile,
            new { u = user.ID, name = user.DisplayOrUserName() });
    }

    /// <summary>
    /// Deletes a note (the own note, an admin every note).
    /// </summary>
    /// <param name="u">The user id.</param>
    /// <param name="noteId">The note id.</param>
    /// <returns>The profile.</returns>
    public async Task<IActionResult> OnPostDeleteNoteAsync(int u, int noteId)
    {
        if (!UserNoteHelper.CanUse(this.PageBoardContext))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        var note = await this.GetRepository<UserNote>().GetByIdAsync(noteId);

        if (note is null || note.UserID != u || !UserNoteHelper.CanDelete(this.PageBoardContext, note))
        {
            return this.Get<ILinkBuilder>().AccessDenied();
        }

        await this.GetRepository<UserNote>().DeleteByIdAsync(note.ID);

        this.PageBoardContext.SessionNotify(this.GetText("PROFILE", "NOTE_DELETED"), MessageTypes.info);

        var user = await this.GetRepository<User>().GetByIdAsync(u);

        return this.Get<ILinkBuilder>().Redirect(
            ForumPages.UserProfile,
            new { u, name = user?.DisplayOrUserName() ?? string.Empty });
    }

    /// <summary>
    /// add page links.
    /// </summary>
    /// <param name="userDisplayName">
    /// The user display name.
    /// </param>
    private void AddPageLinks(string userDisplayName)
    {
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("MEMBERS"),
            this.Get<IPermissions>().Check(this.PageBoardContext.BoardSettings.MembersListViewPermissions)
                ? this.Get<ILinkBuilder>().GetLink(ForumPages.Members)
                : null);
        this.PageBoardContext.PageLinks.AddLink(userDisplayName, string.Empty);
    }

    /// <summary>
    /// The on get.
    /// </summary>
    public async Task<IActionResult> OnGetAsync(int u)
    {
        return u == 0
            ?
            // No such user exists
            this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid)
            : await this.BindDataAsync(u);
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private async Task<IActionResult> BindDataAsync(int userId)
    {
        this.CombinedUser = await this.Get<IAspNetUsersHelper>().GetBoardUserAsync(userId);

        if (this.CombinedUser is null || this.CombinedUser.Item1.ID == 0)
        {
            // No such user exists or this is a nntp user ("0")
            return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
        }

        var slugRedirect = this.RedirectToCurrentSlug(this.CombinedUser.Item1.DisplayOrUserName());

        if (slugRedirect is not null)
        {
            return slugRedirect;
        }

        // the notes of the moderators
        if (UserNoteHelper.CanUse(this.PageBoardContext))
        {
            this.Notes = await UserNoteHelper.ListAsync(userId);
        }

        // populate user information controls...
        // Is BuddyList feature enabled?
        if (this.PageBoardContext.BoardSettings.EnableBuddyList && !this.PageBoardContext.IsGuest)
        {
            this.SetupBuddyList();
        }

        // Show User Medals
        if (this.PageBoardContext.BoardSettings.ShowMedals)
        {
            this.Medals = this.Get<IUserMedalService>().GetUserMedals(userId);
        }

        // the achievements of the user (the ones the user shows first)
        if (this.PageBoardContext.BoardSettings.EnableAchievements)
        {
            this.Achievements =
            [
                .. (await this.Get<IAchievementService>().GetAchievementInfosAsync(
                        this.PageBoardContext.PageBoardID,
                        userId,
                        false)).Where(a => a.Unlocked).OrderByDescending(a => a.Featured)
                    .ThenByDescending(a => a.Rarity).ThenByDescending(a => a.Points)
            ];
        }

        this.AddPageLinks(this.CombinedUser.Item1.DisplayOrUserName());

        this.SetupUserStatistics();

        this.SetupUserLinks();

        this.Groups = this.GetRepository<UserGroup>().List(this.CombinedUser.Item1.ID);

        this.Thanks = this.GetRepository<Thanks>().ThanksToUser(this.CombinedUser.Item1.ID);

        if (this.PageBoardContext.BoardSettings.ShowForumExperts)
        {
            var experts = this.Get<ForumExperts>();
            var knownFor = experts.GetKnownFor(this.CombinedUser.Item1.ID, this.PageBoardContext.PageUserID);
            var forums = knownFor.Count == 0
                             ? []
                             : this.GetRepository<Forum>().GetByIds(knownFor.Select(k => k.ForumID)).ToDictionary(f => f.ID);

            this.KnownFor =
            [
                .. knownFor.Where(k => forums.ContainsKey(k.ForumID)).Select(
                    k => (forums[k.ForumID], k, experts.GetExpert(k.ForumID, k.UserID) is not null))
            ];
        }

        this.LastPosts = this.GetRepository<Message>().GetAllUserMessagesWithAccess(
            this.PageBoardContext.PageBoardID,
            userId,
            this.PageBoardContext.PageUserID,
            10);

        // select hours
        this.SuspendUnit = "1";

        // default number of hours to suspend user for
        this.SuspendCount = 2;

        if (!this.PageBoardContext.BoardSettings.EnableAlbum)
        {
            return this.Page();
        }

        var albums = this.GetRepository<UserAlbum>().ListByUserPaged(
            userId,
            this.PageBoardContext.PageIndex,
            this.PageBoardContext.BoardSettings.AlbumsPerPage);

        this.Albums = !albums.NullOrEmpty() ? albums : [];

        return this.Page();
    }

    /// <summary>
    /// The setup buddy list.
    /// </summary>
    private void SetupBuddyList()
    {
        if (this.CombinedUser.Item1.ID == this.PageBoardContext.PageUserID)
        {
            this.ShowAddBuddyLink = false;
            this.ShowRemoveBuddyLink = false;
        }
        else
        {
            if (this.Get<IFriends>().IsBuddy(this.CombinedUser.Item1.ID))
            {
                this.ShowAddBuddyLink = false;
                this.ShowRemoveBuddyLink = true;
            }
            else
            {
                this.ShowAddBuddyLink = true;
                this.ShowRemoveBuddyLink = false;
            }

            // no new requests, a friend can still be removed
            if (this.CombinedUser.Item1.Block.BlockFriendRequests)
            {
                this.ShowAddBuddyLink = false;
            }
        }

        this.Friends = this.GetRepository<Buddy>().GetAllFriends(this.CombinedUser.Item1.ID);
    }

    /// <summary>
    /// The setup user links.
    /// </summary>
    private void SetupUserLinks()
    {
        if (this.CombinedUser.Item2.Profile_Blog.IsSet())
        {
            var link = this.CombinedUser.Item2.Profile_Blog.Replace("\"", string.Empty);

            if (!link.StartsWith("http", StringComparison.CurrentCultureIgnoreCase))
            {
                link = $"https://{link}";
            }

            this.BlogUrl = link;
        }

        this.ShowSocialMediaCard = this.BlogUrl.IsSet();

        // only the fields the current user may see (the view permission of the field, the own values always)
        var permissions = this.Get<IPermissions>();

        this.CustomProfile = [.. this.DataCache.GetOrSet(
                string.Format(Constants.Cache.UserCustomProfileData, this.CombinedUser.Item1.ID),
                () => this.GetRepository<ProfileCustom>().ListByUser(this.CombinedUser.Item1.ID))
            .Where(x => permissions.CanViewProfileField(x.Item2, this.CombinedUser.Item1.ID))];

        // no contact buttons on the own profile and for guests (a guest can't send messages or emails)
        if (this.CombinedUser.Item1.ID == this.PageBoardContext.PageUserID || this.PageBoardContext.IsGuest)
        {
            return;
        }

        // admins and users in the friend list of the user (not just a request) are excluded from the blocking
        var isFriend = this.GetRepository<Buddy>().Exists(
            b => b.FromUserID == this.CombinedUser.Item1.ID && b.ToUserID == this.PageBoardContext.PageUserID && b.Approved);

        // the pages refuse a message or an email to a member who ignores the user
        var isIgnored = !this.PageBoardContext.IsAdmin && this.GetRepository<IgnoreUser>().Exists(
                            i => i.UserID == this.CombinedUser.Item1.ID && i.IgnoredUserID == this.PageBoardContext.PageUserID);

        if (isIgnored)
        {
            return;
        }

        this.ShowPmLink = !this.CombinedUser.Item1.UserFlags.IsGuest &&
                          (this.PageBoardContext.IsAdmin || !NewMemberHelper.PrivateMessagesBlocked(this.PageBoardContext)) &&
                          this.PageBoardContext.BoardSettings.AllowPrivateMessages;

        if (this.ShowPmLink)
        {
            if (this.CombinedUser.Item1.Block.BlockPMs)
            {
                this.ShowPmLink = false;
            }

            if (this.PageBoardContext.IsAdmin || isFriend)
            {
                this.ShowPmLink = true;
            }
        }

        // email link
        this.ShowEmailLink = !this.CombinedUser.Item1.UserFlags.IsGuest &&
                             this.PageBoardContext.BoardSettings.AllowEmailSending;

        if (!this.ShowEmailLink)
        {
            return;
        }

        if (this.CombinedUser.Item1.Block.BlockEmails && !this.PageBoardContext.IsAdmin)
        {
            this.ShowEmailLink = false;
        }

        if (this.PageBoardContext.IsAdmin || isFriend)
        {
            this.ShowEmailLink = true;
        }
    }

    /// <summary>
    /// The setup user statistics.
    /// </summary>
    private void SetupUserStatistics()
    {
        this.Stats = this.CombinedUser.Item1.NumPosts.ToString();
    }
}