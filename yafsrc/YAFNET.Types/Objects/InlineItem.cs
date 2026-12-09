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

namespace YAF.Types.Objects;

using YAF.Types.Constants;

/// <summary>
/// An inline CSS or script block of a page, rendered by the head and scripts tag helpers.
/// </summary>
public class InlineItem
{
    /// <summary>
    /// Gets or sets the (compressed) CSS or JavaScript code.
    /// </summary>
    public string Code { get; set; }

    /// <summary>
    /// Gets or sets the unique name of the block (a block with the same name is added only once).
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the inline code type.
    /// </summary>
    public InlineType Type { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the block was already rendered into the page.
    /// </summary>
    public bool IsInjected { get; set; }
}