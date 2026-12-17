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


namespace YAF.Tests.Helpers;

using System.Runtime.Caching;

using NSubstitute;

using YAF.Configuration;
using YAF.Core.Helpers;
using YAF.Types.Interfaces;

/// <summary>
/// The settings of the current board: read from the memory cache once while they do not change.
/// </summary>
[TestFixture]
public class CurrentBoardSettingsTests
{
    private string key;

    private ITreatCacheKey treatCacheKey;

    private IHaveBoardID haveBoardId;

    [SetUp]
    public void SetUp()
    {
        this.key = $"CurrentBoardSettingsTests{Guid.NewGuid():N}";
        this.treatCacheKey = Substitute.For<ITreatCacheKey>();
        this.treatCacheKey.Treat(Arg.Any<string>()).Returns(this.key);
        this.haveBoardId = Substitute.For<IHaveBoardID>();
        this.haveBoardId.BoardID.Returns(1);
    }

    [TearDown]
    public void TearDown()
    {
        MemoryCache.Default.Remove(this.key);
    }

    [Test]
    [Description("The settings are read from the memory cache once, the next reads return them while the cache did not change (a page reads them hundreds of times)")]
    public void Settings_Are_Kept_Test()
    {
        var provider = this.NewProvider();
        var settings = new BoardSettings();
        provider.Instance = settings;

        provider.Instance.Should().BeSameAs(settings);
        this.treatCacheKey.ClearReceivedCalls();

        for (var i = 0; i < 10; i++)
        {
            provider.Instance.Should().BeSameAs(settings);
        }

        this.treatCacheKey.ReceivedCalls().Should().BeEmpty();
    }

    [Test]
    [Description("Settings that are removed from the cache (a reset or a clear of the cache by another request) and set again are read at once")]
    public void Changed_Settings_Are_Read_Test()
    {
        var provider = this.NewProvider();
        var first = new BoardSettings();
        provider.Instance = first;
        provider.Instance.Should().BeSameAs(first);

        // a clear of the data cache removes the entry directly
        MemoryCache.Default.Remove(this.key);

        var second = new BoardSettings();
        this.NewProvider().Instance = second;

        provider.Instance.Should().BeSameAs(second);

        // another request resets and sets them
        var third = new BoardSettings();
        var other = this.NewProvider();
        other.Reset();
        other.Instance = third;

        provider.Instance.Should().BeSameAs(third);
    }

    [Test]
    [Description("Null resets the settings (e.g. after a board was created); it was ignored before")]
    public void Null_Resets_Test()
    {
        var provider = this.NewProvider();
        provider.Instance = new BoardSettings();

        provider.Instance = null;

        MemoryCache.Default.Contains(this.key).Should().BeFalse();
    }

    [Test]
    [Description("The settings of another board are read from the cache")]
    public void Other_Board_Test()
    {
        var provider = this.NewProvider();
        provider.Instance = new BoardSettings();
        _ = provider.Instance;

        var otherKey = $"{this.key}-2";
        var otherSettings = new BoardSettings();
        MemoryCache.Default.Set(otherKey, otherSettings, new CacheItemPolicy());

        try
        {
            this.haveBoardId.BoardID.Returns(2);
            this.treatCacheKey.Treat(Arg.Any<string>()).Returns(otherKey);

            provider.Instance.Should().BeSameAs(otherSettings);
        }
        finally
        {
            MemoryCache.Default.Remove(otherKey);
        }
    }

    private CurrentBoardSettings NewProvider() =>
        new(Substitute.For<IInjectServices>(), this.haveBoardId, this.treatCacheKey);
}
