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

namespace YAF.Types.Interfaces;

/// <summary>
/// A component that shows a localized text (page, tag and up to three format parameters).
/// </summary>
public interface ILocalizationSupport
{
    /// <summary>
    /// Gets or sets a value indicating whether BB code in the text is enabled.
    /// </summary>
    bool EnableBBCode { get; set; }

    /// <summary>
    /// Gets or sets the page of the text in the language file.
    /// </summary>
    string LocalizedPage { get; set; }

    /// <summary>
    /// Gets or sets the tag of the text in the language file.
    /// </summary>
    string LocalizedTag { get; set; }

    /// <summary>
    /// Gets or sets the format parameter <c>{0}</c> of the text.
    /// </summary>
    string Param0 { get; set; }

    /// <summary>
    /// Gets or sets the format parameter <c>{1}</c> of the text.
    /// </summary>
    string Param1 { get; set; }

    /// <summary>
    /// Gets or sets the format parameter <c>{2}</c> of the text.
    /// </summary>
    string Param2 { get; set; }
}