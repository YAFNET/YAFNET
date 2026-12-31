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

namespace YAF.Types.Constants;

/// <summary>
/// The pages of the forum (the page name of a forum page, used for links, the menus and the page access).
/// </summary>
public enum ForumPages
{
    /// <summary>
    /// The start page of the forum (the categories and forums of the board).
    /// </summary>
    Index,

    /// <summary>
    /// The digest page.
    /// </summary>
    Digest,

    /// <summary>
    /// The error page.
    /// </summary>
    Error,

    /// <summary>
    /// The topic list of a forum.
    /// </summary>
    Topics,

    /// <summary>
    /// The posts of a topic.
    /// </summary>
    Posts,

    /// <summary>
    /// The page that shows a single post (the link of a post).
    /// </summary>
    Post,

    /// <summary>
    /// The user profile page.
    /// </summary>
    UserProfile,

    /// <summary>
    /// The page of the active users.
    /// </summary>
    ActiveUsers,

    /// <summary>
    /// The site map.
    /// </summary>
    SiteMap,

    /// <summary>
    /// The post topic page.
    /// </summary>
    PostTopic,

    /// <summary>
    /// The edit message page.
    /// </summary>
    EditMessage,

    /// <summary>
    /// The post message page.
    /// </summary>
    PostMessage,

    /// <summary>
    /// The DeleteMessage page.
    /// </summary>
    DeleteMessage,

    /// <summary>
    /// The Move Message page.
    /// </summary>
    MoveMessage,

    /// <summary>
    /// The page that shows the edit history of a post.
    /// </summary>
    MessageHistory,

    /// <summary>
    /// The page to send a topic to someone by email.
    /// </summary>
    EmailTopic,

    /// <summary>
    /// The print view of a topic.
    /// </summary>
    PrintTopic,

    /// <summary>
    /// The Members page.
    /// </summary>
    Members,

    /// <summary>
    /// The page to report a post.
    /// </summary>
    ReportPost,

    /// <summary>
    /// The notifications of the user (mentions, quotes, reactions, replies to watched topics).
    /// </summary>
    Notification,

    /// <summary>
    /// The images of an album.
    /// </summary>
    Album,

    /// <summary>
    /// The albums of a user.
    /// </summary>
    Albums,

    /// <summary>
    /// The page to edit an album and its images.
    /// </summary>
    EditAlbumImages,

    /// <summary>
    /// The info page that shows an <see cref="InfoMessage"/>.
    /// </summary>
    Info,

    /// <summary>
    /// The cookies page.
    /// </summary>
    Cookies,

    /// <summary>
    /// The Rules and Privacy page.
    /// </summary>
    Privacy,

    /// <summary>
    /// The Search page.
    /// </summary>
    Search,

    /// <summary>
    /// The moderate index page.
    /// </summary>
    Moderate_Moderate,

    /// <summary>
    /// The moderate forum page.
    /// </summary>
    Moderate_Forums,

    /// <summary>
    /// The moderate reported posts page.
    /// </summary>
    Moderate_ReportedPosts,

    /// <summary>
    /// The moderate unapproved posts page.
    /// </summary>
    Moderate_UnapprovedPosts,

    /// <summary>
    /// The canned replies of the moderators.
    /// </summary>
    Moderate_CannedReplies,

    /// <summary>
    /// The open appeals of the members against moderation actions.
    /// </summary>
    Moderate_Appeals,

    /// <summary>
    /// The page to send an email to a user.
    /// </summary>
    Email,

    /// <summary>
    /// The page to create or edit a poll.
    /// </summary>
    PollEdit,

    /// <summary>
    /// The help page.
    /// </summary>
    Help,

    /// <summary>
    /// The Team page.
    /// </summary>
    Team,

    /// <summary>
    /// The moderation log (and the appeals of the member).
    /// </summary>
    ModerationLog,

    /// <summary>
    /// The page that confirms the email address of a new account.
    /// </summary>
    Account_Approve,

    /// <summary>
    /// The Account Forgot Password page.
    /// </summary>
    Account_ForgotPassword,

    /// <summary>
    /// The Logout page.
    /// </summary>
    Account_Logout,

    /// <summary>
    /// The Account Reset Password page.
    /// </summary>
    Account_ResetPassword,

    /// <summary>
    /// The Register page.
    /// </summary>
    Account_Register,

    /// <summary>
    /// The Login page.
    /// </summary>
    Account_Login,

    /// <summary>
    /// The Login Authorize 2FA page.
    /// </summary>
    Account_Authorize,

    /// <summary>
    /// The account page of the user.
    /// </summary>
    MyAccount,

    /// <summary>
    /// The admin dashboard.
    /// </summary>
    Admin_Admin,

    /// <summary>
    /// The Admin host settings page.
    /// </summary>
    Admin_HostSettings,

    /// <summary>
    /// The Admin boards page.
    /// </summary>
    Admin_Boards,

    /// <summary>
    /// The Admin Announcement page.
    /// </summary>
    Admin_BoardAnnouncement,

    /// <summary>
    /// The Admin board settings page.
    /// </summary>
    Admin_Settings,

    /// <summary>
    /// The Admin forums page.
    /// </summary>
    Admin_Forums,

    /// <summary>
    /// The Admin banned countries page.
    /// </summary>
    Admin_BannedCountries,

    /// <summary>
    /// The Admin banned email page.
    /// </summary>
    Admin_BannedEmails,

    /// <summary>
    /// The Admin banned IP page.
    /// </summary>
    Admin_BannedIps,

    /// <summary>
    /// The Admin banned name page.
    /// </summary>
    Admin_BannedNames,

    /// <summary>
    /// The Admin banned user agents page.
    /// </summary>
    Admin_BannedUserAgents,

    /// <summary>
    /// The Admin access masks page.
    /// </summary>
    Admin_AccessMasks,

    /// <summary>
    /// The Admin groups page.
    /// </summary>
    Admin_Groups,

    /// <summary>
    /// The Admin users page.
    /// </summary>
    Admin_Users,

    /// <summary>
    /// The Admin ranks page.
    /// </summary>
    Admin_Ranks,

    /// <summary>
    /// The Admin mail page.
    /// </summary>
    Admin_Mail,

    /// <summary>
    /// The Admin medals page.
    /// </summary>
    Admin_Medals,

    /// <summary>
    /// The Admin page access list page.
    /// </summary>
    Admin_PageAccessList,

    /// <summary>
    /// The Admin page access edit page.
    /// </summary>
    Admin_PageAccessEdit,

    /// <summary>
    /// The admin profile definitions page.
    /// </summary>
    Admin_ProfileDefinitions,

    /// <summary>
    /// The Admin prune page.
    /// </summary>
    Admin_Prune,

    /// <summary>
    /// The Admin Restore page.
    /// </summary>
    Admin_Restore,

    /// <summary>
    /// The Admin private messages page.
    /// </summary>
    Admin_Pm,

    /// <summary>
    /// The Admin event log page.
    /// </summary>
    Admin_EventLog,

    /// <summary>
    /// The Admin spam log page.
    /// </summary>
    Admin_SpamLog,

    /// <summary>
    /// The Admin edit access mask page.
    /// </summary>
    Admin_EditAccessMask,

    /// <summary>
    /// The Admin edit board page.
    /// </summary>
    Admin_EditBoard,

    /// <summary>
    /// The Admin edit category page.
    /// </summary>
    Admin_EditCategory,

    /// <summary>
    /// The Admin edit forum page.
    /// </summary>
    Admin_EditForum,

    /// <summary>
    /// The Admin delete forum page.
    /// </summary>
    Admin_DeleteForum,

    /// <summary>
    /// The Admin edit group page.
    /// </summary>
    Admin_EditGroup,

    /// <summary>
    /// The Admin edit medal page.
    /// </summary>
    Admin_EditMedal,

    /// <summary>
    /// The Admin edit rank page.
    /// </summary>
    Admin_EditRank,

    /// <summary>
    /// The Admin edit user page.
    /// </summary>
    Admin_EditUser,

    /// <summary>
    /// The Admin register user page.
    /// </summary>
    Admin_RegisterUser,

    /// <summary>
    /// The Admin replace words page.
    /// </summary>
    Admin_ReplaceWords,

    /// <summary>
    /// The admin spam words page.
    /// </summary>
    Admin_SpamWords,

    /// <summary>
    /// The Admin BBCode page.
    /// </summary>
    Admin_BBCodes,

    /// <summary>
    /// The Admin BBCode edit page.
    /// </summary>
    Admin_EditBBCode,

    /// <summary>
    /// The Admin languages page.
    /// </summary>
    Admin_Languages,

    /// <summary>
    /// The Admin edit language page.
    /// </summary>
    Admin_EditLanguage,

    /// <summary>
    /// The Admin re index page.
    /// </summary>
    Admin_ReIndex,

    /// <summary>
    /// The Admin run SQL page.
    /// </summary>
    Admin_RunSql,

    /// <summary>
    /// The Admin database backup page.
    /// </summary>
    Admin_Backup,

    /// <summary>
    /// The Admin test data page (creates test users, topics and posts).
    /// </summary>
    Admin_TestData,

    /// <summary>
    /// The Admin restart app page.
    /// </summary>
    Admin_RestartApp,

    /// <summary>
    /// The Admin digest page.
    /// </summary>
    Admin_Digest,

    /// <summary>
    /// The Admin attachments page.
    /// </summary>
    Admin_Attachments,

    /// <summary>
    /// The Admin tags page.
    /// </summary>
    Admin_Tags,

    /// <summary>
    /// The server info tab of the host settings.
    /// </summary>
    Host_ServerInfo,

    /// <summary>
    /// The setup tab of the host settings.
    /// </summary>
    Host_Setup,

    /// <summary>
    /// The features tab of the host settings.
    /// </summary>
    Host_Features,

    /// <summary>
    /// The display tab of the host settings.
    /// </summary>
    Host_Display,

    /// <summary>
    /// The adverts tab of the host settings.
    /// </summary>
    Host_Adverts,

    /// <summary>
    /// The permission tab of the host settings.
    /// </summary>
    Host_Permission,

    /// <summary>
    /// The avatars tab of the host settings.
    /// </summary>
    Host_Avatars,

    /// <summary>
    /// The cache tab of the host settings.
    /// </summary>
    Host_Cache,

    /// <summary>
    /// The search tab of the host settings.
    /// </summary>
    Host_Search,

    /// <summary>
    /// The log tab of the host settings.
    /// </summary>
    Host_Log,

    /// <summary>
    /// The attachments of the user.
    /// </summary>
    Profile_Attachments,

    /// <summary>
    /// The block options of the user (who may contact the user) and the ignored users.
    /// </summary>
    Profile_BlockOptions,

    /// <summary>
    /// The Change Password page.
    /// </summary>
    Profile_ChangePassword,

    /// <summary>
    /// The Delete Account page.
    /// </summary>
    Profile_DeleteAccount,

    /// <summary>
    /// The page to change the avatar.
    /// </summary>
    Profile_EditAvatar,

    /// <summary>
    /// The page to edit the profile.
    /// </summary>
    Profile_EditProfile,

    /// <summary>
    /// The page to edit the settings of the user.
    /// </summary>
    Profile_EditSettings,

    /// <summary>
    /// The page to edit the signature.
    /// </summary>
    Profile_EditSignature,

    /// <summary>
    /// The Friends page.
    /// </summary>
    MyFriends,

    /// <summary>
    /// The private messages of the user.
    /// </summary>
    MyMessages,

    /// <summary>
    /// The My Topics page.
    /// </summary>
    MyTopics,

    /// <summary>
    /// The subscriptions of the user (the watched forums and topics and the notification settings).
    /// </summary>
    Profile_Subscriptions,

    /// <summary>
    /// The My Achievements page.
    /// </summary>
    MyAchievements,

    /// <summary>
    /// The Admin achievements page.
    /// </summary>
    Admin_Achievements,

    /// <summary>
    /// The Admin edit achievement page.
    /// </summary>
    Admin_EditAchievement,

    /// <summary>
    /// The My Drafts page.
    /// </summary>
    MyDrafts,

    /// <summary>
    /// The My Bookmarks page.
    /// </summary>
    MyBookmarks,

    /// <summary>
    /// The Merge Topic page.
    /// </summary>
    MergeTopic,

    /// <summary>
    /// The Split Topic page.
    /// </summary>
    SplitTopic,

    /// <summary>
    /// The Warn User page.
    /// </summary>
    WarnUser,

    /// <summary>
    /// The Calendar page (the events of the topics).
    /// </summary>
    Calendar,

    /// <summary>
    /// The Admin mail queue page (host admin).
    /// </summary>
    Admin_MailQueue,

    /// <summary>
    /// The Admin access check page (what a user or a role can do in the forums, and why).
    /// </summary>
    Admin_AccessCheck,

    /// <summary>
    /// The Admin settings history page (the changes of the settings, with rollback).
    /// </summary>
    Admin_SettingsHistory,

    /// <summary>
    /// The Admin community health page (topics waiting for a reply, time to the first reply, lapsing regulars).
    /// </summary>
    Admin_CommunityHealth,

    /// <summary>
    /// The Admin audit log page (what the administrators did, login failures, bans).
    /// </summary>
    Admin_AuditLog,

    /// <summary>
    /// The conversation page: the posts of a topic that reply to or quote each other.
    /// </summary>
    Conversation,

    /// <summary>
    /// The Admin topic statuses page.
    /// </summary>
    Admin_TopicStatuses,

    /// <summary>
    /// The Admin edit topic status page.
    /// </summary>
    Admin_EditTopicStatus,

    /// <summary>
    /// The Admin themes page.
    /// </summary>
    Admin_Themes,

    /// <summary>
    /// A page of a plugin (it has no page name of its own, see the ForumPage constructor without a page).
    /// </summary>
    Custom
}