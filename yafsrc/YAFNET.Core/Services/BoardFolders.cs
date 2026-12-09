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

namespace YAF.Core.Services;

using YAF.Types.Objects;

/// <summary>
/// The folders of the static files of the board.
/// </summary>
public class BoardFolders
{
    /// <summary>
    /// Gets the root folder of the static files of the current board: with multi board folders the static files
    /// root plus the board id, otherwise the static files root.
    /// </summary>
    public string BoardFolder =>
        BoardContext.Current.Get<BoardConfiguration>().MultiBoardFolders
            ? $"{BoardContext.Current.Get<BoardConfiguration>().StaticFilesRoot}{BoardContext.Current.Get<ControlSettings>().BoardID}/"
            : BoardContext.Current.Get<BoardConfiguration>().StaticFilesRoot;

    /// <summary>
    /// Gets the resources folder.
    /// </summary>
    /// <value>
    /// The resources folder
    /// </value>
    public string Resources => "resources";

    /// <summary>
    /// Gets the languages folder.
    /// </summary>
    /// <value>
    /// The languages folder
    /// </value>
    public string Languages => "languages";

    /// <summary>
    /// Gets the uploads folder.
    /// </summary>
    public string Uploads => $"{this.BoardFolder}uploads";

    /// <summary>
    /// Gets the images folder.
    /// </summary>
    public string Images => $"{this.BoardFolder}images";

    /// <summary>
    /// Gets the folder of the avatar images.
    /// </summary>
    public string Avatars => $"{this.BoardFolder}images/Avatars";

    /// <summary>
    /// Gets the folder of the category images.
    /// </summary>
    public string Categories => $"{this.BoardFolder}images/Categories";

    /// <summary>
    /// Gets the folder of the forum images.
    /// </summary>
    public string Forums => $"{this.BoardFolder}images/Forums";

    /// <summary>
    /// Gets the folder of the medal images.
    /// </summary>
    public string Medals => $"{this.BoardFolder}images/Medals";

    /// <summary>
    /// Gets the folder of the board logos.
    /// </summary>
    public string Logos => $"{this.BoardFolder}images/Logos";
}