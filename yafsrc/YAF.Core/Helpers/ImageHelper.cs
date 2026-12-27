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
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

/// <summary>
/// The Image Helper.
/// </summary>
public static class ImageHelper
{
    /// <summary>
    /// Returns resized image stream.
    /// </summary>
    /// <param name="img">
    /// The Image.
    /// </param>
    /// <param name="x">
    /// The image width.
    /// </param>
    /// <param name="y">
    /// The image height.
    /// </param>
    /// <returns>
    /// A resized image stream.
    /// </returns>
    public static Stream GetResizedImageStreamFromImage(Image img, long x, long y)
    {
        // photos of phones are saved turned, with the orientation in the file: it is lost in the resized image,
        // that is why the resized image is turned
        var rotation = GetRotation(img);

        if (rotation is RotateFlipType.Rotate90FlipNone or RotateFlipType.Rotate270FlipNone
            or RotateFlipType.Rotate90FlipX or RotateFlipType.Rotate270FlipX)
        {
            (x, y) = (y, x);
        }

        double newWidth = img.Width;
        double newHeight = img.Height;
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

        // a very flat (or narrow) image has at least one pixel
        using var bitmap = new Bitmap(Math.Max((int)newWidth, 1), Math.Max((int)newHeight, 1));

        using (var graphics = Graphics.FromImage(bitmap))
        using (var attributes = new ImageAttributes())
        {
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            graphics.CompositingMode = CompositingMode.SourceCopy;
            attributes.SetWrapMode(WrapMode.TileFlipXY);

            graphics.DrawImage(
                img,
                new Rectangle(0, 0, bitmap.Width, bitmap.Height),
                0,
                0,
                img.Width,
                img.Height,
                GraphicsUnit.Pixel,
                attributes);
        }

        bitmap.RotateFlip(rotation);

        var resized = new MemoryStream();
        bitmap.Save(resized, img.RawFormat);
        return resized;
    }

    /// <summary>
    /// Gets how the image must be turned to be shown upright (the orientation of the EXIF data).
    /// </summary>
    /// <param name="img">The image.</param>
    /// <returns>The rotation.</returns>
    private static RotateFlipType GetRotation(Image img)
    {
        const int OrientationId = 0x0112;

        if (!img.PropertyIdList.Contains(OrientationId))
        {
            return RotateFlipType.RotateNoneFlipNone;
        }

        return img.GetPropertyItem(OrientationId).Value?.FirstOrDefault() switch
            {
                2 => RotateFlipType.RotateNoneFlipX,
                3 => RotateFlipType.Rotate180FlipNone,
                4 => RotateFlipType.Rotate180FlipX,
                5 => RotateFlipType.Rotate90FlipX,
                6 => RotateFlipType.Rotate90FlipNone,
                7 => RotateFlipType.Rotate270FlipX,
                8 => RotateFlipType.Rotate270FlipNone,
                _ => RotateFlipType.RotateNoneFlipNone
            };
    }
}
