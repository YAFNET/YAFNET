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

using YAF.Orm.Attributes;

using YAF.Types.Models;

/// <summary>
/// Migration 1001: adds the Description column to the Board table and the Referer and Country columns to the Active table, and imports the private messages of YAF 3 into the new private message system.
/// </summary>
[Description("Adds Description to the board table, and adds the Referer and Country column to the Active table. Imports old PM from YAF 3 in to the new private message system")]
public class Migration1001 : MigrationBase
{
    /// <summary>
    /// Adds the new columns and imports the private messages of YAF 3 when their table exists.
    /// </summary>
    public override void Up()
    {
        if (!this.Db.ColumnExists<Board>(x => x.Description))
        {
            this.Db.AddColumn<Board>(x => x.Description);
        }

        if (!this.Db.ColumnExists<Active>(x => x.Referer))
        {
            this.Db.AddColumn<Active>(x => x.Referer);
        }

        if (!this.Db.ColumnExists<Active>(x => x.Country))
        {
            this.Db.AddColumn<Active>(x => x.Country);
        }

        if (!this.Db.TableExists<PMessage>())
        {
            return;
        }

        this.ImportOldMessages();
    }

    /// <summary>
    /// Imports old PM from YAF 3 in to the new private message system
    /// </summary>
    private void ImportOldMessages()
    {
        var expression = this.Db.From<PMessage>();

        // only the columns that are imported: the tables of 1.9.x do not have all columns of the models (e.g. ReplyTo)
        expression.Join<UserPMessage>((a, b) => a.ID == b.PMessageID).Select<PMessage, UserPMessage>(
            (a, b) => new
            {
                a.Body,
                a.Created,
                FromUserId = a.FromUserID,
                ToUserId = b.UserID
            });

        var messages = this.Db.Select<PrivateMessage>(expression);

        var flags = new PrivateMessageFlags
        {
            IsRead = true
        };

        // Import Messages
        foreach (var message in messages)
        {
            message.Flags = flags.BitValue;

            this.Db.Insert(message);
        }

        // Delete old tables
        this.Db.DropTable<UserPMessage>();
        this.Db.DropTable<PMessage>();
    }
}