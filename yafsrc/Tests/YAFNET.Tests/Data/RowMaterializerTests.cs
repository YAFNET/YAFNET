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
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

using ServiceStack.DataAnnotations;
using ServiceStack.OrmLite;

using YAF.Tests.TestInfrastructure;

/// <summary>
/// OrmLite reads the numbers, strings and bools of a row with the typed getters of the reader in a compiled
/// delegate (RowMaterializer), the rows must be the same as the ones the converters read field by field.
/// </summary>
[TestFixture]
[NonParallelizable]
public class RowMaterializerTests
{
    private TestDatabase db;

    public enum Shade
    {
        Light = 1,
        Dark = 2
    }

    [SetUp]
    public void SetUp()
    {
        this.db = new TestDatabase();

        using var connection = this.db.Open();
        connection.CreateTable<MaterializerRow>();
        connection.Insert(new MaterializerRow
            {
                Number = int.MaxValue, Big = long.MinValue, Small = short.MaxValue, Tiny = 255, Flag = true, Ratio = 0.125,
                Price = 12.5m, Score = 1.5f, Name = "first", MaybeNumber = 7, MaybeFlag = false, Key = Guid.NewGuid(),
                When = new DateTime(2026, 12, 16, 8, 30, 0, DateTimeKind.Unspecified), MaybeWhen = new DateTime(2020, 1, 2, 0, 0, 0, DateTimeKind.Unspecified), Colour = Shade.Dark
            });
        connection.Insert(new MaterializerRow
            {
                Number = -1, Big = 0, Small = -5, Tiny = 0, Flag = false, Ratio = -3, Price = 0, Score = 0, Name = null,
                MaybeNumber = null, MaybeFlag = null, Key = Guid.Empty, When = DateTime.MinValue, MaybeWhen = null,
                Colour = Shade.Light
            });
        connection.Insert(new MaterializerRow { Name = "  padded  ", When = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified) });
    }

    [TearDown]
    public void TearDown()
    {
        OrmLiteConfig.DisableRowMaterializer = false;
        OrmLiteConfig.StringFilter = null;
        this.db?.Dispose();
    }

    [Test]
    [Description("The compiled reader gives the same rows as the converters, with NULLs, extremes, enums and dates")]
    public void Same_Rows_As_The_Converters_Test()
    {
        using var connection = this.db.Open();

        var fast = Read(() => connection.Select<MaterializerRow>(x => x.Id > 0));
        var fastAgain = Read(() => connection.Select<MaterializerRow>(x => x.Id > 0));
        var slow = Read(() => connection.Select<MaterializerRow>(x => x.Id > 0), disabled: true);

        fast.Should().HaveCount(3);
        fast.Should().BeEquivalentTo(slow, o => o.WithStrictOrdering());
        fastAgain.Should().BeEquivalentTo(slow, o => o.WithStrictOrdering());

        fast[0].Number.Should().Be(int.MaxValue);
        fast[0].Big.Should().Be(long.MinValue);
        fast[0].Tiny.Should().Be(255);
        fast[0].Price.Should().Be(12.5m);
        fast[0].Colour.Should().Be(Shade.Dark);
        fast[1].Name.Should().BeNull();
        fast[1].MaybeNumber.Should().BeNull();
        fast[1].MaybeFlag.Should().BeNull();
    }

    [Test]
    [Description("A single row and a projection into another class are read the same way")]
    public void Single_And_Projection_Test()
    {
        using var connection = this.db.Open();

        var single = connection.Single<MaterializerRow>(x => x.Number == -1);
        single.Small.Should().Be(-5);
        single.Flag.Should().BeFalse();

        var q = connection.From<MaterializerRow>().OrderBy(x => x.Id)
            .Select(x => new { x.Id, Count = x.Number, Label = x.Name });

        var fast = Read(() => connection.Select<MaterializerSummary>(q));
        var slow = Read(() => connection.Select<MaterializerSummary>(q), disabled: true);

        fast.Should().BeEquivalentTo(slow, o => o.WithStrictOrdering());
        fast[0].Count.Should().Be(int.MaxValue);
        fast[1].Label.Should().BeNull();
    }

    [Test]
    [Description("NULL in the column of a non-nullable property (LEFT JOIN without a match) gives its default, also after the first time")]
    public void Null_In_Column_Of_Non_Nullable_Property_Test()
    {
        using var connection = this.db.Open();

        var table = connection.GetQuotedTableName<MaterializerRow>();
        var sql = $"SELECT a.\"Id\", b.\"Number\" AS \"Count\", b.\"Name\" AS \"Label\" FROM {table} a "
                  + $"LEFT JOIN {table} b ON b.\"Id\" = a.\"Id\" AND a.\"Id\" <> 2 ORDER BY a.\"Id\"";

        for (var i = 0; i < 3; i++)
        {
            var rows = connection.Select<MaterializerSummary>(sql);

            rows.Select(r => r.Count).Should().Equal(int.MaxValue, 0, 0);
            rows.Select(r => r.Label).Should().Equal("first", null, "  padded  ");
        }
    }

    [Test]
    [Description("OrmLiteConfig.StringFilter is still applied to the strings")]
    public void String_Filter_Is_Applied_Test()
    {
        using var connection = this.db.Open();

        // the compiled reader of the mapping exists already
        connection.Select<MaterializerRow>(x => x.Id > 0);

        OrmLiteConfig.StringFilter = s => s.Trim();

        connection.Single<MaterializerRow>(x => x.Id == 3).Name.Should().Be("padded");
    }

    [Test]
    [Description("A number that does not fit the property is reported like before (the converter throws)")]
    public void Overflow_Is_Reported_Like_Before_Test()
    {
        using var connection = this.db.Open();

        const string Sql = "SELECT 1 AS \"Id\", 3000000000 AS \"Count\", 'x' AS \"Label\"";

        var fast = Catch(() => connection.Select<MaterializerSummary>(Sql));
        var slow = Catch(() => connection.Select<MaterializerSummary>(Sql), disabled: true);

        (fast?.GetType()).Should().Be(slow?.GetType());
    }

    [Test]
    [Description("A field whose converter has overloads of FromDbValue() (DateOnly) does not cost the other fields their compiled read")]
    public void Converter_With_Overloads_Keeps_The_Compiled_Read_Test()
    {
        using var connection = this.db.Open();
        connection.CreateTable<MaterializerDay>();
        connection.Insert(new MaterializerDay { Name = "day", Day = new DateOnly(2026, 12, 16) });

        var fast = Read(() => connection.Select<MaterializerDay>(x => x.Id > 0));
        var slow = Read(() => connection.Select<MaterializerDay>(x => x.Id > 0), disabled: true);

        fast.Should().BeEquivalentTo(slow);
        fast[0].Day.Should().Be(new DateOnly(2026, 12, 16));

        CompiledFields<MaterializerDay>().Should().Contain([nameof(MaterializerDay.Id), nameof(MaterializerDay.Name)]);
    }

    [Test]
    [Description("The dates are read typed by their converter, with the values and kinds the converter gives for each DateStyle")]
    public void Dates_Are_Read_Typed_With_The_Kind_Of_The_Converter_Test(
        [Values(DateTimeKind.Unspecified, DateTimeKind.Utc, DateTimeKind.Local)] DateTimeKind dateStyle)
    {
        using var connection = this.db.Open();
        var converter = connection.GetDialectProvider().GetDateTimeConverter();
        var style = converter.DateStyle;

        try
        {
            converter.DateStyle = dateStyle;

            var fast = Read(() => connection.Select<MaterializerRow>(x => x.Id > 0));
            var slow = Read(() => connection.Select<MaterializerRow>(x => x.Id > 0), disabled: true);

            fast.Select(r => (r.When, r.When.Kind, r.MaybeWhen, r.MaybeWhen?.Kind))
                .Should().Equal(slow.Select(r => (r.When, r.When.Kind, r.MaybeWhen, r.MaybeWhen?.Kind)));
            fast[1].MaybeWhen.Should().BeNull();
        }
        finally
        {
            converter.DateStyle = style;
        }

        CompiledFields<MaterializerRow>().Should().Contain([nameof(MaterializerRow.When), nameof(MaterializerRow.MaybeWhen)]);
    }

    [Test]
    [Description("NULL in the date column of a non-nullable DateTime (LEFT JOIN without a match) gives its default, also after the first time")]
    public void Null_In_Date_Column_Of_Non_Nullable_DateTime_Test()
    {
        using var connection = this.db.Open();

        var table = connection.GetQuotedTableName<MaterializerRow>();
        var sql = $"SELECT a.\"Id\", b.\"When\" AS \"When\" FROM {table} a "
                  + $"LEFT JOIN {table} b ON b.\"Id\" = a.\"Id\" AND a.\"Id\" <> 2 ORDER BY a.\"Id\"";

        var slow = Read(() => connection.Select<MaterializerDated>(sql), disabled: true);

        for (var i = 0; i < 3; i++)
        {
            var rows = connection.Select<MaterializerDated>(sql);

            rows.Select(r => r.When).Should().Equal(slow.Select(r => r.When));
            rows[1].When.Should().Be(default);
        }
    }

    [Test]
    [Description("A SQLite column can hold another storage class in each row (5 as INTEGER, 5.5 as REAL in a DECIMAL column), the later rows are read with their own type")]
    public void Column_Type_Changes_From_Row_To_Row_Test()
    {
        using var connection = this.db.Open();

        connection.Insert(new MaterializerRow { Price = 5, Ratio = 4, When = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified) });
        connection.Insert(new MaterializerRow { Price = 5.5m, Ratio = 4.25, When = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Unspecified) });

        var q = connection.From<MaterializerRow>().Where(x => x.Id > 3).OrderBy(x => x.Id);

        for (var i = 0; i < 2; i++)
        {
            var fast = Read(() => connection.Select(q));
            var slow = Read(() => connection.Select(q), disabled: true);

            fast.Select(r => r.Price).Should().Equal(5m, 5.5m);
            fast.Select(r => r.Ratio).Should().Equal(4d, 4.25d);
            fast.Should().BeEquivalentTo(slow, o => o.WithStrictOrdering());
        }
    }

    /// <summary>
    /// The fields the compiled readers of a model read typed (the rest is read by the converters), found by reflection
    /// as RowMaterializer is internal: the rows are the same either way, only this tells whether the fast path is used.
    /// </summary>
    private static List<string> CompiledFields<T>()
    {
        const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

        var materializer = typeof(OrmLiteConfig).Assembly.GetType("ServiceStack.OrmLite.RowMaterializer", throwOnError: true)!;
        var plans = (System.Collections.IEnumerable)materializer.GetField("Plans", BindingFlags.NonPublic | BindingFlags.Static)!
            .GetValue(null)!;

        var fields = new List<string>();
        foreach (var entry in plans)
        {
            var holder = entry.GetType().GetProperty("Value")!.GetValue(entry)!;
            var plan = holder.GetType().GetField("plan", Private)!.GetValue(holder);
            if (plan == null || (Type)plan.GetType().GetProperty("ModelType")!.GetValue(plan) != typeof(T))
            {
                continue;
            }

            var fastIndexes = (int[])plan.GetType().GetProperty("FastIndexes")!.GetValue(plan)!;
            foreach (var mapping in (Tuple<FieldDefinition, int, IOrmLiteConverter>[])entry.GetType().GetProperty("Key")!.GetValue(entry)!)
            {
                if (fastIndexes.Contains(mapping.Item2))
                {
                    fields.Add(mapping.Item1.Name);
                }
            }
        }

        return fields;
    }

    private static List<T> Read<T>(Func<List<T>> read, bool disabled = false)
    {
        OrmLiteConfig.DisableRowMaterializer = disabled;
        try
        {
            return read();
        }
        finally
        {
            OrmLiteConfig.DisableRowMaterializer = false;
        }
    }

    private static Exception Catch<T>(Func<List<T>> read, bool disabled = false)
    {
        try
        {
            Read(read, disabled);
            return null;
        }
        catch (Exception ex)
        {
            return ex;
        }
    }

    [Alias("MaterializerRow")]
    public class MaterializerRow
    {
        [AutoIncrement]
        public int Id { get; set; }

        public int Number { get; set; }

        public long Big { get; set; }

        public short Small { get; set; }

        public byte Tiny { get; set; }

        public bool Flag { get; set; }

        public double Ratio { get; set; }

        public decimal Price { get; set; }

        public float Score { get; set; }

        public string Name { get; set; }

        public int? MaybeNumber { get; set; }

        public bool? MaybeFlag { get; set; }

        public Guid Key { get; set; }

        public DateTime When { get; set; }

        public DateTime? MaybeWhen { get; set; }

        public Shade Colour { get; set; }
    }

    [Alias("MaterializerDay")]
    public class MaterializerDay
    {
        [AutoIncrement]
        public int Id { get; set; }

        public string Name { get; set; }

        public DateOnly Day { get; set; }
    }

    public class MaterializerDated
    {
        public int Id { get; set; }

        public DateTime When { get; set; }
    }

    public class MaterializerSummary
    {
        public int Id { get; set; }

        public int Count { get; set; }

        public string Label { get; set; }
    }
}
