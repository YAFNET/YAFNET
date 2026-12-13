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

using System.IO;

using SkiaSharp;

using YAF.Core.Controllers.Modals;

/// <summary>
/// The favicon and the app icons created from the logo of the board.
/// </summary>
[TestFixture]
public class AppIconHelperTests
{
    private string folder;

    [SetUp]
    public void SetUp()
    {
        this.folder = Path.Combine(Path.GetTempPath(), $"yaf-icons-{Guid.NewGuid():N}");
        Directory.CreateDirectory(this.folder);
    }

    [TearDown]
    public void TearDown()
    {
        Directory.Delete(this.folder, true);
    }

    [Test]
    public void All_Icons_Are_Created_With_Their_Sizes()
    {
        using var logo = Logo(400, 100, SKColors.Transparent);

        AppIconHelper.CreateAppIcons(logo, SKColors.White, this.folder);

        Directory.GetFiles(this.folder).Select(Path.GetFileName).Should().BeEquivalentTo(AppIconHelper.FileNames);
        AppIconHelper.SplashSizes.Should().HaveCount(40);

        foreach (var (width, height) in AppIconHelper.SplashSizes)
        {
            using var codec = SKCodec.Create(Path.Combine(this.folder, AppIconHelper.SplashFileName(width, height)));

            codec.EncodedFormat.Should().Be(SKEncodedImageFormat.Webp);
            codec.Info.Width.Should().Be(width);
            codec.Info.Height.Should().Be(height);
        }

        using var apple = SKBitmap.Decode(Path.Combine(this.folder, AppIconHelper.AppleIconFileName));

        apple.Width.Should().Be(180);
        IsNear(apple.GetPixel(0, 0), SKColors.White).Should().BeTrue("the apple touch icon has the background");

        using var maskable = SKBitmap.Decode(Path.Combine(this.folder, AppIconHelper.ManifestIconFileName(512)));

        maskable.Width.Should().Be(512);

        // the logo stays inside of the safe zone of the maskable icon (the circle with 80 % of the size)
        IsNear(maskable.GetPixel(256, 256), SKColors.Red).Should().BeTrue();
        IsNear(maskable.GetPixel(40, 256), SKColors.White).Should().BeTrue();
    }

    [Test]
    public void The_Favicon_Is_An_Ico_File_With_Three_Png_Images()
    {
        using var logo = Logo(100, 100, SKColors.Transparent);

        AppIconHelper.CreateAppIcons(logo, SKColors.White, this.folder);

        var ico = File.ReadAllBytes(Path.Combine(this.folder, AppIconHelper.FaviconFileName));

        BitConverter.ToInt16(ico, 2).Should().Be(1, "an icon");
        BitConverter.ToInt16(ico, 4).Should().Be(3);

        var sizes = new List<int>();

        for (var i = 0; i < 3; i++)
        {
            var entry = 6 + (i * 16);
            var length = BitConverter.ToInt32(ico, entry + 8);
            var offset = BitConverter.ToInt32(ico, entry + 12);

            using var image = SKBitmap.Decode(ico.AsSpan(offset, length));

            image.Width.Should().Be(ico[entry]);
            sizes.Add(image.Width);

            // the favicon keeps the transparency of the logo, the red square fills it
            image.GetPixel(image.Width / 2, image.Height / 2).Should().Be(SKColors.Red);
        }

        sizes.Should().Equal(16, 32, 48);
    }

    [Test]
    public void The_Empty_Border_Of_The_Logo_Is_Cut_Off()
    {
        // a transparent border
        using var transparent = Logo(400, 200, SKColors.Transparent);

        AppIconHelper.ContentBounds(transparent).Should().Be(new SKRectI(40, 20, 360, 180));

        // a white background
        using var white = Logo(400, 200, SKColors.White);

        AppIconHelper.ContentBounds(white).Should().Be(new SKRectI(40, 20, 360, 180));

        // an empty image is used as it is
        using var empty = new SKBitmap(50, 30);

        empty.Erase(SKColors.White);

        AppIconHelper.ContentBounds(empty).Should().Be(new SKRectI(0, 0, 50, 30));
    }

    [Test]
    public void Existing_Icons_Are_Replaced()
    {
        var favicon = Path.Combine(this.folder, AppIconHelper.FaviconFileName);

        File.WriteAllText(favicon, "old");

        using var logo = Logo(100, 100, SKColors.Transparent);

        AppIconHelper.CreateAppIcons(logo, SKColors.Black, this.folder);

        File.ReadAllBytes(favicon).Take(4).Should().Equal(0, 0, 1, 0);
        Directory.GetFiles(this.folder, "*.tmp").Should().BeEmpty();
    }

    [TestCase("My Forum Logo!.png", ".png", ExpectedResult = "My-Forum-Logo.png")]
    [TestCase("../../web.config", ".png", ExpectedResult = "web.png")]
    [TestCase("logo.svg", ".webp", ExpectedResult = "logo.webp")]
    [TestCase("äöü.jpg", ".jpg", ExpectedResult = "logo.jpg")]
    [TestCase("", ".gif", ExpectedResult = "logo.gif")]
    [TestCase("a-very-long-name-of-a-logo-file-that-has-more-than-fifty-characters.png", ".png", ExpectedResult = "a-very-long-name-of-a-logo-file-that-has-more-than.png")]
    public string The_Logo_Gets_A_Safe_File_Name(string uploadName, string extension)
    {
        return BoardLogoController.GetLogoFileName(this.folder, uploadName, extension);
    }

    [Test]
    public void A_Taken_Logo_Name_Gets_A_Number()
    {
        File.WriteAllText(Path.Combine(this.folder, "logo.png"), string.Empty);
        File.WriteAllText(Path.Combine(this.folder, "logo-1.png"), string.Empty);

        BoardLogoController.GetLogoFileName(this.folder, "logo.png", ".png").Should().Be("logo-2.png");
    }

    /// <summary>
    /// Checks a color of a WebP image (lossy, the colors are a little different).
    /// </summary>
    private static bool IsNear(SKColor color, SKColor expected) =>
        Math.Abs(color.Red - expected.Red) < 8 && Math.Abs(color.Green - expected.Green) < 8
                                               && Math.Abs(color.Blue - expected.Blue) < 8;

    /// <summary>
    /// A logo: a red rectangle with a border of 10 % on the background.
    /// </summary>
    private static SKBitmap Logo(int width, int height, SKColor background)
    {
        var bitmap = new SKBitmap(width, height);

        bitmap.Erase(background);

        using var canvas = new SKCanvas(bitmap);
        using var paint = new SKPaint { Color = SKColors.Red };

        canvas.DrawRect(width / 10f, height / 10f, width * 0.8f, height * 0.8f, paint);

        return bitmap;
    }
}
