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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

/// <summary>
/// Makes an uploaded SVG image safe: the image is built again from the elements and attributes of drawings only
/// (an allowlist). Scripts, event attributes (onload...), links to other files or to javascript:, HTML in a
/// foreignObject, animations, comments, processing instructions and the DTD (entities) are left out.
/// </summary>
public static partial class SvgSanitizer
{
    /// <summary>
    /// The SVG namespace.
    /// </summary>
    private static readonly XNamespace Svg = "http://www.w3.org/2000/svg";

    /// <summary>
    /// The XLink namespace (xlink:href).
    /// </summary>
    private static readonly XNamespace XLink = "http://www.w3.org/1999/xlink";

    /// <summary>
    /// The elements that are kept (no script, foreignObject, animate, set, a, iframe...).
    /// </summary>
    private static readonly HashSet<string> Elements = new(StringComparer.Ordinal)
    {
        "svg", "g", "defs", "title", "desc", "symbol", "use", "path", "rect", "circle", "ellipse", "line",
        "polyline", "polygon", "text", "tspan", "textPath", "linearGradient", "radialGradient", "stop", "clipPath",
        "mask", "pattern", "image", "marker", "style", "switch", "filter", "feBlend", "feColorMatrix",
        "feComponentTransfer", "feComposite", "feConvolveMatrix", "feDiffuseLighting", "feDisplacementMap",
        "feDistantLight", "feDropShadow", "feFlood", "feFuncA", "feFuncB", "feFuncG", "feFuncR",
        "feGaussianBlur", "feMerge", "feMergeNode", "feMorphology", "feOffset", "fePointLight",
        "feSpecularLighting", "feSpotLight", "feTile", "feTurbulence"
    };

    /// <summary>
    /// The attributes that are kept (no event attributes, no href except the checked ones).
    /// </summary>
    private static readonly HashSet<string> Attributes = new(StringComparer.Ordinal)
    {
        "id", "class", "style", "x", "y", "x1", "y1", "x2", "y2", "cx", "cy", "r", "rx", "ry", "fx", "fy", "fr",
        "width", "height", "d", "points", "pathLength", "transform", "viewBox", "preserveAspectRatio", "version",
        "fill", "fill-opacity", "fill-rule", "stroke", "stroke-width", "stroke-linecap", "stroke-linejoin",
        "stroke-miterlimit", "stroke-dasharray", "stroke-dashoffset", "stroke-opacity", "opacity", "clip-path",
        "clip-rule", "mask", "filter", "color", "display", "visibility", "overflow", "paint-order",
        "vector-effect", "shape-rendering", "image-rendering", "text-rendering", "color-interpolation",
        "color-interpolation-filters", "mix-blend-mode", "isolation", "font-family", "font-size",
        "font-size-adjust", "font-weight", "font-style", "font-variant", "font-stretch", "text-anchor",
        "dominant-baseline", "alignment-baseline", "baseline-shift", "letter-spacing", "word-spacing",
        "text-decoration", "writing-mode", "direction", "unicode-bidi", "dx", "dy", "rotate", "textLength",
        "lengthAdjust", "startOffset", "method", "spacing", "side", "offset", "stop-color", "stop-opacity",
        "gradientUnits", "gradientTransform", "spreadMethod", "patternUnits", "patternContentUnits",
        "patternTransform", "clipPathUnits", "maskUnits", "maskContentUnits", "markerWidth", "markerHeight",
        "markerUnits", "refX", "refY", "orient", "marker-start", "marker-mid", "marker-end", "filterUnits",
        "primitiveUnits", "in", "in2", "result", "stdDeviation", "mode", "operator", "k1", "k2", "k3", "k4",
        "values", "type", "tableValues", "slope", "intercept", "amplitude", "exponent", "flood-color",
        "flood-opacity", "lighting-color", "radius", "scale", "xChannelSelector", "yChannelSelector",
        "baseFrequency", "numOctaves", "seed", "stitchTiles", "order", "kernelMatrix", "divisor", "bias",
        "targetX", "targetY", "edgeMode", "preserveAlpha", "surfaceScale", "diffuseConstant",
        "specularConstant", "specularExponent", "azimuth", "elevation", "z", "pointsAtX", "pointsAtY",
        "pointsAtZ", "limitingConeAngle", "requiredFeatures", "requiredExtensions", "systemLanguage"
    };

    /// <summary>
    /// The elements with a link (href) to another element of the image.
    /// </summary>
    private static readonly HashSet<string> LinkElements = new(StringComparer.Ordinal)
    {
        "use", "image", "linearGradient", "radialGradient", "pattern", "textPath", "filter"
    };

    /// <summary>
    /// Sanitizes an SVG image.
    /// </summary>
    /// <param name="data">The file.</param>
    /// <param name="svg">The safe SVG image (UTF-8).</param>
    /// <returns>False if the file is no SVG image.</returns>
    public static bool TrySanitize(byte[] data, out byte[] svg)
    {
        ArgumentNullException.ThrowIfNull(data);

        svg = [];

        XDocument document;

        var settings = new XmlReaderSettings
                       {
                           // a DOCTYPE (e.g. of Illustrator) is skipped, its entities are never expanded
                           DtdProcessing = DtdProcessing.Ignore,
                           XmlResolver = null,
                           MaxCharactersInDocument = 20_000_000,
                           IgnoreComments = true,
                           IgnoreProcessingInstructions = true
                       };

        try
        {
            using var reader = XmlReader.Create(new MemoryStream(data), settings);

            document = XDocument.Load(reader);
        }
        catch (XmlException)
        {
            return false;
        }

        if (document.Root is null || document.Root.Name != Svg + "svg")
        {
            return false;
        }

        var root = CleanElement(document.Root);

        root.SetAttributeValue(XNamespace.Xmlns + "xlink", XLink.NamespaceName);

        using var output = new MemoryStream();

        using (var writer = XmlWriter.Create(
                   output,
                   new XmlWriterSettings { Encoding = new System.Text.UTF8Encoding(false), Indent = false }))
        {
            new XDocument(new XDeclaration("1.0", "utf-8", null), root).Save(writer);
        }

        svg = output.ToArray();

        return true;
    }

    /// <summary>
    /// Builds an element again with its allowed attributes and children.
    /// </summary>
    /// <param name="element">The element of the uploaded image.</param>
    /// <returns>The clean element.</returns>
    private static XElement CleanElement(XElement element)
    {
        var name = element.Name.LocalName;
        var clean = new XElement(Svg + name);

        foreach (var attribute in element.Attributes())
        {
            if (attribute.IsNamespaceDeclaration)
            {
                continue;
            }

            var attributeName = attribute.Name;
            var value = attribute.Value;

            // links only to elements of the image (#id) or embedded images
            if (attributeName.LocalName == "href"
                && (attributeName.Namespace == XNamespace.None || attributeName.Namespace == XLink))
            {
                if (LinkElements.Contains(name) && IsSafeLink(value, name == "image"))
                {
                    clean.SetAttributeValue(XLink + "href", value);
                }

                continue;
            }

            if (attributeName == XNamespace.Xml + "space")
            {
                clean.SetAttributeValue(attributeName, value);
                continue;
            }

            if (attributeName.Namespace != XNamespace.None || !Attributes.Contains(attributeName.LocalName)
                                                             || !IsSafeValue(value))
            {
                continue;
            }

            clean.SetAttributeValue(attributeName, value);
        }

        foreach (var node in element.Nodes())
        {
            switch (node)
            {
                case XElement child when child.Name.Namespace == Svg && Elements.Contains(child.Name.LocalName):
                    clean.Add(CleanElement(child));
                    break;
                case XText text when name == "style":
                    if (IsSafeValue(text.Value))
                    {
                        clean.Add(new XText(text.Value));
                    }

                    break;
                case XText text:
                    clean.Add(new XText(text.Value));
                    break;
            }
        }

        return clean;
    }

    /// <summary>
    /// Checks whether a link points to an element of the image or (for an image element) is an embedded PNG,
    /// JPEG, GIF or WebP image.
    /// </summary>
    /// <param name="value">The link (href).</param>
    /// <param name="image">Whether the link is the link of an image element.</param>
    /// <returns><see langword="true"/> if the link can be kept.</returns>
    private static bool IsSafeLink(string value, bool image)
    {
        var link = value.Trim();

        return link.StartsWith('#') && !link.Contains('(')
               || image && EmbeddedImage().IsMatch(link);
    }

    /// <summary>
    /// Checks whether a value (attribute, style attribute or style element) is without links to other files,
    /// javascript: and css that loads other files (@import) or runs code (expression, behavior).
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns><see langword="true"/> if the value can be kept.</returns>
    private static bool IsSafeValue(string value)
    {
        var lower = value.ToLowerInvariant();

        if (lower.Contains("javascript:") || lower.Contains("@import") || lower.Contains("expression(")
            || lower.Contains("behavior") || lower.Contains("-moz-binding") || lower.Contains('\\')
            || lower.Contains("<"))
        {
            return false;
        }

        // all url(...) point to an element of the image
        return CssUrl().Matches(lower)
            .All(match => match.Groups["url"].Value.Trim().TrimStart('\'', '"').StartsWith('#'));
    }

    /// <summary>
    /// An embedded image.
    /// </summary>
    [GeneratedRegex(@"^data:image/(png|jpeg|gif|webp);base64,[A-Za-z0-9+/=\s]+$")]
    private static partial Regex EmbeddedImage();

    /// <summary>
    /// The urls of css.
    /// </summary>
    [GeneratedRegex(@"url\s*\((?<url>[^)]*)\)")]
    private static partial Regex CssUrl();
}
