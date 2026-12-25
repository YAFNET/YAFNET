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

namespace YAF.Tests.Services;

using System.Threading;
using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using YAF.Core.Services.Cache;
using YAF.Types.Interfaces;

/// <summary>
/// The production <see cref="HttpRuntimeCache"/> (keys per board).
/// </summary>
[TestFixture]
public class HttpRuntimeCacheTests
{
    private ForumMemoryCache memoryCache;

    private HttpRuntimeCache cache;

    private string prefix;

    [SetUp]
    public void SetUp()
    {
        this.memoryCache = new ForumMemoryCache();
        this.cache = this.CreateCache(1);
        this.prefix = $"t{Guid.NewGuid():N}";
    }

    [TearDown]
    public void TearDown()
    {
        this.memoryCache.Dispose();
    }

    [Test]
    [Description("Set, get, indexer and remove")]
    public void Set_Get_Remove_Test()
    {
        var key = this.Key("a");

        this.cache.Get(key).Should().BeNull();

        this.cache.Set(key, "value");
        this.cache.Get(key).Should().Be("value");
        this.cache[key].Should().Be("value");
        this.cache.Get<string>(key).Should().Be("value");
        this.cache.Get<int>(key).Should().Be(0, "a value of another type is not returned");

        this.cache[key] = "other";
        this.cache.Get(key).Should().Be("other");

        this.cache.Remove(key);
        this.cache.Get(key).Should().BeNull();
    }

    [Test]
    [Description("GetOrSet computes once and returns the cached value afterwards")]
    public void GetOrSet_Test()
    {
        var calls = 0;

        this.cache.GetOrSet(this.Key("a"), () => ++calls).Should().Be(1);
        this.cache.GetOrSet(this.Key("a"), () => ++calls).Should().Be(1);
        this.cache.GetOrSet(this.Key("b"), () => ++calls, TimeSpan.FromMinutes(1)).Should().Be(2);
        this.cache.GetOrSet(this.Key("b"), () => ++calls, TimeSpan.FromMinutes(1)).Should().Be(2);

        calls.Should().Be(2);
    }

    [Test]
    [Description("Null results are not cached")]
    public void GetOrSet_Null_Not_Cached_Test()
    {
        var calls = 0;

        this.cache.GetOrSet<string>(this.Key("a"), () => { calls++; return null; });
        this.cache.GetOrSet<string>(this.Key("a"), () => { calls++; return null; });

        calls.Should().Be(2);
    }

    [Test]
    [Description("GetOrSetAsync computes once")]
    public async Task GetOrSetAsync_Test()
    {
        var calls = 0;

        (await this.cache.GetOrSetAsync(this.Key("a"), () => Task.FromResult(++calls))).Should().Be(1);
        (await this.cache.GetOrSetAsync(this.Key("a"), () => Task.FromResult(++calls))).Should().Be(1);
        (await this.cache.GetOrSetAsync(this.Key("b"), () => Task.FromResult(++calls), TimeSpan.FromMinutes(1))).Should().Be(2);

        calls.Should().Be(2);
    }

    [Test]
    [Description("A failed load is not cached, the next call loads again")]
    [TestCase(false)]
    [TestCase(true)]
    public async Task GetOrSetAsync_Failure_Not_Cached_Test(bool withTimeout)
    {
        var key = this.Key("a");
        var fail = true;

        Task<string> Load() => fail ? Task.FromException<string>(new InvalidOperationException("db down")) : Task.FromResult("ok");

        Task<string> Get() => withTimeout
            ? this.cache.GetOrSetAsync(key, Load, TimeSpan.FromHours(1))
            : this.cache.GetOrSetAsync(key, Load);

        await FluentActions.Awaiting(Get).Should().ThrowAsync<InvalidOperationException>();

        fail = false;

        (await Get()).Should().Be("ok", "the failure must not stay in the cache");
    }

    [Test]
    [Description("Set with a timeout replaces an existing value")]
    public void Set_With_Timeout_Test()
    {
        var key = this.Key("a");

        this.cache.Set(key, "first", TimeSpan.FromMinutes(1));
        this.cache.Set(key, "second", TimeSpan.FromMinutes(1));

        this.cache.Get(key).Should().Be("second");
    }

    [Test]
    [Description("An expired item is not returned and is loaded again, a timeout of 0 does not cache")]
    public async Task Expired_Test()
    {
        var calls = 0;

        this.cache.GetOrSet(this.Key("zero"), () => ++calls, TimeSpan.Zero).Should().Be(1);
        this.cache.GetOrSet(this.Key("zero"), () => ++calls, TimeSpan.Zero).Should().Be(2);

        this.cache.Set(this.Key("a"), "value", TimeSpan.FromMilliseconds(50));
        await Task.Delay(200);

        this.cache.Get(this.Key("a")).Should().BeNull();
        this.cache.GetAll<object>().Should().BeEmpty();
    }

    [Test]
    [Description("The cached value is the same instance (e.g. the lists of the active discussions are added to a cached dictionary)")]
    public void Same_Instance_Test()
    {
        var value = new List<string>();

        this.cache.Set(this.Key("a"), value);
        this.cache.Get<List<string>>(this.Key("a")).Should().BeSameAs(value);
    }

    [Test]
    [Description("Many requests at the same time load a value once")]
    public void GetOrSet_Parallel_Test()
    {
        var calls = 0;

        Parallel.For(
            0,
            100,
            _ => this.cache.GetOrSet(
                this.Key("a"),
                () =>
                {
                    SpinWait.SpinUntil(() => false, 20);
                    return Interlocked.Increment(ref calls);
                }).Should().Be(1));

        calls.Should().Be(1);
    }

    [Test]
    [Description("The data cache and the object store of the application are the same cache")]
    public void Same_Cache_In_The_Container_Test()
    {
        var builder = new ContainerBuilder();
        builder.RegisterModule<YAF.Core.Modules.GeneralModule>();
        var haveBoardId = Substitute.For<IHaveBoardID>();
        haveBoardId.BoardID.Returns(1);
        builder.RegisterInstance<ITreatCacheKey>(new TreatCacheKeyWithBoard(haveBoardId));

        using var container = builder.Build();

        container.Resolve<IDataCache>().Set("a", "value");

        container.Resolve<IObjectStore>().Get("a").Should().Be("value");
    }

    [Test]
    [Description("Keys are per board")]
    public void Keys_Per_Board_Test()
    {
        var key = this.Key("a");
        var otherBoard = this.CreateCache(2);

        this.cache.Set(key, "board 1");

        otherBoard.Get(key).Should().BeNull();

        otherBoard.Set(key, "board 2");
        this.cache.Get(key).Should().Be("board 1");

        otherBoard.Remove(key);
    }

    [Test]
    [Description("Clear removes the items of the current board only, ClearAllBoards the items of every board")]
    public void Clear_Current_Board_And_All_Boards_Test()
    {
        var otherBoard = this.CreateCache(2);

        this.cache.Set(this.Key("a"), "board 1");
        this.cache.Set(this.Key("b"), "board 1", TimeSpan.FromMinutes(5));
        otherBoard.Set(this.Key("a"), "board 2");
        otherBoard.Set(this.Key("c"), "board 2");

        this.cache.Clear();

        this.cache.Get(this.Key("a")).Should().BeNull();
        this.cache.Get(this.Key("b")).Should().BeNull();
        otherBoard.Get(this.Key("a")).Should().Be("board 2", "the cache of another board is kept");
        otherBoard.Get(this.Key("c")).Should().Be("board 2");

        this.cache.Set(this.Key("a"), "board 1");

        this.cache.ClearAllBoards();

        this.cache.Get(this.Key("a")).Should().BeNull();
        otherBoard.Get(this.Key("a")).Should().BeNull("the cache of all boards is cleared");
        otherBoard.Get(this.Key("c")).Should().BeNull();
        this.cache.GetAll<object>().Should().NotContain(kv => kv.Key.StartsWith(this.prefix));
    }

    [Test]
    [Description("A $ in the key does not break the key format")]
    public void Dollar_In_Key_Test()
    {
        var key = this.Key("a$b");

        this.cache.Set(key, "value");

        this.cache.Get(key).Should().Be("value");
        this.cache.GetAll<string>().Should().Contain(kv => kv.Key == this.Key("a.b"));
    }

    [Test]
    [Description("GetAll, CountOf, RemoveOf and Remove(where)")]
    public void GetAll_Test()
    {
        this.cache.Set(this.Key("s1"), "x");
        this.cache.Set(this.Key("s2"), "y");
        this.cache.Set(this.Key("n1"), 42);

        this.cache.GetAll<string>().Where(kv => kv.Key.StartsWith(this.prefix)).Select(kv => kv.Value)
            .Should().BeEquivalentTo("x", "y");
        this.cache.GetAll<int>().Should().Contain(kv => kv.Key == this.Key("n1") && kv.Value == 42);

        this.cache.Remove(k => k == this.Key("s1"));
        this.cache.Get(this.Key("s1")).Should().BeNull();
        this.cache.Get(this.Key("s2")).Should().Be("y");
    }

    [Test]
    [Description("Null keys and factories are rejected")]
    public void Null_Arguments_Test()
    {
        this.cache.Invoking(c => c.Get(null)).Should().Throw<ArgumentNullException>();
        this.cache.Invoking(c => c.GetOrSet<string>(null, () => "x")).Should().Throw<ArgumentNullException>();
        this.cache.Invoking(c => c.GetOrSet<string>("k", null)).Should().Throw<ArgumentNullException>();
        this.cache.Invoking(c => c.Set(null, "x", TimeSpan.FromMinutes(1))).Should().Throw<ArgumentNullException>();
    }

    [Test]
    [Description("The lock object of a key is stable")]
    public void StaticLockObject_Test()
    {
        var locks = new StaticLockObject();

        locks.Get("a").Should().BeSameAs(locks.Get("a"));
        locks.Invoking(l => l.Get(null)).Should().Throw<ArgumentNullException>();
    }

    private HttpRuntimeCache CreateCache(int boardId)
    {
        var haveBoardId = Substitute.For<IHaveBoardID>();
        haveBoardId.BoardID.Returns(boardId);

        return new HttpRuntimeCache(this.memoryCache, new StaticLockObject(), new TreatCacheKeyWithBoard(haveBoardId));
    }

    private string Key(string name)
    {
        return $"{this.prefix}{name}";
    }
}
