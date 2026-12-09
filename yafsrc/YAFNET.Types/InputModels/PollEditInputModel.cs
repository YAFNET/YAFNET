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

using Microsoft.AspNetCore.Mvc;

using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

using YAF.Types.Models;

namespace YAF.Types.InputModels;

/// <summary>
/// The input of the Poll Edit page.
/// </summary>
public class PollEditInputModel
{
    /// <summary>
    /// Gets or sets a value indicating whether the results are hidden until the poll expires.
    /// </summary>
    public bool IsClosedBoundCheckBox { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether users can vote for more than one choice.
    /// </summary>
    public bool AllowMultipleChoicesCheckBox { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the names of the voters are shown.
    /// </summary>
    public bool ShowVotersCheckBox { get; set; }

    /// <summary>
    /// Gets or sets the question of the poll.
    /// </summary>
    [BindProperty, MaxLength(255)]
    public string Question { get; set; }

    /// <summary>
    /// Gets or sets the URL of an image for the question.
    /// </summary>
    [BindProperty, MaxLength(255)]
    public string QuestionObjectPath { get; set; }

    /// <summary>
    /// Gets or sets the days the poll runs (empty: it never expires).
    /// </summary>
    [BindProperty, MaxLength(10)]
    public string PollExpire { get; set; }

    /// <summary>
    /// Gets or sets the choices of the poll.
    /// </summary>
    public List<Choice> Choices { get; set; }
}