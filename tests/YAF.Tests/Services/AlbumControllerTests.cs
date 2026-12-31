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

namespace YAF.Tests.Services;

using System.Collections.Specialized;
using System.Web;

using Autofac;

using NSubstitute;

using YAF.Core.Controllers;
using YAF.Tests.TestInfrastructure;
using YAF.Types.Interfaces;
using YAF.Types.Interfaces.Services;

/// <summary>
/// The titles and captions of the albums (<see cref="AlbumController"/>).
/// </summary>
[TestFixture]
[NonParallelizable]
public class AlbumControllerTests
{
    private readonly NameValueCollection form = [];

    private IAlbum album;

    private TestBoardContext board;

    [SetUp]
    public void SetUp()
    {
        this.album = Substitute.For<IAlbum>();

        var unvalidated = Substitute.For<UnvalidatedRequestValuesBase>();
        unvalidated.Form.Returns(this.form);

        var request = Substitute.For<HttpRequestBase>();
        request.Unvalidated.Returns(unvalidated);

        this.board = new TestBoardContext(
            b =>
            {
                b.RegisterInstance(request).As<HttpRequestBase>();
                b.RegisterInstance(this.album).As<IAlbum>();
            });

        // the texts of the German language file
        this.board.Localization
            .Add("DEFAULT", "ALBUM_CHANGE_TITLE", "Titel hinzufügen")
            .Add("DEFAULT", "ALBUM_IMAGE_CHANGE_CAPTION", "Bildunterschrift hinzufügen")
            .Add("DEFAULT", "ALBUM_IMAGE_CHANGE_CAPTION2", "Bildunterschrift ändern");
    }

    [TearDown]
    public void TearDown()
    {
        this.board?.Dispose();
    }

    [Test]
    [Description("The placeholder of an album without title (add title) is not saved as its title")]
    public void Placeholder_Is_Not_Saved_Test()
    {
        this.Fill(" Titel hinzufügen ");
        new AlbumController().ChangeAlbumTitle();

        foreach (var text in new[] { " Bildunterschrift hinzufügen ", "Bildunterschrift ändern" })
        {
            this.Fill(text);
            new AlbumController().ChangeImageCaption();
        }

        this.album.DidNotReceiveWithAnyArgs().ChangeAlbumTitle(default, default);
        this.album.DidNotReceiveWithAnyArgs().ChangeImageCaption(default, default);
    }

    [Test]
    [Description("The title and the caption are saved html encoded")]
    public void Text_Is_Saved_Encoded_Test()
    {
        this.Fill(" Tom & Jerry ");

        new AlbumController().ChangeAlbumTitle();
        new AlbumController().ChangeImageCaption();

        this.album.Received(1).ChangeAlbumTitle(5, "Tom &amp; Jerry");
        this.album.Received(1).ChangeImageCaption(5, "Tom &amp; Jerry");
    }

    private void Fill(string value)
    {
        this.form["id"] = "5";
        this.form["value"] = value;
    }
}
