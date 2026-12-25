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
namespace YAF.Core.Helpers;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using SkiaSharp;

/// <summary>
/// Creates the favicon, the icons of the installed app (PWA) and its start screens (apple-touch-startup-image)
/// from the logo of the board, with the file names the forum links (see PwaTagHelperComponent and the
/// manifest.json).
/// </summary>
public static class AppIconHelper
{
    /// <summary>
    /// The file name of the favicon.
    /// </summary>
    public const string FaviconFileName = "favicon.ico";

    /// <summary>
    /// The file name of the apple touch icon.
    /// </summary>
    public const string AppleIconFileName = "apple-icon-180.webp";

    /// <summary>
    /// The sizes of the favicon (one PNG image each in the ico file).
    /// </summary>
    private static readonly int[] FaviconSizes = [16, 32, 48];

    /// <summary>
    /// The sizes of the icons of the web manifest (manifest-icon-{size}.maskable.webp).
    /// </summary>
    private static readonly int[] ManifestIconSizes = [192, 512];

    /// <summary>
    /// The start screens of iOS and iPadOS in portrait orientation with the pixel ratio of the device.
    /// </summary>
    public static IReadOnlyList<(int Width, int Height, int PixelRatio)> SplashScreens { get; } =
        [
            (2048, 2732, 2), (1668, 2388, 2), (1536, 2048, 2), (1640, 2360, 2), (1668, 2224, 2), (1620, 2160, 2),
            (1488, 2266, 2), (1320, 2868, 3), (1206, 2622, 3), (1260, 2736, 3), (1290, 2796, 3), (1179, 2556, 3),
            (1170, 2532, 3), (1284, 2778, 3), (1125, 2436, 3), (1242, 2688, 3), (828, 1792, 2), (1242, 2208, 3),
            (750, 1334, 2), (640, 1136, 2)
        ];

    /// <summary>
    /// The sizes of the start screens of iOS and iPadOS (apple-splash-{width}-{height}.webp), portrait and landscape.
    /// </summary>
    public static IReadOnlyList<(int Width, int Height)> SplashSizes { get; } =
        SplashScreens.SelectMany(screen => new[] { (screen.Width, screen.Height), (screen.Height, screen.Width) }).ToList();

    /// <summary>
    /// Gets the names of all files <see cref="CreateAppIcons"/> writes.
    /// </summary>
    public static IEnumerable<string> FileNames =>
        new[] { FaviconFileName, AppleIconFileName }
            .Concat(ManifestIconSizes.Select(ManifestIconFileName))
            .Concat(SplashSizes.Select(size => SplashFileName(size.Width, size.Height)));

    /// <summary>
    /// The file name of an icon of the web manifest.
    /// </summary>
    /// <param name="size">The size.</param>
    /// <returns>The file name.</returns>
    public static string ManifestIconFileName(int size) => $"manifest-icon-{size}.maskable.webp";

    /// <summary>
    /// The file name of a start screen.
    /// </summary>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The file name.</returns>
    public static string SplashFileName(int width, int height) => $"apple-splash-{width}-{height}.webp";

    /// <summary>
    /// Creates the favicon, the app icons and the start screens from the logo in the assets folder (existing files
    /// are replaced). The empty border of the logo (transparent or the color of its corner) is cut off; the favicon
    /// keeps the transparency of the logo, the other images get the background color (iOS shows transparent
    /// icons on black, the maskable icons need a background in the whole square).
    /// </summary>
    /// <param name="logo">The logo.</param>
    /// <param name="background">The background color of the app icons and the start screens.</param>
    /// <param name="assetsFolder">The assets folder (wwwroot/assets).</param>
    public static void CreateAppIcons(SKBitmap logo, SKColor background, string assetsFolder)
    {
        ArgumentNullException.ThrowIfNull(logo);
        ArgumentNullException.ThrowIfNull(assetsFolder);

        Directory.CreateDirectory(assetsFolder);

        using var image = SKImage.FromBitmap(logo);

        var content = ContentBounds(logo);

        // the favicon: the logo fills the square (the favicon is tiny)
        WriteFile(
            assetsFolder,
            FaviconFileName,
            stream => WriteIco(stream, FaviconSizes.Select(size => Render(image, content, size, size, size, size, SKColors.Transparent)).ToList()));

        // the apple touch icon with a small border
        WriteImage(assetsFolder, AppleIconFileName, Render(image, content, 180, 180, 150, 150, background));

        // maskable icons: the logo stays inside of the safe zone (the circle with 80 % of the size)
        foreach (var size in ManifestIconSizes)
        {
            var inner = (int)(size * 0.75);

            WriteImage(assetsFolder, ManifestIconFileName(size), Render(image, content, size, size, inner, inner, background));
        }

        // the start screens: the logo in the middle (like the start screens of YAF.NET)
        foreach (var (width, height) in SplashSizes)
        {
            WriteImage(
                assetsFolder,
                SplashFileName(width, height),
                Render(image, content, width, height, (int)(width * 0.75), (int)(height * 0.6), background));
        }
    }

    /// <summary>
    /// Gets the part of the logo without its empty border: the rows and columns at the edges that only have the
    /// color of the top left corner (transparent or e.g. a white background).
    /// </summary>
    /// <param name="logo">The logo.</param>
    /// <returns>The bounds of the content (the whole logo if it is empty).</returns>
    public static SKRectI ContentBounds(SKBitmap logo)
    {
        ArgumentNullException.ThrowIfNull(logo);

        using var pixels = logo.Copy(SKColorType.Rgba8888);

        var width = pixels.Width;
        var height = pixels.Height;
        var rowBytes = pixels.RowBytes;
        var span = pixels.GetPixelSpan();

        var corner = new SKColor(span[0], span[1], span[2], span[3]);

        var top = 0;

        while (top < height && LineIsEmpty(span, corner, top * rowBytes, 4, width))
        {
            top++;
        }

        if (top == height)
        {
            return new SKRectI(0, 0, width, height);
        }

        var bottom = height - 1;

        while (LineIsEmpty(span, corner, bottom * rowBytes, 4, width))
        {
            bottom--;
        }

        var rows = bottom - top + 1;

        var left = 0;

        while (LineIsEmpty(span, corner, (top * rowBytes) + (left * 4), rowBytes, rows))
        {
            left++;
        }

        var right = width - 1;

        while (LineIsEmpty(span, corner, (top * rowBytes) + (right * 4), rowBytes, rows))
        {
            right--;
        }

        return new SKRectI(left, top, right + 1, bottom + 1);
    }

    /// <summary>
    /// Checks if all pixels of a row or a column have the color of the corner (transparent pixels are all the same).
    /// </summary>
    /// <param name="pixels">The RGBA pixels.</param>
    /// <param name="corner">The color of the corner.</param>
    /// <param name="start">The index of the first pixel.</param>
    /// <param name="step">The bytes to the next pixel.</param>
    /// <param name="count">The number of pixels.</param>
    /// <returns><see langword="true"/> if all pixels have the color of the corner.</returns>
    private static bool LineIsEmpty(ReadOnlySpan<byte> pixels, SKColor corner, int start, int step, int count)
    {
        for (int n = 0, i = start; n < count; n++, i += step)
        {
            var alpha = pixels[i + 3];

            if (alpha < 16 && corner.Alpha < 16)
            {
                continue;
            }

            if (Math.Abs(pixels[i] - corner.Red) >= 16 || Math.Abs(pixels[i + 1] - corner.Green) >= 16
                                                       || Math.Abs(pixels[i + 2] - corner.Blue) >= 16
                                                       || Math.Abs(alpha - corner.Alpha) >= 16)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Draws the part of the logo centered into an image of the size, as big as it fits into the inner box.
    /// </summary>
    /// <param name="logo">The logo.</param>
    /// <param name="content">The part of the logo that is drawn, see <see cref="ContentBounds"/>.</param>
    /// <param name="width">The width of the image.</param>
    /// <param name="height">The height of the image.</param>
    /// <param name="innerWidth">The width of the box the logo has to fit into.</param>
    /// <param name="innerHeight">The height of the box the logo has to fit into.</param>
    /// <param name="background">The background color.</param>
    /// <returns>The image (the caller disposes it).</returns>
    private static SKBitmap Render(SKImage logo, SKRectI content, int width, int height, int innerWidth, int innerHeight, SKColor background)
    {
        var bitmap = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));

        using var canvas = new SKCanvas(bitmap);

        canvas.Clear(background);

        var scale = Math.Min((float)innerWidth / content.Width, (float)innerHeight / content.Height);
        var drawWidth = content.Width * scale;
        var drawHeight = content.Height * scale;

        var target = SKRect.Create((width - drawWidth) / 2, (height - drawHeight) / 2, drawWidth, drawHeight);

        // smaller: with mipmaps (a cubic filter alone gives jagged edges when the logo is a lot smaller)
        var sampling = scale < 1
            ? new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)
            : new SKSamplingOptions(SKCubicResampler.Mitchell);

        using var paint = new SKPaint();

        canvas.DrawImage(logo, SKRect.Create(content.Left, content.Top, content.Width, content.Height), target, sampling, paint);
        canvas.Flush();

        return bitmap;
    }

    /// <summary>
    /// Saves the image as WebP and disposes it.
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="image">The image.</param>
    private static void WriteImage(string folder, string fileName, SKBitmap image)
    {
        using (image)
        {
            WriteFile(folder, fileName, stream => ImageHelper.SaveAsWebp(image, stream));
        }
    }

    /// <summary>
    /// Writes a file into a temporary file first and replaces the old file with it (a browser never gets a half
    /// written file).
    /// </summary>
    /// <param name="folder">The folder.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="write">Writes the content into the stream of the file.</param>
    private static void WriteFile(string folder, string fileName, Action<Stream> write)
    {
        var path = Path.Combine(folder, fileName);
        var temp = $"{path}.{Guid.NewGuid():N}.tmp";

        try
        {
            using (var stream = File.Create(temp))
            {
                write(stream);
            }

            File.Move(temp, path, true);
        }
        finally
        {
            if (File.Exists(temp))
            {
                File.Delete(temp);
            }
        }
    }

    /// <summary>
    /// Writes an ico file with PNG images (all browsers show them, smaller than bitmaps).
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="images">The images (they are disposed).</param>
    public static void WriteIco(Stream stream, IReadOnlyList<SKBitmap> images)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(images);

        var pngs = new List<(int Width, int Height, byte[] Data)>();

        foreach (var image in images)
        {
            using (image)
            {
                using var png = new MemoryStream();

                ImageHelper.Save(image, SKEncodedImageFormat.Png, png);

                pngs.Add((image.Width, image.Height, png.ToArray()));
            }
        }

        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, true);

        // ICONDIR: reserved, type 1 = icon, count
        writer.Write((short)0);
        writer.Write((short)1);
        writer.Write((short)pngs.Count);

        var offset = 6 + (16 * pngs.Count);

        foreach (var (width, height, data) in pngs)
        {
            // ICONDIRENTRY: width and height (0 = 256), colors, reserved, planes, bits per pixel, size, offset
            writer.Write((byte)(width >= 256 ? 0 : width));
            writer.Write((byte)(height >= 256 ? 0 : height));
            writer.Write((byte)0);
            writer.Write((byte)0);
            writer.Write((short)1);
            writer.Write((short)32);
            writer.Write(data.Length);
            writer.Write(offset);

            offset += data.Length;
        }

        pngs.ForEach(png => writer.Write(png.Data));
    }
}
