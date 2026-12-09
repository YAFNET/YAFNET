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

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the Admin &gt; Edit BB Code page (a BB code extension).
/// </summary>
public class EditBBCodeInputModel
{
    /// <summary>
    /// Gets or sets the id of the BB code (<c>0</c> for a new BB code).
    /// </summary>
    public int BBCodeId { get; set; }

    /// <summary>
    /// Gets or sets the name of the BB code (the tag without brackets).
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the order in which the BB code extensions are executed (lowest first).
    /// </summary>
    public int ExecOrder { get; set; }

    /// <summary>
    /// Gets or sets the description of the BB code for the users.
    /// </summary>
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the JavaScript that runs when the editor button of the BB code is clicked.
    /// </summary>
    public string OnClickJS { get; set; }

    /// <summary>
    /// Gets or sets the JavaScript that helps to display the BB code.
    /// </summary>
    public string DisplayJS { get; set; }

    /// <summary>
    /// Gets or sets the JavaScript that changes the editor (<c>{editorid}</c> is replaced with the id of the editor).
    /// </summary>
    public string EditJS { get; set; }

    /// <summary>
    /// Gets or sets the CSS that helps to display the BB code.
    /// </summary>
    public string DisplayCSS { get; set; }

    /// <summary>
    /// Gets or sets the regular expression that finds the BB code.
    /// </summary>
    public string SearchRegEx { get; set; }

    /// <summary>
    /// Gets or sets the regular expression that replaces the found BB code.
    /// </summary>
    public string ReplaceRegEx { get; set; }

    /// <summary>
    /// Gets or sets the variables of the replacement, separated by <c>;</c>.
    /// </summary>
    public string Variables { get; set; }

    /// <summary>
    /// Gets or sets the full class name of the server-side module that renders the BB code.
    /// </summary>
    public string ModuleClass { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the server-side module (<see cref="ModuleClass"/>) is used instead of <see cref="ReplaceRegEx"/>.
    /// </summary>
    public bool UseModule { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the BB code has a button in the toolbar of the editor.
    /// </summary>
    public bool UseToolbar { get; set; }
}