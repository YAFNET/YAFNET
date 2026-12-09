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

using ServiceStack.DataAnnotations;

namespace YAF.Types.Models;

/// <summary>
/// A class which represents the BBCode table: a custom BBCode of a board.
/// </summary>
[Serializable]
public class BBCode : IEntity, IHaveBoardID, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("BBCodeID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the board id.
    /// </summary>
    [References(typeof(Board))]
    [Required]
    public int BoardID { get; set; }

    /// <summary>
    /// Gets or sets the name of the BBCode (the tag).
    /// </summary>
    [Required]
    [StringLength(255)]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the BBCode.
    /// </summary>
    [StringLength(4000)]
    public string Description { get; set; }

    /// <summary>
    /// Gets or sets the JavaScript of the toolbar button of the BBCode (saved, imported and exported, the current editors don't run it).
    /// </summary>
    [StringLength(1000)]
    public string OnClickJS { get; set; }

    /// <summary>
    /// Gets or sets the JavaScript that is added to the pages that show the BBCode.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string DisplayJS { get; set; }

    /// <summary>
    /// Gets or sets the JavaScript that is added to the pages with the editor.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string EditJS { get; set; }

    /// <summary>
    /// Gets or sets the CSS that is added to the pages that show the BBCode.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string DisplayCSS { get; set; }

    /// <summary>
    /// Gets or sets the regular expression that finds the BBCode in a post.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string SearchRegex { get; set; }

    /// <summary>
    /// Gets or sets the replacement (HTML) of the found BBCode.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string ReplaceRegex { get; set; }

    /// <summary>
    /// Gets or sets the names of the variables of the regular expressions (separated by <c>;</c>).
    /// </summary>
    [StringLength(1000)]
    public string Variables { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the BBCode is rendered by the class in <see cref="ModuleClass"/> instead of the replace regex.
    /// </summary>
    public bool? UseModule { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the BBCode has a button in the toolbar of the editor.
    /// </summary>
    public bool? UseToolbar { get; set; }

    /// <summary>
    /// Gets or sets the name of the class that renders the BBCode.
    /// </summary>
    [StringLength(255)]
    public string ModuleClass { get; set; }

    /// <summary>
    /// Gets or sets the order in which the BBCodes are applied.
    /// </summary>
    [Required]
    public int ExecOrder { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether this <see cref="BBCode"/> is selected.
    /// </summary>
    /// <value><c>true</c> if selected; otherwise, <c>false</c>.</value>
    [Ignore]
    public bool Selected { get; set; }

    /// <summary>
    /// Checks whether two BBCodes have the same definition (all columns but the id and the board id).
    /// </summary>
    /// <param name="x">The first BBCode.</param>
    /// <param name="y">The second BBCode.</param>
    /// <returns><c>true</c> if both BBCodes have the same definition.</returns>
    public static bool Equals(BBCode x, BBCode y)
    {
        return x.Name == y.Name &&
               x.Description == y.Description &&
               x.OnClickJS == y.OnClickJS &&
               x.DisplayJS == y.DisplayJS &&
               x.EditJS == y.EditJS &&
               x.DisplayCSS == y.DisplayCSS &&
               x.SearchRegex == y.SearchRegex &&
               x.ReplaceRegex == y.ReplaceRegex &&
               x.Variables == y.Variables &&
               x.UseModule == y.UseModule &&
               x.UseToolbar == y.UseToolbar &&
               x.ModuleClass == y.ModuleClass &&
               x.ExecOrder == y.ExecOrder;
    }
}