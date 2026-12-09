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

namespace YAF.Types.Constants;

using System.Xml.Serialization;

/// <summary>
/// An URL entry of the sitemap (the <c>url</c> element).
/// </summary>
public class UrlLocation
{
    /// <summary>
    /// How often the page is likely to change (the values of the <c>changefreq</c> element).
    /// </summary>
    public enum ChangeFrequencies
    {
        /// <summary>
        /// Changes with every access.
        /// </summary>
        always,

        /// <summary>
        /// Hourly.
        /// </summary>
        hourly,

        /// <summary>
        /// Daily.
        /// </summary>
        daily,

        /// <summary>
        /// Weekly.
        /// </summary>
        weekly,

        /// <summary>
        /// Monthly.
        /// </summary>
        monthly,

        /// <summary>
        /// Yearly.
        /// </summary>
        yearly,

        /// <summary>
        /// Archived, never changes.
        /// </summary>
        never
    }

    /// <summary>
    /// Gets or sets the absolute URL of the page.
    /// </summary>
    [XmlElement("loc", Order = 1)]
    public string Url { get; set; }

    /// <summary>
    /// Gets or sets the date the page was last modified.
    /// </summary>
    [XmlElement("lastmod", Order = 2)]
    public string LastModified { get; set; }

    /// <summary>
    /// Gets or sets the change frequency.
    /// </summary>
    [XmlElement("changefreq", Order = 3)]
    public ChangeFrequencies? ChangeFrequency { get; set; }

    /// <summary>
    /// Gets or sets the priority of the page compared to the other pages (0.0 to 1.0).
    /// </summary>
    [XmlElement("priority", Order = 4)]
    public double? Priority { get; set; }

    /// <summary>
    /// Tells the XML serializer whether to write the priority.
    /// </summary>
    /// <returns>
    /// <c>true</c> if a priority is set.
    /// </returns>
    public bool ShouldSerializePriority()
    {
        return this.Priority.HasValue;
    }

    /// <summary>
    /// Tells the XML serializer whether to write the change frequency.
    /// </summary>
    /// <returns>
    /// <c>true</c> if a change frequency is set.
    /// </returns>
    public bool ShouldSerializeChangeFrequency()
    {
        return this.ChangeFrequency.HasValue;
    }
}