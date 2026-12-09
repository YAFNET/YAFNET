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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Core.Helpers;

using System;
using System.Globalization;
using System.Security;

/// <summary>
/// Creates the generated avatar (svg) of users without an own avatar. The same seed always gives the same picture.
/// </summary>
public static class AvatarGenerator
{
    /// <summary>
    /// The size of the drawing of the pattern styles (the svg is scaled to the avatar size).
    /// </summary>
    private const int Size = 80;

    /// <summary>
    /// The color palettes of the pattern styles (Identicon picks its own color).
    /// </summary>
    private static readonly string[][] Palettes =
    [
        ["#264653", "#2a9d8f", "#e9c46a", "#f4a261", "#e76f51"],
        ["#0b132b", "#1c2541", "#3a506b", "#5bc0be", "#e0fbfc"],
        ["#ffbe0b", "#fb5607", "#ff006e", "#8338ec", "#3a86ff"],
        ["#355070", "#6d597a", "#b56576", "#e56b6f", "#eaac8b"],
        ["#003049", "#d62828", "#f77f00", "#fcbf49", "#eae2b7"],
        ["#606c38", "#283618", "#fefae0", "#dda15e", "#bc6c25"],
        ["#22223b", "#4a4e69", "#9a8c98", "#c9ada7", "#f2e9e4"],
        ["#ef476f", "#ffd166", "#06d6a0", "#118ab2", "#073b4c"],
        ["#5f0f40", "#9a031e", "#fb8b24", "#e36414", "#0f4c5c"],
        ["#cdb4db", "#ffc8dd", "#ffafcc", "#bde0fe", "#a2d2ff"],
        ["#2b2d42", "#8d99ae", "#edf2f4", "#ef233c", "#d90429"],
        ["#04724d", "#6ccff6", "#f1e9da", "#ffd400", "#f45b69"]
    ];

    /// <summary>
    /// Creates the avatar.
    /// </summary>
    /// <param name="style">The style.</param>
    /// <param name="seed">The seed (the same seed gives the same picture), e.g. the user key.</param>
    /// <param name="initials">The initials of the name (only the text style).</param>
    /// <param name="textBackground">The background color of the text style.</param>
    /// <param name="width">The width.</param>
    /// <param name="height">The height.</param>
    /// <returns>The svg document.</returns>
    public static string CreateSvg(
        AvatarStyle style,
        string seed,
        string initials,
        string textBackground,
        int width,
        int height)
    {
        width = Math.Max(width, 1);
        height = Math.Max(height, 1);

        if (style == AvatarStyle.Text || !Enum.IsDefined(style))
        {
            return CreateText(initials, textBackground, width, height);
        }

        var random = new SeedRandom(seed);
        var body = new StringBuilder();

        switch (style)
        {
            case AvatarStyle.Identicon:
                DrawIdenticon(body, random);
                break;
            case AvatarStyle.Pixel:
                DrawPixel(body, random);
                break;
            case AvatarStyle.Marble:
                DrawMarble(body, random);
                break;
            case AvatarStyle.Bauhaus:
                DrawBauhaus(body, random);
                break;
            case AvatarStyle.Rings:
                DrawRings(body, random);
                break;
            case AvatarStyle.Sunset:
                DrawSunset(body, random);
                break;
            default:
                DrawFace(body, random);
                break;
        }

        // the drawing is square (the avatars are shown in squares and circles, a 200 x 100 svg lost the upper and the
        // lower part of the pattern there)
        var side = Math.Max(width, height);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"""<?xml version="1.0" encoding="UTF-8"?><svg xmlns="http://www.w3.org/2000/svg" width="{side}px" height="{side}px" viewBox="0 0 {Size} {Size}">{body}</svg>""");
    }

    /// <summary>
    /// The initials on a colored background.
    /// </summary>
    private static string CreateText(string initials, string background, int width, int height)
    {
        // the abbreviation of the name, encoded for the svg (xml), e.g. "T&amp;" for "Tom & Jerry"
        var text = SecurityElement.Escape(initials ?? string.Empty);
        var fontSize = Math.Floor(width * 0.3);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"""<?xml version="1.0" encoding="UTF-8"?><svg xmlns="http://www.w3.org/2000/svg" width="{width}px" height="{height}px" viewBox="0 0 {width} {height}" version="1.1"><rect fill="{background}" width="{width}" height="{height}"/><text x="50%" y="50%" style="line-height: 1;font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', 'Roboto', 'Oxygen', 'Ubuntu', 'Fira Sans', 'Droid Sans', 'Helvetica Neue', sans-serif;" alignment-baseline="middle" text-anchor="middle" font-size="{fontSize}" font-weight="500" dy=".1em" dominant-baseline="middle" fill="#fff5f5f5">{text}</text></svg>""");
    }

    /// <summary>
    /// A symmetric 5x5 pattern in one color on a light background (like the GitHub identicons).
    /// </summary>
    private static void DrawIdenticon(StringBuilder svg, SeedRandom random)
    {
        var color = HslToHex(random.Next(360), 45 + random.Next(25), 45 + random.Next(15));

        svg.Append("<rect width=\"80\" height=\"80\" fill=\"#f0f0f0\"/>");

        const int Margin = 10;
        const int Cell = 12;

        var filled = 0;

        // three columns decide the five (the 4th and 5th mirror the 2nd and 1st)
        for (var row = 0; row < 5; row++)
        {
            for (var column = 0; column < 3; column++)
            {
                if (random.Next(2) == 0 && !(filled == 0 && row == 4 && column == 2))
                {
                    continue;
                }

                filled++;

                AppendCell(svg, Margin + column * Cell, Margin + row * Cell, Cell, color);

                if (column < 2)
                {
                    AppendCell(svg, Margin + (4 - column) * Cell, Margin + row * Cell, Cell, color);
                }
            }
        }
    }

    /// <summary>
    /// A colorful 8x8 pixel grid.
    /// </summary>
    private static void DrawPixel(StringBuilder svg, SeedRandom random)
    {
        var colors = PickPalette(random);

        for (var row = 0; row < 8; row++)
        {
            for (var column = 0; column < 8; column++)
            {
                AppendCell(svg, column * 10, row * 10, 10, colors[random.Next(colors.Length)]);
            }
        }
    }

    /// <summary>
    /// Soft blurred color shapes.
    /// </summary>
    private static void DrawMarble(StringBuilder svg, SeedRandom random)
    {
        var colors = PickPalette(random);

        svg.Append(
            "<defs><filter id=\"blur\" filterUnits=\"userSpaceOnUse\" x=\"-40\" y=\"-40\" width=\"160\" height=\"160\"><feGaussianBlur stdDeviation=\"8\"/></filter></defs>");
        svg.Append(CultureInfo.InvariantCulture, $"""<rect width="80" height="80" fill="{colors[0]}"/>""");
        svg.Append("<g filter=\"url(#blur)\">");

        for (var i = 1; i <= 3; i++)
        {
            var rx = 18 + random.Next(22);
            var ry = 10 + random.Next(18);

            svg.Append(
                CultureInfo.InvariantCulture,
                $"""<ellipse cx="{10 + random.Next(61)}" cy="{10 + random.Next(61)}" rx="{rx}" ry="{ry}" fill="{colors[i]}" transform="rotate({random.Next(180)} 40 40)" opacity="0.9"/>""");
        }

        svg.Append("</g>");
    }

    /// <summary>
    /// Geometric shapes: a bar, a circle and a line.
    /// </summary>
    private static void DrawBauhaus(StringBuilder svg, SeedRandom random)
    {
        var colors = PickPalette(random);

        svg.Append(CultureInfo.InvariantCulture, $"""<rect width="80" height="80" fill="{colors[0]}"/>""");

        var barHeight = 14 + random.Next(20);

        svg.Append(
            CultureInfo.InvariantCulture,
            $"""<rect x="-20" y="{40 - barHeight / 2}" width="120" height="{barHeight}" fill="{colors[1]}" transform="translate({random.Next(21) - 10} {random.Next(31) - 15}) rotate({random.Next(360)} 40 40)"/>""");

        svg.Append(
            CultureInfo.InvariantCulture,
            $"""<circle cx="{20 + random.Next(41)}" cy="{20 + random.Next(41)}" r="{10 + random.Next(12)}" fill="{colors[2]}"/>""");

        svg.Append(
            CultureInfo.InvariantCulture,
            $"""<line x1="0" y1="40" x2="80" y2="40" stroke="{colors[3]}" stroke-width="{2 + random.Next(3)}" transform="translate({random.Next(31) - 15} {random.Next(31) - 15}) rotate({random.Next(360)} 40 40)"/>""");
    }

    /// <summary>
    /// Concentric rings, each split in two colors.
    /// </summary>
    private static void DrawRings(StringBuilder svg, SeedRandom random)
    {
        var colors = PickPalette(random);
        var angle = random.Next(360);

        svg.Append(CultureInfo.InvariantCulture, $"""<rect width="80" height="80" fill="{colors[0]}"/>""");

        int[] radii = [36, 27, 18, 9];

        for (var i = 0; i < radii.Length; i++)
        {
            var r = radii[i];
            var first = colors[(i + 1) % colors.Length];
            var second = colors[(i + 2) % colors.Length];

            svg.Append(CultureInfo.InvariantCulture, $"""<circle cx="40" cy="40" r="{r}" fill="{first}"/>""");

            // the upper half of the ring in the second color, turned by the angle
            svg.Append(
                CultureInfo.InvariantCulture,
                $"""<path d="M{40 - r} 40A{r} {r} 0 0 1 {40 + r} 40Z" fill="{second}" transform="rotate({angle} 40 40)"/>""");
        }
    }

    /// <summary>
    /// A sky gradient, a sun and a sea gradient.
    /// </summary>
    private static void DrawSunset(StringBuilder svg, SeedRandom random)
    {
        var colors = PickPalette(random);
        var horizon = 38 + random.Next(12);

        svg.Append(
            CultureInfo.InvariantCulture,
            $"""<defs><linearGradient id="sky" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{colors[0]}"/><stop offset="1" stop-color="{colors[1]}"/></linearGradient><linearGradient id="sea" x1="0" y1="0" x2="0" y2="1"><stop offset="0" stop-color="{colors[3]}"/><stop offset="1" stop-color="{colors[4]}"/></linearGradient></defs>""");
        svg.Append(CultureInfo.InvariantCulture, $"""<rect width="80" height="{horizon}" fill="url(#sky)"/>""");
        svg.Append(
            CultureInfo.InvariantCulture,
            $"""<circle cx="{25 + random.Next(31)}" cy="{horizon}" r="{12 + random.Next(10)}" fill="{colors[2]}"/>""");
        svg.Append(
            CultureInfo.InvariantCulture,
            $"""<rect y="{horizon}" width="80" height="{80 - horizon}" fill="url(#sea)"/>""");
    }

    /// <summary>
    /// A simple face on a colored background.
    /// </summary>
    private static void DrawFace(StringBuilder svg, SeedRandom random)
    {
        var colors = PickPalette(random);
        var head = colors[1];
        var ink = IsLight(head) ? "#1b1b1b" : "#ffffff";

        var size = 50 + random.Next(14);
        var corner = random.Next(3) == 0 ? size / 2 : 8 + random.Next(10);
        var eyeDistance = 8 + random.Next(5);
        var eyeY = 34 + random.Next(4);

        svg.Append(CultureInfo.InvariantCulture, $"""<rect width="80" height="80" fill="{colors[0]}"/>""");
        svg.Append(
            CultureInfo.InvariantCulture,
            $"""<g transform="translate({random.Next(13) - 6} {random.Next(11) - 4}) rotate({random.Next(41) - 20} 40 40)">""");
        svg.Append(
            CultureInfo.InvariantCulture,
            $"""<rect x="{40 - size / 2}" y="{40 - size / 2}" width="{size}" height="{size}" rx="{corner}" fill="{head}"/>""");

        if (random.Next(2) == 0)
        {
            // round eyes
            svg.Append(
                CultureInfo.InvariantCulture,
                $"""<circle cx="{40 - eyeDistance}" cy="{eyeY}" r="3.5" fill="{ink}"/><circle cx="{40 + eyeDistance}" cy="{eyeY}" r="3.5" fill="{ink}"/>""");
        }
        else
        {
            // tall eyes
            svg.Append(
                CultureInfo.InvariantCulture,
                $"""<rect x="{38 - eyeDistance}" y="{eyeY - 4}" width="3" height="8" rx="1.5" fill="{ink}"/><rect x="{38 + eyeDistance}" y="{eyeY - 4}" width="3" height="8" rx="1.5" fill="{ink}"/>""");
        }

        var mouthY = eyeY + 11 + random.Next(3);

        switch (random.Next(3))
        {
            case 0:
                // smile
                svg.Append(
                    CultureInfo.InvariantCulture,
                    $"""<path d="M31 {mouthY}Q40 {mouthY + 8} 49 {mouthY}" stroke="{ink}" stroke-width="3" fill="none" stroke-linecap="round"/>""");
                break;
            case 1:
                // open mouth
                svg.Append(
                    CultureInfo.InvariantCulture,
                    $"""<ellipse cx="40" cy="{mouthY + 1}" rx="6" ry="4" fill="{ink}"/>""");
                break;
            default:
                // straight
                svg.Append(
                    CultureInfo.InvariantCulture,
                    $"""<line x1="33" y1="{mouthY + 1}" x2="47" y2="{mouthY + 1}" stroke="{ink}" stroke-width="3" stroke-linecap="round"/>""");
                break;
        }

        svg.Append("</g>");
    }

    /// <summary>
    /// Appends a square.
    /// </summary>
    private static void AppendCell(StringBuilder svg, int x, int y, int size, string color)
    {
        svg.Append(
            CultureInfo.InvariantCulture,
            $"""<rect x="{x}" y="{y}" width="{size}" height="{size}" fill="{color}"/>""");
    }

    /// <summary>
    /// Picks a palette and shuffles its colors.
    /// </summary>
    private static string[] PickPalette(SeedRandom random)
    {
        var colors = (string[])Palettes[random.Next(Palettes.Length)].Clone();

        for (var i = colors.Length - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (colors[i], colors[j]) = (colors[j], colors[i]);
        }

        return colors;
    }

    /// <summary>
    /// Whether a color (#rrggbb) is light (dark ink on it).
    /// </summary>
    private static bool IsLight(string color)
    {
        var r = Convert.ToInt32(color.Substring(1, 2), 16);
        var g = Convert.ToInt32(color.Substring(3, 2), 16);
        var b = Convert.ToInt32(color.Substring(5, 2), 16);

        return 0.299 * r + 0.587 * g + 0.114 * b > 150;
    }

    /// <summary>
    /// Converts a HSL color to #rrggbb.
    /// </summary>
    private static string HslToHex(int hue, int saturation, int lightness)
    {
        var s = saturation / 100d;
        var l = lightness / 100d;
        var c = (1 - Math.Abs(2 * l - 1)) * s;
        var x = c * (1 - Math.Abs(hue / 60d % 2 - 1));
        var m = l - c / 2;

        var (r, g, b) = (hue / 60) switch
        {
            0 => (c, x, 0d),
            1 => (x, c, 0d),
            2 => (0d, c, x),
            3 => (0d, x, c),
            4 => (x, 0d, c),
            _ => (c, 0d, x)
        };

        return string.Create(
            CultureInfo.InvariantCulture,
            $"#{(int)Math.Round((r + m) * 255):x2}{(int)Math.Round((g + m) * 255):x2}{(int)Math.Round((b + m) * 255):x2}");
    }

    /// <summary>
    /// A small random number generator from a seed text (xorshift), the same on every server and .NET version
    /// (string.GetHashCode and System.Random are not).
    /// </summary>
    private sealed class SeedRandom
    {
        /// <summary>
        /// The state of the xorshift generator (never 0).
        /// </summary>
        private uint state;

        /// <summary>
        /// Initializes a new instance of the <see cref="SeedRandom"/> class.
        /// </summary>
        /// <param name="seed">The seed text.</param>
        public SeedRandom(string seed)
        {
            // FNV-1a
            var hash = 2166136261u;

            foreach (var b in Encoding.UTF8.GetBytes(seed ?? string.Empty))
            {
                hash ^= b;
                hash *= 16777619u;
            }

            this.state = hash == 0 ? 0x9E3779B9u : hash;

            // mixes the first numbers of similar seeds (e.g. "1" and "2")
            for (var i = 0; i < 8; i++)
            {
                this.NextUInt();
            }
        }

        /// <summary>
        /// Gets the next number from 0 to max - 1.
        /// </summary>
        /// <param name="max">The exclusive upper bound.</param>
        /// <returns>The number.</returns>
        public int Next(int max) => (int)(this.NextUInt() % (uint)max);

        /// <summary>
        /// Advances the state and returns it as the next number.
        /// </summary>
        /// <returns>The number.</returns>
        private uint NextUInt()
        {
            this.state ^= this.state << 13;
            this.state ^= this.state >> 17;
            this.state ^= this.state << 5;

            return this.state;
        }
    }
}
