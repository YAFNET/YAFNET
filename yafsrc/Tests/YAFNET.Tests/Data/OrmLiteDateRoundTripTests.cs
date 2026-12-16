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

using System;
using System.Linq;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// A date is read back as it was written, also when it is written into the SQL text (BulkInsert) instead of a parameter.
/// </summary>
[TestFixture]
[NonParallelizable]
public class OrmLiteDateRoundTripTests
{
    [Test]
    [Description("DateStyle UTC (YAF): a date of BulkInsert is read back like one of Insert, not shifted by the time zone of the server")]
    public void Bulk_Insert_Date_Is_Read_Back_The_Same_Test([Values(DateTimeKind.Utc, DateTimeKind.Unspecified, DateTimeKind.Local)] DateTimeKind dateStyle)
    {
        using var db = new TestDatabase();
        using var connection = db.Open();
        var converter = connection.GetDialectProvider().GetDateTimeConverter();
        var style = converter.DateStyle;

        try
        {
            converter.DateStyle = dateStyle;
            connection.CreateTable<DatedRow>();

            var when = new DateTime(2026, 12, 16, 10, 0, 0, 500, DateTimeKind.Utc);
            connection.Insert(new DatedRow { Id = 1, When = when });
            connection.BulkInsert([new DatedRow { Id = 2, When = when }]);

            var rows = connection.Select<DatedRow>().OrderBy(r => r.Id).ToList();

            rows[1].When.ToUniversalTime().Should().Be(rows[0].When.ToUniversalTime());
            rows[1].When.Kind.Should().Be(rows[0].When.Kind);
            connection.Count<DatedRow>(r => r.When == when).Should().Be(2);
        }
        finally
        {
            converter.DateStyle = style;
        }
    }

    [Alias("DatedRow")]
    public class DatedRow
    {
        [PrimaryKey]
        public int Id { get; set; }

        public DateTime When { get; set; }
    }
}
