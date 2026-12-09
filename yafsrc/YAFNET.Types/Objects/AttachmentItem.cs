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

/// <summary>
/// An attachment in the attachment list of the editor (or an image in the album list), returned by the api.
/// </summary>
public class AttachmentItem
{
    /// <summary>
    /// Gets or sets the name of the file.
    /// </summary>
    /// <value>
    /// The name of the file.
    /// </value>
    public string FileName { get; set; }

    /// <summary>
    /// Gets or sets the JavaScript code that runs when the item is clicked (e.g. inserts the attachment into the editor).
    /// </summary>
    /// <value>
    /// The JavaScript code of the click handler.
    /// </value>
    public string OnClick { get; set; }

    /// <summary>
    /// Gets or sets the URL of the image for the preview (only set for images).
    /// </summary>
    /// <value>
    /// The URL of the image.
    /// </value>
    public string DataURL { get; set; }

    /// <summary>
    /// Gets or sets the HTML of the item: the icon (or image) and the description.
    /// </summary>
    /// <value>
    /// The HTML of the icon and the description.
    /// </value>
    public string IconImage { get; set; }
}