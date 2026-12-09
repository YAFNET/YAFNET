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
/// A class which represents the MessageReported table: a reported post, with a copy of its text.
/// </summary>
[Serializable]
public class MessageReported : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id of the reported message.
    /// </summary>
    [Alias("MessageID")]
    [Required]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the text of the post when it was (first) reported.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    public string Message { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a moderator has resolved the report.
    /// </summary>
    public bool? Resolved { get; set; }

    /// <summary>
    /// Gets or sets the id of the moderator who resolved the report.
    /// </summary>
    public int? ResolvedBy { get; set; }

    /// <summary>
    /// Gets or sets the time the report was resolved.
    /// </summary>
    public DateTime? ResolvedDate { get; set; }
}