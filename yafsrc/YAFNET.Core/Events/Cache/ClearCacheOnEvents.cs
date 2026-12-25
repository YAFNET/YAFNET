/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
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

using System;

namespace YAF.Core.Events.Cache;

using YAF.Types.Attributes;
using YAF.Types.Constants;
using YAF.Types.Models;

/// <summary>
/// Clears the cached data (and the active access tables) when the data they were built from changes.
/// </summary>
[ExportService(ServiceLifetimeScope.InstancePerScope)]
public class ClearCacheOnEvents : IHaveServiceLocator,
                                  IHandleEvent<SuccessfulUserLoginEvent>,
                                  IHandleEvent<UpdateUserEvent>,
                                  IHandleEvent<UserLogoutEvent>,
                                  IHandleEvent<ClearMedalsCacheEvent>,
                                  IHandleEvent<MemberInitialsChangedEvent>,
                                  IHandleEvent<RepositoryEvent<User>>,
                                  IHandleEvent<RepositoryEvent<BannedIP>>,
                                  IHandleEvent<RepositoryEvent<BannedUserAgent>>,
                                  IHandleEvent<RepositoryEvent<BannedCountry>>,
                                  IHandleEvent<RepositoryEvent<ReplaceWords>>,
                                  IHandleEvent<RepositoryEvent<SpamWords>>,
                                  IHandleEvent<RepositoryEvent<ProfileDefinition>>,
                                  IHandleEvent<RepositoryEvent<AccessMask>>,
                                  IHandleEvent<RepositoryEvent<BBCode>>,
                                  IHandleEvent<RepositoryEvent<Group>>,
                                  IHandleEvent<RepositoryEvent<Rank>>,
                                  IHandleEvent<RepositoryEvent<UserForum>>,
                                  IHandleEvent<RepositoryEvent<Category>>,
                                  IHandleEvent<RepositoryEvent<Forum>>,
                                  IHandleEvent<RepositoryEvent<Message>>,
                                  IHandleEvent<RepositoryEvent<Topic>>,
                                  IHandleEvent<RepositoryEvent<UserGroup>>,
                                  IHandleEvent<RepositoryEvent<ForumAccess>>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ClearCacheOnEvents"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    /// <param name="dataCache">
    /// The data Cache.
    /// </param>
    public ClearCacheOnEvents(IServiceLocator serviceLocator, IDataCache dataCache)
    {
        ArgumentNullException.ThrowIfNull(serviceLocator);
        ArgumentNullException.ThrowIfNull(dataCache);

        this.ServiceLocator = serviceLocator;
        this.DataCache = dataCache;
    }

    /// <summary>
    /// Gets or sets the data cache.
    /// </summary>
    public IDataCache DataCache { get; set; }

    /// <summary>
    ///   Gets the order in which the handler runs (handlers with lower values run first).
    /// </summary>
    public int Order => 10000;

    /// <summary>
    ///   Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Clears the cached online users, active discussions and user statistics, so the user is shown as online at once.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    void IHandleEvent<SuccessfulUserLoginEvent>.Handle(SuccessfulUserLoginEvent @event)
    {
        // to clear the cache to show user in the list at once
        this.DataCache.Remove(Constants.Cache.UsersOnlineStatus);
        this.DataCache.Remove(Constants.Cache.ActiveDiscussions);
        this.DataCache.Remove(Constants.Cache.BoardUserStats);
    }

    /// <summary>
    /// Clears the cached moderators, the cached lazy data of the updated user and the cached first characters of the
    /// member names (the letters of the members page).
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    void IHandleEvent<UpdateUserEvent>.Handle(UpdateUserEvent @event)
    {
        // clear the cache for this user...
        var userId = @event.UserId;

        // update forum moderators cache just in case something was changed...
        this.ClearModeratorsCache();

        // Clearing cache with old Active User Lazy Data ...
        this.DataCache.Remove(string.Format(Constants.Cache.ActiveUserLazyData, userId));

        // the user may be approved or renamed: the letters of the members page
        this.DataCache.Remove(Constants.Cache.MemberInitials);
    }

    /// <summary>
    /// Clears the cached lazy data of the user and the cached online users.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    void IHandleEvent<UserLogoutEvent>.Handle(UserLogoutEvent @event)
    {
        // Clearing user cache with permissions data and active users cache
        this.DataCache.Remove(string.Format(Constants.Cache.ActiveUserLazyData, @event.UserId));
        this.DataCache.Remove(Constants.Cache.UsersOnlineStatus);
    }

    /// <summary>
    /// Clears the cached medals of all users.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    void IHandleEvent<ClearMedalsCacheEvent>.Handle(ClearMedalsCacheEvent @event)
    {
        this.ClearMedalsCache();
    }

    /// <summary>
    /// Clears the cached first characters of the member names (the letters of the members page).
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(MemberInitialsChangedEvent @event)
    {
        this.DataCache.Remove(Constants.Cache.MemberInitials);
    }

    /// <summary>
    /// Clears the whole data cache when a user is deleted.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<User> @event)
    {
        if (!@event.RepositoryEventType.IsIn(RepositoryEventType.Delete))
        {
            return;
        }

        // clear the cache
        this.DataCache.Clear();
    }

    /// <summary>
    /// Clears the cached banned IP addresses.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<BannedIP> @event)
    {
        this.DataCache.Remove(Constants.Cache.BannedIP);
    }

    /// <summary>
    /// Clears the cached banned user agents.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<BannedUserAgent> @event)
    {
        this.DataCache.Remove(Constants.Cache.BannedUserAgent);
    }

    /// <summary>
    /// Clears the cached banned countries.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<BannedCountry> @event)
    {
        this.DataCache.Remove(Constants.Cache.BannedCountry);
    }

    /// <summary>
    /// Clears the cached replace words.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<ReplaceWords> @event)
    {
        this.DataCache.Remove(Constants.Cache.ReplaceWords);
    }

    /// <summary>
    /// Clears the cached spam words.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<SpamWords> @event)
    {
        this.DataCache.Remove(Constants.Cache.SpamWords);
    }

    /// <summary>
    /// Clears the cached custom profile data of all users: it contains the field definitions (name, shown in the user info).
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<ProfileDefinition> @event)
    {
        this.DataCache.Remove(
            k => k.StartsWith(string.Format(Constants.Cache.UserCustomProfileData, string.Empty)));
    }

    /// <summary>
    /// Clears the cached moderators and the active access tables.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<AccessMask> @event)
    {
        this.ClearModeratorsCache();
        this.ClearAccess();
    }

    /// <summary>
    /// Clears the cached custom BB codes, their regular expressions and the cached rule engines that contain them.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<BBCode> @event)
    {
        this.DataCache.Remove(Constants.Cache.CustomBBCode);
        this.Get<IObjectStore>().Remove(Constants.Cache.CustomBBCodeRegExDictionary);

        // the custom BBCodes without a module are compiled into the cached rule engines (one per flag combination)
        this.Get<IObjectStore>().RemoveOf<object>(
            k => k.Key.StartsWith(string.Format(Constants.Cache.ReplaceRules, string.Empty)));
    }

    /// <summary>
    /// Clears the cached moderators, the active access tables and the cached lazy data of all users.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<Group> @event)
    {
        // remove caching in case something got updated...
        this.ClearModeratorsCache();

        // the group flags (admin, moderator, ...) are part of the access rights
        this.ClearAccess();

        // Clearing cache with old permissions data...
        this.DataCache.Remove(
            k => k.StartsWith(string.Format(Constants.Cache.ActiveUserLazyData, string.Empty)));
    }

    /// <summary>
    /// Clears the cached lazy data of all users.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<Rank> @event)
    {
        // Clearing cache with old permissions data...
        this.DataCache.RemoveOf<object>(
            k => k.Key.StartsWith(string.Format(Constants.Cache.ActiveUserLazyData, string.Empty)));
    }

    /// <summary>
    /// Clears the cached moderators and the active access tables.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<UserForum> @event)
    {
        this.ClearModeratorsCache();

        // the access mask of a user in a forum changed
        this.ClearAccess();
    }

    /// <summary>
    /// Clears the cached active discussions and moderators.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<Category> @event)
    {
#pragma warning disable S125
        /*if (!@event.RepositoryEventType.IsIn(RepositoryEventType.Delete, RepositoryEventType.Update))
        {
            return;
        }*/
#pragma warning restore S125

        // clear active discussions cache ..
        this.DataCache.Remove(Constants.Cache.ActiveDiscussions);

        this.ClearModeratorsCache();
    }

    /// <summary>
    /// Clears the cached active discussions, forum jump lists and moderators and the active access tables.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<Forum> @event)
    {
        // clear active discussions cache..
        this.DataCache.Remove(Constants.Cache.ActiveDiscussions);

        this.DataCache.Remove(
            k => k.StartsWith(string.Format(Constants.Cache.ForumJump, string.Empty)));

        this.ClearModeratorsCache();
        this.ClearAccess();
    }

    /// <summary>
    /// Clears the cached board statistics, user statistics and most active users.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<Message> @event)
    {
        this.Get<IDataCache>().Remove(Constants.Cache.BoardStats);
        this.Get<IDataCache>().Remove(Constants.Cache.BoardUserStats);
        this.Get<IDataCache>().Remove(Constants.Cache.MostActiveUsers);
    }

    /// <summary>
    /// Clears the cached board statistics and user statistics.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<Topic> @event)
    {
        this.Get<IDataCache>().Remove(Constants.Cache.BoardStats);
        this.Get<IDataCache>().Remove(Constants.Cache.BoardUserStats);
    }

    /// <summary>
    /// Clears the active access tables and the cached medals of all users.
    /// </summary>
    /// <param name="event">
    ///     The event.
    /// </param>
    public void Handle(RepositoryEvent<UserGroup> @event)
    {
        // joining and leaving a group changes the access rights, leaving must revoke them at once
        this.ClearAccess();

        // ... and the medals of the group shown for the user
        this.ClearMedalsCache();
    }

    /// <summary>
    /// Clears the active access tables and the cached moderators.
    /// </summary>
    /// <param name="event">The event.</param>
    public void Handle(RepositoryEvent<ForumAccess> @event)
    {
        // the access mask of a group in a forum changed (also who moderates the forum)
        this.ClearAccess();
        this.ClearModeratorsCache();
    }

    /// <summary>
    /// Clears the cached forum moderators.
    /// </summary>
    private void ClearModeratorsCache()
    {
        this.DataCache.Remove(Constants.Cache.ForumModerators);
    }

    /// <summary>
    /// Clears the cached medals of all users.
    /// </summary>
    private void ClearMedalsCache()
    {
        this.DataCache.Remove(k => k.StartsWith(string.Format(Constants.Cache.UserMedals, string.Empty)));
    }

    /// <summary>
    /// Empties the tables of the active users and their access rights, so the access rights are loaded again.
    /// </summary>
    private void ClearAccess()
    {
        this.GetRepository<Active>().DeleteAll();
        this.GetRepository<ActiveAccess>().DeleteAll();
    }
}