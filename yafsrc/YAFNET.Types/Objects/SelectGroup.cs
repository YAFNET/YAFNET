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

using System.Collections.Generic;
using System.Runtime.Serialization;

/// <summary>
/// A group of options of a select box (e.g. a category with its forums), returned by the api.
/// </summary>
[DataContract]
public class SelectGroup
{
    /// <summary>
    /// Gets or sets the id of the group.
    /// </summary>
    /// <value>
    /// The id.
    /// </value>
    [DataMember]
    public int id { get; set; }

    /// <summary>
    /// Gets or sets the text of the group.
    /// </summary>
    /// <value>
    /// The text.
    /// </value>
    [DataMember]
    public string text { get; set; }

    /// <summary>
    /// Gets or sets the options of the group.
    /// </summary>
    /// <value>
    /// The options.
    /// </value>
    [DataMember]
    public List<SelectOptions> children { get; set; }
}