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

using System.Threading.Tasks;

using Autofac;

using NSubstitute;

using YAF.Orm;

using YAF.Core.BBCode;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Interfaces.Services;
using YAF.Types.Models.Identity;
using YAF.Web.BBCodes;

using BBCodeModel = YAF.Types.Models.BBCode;

/// <summary>
/// The BBCode modules of the forum (hidden content and attachments) with the search expressions of the
/// installation, rendered like in a post.
/// </summary>
[TestFixture]
[NonParallelizable]
public class BBCodeModulesTests
{
    private const string HidePosts = @"\[hide-posts=(?<posts>([0-9]*))\](?<inner>(.|\n)*?)\[\/hide-posts\]";

    private const string HideThanks = @"\[hide-thanks=(?<thanks>([0-9]*))\](?<inner>(.|\n)*?)\[\/hide-thanks\]";

    private const string AttachRegex = @"\[attach\](?<inner>.+?)\[\/attach\]";

    private const string AlbumImageRegex = @"\[albumimg\](?<inner>.+?)\[\/albumimg\]";

    private const string GroupHideRegex =
        @"\[group-hide\](?<inner>(.|\n)*?)\[\/group-hide\]|\[group-hide=(?<group>([^""\r\n\]\[]*?))\](?<inner>(.|\n)*?)\[\/group-hide\]";

    private readonly List<string> readerRoles = [];

    private readonly IAspNetUsersHelper users = Substitute.For<IAspNetUsersHelper>();

    private TestBoardContext board;

    private TestDatabase db;

    private int author;

    private int reader;

    [SetUp]
    public void SetUp()
    {
        this.board = new TestBoardContext(
            b =>
            {
                b.Register<Func<IEnumerable<bool>, IProcessReplaceRules>>(_ => _ => new ProcessReplaceRules());
                b.RegisterType<BBCodeService>().As<IBBCodeService>();

                // the roles of the reader
                var roles = Substitute.For<IAspNetRolesHelper>();
                roles.GetRolesForUserAsync(Arg.Any<AspNetUsers>())
                    .Returns(_ => Task.FromResult<IList<string>>(this.readerRoles));
                b.RegisterInstance(roles).As<IAspNetRolesHelper>();

                // the accounts of the user link
                b.RegisterInstance(this.users).As<IAspNetUsersHelper>();
            },
            useDatabase: true);

        this.readerRoles.Clear();

        this.db = this.board.Database;
        this.author = this.db.AddUser("Author");
        this.reader = this.db.AddUser("Reader");
        this.board.LoginAs(this.reader);
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [TestCase(null, 0)]
    [TestCase("", 0)]
    [TestCase("5", 5)]
    [TestCase("99999999999", int.MaxValue)]
    [Description("The number of a hide BBCode can be empty (0) or too big (nobody but the author and the admins)")]
    public void ParseCount_Test(string value, int expected)
    {
        HideBBCodeModule.ParseCount(value).Should().Be(expected);
    }

    [TestCase("[hide-posts=]hidden text[/hide-posts]", true)]
    [TestCase("[hide-posts=99999999999]hidden text[/hide-posts]", false)]
    [TestCase("[hide-thanks=]hidden text[/hide-thanks]", true)]
    [Description("A hide BBCode with an empty (0) or too big number (nobody) does not break the post")]
    public async Task Hide_Invalid_Number_Test(string message, bool shown)
    {
        this.AddCode("HIDE-POSTS", HidePosts, typeof(HideBBCodeModule), "posts");
        this.AddCode("HIDE-THANKS", HideThanks, typeof(HideBBCodeModule), "thanks");

        var html = await this.FormatAsync($"before {message} after");

        html.Should().StartWith("before ").And.EndWith(" after");

        if (shown)
        {
            html.Should().Contain("hidden text");
        }
        else
        {
            html.Should().NotContain("hidden text");
        }
    }

    [Test]
    [Description("Hide-thanks shows the content to users who received enough thanks (not who gave them)")]
    public async Task Hide_Thanks_Counts_Received_Thanks_Test()
    {
        this.AddCode("HIDE-THANKS", HideThanks, typeof(HideBBCodeModule), "thanks");

        var topic = this.db.AddTopic(this.db.AddForum(), this.author);
        var authorsPost = this.db.AddMessage(topic, this.author);
        var readersPost = this.db.AddMessage(topic, this.reader);

        // the reader gave a thanks
        this.board.Current.GetRepository<YAF.Types.Models.Thanks>().AddMessageThanks(this.reader, this.author, authorsPost);

        (await this.FormatAsync("[hide-thanks=1]secret[/hide-thanks]")).Should().NotContain("secret", "the reader received no thanks");

        // the reader received a thanks
        this.board.Current.GetRepository<YAF.Types.Models.Thanks>().AddMessageThanks(this.author, this.reader, readersPost);

        (await this.FormatAsync("[hide-thanks=1]secret[/hide-thanks]")).Should().Contain("secret");
    }

    [Test]
    [Description("Hide shows the content to the author and to a member who thanked the post, not to the others")]
    public async Task Hide_Until_Thanked_Test()
    {
        this.AddCode("HIDE", @"\[hide\](?<inner>(.|\n)*?)\[\/hide\]", typeof(HideBBCodeModule));

        var topic = this.db.AddTopic(this.db.AddForum(), this.author);
        var post = this.db.AddMessage(topic, this.author);
        var otherPost = this.db.AddMessage(topic, this.author);

        (await this.FormatAsync("[hide]secret[/hide]", post)).Should().NotContain("secret");

        this.board.Current.GetRepository<YAF.Types.Models.Thanks>().AddMessageThanks(this.reader, this.author, post);

        (await this.FormatAsync("[hide]secret[/hide]", post)).Should().Be("secret");
        (await this.FormatAsync("[hide]secret[/hide]", otherPost)).Should().NotContain("secret", "only this post was thanked");

        this.board.LoginAs(this.author);

        (await this.FormatAsync("[hide]secret[/hide]", otherPost)).Should().Be("secret");
    }

    [Test]
    [Description("Hide-reply shows the content to a member who replied in the topic of the message, also outside the topic (e.g. in the search results)")]
    public async Task Hide_Reply_Uses_The_Topic_Of_The_Message_Test()
    {
        this.AddCode("HIDE-REPLY", @"\[hide-reply\](?<inner>(.|\n)*?)\[\/hide-reply\]", typeof(HideReplyModule));
        this.AddCode("HIDE-REPLY-THANKS", @"\[hide-reply-thanks\](?<inner>(.|\n)*?)\[\/hide-reply-thanks\]", typeof(HideReplyThanksModule));

        var topic = this.db.AddTopic(this.db.AddForum(), this.author);
        var authorsPost = this.db.AddMessage(topic, this.author);

        // no topic on the current page
        this.board.Current.PageTopicID.Should().Be(0);

        (await this.FormatAsync("[hide-reply]secret[/hide-reply]", authorsPost)).Should().NotContain("secret", "the reader did not reply");
        (await this.FormatAsync("[hide-reply-thanks]secret[/hide-reply-thanks]", authorsPost)).Should().NotContain("secret", "the reader did not reply");

        // the reader replied
        this.db.AddMessage(topic, this.reader);

        (await this.FormatAsync("[hide-reply]secret[/hide-reply]", authorsPost)).Should().Contain("secret");
        (await this.FormatAsync("[hide-reply-thanks]secret[/hide-reply-thanks]", authorsPost)).Should().Contain("secret");
    }

    [Test]
    [Description("The heading of the hidden content of [hide] is the text of the language")]
    public async Task Hide_Heading_Is_Localized_Test()
    {
        this.AddCode("HIDE", @"\[hide\](?<inner>(.|\n)*?)\[\/hide\]", typeof(HideBBCodeModule));
        this.board.Localization.Add("BBCODEMODULE", "HIDDENMOD_TITLE", "Verborgener Inhalt");

        var topic = this.db.AddTopic(this.db.AddForum(), this.author);
        var authorsPost = this.db.AddMessage(topic, this.author);

        var html = await this.FormatAsync("[hide]secret[/hide]", authorsPost);

        html.Should().Contain("<h4 class=\"alert-heading\">Verborgener Inhalt</h4>").And.NotContain("secret");
    }

    [TestCase("Editors", "Editors", true)]
    [TestCase("Editors", "editors", true)]
    [TestCase("Editors; Admins", "Admins", true)]
    [TestCase("Editors", "Members;Editors", true)]
    [TestCase("Editors", "Members", false)]
    [TestCase("Editors", "", false)]
    [Description("[group-hide=roles] shows the content to the members of one of the roles, not to other users")]
    public async Task Group_Hide_Test(string groups, string roles, bool shown)
    {
        this.AddCode("GROUP-HIDE", GroupHideRegex, typeof(GroupHide), "group");
        this.readerRoles.AddRange(roles.Split(';', StringSplitOptions.RemoveEmptyEntries));

        var html = await this.FormatAsync($"[group-hide={groups}]secret[/group-hide]");

        if (shown)
        {
            html.Should().Contain("secret");
        }
        else
        {
            html.Should().NotContain("secret");
        }
    }

    [Test]
    [Description("[group-hide] without roles hides the content from guests only, the author always sees it")]
    public async Task Group_Hide_Guests_And_Author_Test()
    {
        this.AddCode("GROUP-HIDE", GroupHideRegex, typeof(GroupHide), "group");

        (await this.FormatAsync("[group-hide]for members[/group-hide]")).Should().Contain("for members");

        // the author of the post
        this.board.LoginAs(this.author);
        (await this.FormatAsync("[group-hide=Editors]secret[/group-hide]")).Should().Contain("secret");

        // a guest
        this.board.LoginAs(this.reader);
        this.board.User.IsGuest = true;
        (await this.FormatAsync("[group-hide]for members[/group-hide]")).Should().NotContain("for members");
    }

    [TestCase("1.5")]
    [TestCase("99999999999")]
    [TestCase("(5)")]
    [TestCase("1e3")]
    [Description("An attachment or album image id that is no whole number does not break the post")]
    public async Task Invalid_Id_Test(string id)
    {
        this.AddCode("ATTACH", AttachRegex, typeof(Attach));
        this.AddCode("ALBUMIMG", AlbumImageRegex, typeof(AlbumImage));

        var html = await this.FormatAsync($"before [attach]{id}[/attach] [albumimg]{id}[/albumimg] after");

        html.Should().StartWith("before ").And.EndWith(" after");
    }

    [Test]
    [Description("The user link shows a known user with a link (also with a leading @), the plain name of an account without a forum user and nothing for a too long name")]
    public async Task User_Link_Test()
    {
        this.AddCode("USERLINK", @"\[userlink\](?<inner>.+?)\[\/userlink\]", typeof(UserLinkBBCodeModule));

        var known = this.db.AddUser("Known", u => u.ProviderUserKey = "key-known");
        this.users.GetUserByNameAsync("Known").Returns(new AspNetUsers { Id = "key-known", UserName = "Known" });
        this.users.GetUserByNameAsync("Orphan").Returns(new AspNetUsers { Id = "key-orphan", UserName = "Orphan" });
        this.board.LinkBuilder.GetUserProfileLink(Arg.Any<int>(), "Known").Returns("/profile/known");

        var html = await this.FormatAsync("[userlink]@Known[/userlink]");

        html.Should().Contain("href=\"/profile/known\"").And.Contain("@Known").And.Contain("text-bg-secondary", "another user");

        // the own name is highlighted
        this.board.LoginAs(known);
        (await this.FormatAsync("[userlink]Known[/userlink]")).Should().Contain("text-bg-primary");

        (await this.FormatAsync("[userlink]Orphan[/userlink]")).Should().Be("Orphan", "an account without a forum user is a name");
        (await this.FormatAsync($"[userlink]{new string('x', 51)}[/userlink]")).Should().BeEmpty("a name is at most 50 characters");
    }

    private Task<string> FormatAsync(string message, int messageId = 1)
    {
        return this.board.Resolve<IBBCodeService>().FormatMessageWithCustomBBCodeAsync(message, messageId, this.author);
    }

    private void AddCode(string name, string search, Type module, string variables = null)
    {
        using var connection = this.db.Open();

        connection.Insert(
            new BBCodeModel
            {
                BoardID = TestDatabase.BoardId,
                Name = name,
                SearchRegex = search,
                UseModule = true,
                ModuleClass = module.AssemblyQualifiedName,
                Variables = variables,
                ExecOrder = 1
            });
    }
}
