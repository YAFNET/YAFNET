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
using System.IO;

using SkiaSharp;

/// <summary>
/// Resizes and encodes images.
/// </summary>
public static class ImageHelper
{
    /// <summary>
    /// The quality used when encoding images (WebP and the other lossy formats).
    /// </summary>
    private const int WebpQuality = 90;

    /// <summary>
    /// Reads an uploaded image, turned upright: photos of phones are saved turned with the orientation in the file
    /// (EXIF), which is lost when the image is encoded again.
    /// </summary>
    /// <param name="stream">The uploaded file.</param>
    /// <returns>The image, or <c>null</c> if the file is not an image.</returns>
    public static SKBitmap Decode(Stream stream)
    {
        using var codec = SKCodec.Create(stream);

        if (codec is null)
        {
            return null;
        }

        var bitmap = SKBitmap.Decode(codec);

        if (bitmap is null || codec.EncodedOrigin is SKEncodedOrigin.TopLeft or SKEncodedOrigin.Default)
        {
            return bitmap;
        }

        using (bitmap)
        {
            float width = bitmap.Width;
            float height = bitmap.Height;

            // where a point of the saved image is in the upright one
            var (matrix, isTurned) = codec.EncodedOrigin switch
            {
                SKEncodedOrigin.TopRight => (new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1), false),
                SKEncodedOrigin.BottomRight => (new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1), false),
                SKEncodedOrigin.BottomLeft => (new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1), false),
                SKEncodedOrigin.LeftTop => (new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1), true),
                SKEncodedOrigin.RightTop => (new SKMatrix(0, -1, height, 1, 0, 0, 0, 0, 1), true),
                SKEncodedOrigin.RightBottom => (new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1), true),
                _ => (new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1), true)
            };

            var info = isTurned ? bitmap.Info.WithSize(bitmap.Height, bitmap.Width) : bitmap.Info;
            var upright = new SKBitmap(info);

            using var canvas = new SKCanvas(upright);

            canvas.Clear(SKColors.Transparent);
            canvas.SetMatrix(matrix);
            canvas.DrawBitmap(bitmap, 0, 0, SKSamplingOptions.Default);

            return upright;
        }
    }

    /// <summary>
    /// Resizes the image to fit into the maximum size (the aspect ratio is kept, a smaller image keeps its size)
    /// and encodes it as WebP.
    /// </summary>
    /// <param name="image">
    ///     The Image.
    /// </param>
    /// <param name="x">
    ///     The maximum width.
    /// </param>
    /// <param name="y">
    ///     The maximum height.
    /// </param>
    /// <returns>
    /// A resized image stream.
    /// </returns>
    public static MemoryStream GetResizedImage(SKBitmap image, long x, long y)
    {
        double newWidth = image.Width;
        double newHeight = image.Height;

        if (newWidth > x)
        {
            newHeight = newHeight * x / newWidth;
            newWidth = x;
        }

        if (newHeight > y)
        {
            newWidth = newWidth * y / newHeight;
            newHeight = y;
        }

        // Resize (a very flat or narrow image has at least one pixel)
        var info = new SKImageInfo(Math.Max((int)newWidth, 1), Math.Max((int)newHeight, 1));

        using var resizedImage = image.Resize(info, new SKSamplingOptions(SKCubicResampler.Mitchell));

        if (resizedImage is null)
        {
            throw new InvalidOperationException("Unable to resize image.");
        }

        // Save the result
        var resized = new MemoryStream();

        SaveAsWebp(resizedImage, resized);

        return resized;
    }

    /// <summary>
    /// Encodes the image as WebP into the given stream.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="stream">The destination stream.</param>
    public static void SaveAsWebp(SKBitmap image, Stream stream)
    {
        Save(image, SKEncodedImageFormat.Webp, stream);
    }

    /// <summary>
    /// Encodes the image using the given format into the given stream.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="format">The encoded image format.</param>
    /// <param name="stream">The destination stream.</param>
    public static void Save(SKBitmap image, SKEncodedImageFormat format, Stream stream)
    {
        if (!image.Encode(stream, format, WebpQuality))
        {
            throw new InvalidOperationException($"Unable to encode image as {format}.");
        }
    }
}