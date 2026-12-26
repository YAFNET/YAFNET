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

namespace YAF.Core.Migrations;

using YAF.Orm;

using System.Data;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;

using YAF.Configuration;
using YAF.Core.Context;
using YAF.Core.Extensions;
using YAF.Core.Model;
using YAF.Types.Extensions;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models;

/// <summary>
/// Version 80 Migrations
/// </summary>
public class Migration80 : IRepositoryMigration, IHaveServiceLocator
{
    /// <summary>
    /// Gets ServiceLocator.
    /// </summary>
    /// <value>The service locator.</value>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    /// Migrate Repositories (Database).
    /// </summary>
    /// <param name="dbAccess">
    /// The Database access.
    /// </param>
    public void MigrateDatabase(IDbAccess dbAccess)
    {
        dbAccess.Execute(
            db =>
            {
                RemoveLegacyFullTextSearch(db);

                return true;
            });

        dbAccess.Execute(
            db =>
            {
                UpgradeTable(this.GetRepository<Board>(), db);

                UpgradeTable(this.GetRepository<BBCode>(), db);

                UpgradeTable(this.GetRepository<Active>(), db);

                UpgradeTable(this.GetRepository<ActiveAccess>(), db);

                UpgradeTable(this.GetRepository<TopicTag>(), db);

                UpgradeTable(this.GetRepository<BannedIP>(), db);

                UpgradeTable(this.GetRepository<Category>(), db);

                UpgradeTable(this.GetRepository<EventLog>(), db);

                UpgradeTable(this.GetRepository<ForumReadTracking>(), db);

                UpgradeTable(this.GetRepository<UserPMessage>(), db);

                UpgradeTable(this.GetRepository<Topic>(), db);

                UpgradeTable(this.GetRepository<TopicReadTracking>(), db);

                UpgradeTable(this.GetRepository<User>(), db);

                UpgradeTable(this.GetRepository<Forum>(), db);

                UpgradeTable(this.GetRepository<Group>(), db);

                UpgradeTable(this.GetRepository<UserMedal>(), db);

                UpgradeTable(this.GetRepository<GroupMedal>(), db);

                UpgradeTable(this.GetRepository<AccessMask>(), db);

                UpgradeTable(this.GetRepository<Replace_Words>(), db);

                UpgradeTable(this.GetRepository<Registry>(), db);

                UpgradeTable(this.GetRepository<Medal>(), db);

                UpgradeTable(this.GetRepository<Message>(), db);

                UpgradeTable(this.GetRepository<MessageHistory>(), db);

                UpgradeTable(this.GetRepository<MessageReported>(), db);

                UpgradeTable(this.GetRepository<MessageReportedAudit>(), db);

                UpgradeTable(this.GetRepository<PMessage>(), db);

                UpgradeTable(this.GetRepository<Rank>(), db);

                UpgradeTable(this.GetRepository<CheckEmail>(), db);

                UpgradeTable(this.GetRepository<Attachment>(), db);

                UpgradeTable(this.GetRepository<PollVote>(), db);

                ///////////////////////////////////////////////////////////

                // Remove old Stuff
                this.UpgradeTablesPolls(db);

                db.DropTable(db.GetTableName("EventLogGroupAccess"));

                db.DropTable(db.GetTableName("TopicStatus"));

                db.DropTable(db.GetTableName("ShoutboxMessage"));

                db.DropTable(db.GetTableName("Mail"));

                db.DropTable(db.GetTableName("Extension"));

                db.DropTable(db.GetTableName("UserProfile"));

                // FileExtension is obsolete, it is only used to migrate the old table
#pragma warning disable CS0618
                if (db.TableExists<FileExtension>())
                {
                    // Migrate File Extensions
                    var extensions = this.GetRepository<FileExtension>().Get(
                        x => x.BoardId == this.Get<BoardSettings>().BoardId);

                    this.GetRepository<Registry>().Save(
                        "allowedfileextensions",
                        extensions.Select(x => x.Extension).ToDelimitedString(","));

                    db.DropTable<FileExtension>();
                }
#pragma warning restore CS0618

                return true;
            });

        dbAccess.Execute(
            db =>
            {
                DeleteStoredProcedures(db);

                DeleteTriggers(db);

                return true;
            });

        dbAccess.Execute(
            db =>
            {
                // display names upgrade routine can run really for ages on large forums
                InitDisplayNames(db);

                return true;
            });

        // Upgrade Views
        dbAccess.Execute(
            db =>
            {
                DropIndexViews(db);

                DropViews(db);

                dbAccess.Information.CreateViews(dbAccess, db);

                dbAccess.Information.CreateIndexViews(dbAccess, db);

                return true;
            });

        // Upgrade Functions
        dbAccess.Execute(
            db =>
            {
                DropFunctions(db);

                return true;
            });
    }

    /// <summary>
    /// The upgrade table active.
    /// </summary>
    /// <param name="db">The database connection.</param>
    private static void UpgradeTable(IRepository<Active> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnMaxLength<Active>(x => x.Location) < 255)
        {
            db.AlterColumn<Active>(x => x.Location);
        }

        if (!db.ColumnExists<Active>(x => x.ForumPage))
        {
            db.AddColumn<Active>(x => x.ForumPage);
        }
        else
        {
            if (db.ColumnMaxLength<Active>(x => x.ForumPage) < 1024)
            {
                db.AlterColumn<Active>(x => x.ForumPage);
            }
        }

        if (db.ColumnMaxLength<Active>(x => x.IP) < 39)
        {
            db.AlterColumn<Active>(x => x.IP);
        }

        if (!db.ColumnExists<Active>(x => x.Flags))
        {
            db.AddColumn<Active>(x => x.Flags);
        }

        if (db.ColumnMaxLength<Active>(x => x.SessionID) < 50)
        {
            db.DropPrimaryKey<Active>();

            db.AlterColumn<Active>(x => x.SessionID);

            db.AddCompositePrimaryKey<Active>(x => new { x.SessionID, x.BoardID });
        }

        repository.DeleteAll();
    }

    private static void UpgradeTable(IRepository<ActiveAccess> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<ActiveAccess>(x => x.LastActive))
        {
            db.AddColumn<ActiveAccess>(x => x.LastActive);
        }

        if (db.ColumnIsNullable<ActiveAccess>(x => x.ForumID))
        {
            db.AlterColumn<ActiveAccess>(x => x.ForumID);
        }

        if (!db.ColumnExists<ActiveAccess>(x => x.IsGuestX))
        {
            db.DeleteAll<ActiveAccess>();

            db.AddColumn<ActiveAccess>(x => x.IsGuestX);
        }

        // -- drop the old contrained just in case
        db.DropIndex<ActiveAccess>($"IX_{db.GetTableName<ActiveAccess>()}");
    }

    private static void UpgradeTable(IRepository<TopicTag> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        db.DropIndex<TopicTag>($"UC_{Config.DatabaseObjectQualifier}TopicTag_TopicID_TagID");
    }

    private static void UpgradeTable(IRepository<User> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<User>(x => x.Flags))
        {
            db.AddColumn<User>(x => x.Flags);
        }

        if (db.ColumnExists<User>("IsHostAdmin"))
        {
            var expression = db.From<User>();

            db.Execute(
                $" update {expression.Table<User>()} set Flags = Flags | 1 where IsHostAdmin<>0");

            db.DropColumn<User>("IsHostAdmin");
        }

        if (db.ColumnExists<User>("Approved"))
        {
            var expression = db.From<User>();

            db.Execute(
                $" update {expression.Table<User>()} set Flags = Flags | 2 where Approved<>0");

            db.DropColumn<User>("Approved");
        }

        if (!db.ColumnExists<User>(x => x.Points))
        {
            db.AddColumn<User>(x => x.Points);
        }

        if (!db.ColumnExists<User>(x => x.PMNotification))
        {
            db.AddColumn<User>(x => x.PMNotification);
        }

        if (!db.ColumnExists<User>(x => x.NotificationType))
        {
            db.AddColumn<User>(x => x.NotificationType);
        }

        if (!db.ColumnExists<User>(x => x.ProviderUserKey))
        {
            db.AddColumn<User>(x => x.ProviderUserKey);
        }

        if (!db.ColumnExists<User>(x => x.AvatarImageType))
        {
            db.AddColumn<User>(x => x.AvatarImageType);
        }

        if (!db.ColumnExists<User>(x => x.Culture))
        {
            db.AddColumn<User>(x => x.Culture);
        }
        else
        {
            if (db.ColumnMaxLength<User>(x => x.Culture) < 10)
            {
                db.AlterColumn<User>(x => x.Culture);
            }
        }

        if (db.ColumnMaxLength<User>(x => x.IP) < 39)
        {
            db.AlterColumn<User>(x => x.IP);
        }

        if (db.ColumnMaxLength<User>(x => x.Name) < 255)
        {
            db.AlterColumn<User>(x => x.Name);
        }

        if (db.ColumnMaxLength<User>(x => x.Email) < 255)
        {
            db.AlterColumn<User>(x => x.Email);
        }

        if (!db.ColumnExists<User>(x => x.UserStyle))
        {
            db.AddColumn<User>(x => x.UserStyle);
        }

        if (db.ColumnDataType<User>(x => x.Signature) == "ntext")
        {
            db.AlterColumn<User>(x => x.Signature);
        }

        var timeZoneType = db.ColumnDataType<User>(x => x.TimeZone);

        if (timeZoneType is "ntext" or "int")
        {
            db.AlterColumn<User>(x => x.TimeZone);
        }

        if (!db.ColumnExists<User>(x => x.SuspendedReason))
        {
            db.AddColumn<User>(x => x.SuspendedReason);
            db.AddColumn<User>(x => x.SuspendedBy);
        }
        else
        {
            if (db.ColumnDataType<User>(x => x.SuspendedReason) == "ntext")
            {
                db.AlterColumn<User>(x => x.SuspendedReason);
            }
        }

        if (!db.ColumnExists<User>(x => x.BlockFlags))
        {
            db.AddColumn<User>(x => x.BlockFlags);
        }

        if (!db.ColumnExists<User>(x => x.Activity))
        {
            db.AddColumn<User>(x => x.Activity);
        }

        if (!db.ColumnExists<User>(x => x.PageSize))
        {
            db.AddColumn<User>(x => x.PageSize);
        }

        if (!db.ColumnExists<User>(x => x.DisplayName))
        {
            var expression = db.From<User>();

            db.Execute($"ALTER TABLE {expression.Table<User>()} ADD DisplayName nvarchar(255)");

            db.Execute($@" update {expression.Table<User>()} set DisplayName = Name");

            db.AlterColumn<User>(x => x.DisplayName);
        }

        if (!db.ColumnExists<User>(x => x.AutoWatchTopics))
        {
            db.AddColumn<User>(x => x.AutoWatchTopics);
        }

        if (!db.ColumnExists<User>(x => x.DailyDigest))
        {
            db.AddColumn<User>(x => x.DailyDigest);
        }
    }

    private static void UpgradeTable(IRepository<Topic> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<Topic>(x => x.Flags))
        {
            // the column has no default in the model, the topics need a value
            db.Execute(
                $"ALTER TABLE {db.From<Topic>().Table<Topic>()} ADD Flags int NOT NULL CONSTRAINT DF_{db.GetTableName<Topic>()}_Flags DEFAULT (0)");

            // all flags of the messages were set (0x7FFFFFFF) before 1.0, only the format flags were used
            db.Execute($" update {db.From<Message>().Table<Message>()} set Flags = Flags & 7");
        }

        if (db.ColumnExists<Topic>("IsLocked"))
        {
            var expression = db.From<Topic>();

            db.Execute(
                $" update {expression.Table<Topic>()} set Flags = Flags | 1 where IsLocked<>0");

            db.DropColumn<Topic>("IsLocked");
        }

        if (!db.ColumnExists<Topic>(x => x.AnswerMessageId))
        {
            db.AddColumn<Topic>(x => x.AnswerMessageId);
        }

        if (!db.ColumnExists<Topic>(x => x.TopicImage))
        {
            db.AddColumn<Topic>(x => x.TopicImage);
        }

        if (db.ColumnMaxLength<Topic>(x => x.UserName) < 255)
        {
            db.AlterColumn<Topic>(x => x.UserName);
        }

        if (db.ColumnMaxLength<Topic>(x => x.LastUserName) < 255)
        {
            db.AlterColumn<Topic>(x => x.LastUserName);
        }

        if (!db.ColumnExists<Topic>(x => x.UserDisplayName))
        {
            db.AddColumn<Topic>(x => x.UserDisplayName);
        }

        if (!db.ColumnExists<Topic>(x => x.LastUserDisplayName))
        {
            db.AddColumn<Topic>(x => x.LastUserDisplayName);
        }

        if (!db.ColumnExists<Topic>(x => x.Description))
        {
            db.AddColumn<Topic>(x => x.Description);
        }

        if (!db.ColumnExists<Topic>(x => x.LinkDate))
        {
            db.AddColumn<Topic>(x => x.LinkDate);
        }

        if (!db.ColumnExists<Topic>(x => x.Status))
        {
            db.AddColumn<Topic>(x => x.Status);
        }

        if (!db.ColumnExists<Topic>(x => x.Styles))
        {
            db.AddColumn<Topic>(x => x.Styles);
        }

        if (!db.ColumnExists<Topic>(x => x.LastMessageFlags))
        {
            db.AddColumn<Topic>(x => x.LastMessageFlags);
        }
    }

    private static void UpgradeTable(IRepository<TopicReadTracking> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        // only the key of the old versions, the key of the model stays
        db.DropConstraint<TopicReadTracking>(
            $"PK_{db.GetTableName<TopicReadTracking>()}_{Config.DatabaseObjectQualifier}TopicTracking");

        if (db.ColumnExists<TopicReadTracking>("TrackingID"))
        {
            db.DropColumn<TopicReadTracking>("TrackingID");
        }
    }

    [SuppressMessage("Security Hotspot", "S2077:Formatting SQL queries is security-sensitive", Justification = "Only table names of the models are formatted into the query (no user input).")]
    private static void UpgradeTable(IRepository<Attachment> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        var foreignKeyName = db.Scalar<string>(
            $"SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS WHERE TABLE_NAME='{db.GetTableName<Attachment>()}' and CONSTRAINT_NAME like '%Message'");

        if (foreignKeyName.IsSet())
        {
            db.DropForeignKey<Attachment>(foreignKeyName);
        }

        if (db.ColumnMaxLength<Attachment>(x => x.ContentType) < 255)
        {
            db.AlterColumn<Attachment>(x => x.ContentType);
        }

        if (db.ColumnExists<Attachment>("FileID"))
        {
            db.DropColumn<Attachment>("FileID");
        }

        if (!db.ColumnExists<Attachment>(x => x.UserID))
        {
            db.AddColumn<Attachment>(x => x.UserID);
        }
    }

    private static void UpgradeTable(IRepository<BannedIP> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<BannedIP>(x => x.Reason))
        {
            db.AddColumn<BannedIP>(x => x.Reason);
        }

        if (!db.ColumnExists<BannedIP>(x => x.UserID))
        {
            db.AddColumn<BannedIP>(x => x.UserID);
        }

        if (db.ColumnMaxLength<BannedIP>(x => x.Mask) < 56)
        {
            db.AlterColumn<BannedIP>(x => x.Mask);
        }
    }

    private static void UpgradeTable(IRepository<BBCode> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<BBCode>(x => x.UseModule))
        {
            db.AddColumn<BBCode>(x => x.UseModule);
            db.AddColumn<BBCode>(x => x.ModuleClass);
        }

        if (!db.ColumnExists<BBCode>(x => x.UseToolbar))
        {
            db.AddColumn<BBCode>(x => x.UseToolbar);
        }

        if (db.ColumnDataType<BBCode>(x => x.DisplayJS) == "ntext")
        {
            db.AlterColumn<BBCode>(x => x.DisplayJS);
        }

        if (db.ColumnDataType<BBCode>(x => x.EditJS) == "ntext")
        {
            db.AlterColumn<BBCode>(x => x.EditJS);
        }

        if (db.ColumnDataType<BBCode>(x => x.DisplayCSS) == "ntext")
        {
            db.AlterColumn<BBCode>(x => x.DisplayCSS);
        }

        if (db.ColumnDataType<BBCode>(x => x.SearchRegex) == "ntext")
        {
            db.AlterColumn<BBCode>(x => x.SearchRegex);
        }

        if (db.ColumnDataType<BBCode>(x => x.ReplaceRegex) == "ntext")
        {
            db.AlterColumn<BBCode>(x => x.ReplaceRegex);
        }
    }

    private static void UpgradeTable(IRepository<Board> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnExists<Board>("BoardUID"))
        {
            db.DropColumn<Board>("BoardUID");
        }

        if (db.ColumnExists<Board>("MembershipAppName"))
        {
            db.DropColumn<Board>("MembershipAppName");
        }

        if (db.ColumnExists<Board>("RolesAppName"))
        {
            db.DropColumn<Board>("RolesAppName");
        }

        if (db.ColumnExists<Board>("AllowThreaded"))
        {
            db.DropColumn<Board>("AllowThreaded");
        }
    }

    private static void UpgradeTable(IRepository<Category> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<Category>(x => x.CategoryImage))
        {
            db.AddColumn<Category>(x => x.CategoryImage);
        }
    }

    private static void UpgradeTable(IRepository<Rank> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<Rank>(x => x.PMLimit))
        {
            db.AddColumn<Rank>(x => x.PMLimit);
        }

        if (!db.ColumnExists<Rank>(x => x.Flags))
        {
            db.AddColumn<Rank>(x => x.Flags);
        }

        if (!db.ColumnExists<Rank>(x => x.Style))
        {
            db.AddColumn<Rank>(x => x.Style);
        }

        if (!db.ColumnExists<Rank>(x => x.SortOrder))
        {
            db.AddColumn<Rank>(x => x.SortOrder);
        }

        if (!db.ColumnExists<Rank>(x => x.Description))
        {
            db.AddColumn<Rank>(x => x.Description);
        }

        if (!db.ColumnExists<Rank>(x => x.UsrSigChars))
        {
            db.AddColumn<Rank>(x => x.UsrSigChars);
        }

        if (!db.ColumnExists<Rank>(x => x.UsrSigBBCodes))
        {
            db.AddColumn<Rank>(x => x.UsrSigBBCodes);
        }

        if (!db.ColumnExists<Rank>(x => x.UsrAlbums))
        {
            db.AddColumn<Rank>(x => x.UsrAlbums);
        }

        if (!db.ColumnExists<Rank>(x => x.UsrAlbumImages))
        {
            db.AddColumn<Rank>(x => x.UsrAlbumImages);
        }

        if (db.ColumnExists<Rank>("RankImage"))
        {
            db.DropColumn<Rank>("RankImage");
        }

        if (db.ColumnExists<Rank>("IsStart"))
        {
            var expression = db.From<Rank>();

            db.Execute(
                $@" update {expression.Table<Rank>()} set Flags = Flags | 1 where IsStart<>0");

            db.DropColumn<Rank>("IsStart");
        }

        if (db.ColumnExists<Rank>("IsLadder"))
        {
            var expression = db.From<Rank>();

            db.Execute(
                $@" update {expression.Table<Rank>()} set Flags = Flags | 2 where IsLadder<>0");

            db.DropColumn<Rank>("IsLadder");
        }

        if (db.ColumnExists<Rank>("UsrSigHTMLTags"))
        {
            db.DropColumn<Rank>("UsrSigHTMLTags");
        }
    }

    private static void UpgradeTable(IRepository<Registry> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<Registry>(x => x.BoardID))
        {
            db.AddColumn<Registry>(x => x.BoardID);
        }

        // NVARCHAR(400) before 1.9
        if (db.ColumnDataType<Registry>(x => x.Value) == "ntext"
            || db.ColumnMaxLength<Registry>(x => x.Value) is > 0 and <= 4000)
        {
            db.AlterColumn<Registry>(x => x.Value);
        }
    }

    private static void UpgradeTable(IRepository<Replace_Words> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnMaxLength<Replace_Words>(x => x.BadWord) < 255)
        {
            db.AlterColumn<Replace_Words>(x => x.BadWord);
        }

        if (db.ColumnMaxLength<Replace_Words>(x => x.GoodWord) < 255)
        {
            db.AlterColumn<Replace_Words>(x => x.GoodWord);
        }

        if (!db.ColumnExists<Replace_Words>(x => x.BoardID))
        {
            db.AddColumn<Replace_Words>(x => x.BoardID);
        }
    }

    private static void UpgradeTable(IRepository<CheckEmail> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        db.DropIndex<CheckEmail>($"IX_{db.GetTableName<CheckEmail>()}");

        if (db.ColumnMaxLength<CheckEmail>(x => x.Email) < 255)
        {
            db.AlterColumn<CheckEmail>(x => x.Email);
        }

        if (db.ColumnMaxLength<CheckEmail>(x => x.Hash) < 255)
        {
            db.AlterColumn<CheckEmail>(x => x.Hash);
        }
    }

    private static void UpgradeTable(IRepository<EventLog> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<EventLog>(x => x.Description) == "ntext")
        {
            db.AlterColumn<EventLog>(x => x.Description);
        }

        if (!db.ColumnIsNullable<EventLog>(x => x.UserID))
        {
            db.AlterColumn<EventLog>(x => x.UserID);
        }

        if (!db.ColumnExists<EventLog>(x => x.Type))
        {
            db.AddColumn<EventLog>(x => x.Type);
        }
    }

    private static void UpgradeTable(IRepository<Forum> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<Forum>(x => x.RemoteURL))
        {
            db.AddColumn<Forum>(x => x.RemoteURL);
        }

        if (!db.ColumnExists<Forum>(x => x.ModeratedPostCount))
        {
            db.AddColumn<Forum>(x => x.ModeratedPostCount);
        }

        if (!db.ColumnExists<Forum>(x => x.IsModeratedNewTopicOnly))
        {
            db.AddColumn<Forum>(x => x.IsModeratedNewTopicOnly);
        }

        if (!db.ColumnExists<Forum>(x => x.Flags))
        {
            db.AddColumn<Forum>(x => x.Flags);
        }

        if (!db.ColumnExists<Forum>(x => x.ThemeURL))
        {
            db.AddColumn<Forum>(x => x.ThemeURL);
        }

        if (!db.ColumnExists<Forum>(x => x.ImageURL))
        {
            db.AddColumn<Forum>(x => x.ImageURL);
        }

        if (db.ColumnExists<Forum>("Locked"))
        {
            var expression = db.From<Forum>();

            db.Execute(
                $@" update {expression.Table<Forum>()} set Flags = Flags | 1 where Locked<>0");

            db.DropColumn<Forum>("Locked");
        }

        if (db.ColumnExists<Forum>("Hidden"))
        {
            var expression = db.From<Forum>();

            db.Execute(
                $@" update {expression.Table<Forum>()} set Flags = Flags | 2 where Hidden<>0");

            db.DropColumn<Forum>("Hidden");
        }

        if (db.ColumnExists<Forum>("IsTest"))
        {
            var expression = db.From<Forum>();

            db.Execute(
                $@" update {expression.Table<Forum>()} set Flags = Flags | 4 where IsTest<>0");

            db.DropColumn<Forum>("IsTest");
        }

        if (db.ColumnExists<Forum>("Moderated"))
        {
            var expression = db.From<Forum>();

            db.Execute(
                $@" update {expression.Table<Forum>()} set Flags = Flags | 8 where Moderated<>0");

            db.DropColumn<Forum>("Moderated");
        }

        if (!db.ColumnExists<Forum>(x => x.Styles))
        {
            db.AddColumn<Forum>(x => x.Styles);
        }

        if (db.ColumnMaxLength<Forum>(x => x.LastUserName) < 255)
        {
            db.AlterColumn<Forum>(x => x.LastUserName);
        }

        if (!db.ColumnExists<Forum>(x => x.LastUserDisplayName))
        {
            db.AddColumn<Forum>(x => x.LastUserDisplayName);
        }

        if (!db.ColumnExists<Forum>(x => x.UserID))
        {
            db.AddColumn<Forum>(x => x.UserID);
        }

        if (!db.ColumnIsNullable<Forum>(x => x.Description))
        {
            db.AlterColumn<Forum>(x => x.Description);
        }
    }

    private static void UpgradeTable(IRepository<ForumReadTracking> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        // only the key of the old versions, the key of the model stays
        db.DropConstraint<ForumReadTracking>(
            $"PK_{db.GetTableName<ForumReadTracking>()}_{Config.DatabaseObjectQualifier}ForumReadTracking");
    }

    private static void UpgradeTable(IRepository<UserPMessage> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<UserPMessage>(x => x.Flags))
        {
            db.AddColumn<UserPMessage>(x => x.Flags);
        }

        if (!db.ColumnExists<UserPMessage>(x => x.IsReply))
        {
            db.AddColumn<UserPMessage>(x => x.IsReply);
        }
    }

    private static void UpgradeTable(IRepository<Group> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnMaxLength<Group>(x => x.Name) < 255)
        {
            db.DropIndex<Group>($"IX_{db.GetTableName<Group>()}");

            db.AlterColumn<Group>(x => x.Name);
        }

        if (!db.ColumnExists<Group>(x => x.Flags))
        {
            db.AddColumn<Group>(x => x.Flags);
        }

        if (db.ColumnExists<Group>("IsAdmin"))
        {
            var expression = db.From<Group>();

            db.Execute(
                $@" update {expression.Table<Group>()} set Flags = Flags | 1 where IsAdmin<>0");

            db.DropColumn<Group>("IsAdmin");
        }

        if (db.ColumnExists<Group>("IsGuest"))
        {
            var expression = db.From<Group>();

            db.Execute(
                $@" update {expression.Table<Group>()} set Flags = Flags | 2 where IsGuest<>0");

            db.DropColumn<Group>("IsGuest");
        }

        if (db.ColumnExists<Group>("IsStart"))
        {
            var expression = db.From<Group>();

            db.Execute(
                $@" update {expression.Table<Group>()} set Flags = Flags | 4 where IsStart<>0");

            db.DropColumn<Group>("IsStart");
        }

        if (db.ColumnExists<Group>("IsModerator"))
        {
            var expression = db.From<Group>();

            db.Execute(
                $@" update {expression.Table<Group>()} set Flags = Flags | 8 where IsModerator<>0");

            db.DropColumn<Group>("IsModerator");
        }

        if (!db.ColumnExists<Group>(x => x.PMLimit))
        {
            db.AddColumn<Group>(x => x.PMLimit);
        }

        if (!db.ColumnExists<Group>(x => x.Style))
        {
            db.AddColumn<Group>(x => x.Style);
        }

        if (!db.ColumnExists<Group>(x => x.SortOrder))
        {
            db.AddColumn<Group>(x => x.SortOrder);
        }

        if (!db.ColumnExists<Group>(x => x.Description))
        {
            db.AddColumn<Group>(x => x.Description);
        }

        if (!db.ColumnExists<Group>(x => x.UsrSigChars))
        {
            db.AddColumn<Group>(x => x.UsrSigChars);
        }

        if (!db.ColumnExists<Group>(x => x.UsrSigBBCodes))
        {
            db.AddColumn<Group>(x => x.UsrSigBBCodes);
        }

        if (!db.ColumnExists<Group>(x => x.UsrAlbums))
        {
            db.AddColumn<Group>(x => x.UsrAlbums);
        }

        if (!db.ColumnExists<Group>(x => x.UsrAlbumImages))
        {
            db.AddColumn<Group>(x => x.UsrAlbumImages);
        }

        if (db.ColumnExists<Group>("UsrSigHTMLTags"))
        {
            db.DropColumn<Group>("UsrSigHTMLTags");
        }
    }

    private static void UpgradeTable(IRepository<UserMedal> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnExists<UserMedal>("OnlyRibbon"))
        {
            db.DropConstraint<UserMedal>(
                $"DF_{Config.DatabaseObjectQualifier}{nameof(UserMedal)}_OnlyRibbon");

            db.DropColumn<UserMedal>("OnlyRibbon");
        }
    }

    private static void UpgradeTable(IRepository<GroupMedal> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnExists<GroupMedal>("OnlyRibbon"))
        {
            var expression = db.From<GroupMedal>();

            // delete any old medals without valid groups.
            db.Execute(
                $@"DELETE FROM {expression.Table<GroupMedal>()} WHERE GroupID NOT IN (SELECT GroupID FROM {expression.Table<Group>()})");

            db.DropConstraint<GroupMedal>(
                $"DF_{Config.DatabaseObjectQualifier}{nameof(GroupMedal)}_OnlyRibbon");

            db.DropColumn<GroupMedal>("OnlyRibbon");
        }
    }

    private static void UpgradeTable(IRepository<Medal> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<Medal>(x => x.Description) == "ntext")
        {
            db.AlterColumn<Medal>(x => x.Description);
        }

        if (db.ColumnExists<Medal>("SmallMedalWidth"))
        {
            db.DropColumn<Medal>("SmallMedalWidth");
            db.DropColumn<Medal>("SmallMedalHeight");
            db.DropColumn<Medal>("SmallRibbonWidth");
            db.DropColumn<Medal>("SmallRibbonHeight");
            db.DropColumn<Medal>("RibbonURL");
            db.DropColumn<Medal>("SmallMedalURL");
            db.DropColumn<Medal>("SmallRibbonURL");

            db.DropConstraint<Medal>(
                $"DF_{Config.DatabaseObjectQualifier}{nameof(Medal)}_DefaultOrder");
            db.DropColumn<Medal>("SortOrder");
        }
    }

    private static void UpgradeTable(IRepository<Message> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<Message>(x => x.MessageText) == "ntext")
        {
            db.AlterColumn<Message>(x => x.MessageText);
        }

        if (!db.ColumnExists<Message>(x => x.UserDisplayName))
        {
            db.AddColumn<Message>(x => x.UserDisplayName);
        }

        if (!db.ColumnExists<Message>(x => x.EditReason))
        {
            db.AddColumn<Message>(x => x.EditReason);
        }

        if (!db.ColumnExists<Message>(x => x.IsModeratorChanged))
        {
            db.AddColumn<Message>(x => x.IsModeratorChanged);
        }

        if (!db.ColumnExists<Message>(x => x.DeleteReason))
        {
            db.AddColumn<Message>(x => x.DeleteReason);
        }

        if (!db.ColumnExists<Message>(x => x.EditedBy))
        {
            db.AddColumn<Message>(x => x.EditedBy);
        }

        if (!db.ColumnExists<Message>(x => x.ExternalMessageId))
        {
            db.AddColumn<Message>(x => x.ExternalMessageId);
        }
        else
        {
            if (db.ColumnMaxLength<Message>(x => x.ExternalMessageId) < 255)
            {
                db.AlterColumn<Message>(x => x.ExternalMessageId);
            }
        }

        if (!db.ColumnExists<Message>(x => x.ReferenceMessageId))
        {
            db.AddColumn<Message>(x => x.ReferenceMessageId);
        }

        if (db.ColumnMaxLength<Message>(x => x.IP) < 39)
        {
            db.AlterColumn<Message>(x => x.IP);
        }

        if (db.ColumnMaxLength<Message>(x => x.UserName) < 255)
        {
            db.AlterColumn<Message>(x => x.UserName);
        }

        if (db.ColumnExists<Message>("Approved"))
        {
            var expression = db.From<Message>();

            db.Execute(
                $@" update {expression.Table<Message>()} set Flags = Flags | 16 where Approved <> 0");

            db.DropColumn<Message>("Approved");
        }
    }

    private static void UpgradeTable(IRepository<MessageHistory> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<MessageHistory>(x => x.Message) == "ntext")
        {
            db.AlterColumn<MessageHistory>(x => x.Message);
        }

        if (db.ColumnMaxLength<MessageHistory>(x => x.IP) < 39)
        {
            db.AlterColumn<MessageHistory>(x => x.IP);
        }

        if (db.ColumnIsNullable<MessageHistory>(x => x.Edited))
        {
            // the dependency should be dropped first
            db.DropIndex<MessageHistory>($"IX_{db.GetTableName<MessageHistory>()}");

            var expression = db.From<MessageHistory>();

            db.Execute(
                $@" update {expression.Table<MessageHistory>()} set Edited = GETDATE() WHERE Edited IS NULL");

            db.AlterColumn<MessageHistory>(x => x.Edited);
        }

        if (db.ColumnExists<MessageHistory>("MessageHistoryID"))
        {
            db.DropConstraint<MessageHistory>(
                $"DF_{Config.DatabaseObjectQualifier}{nameof(MessageHistory)}_MessageHistoryID");

            db.DropColumn<MessageHistory>("MessageHistoryID");
        }
    }

    private static void UpgradeTable(IRepository<MessageReported> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<MessageReported>(x => x.Message) == "ntext")
        {
            db.AlterColumn<MessageReported>(x => x.Message);
        }
    }

    private static void UpgradeTable(
        IRepository<MessageReportedAudit> repository,
        IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<MessageReportedAudit>(x => x.ReportedNumber))
        {
            db.AddColumn<MessageReportedAudit>(x => x.ReportedNumber);
        }

        if (!db.ColumnExists<MessageReportedAudit>(x => x.ReportText))
        {
            db.AddColumn<MessageReportedAudit>(x => x.ReportText);
        }

        if (db.ColumnIsNullable<MessageReportedAudit>(x => x.MessageID))
        {
            db.AlterColumn<MessageReportedAudit>(x => x.MessageID);
        }
    }

    private static void UpgradeTable(IRepository<PMessage> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (db.ColumnDataType<PMessage>(x => x.Body) == "ntext")
        {
            db.AlterColumn<PMessage>(x => x.Body);
        }

        if (!db.ColumnExists<PMessage>(x => x.Flags))
        {
            db.AddColumn<PMessage>(x => x.Flags);
        }

        if (!db.ColumnExists<PMessage>(x => x.ReplyTo))
        {
            db.AddColumn<PMessage>(x => x.ReplyTo);
        }
    }

    private static void UpgradeTable(IRepository<PollVote> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<PollVote>(x => x.ChoiceID))
        {
            db.AddColumn<PollVote>(x => x.ChoiceID);
        }
    }

    private static void UpgradeTable(IRepository<AccessMask> repository, IDbConnection db)
    {
        CodeContracts.ThrowIfNull(repository);

        if (!db.ColumnExists<AccessMask>(x => x.Flags))
        {
            db.AddColumn<AccessMask>(x => x.Flags);
        }

        if (db.ColumnExists<AccessMask>("ReadAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 1 where ReadAccess<>0");

            db.DropColumn<AccessMask>("ReadAccess");
        }

        if (db.ColumnExists<AccessMask>("PostAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 2 where PostAccess<>0");

            db.DropColumn<AccessMask>("PostAccess");
        }

        if (db.ColumnExists<AccessMask>("ReplyAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 4 where ReplyAccess<>0");

            db.DropColumn<AccessMask>("ReplyAccess");
        }

        if (db.ColumnExists<AccessMask>("PriorityAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 8 where PriorityAccess<>0");

            db.DropColumn<AccessMask>("PriorityAccess");
        }

        if (db.ColumnExists<AccessMask>("PollAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 16 where PollAccess<>0");

            db.DropColumn<AccessMask>("PollAccess");
        }

        if (db.ColumnExists<AccessMask>("VoteAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 32 where VoteAccess<>0");

            db.DropColumn<AccessMask>("VoteAccess");
        }

        if (db.ColumnExists<AccessMask>("ModeratorAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 64 where ModeratorAccess<>0");

            db.DropColumn<AccessMask>("ModeratorAccess");
        }

        if (db.ColumnExists<AccessMask>("EditAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 128 where EditAccess<>0");

            db.DropColumn<AccessMask>("EditAccess");
        }

        if (db.ColumnExists<AccessMask>("DeleteAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 256 where DeleteAccess<>0");

            db.DropColumn<AccessMask>("DeleteAccess");
        }

        if (db.ColumnExists<AccessMask>("UploadAccess"))
        {
            var expression = db.From<AccessMask>();

            db.Execute(
                $@" update {expression.Table<AccessMask>()} set Flags = Flags | 512 where UploadAccess<>0");

            db.DropColumn<AccessMask>("UploadAccess");
        }

        if (!db.ColumnExists<AccessMask>(x => x.SortOrder))
        {
            db.AddColumn<AccessMask>(x => x.SortOrder);
        }
    }

    [SuppressMessage("Minor Code Smell", "S2325:Methods and properties that don't access instance data should be static", Justification = "Public api is kept.")]
    [SuppressMessage("Security Hotspot", "S2077:Formatting SQL queries is security-sensitive", Justification = "Only table names of the models are formatted into the query (no user input).")]
    public void UpgradeTablesPolls(IDbConnection db)
    {
        // should drop it else error
        var foreignKeyName = db.Scalar<string>(
            $"SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS WHERE TABLE_NAME='{db.GetTableName<Topic>()}' and CONSTRAINT_NAME like '%Poll'");

        if (foreignKeyName.IsSet())
        {
            db.DropForeignKey<Topic>(foreignKeyName);
        }

        if (!db.ColumnExists<Choice>(x => x.ObjectPath))
        {
            db.AddColumn<Choice>(x => x.ObjectPath);
        }

        if (!db.ColumnExists<Poll>(x => x.Closes))
        {
            db.AddColumn<Poll>(x => x.Closes);
        }

        if (db.ColumnMaxLength<Poll>(x => x.Question) < 256)
        {
            db.AlterColumn<Poll>(x => x.Question);
        }

        if (!db.ColumnExists<Poll>(x => x.UserID))
        {
            db.AddColumn<Poll>(x => x.UserID);
        }

        if (!db.ColumnExists<Poll>(x => x.ObjectPath))
        {
            db.AddColumn<Poll>(x => x.ObjectPath);
        }

        if (!db.ColumnExists<Poll>(x => x.Flags))
        {
            db.AddColumn<Poll>(x => x.Flags);
        }

        if (db.ColumnExists<Poll>("MimeType"))
        {
            db.DropColumn<Poll>("MimeType");
        }

        if (db.ColumnExists<Choice>("MimeType"))
        {
            db.DropColumn<Choice>("MimeType");
        }

        var foreignTopicKeyName = db.Scalar<string>(
            $"SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS WHERE TABLE_NAME='{db.GetTableName<Topic>()}' and CONSTRAINT_NAME like '%PollGroupCluster'");

        if (foreignTopicKeyName.IsSet())
        {
            db.DropForeignKey<Topic>(foreignTopicKeyName);
        }

        var foreignPollKeyName = db.Scalar<string>(
            $"SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS WHERE TABLE_NAME='{db.GetTableName<Poll>()}' and CONSTRAINT_NAME like '%PollGroupCluster'");

        if (foreignPollKeyName.IsSet())
        {
            db.DropForeignKey<Poll>(foreignPollKeyName);
        }

        var foreignForumKeyName = db.Scalar<string>(
            $"SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS WHERE TABLE_NAME='{db.GetTableName<Forum>()}' and CONSTRAINT_NAME like '%PollGroupCluster'");

        if (foreignForumKeyName.IsSet())
        {
            db.DropForeignKey<Forum>(foreignForumKeyName);
        }

        var foreignCategoryKeyName = db.Scalar<string>(
            $"SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS WHERE TABLE_NAME='{db.GetTableName<Category>()}' and CONSTRAINT_NAME like '%PollGroupCluster'");

        if (foreignCategoryKeyName.IsSet())
        {
            db.DropForeignKey<Category>(foreignCategoryKeyName);
        }

        // PollGroupCluster is obsolete, it is only used to drop the old table
#pragma warning disable CS0618
        var foreignClusterKeyName = db.Scalar<string>(
            $"SELECT CONSTRAINT_NAME FROM INFORMATION_SCHEMA.TABLE_CONSTRAINTS WHERE TABLE_NAME='{db.GetTableName<PollGroupCluster>()}' and CONSTRAINT_NAME like '%PollGroupCluster'");

        if (foreignClusterKeyName.IsSet())
        {
            db.DropForeignKey<PollGroupCluster>(foreignClusterKeyName);
        }

        db.DropTable(db.GetTableName("PollVoteRefuse"));

        // Drop Columns first
        if (db.ColumnExists<Poll>("PollGroupID"))
        {
            db.DropColumn<Poll>("PollGroupID");
        }

        if (db.ColumnExists<Category>("PollGroupID"))
        {
            db.DropColumn<Category>("PollGroupID");
        }

        if (db.ColumnExists<Forum>("PollGroupID"))
        {
            db.DropColumn<Forum>("PollGroupID");
        }

        if (db.TableExists<PollGroupCluster>())
        {
            db.DropTable<PollGroupCluster>();
        }
#pragma warning restore CS0618
    }

    /// <summary>
    /// Deletes all the stored procedures.
    /// </summary>
    /// <param name="db">The database connection.</param>
    [SuppressMessage("Security Hotspot", "S2077:Formatting SQL queries is security-sensitive", Justification = "Only the configured database object qualifier is formatted into the query (no user input).")]
    private static void DeleteStoredProcedures(IDbConnection db)
    {
        var list = db.Column<string>(
            $"""
             DECLARE @DropScript varchar(max)
             
                                set @DropScript = ''
             
                                SELECT 'DROP PROC '+SCHEMA_NAME(schema_id)+'.' + name +';'
                                FROM sys.procedures
                                WHERE TYPE='P'
                                AND name like '{Config.DatabaseObjectQualifier}%'
             """);

        if (list.Any())
        {
            list.ForEach(drop => db.Execute(drop));
        }
    }

    /// <summary>
    /// Deletes the triggers.
    /// </summary>
    /// <param name="db">The database connection.</param>
    [SuppressMessage("Security Hotspot", "S2077:Formatting SQL queries is security-sensitive", Justification = "Only the configured database object qualifier is formatted into the query (no user input).")]
    private static void DeleteTriggers(IDbConnection db)
    {
        var list = db.Column<string>(
            $"""
             DECLARE @DropScript varchar(max)
             
                                set @DropScript = ''
             
                                SELECT 'DROP TRIGGER '+ OBJECT_SCHEMA_NAME(object_id) +'.' + name +';'
                                FROM sys.triggers
                                where name like '{Config.DatabaseObjectQualifier}%'
             """);

        if (list.Any())
        {
            list.ForEach(drop => db.Execute(drop));
        }
    }

    /// <summary>
    /// Fills the missing display names of the last posters of the forums and of the messages: the display name of the
    /// member, or the name the guest entered.
    /// </summary>
    /// <param name="db">The database connection.</param>
    private static void InitDisplayNames(IDbConnection db)
    {
        var expression = db.From<Message>().Where(x => x.UserDisplayName == null)
            .SelectCount("*");

        if (db.Scalar<int>(expression) > 0)
        {
            // the posts of guests all belong to the guest user (flag 4), their name is the one the guest entered
            var sql = $"""
                       update d set d.LastUserDisplayName = case when u.Flags & 4 = 4
                           then coalesce(d.LastUserName, u.DisplayName, u.Name) else coalesce(u.DisplayName, u.Name) end
                       from {expression.Table<Forum>()} d
                       join {expression.Table<User>()} u on u.UserID = d.LastUserID
                       where d.LastUserDisplayName is null;

                       update d set d.UserDisplayName = case when u.Flags & 4 = 4
                           then coalesce(d.UserName, u.DisplayName, u.Name) else coalesce(u.DisplayName, u.Name) end
                       from {expression.Table<Message>()} d
                       join {expression.Table<User>()} u on u.UserID = d.UserID
                       where d.UserDisplayName is null;
                       """;

            db.Execute(sql);
        }
    }

    /// <summary>
    /// Removes the legacy full text search.
    /// </summary>
    /// <param name="db">The database connection.</param>
    private static void RemoveLegacyFullTextSearch(IDbConnection db)
    {
        var sb = new StringBuilder();

        var expression = db.From<Message>();

        sb.Append(
            $"if exists (select top 1 * from sys.fulltext_index_columns where object_id = object_id('{expression.Table<Message>()}'))");
        sb.AppendLine("begin");

        sb.AppendLine($"EXEC sp_fulltext_column N'{expression.Table<Message>()}', N'Message', N'drop'");

        sb.AppendLine("end");

        db.Execute(sb.ToString());

        sb.Clear();

        sb.Append(
            $"if exists (select top 1 * from sys.fulltext_index_columns where object_id = object_id('{expression.Table<Topic>()}'))");
        sb.AppendLine("begin");

        sb.AppendLine($"EXEC sp_fulltext_column N'{expression.Table<Topic>()}', N'Topic', N'drop'");

        sb.AppendLine("end");

        db.Execute(sb.ToString());
    }

    /// <summary>
    /// Drop indexes on views here
    /// </summary>
    /// <param name="db">The database connection.</param>
    private static void DropIndexViews(IDbConnection db)
    {
        db.DropViewIndex<vaccess_user>("UserForum_PK");
        db.DropViewIndex<vaccess_null>("UserForum_PK");
        db.DropViewIndex<vaccess_group>("UserForum_PK");
    }

    /// <summary>
    /// Drops the views.
    /// </summary>
    /// <param name="db">The database connection.</param>
    private static void DropViews(IDbConnection db)
    {
        db.DropView<VAccess>();
        db.DropView<vaccessfull>();
        db.DropView<vaccess_group>();
        db.DropView<vaccess_null>();
        db.DropView<vaccess_user>();
    }

    /// <summary>
    /// Drops the scalar functions.
    /// </summary>
    /// <param name="db">The database connection.</param>
    private static void DropFunctions(IDbConnection db)
    {
        string[] functions =
        [
            "registry_value",
            "bitset",
            "forum_posts",
            "forum_topics",
            "forum_subforums",
            "forum_lasttopic",
            "forum_lastposted",
            "medal_getribbonsetting",
            "medal_getsortorder",
            "medal_gethide",
            "get_userstyle",
            "message_getthanksinfo",
            "forum_save_parentschecker",
            "Split"
        ];

        foreach (var function in functions)
        {
            db.DropFunction(db.GetTableName(function));
        }
    }
}