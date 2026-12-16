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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */


namespace YAF.Tests.Data;

using System.Linq;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// The text "null" is a value, not NULL.
/// </summary>
[TestFixture]
public class OrmLiteNullTextTests
{
    [Test]
    [Description("A comparison with the text \"null\" (e.g. a user with the display name null) finds the text, not the rows without a value")]
    public void Text_Null_Is_A_Value_Test()
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        connection.CreateTable<NullTextRow>();
        connection.Insert(new NullTextRow { Id = 1, Name = "null" });
        connection.Insert(new NullTextRow { Id = 2, Name = null });
        connection.Insert(new NullTextRow { Id = 3, Name = "Null" });

        var name = "null";

        connection.Select<NullTextRow>(x => x.Name == name).Select(x => x.Id).Should().Equal(1);
        connection.Select<NullTextRow>(x => x.Name == "null").Select(x => x.Id).Should().Equal(1);
        connection.Select<NullTextRow>(x => x.Name != name).Select(x => x.Id).Order().Should().Equal(3);
        connection.Select<NullTextRow>(x => x.Name == null).Select(x => x.Id).Should().Equal(2);
        connection.Select<NullTextRow>(x => x.Name != null).Select(x => x.Id).Order().Should().Equal(1, 3);
    }

    public class NullTextRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public string Name { get; set; }
    }
}
