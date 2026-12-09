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

using System.Runtime.Serialization;
using System.Text.Json.Serialization;

/// <summary>
/// The answer of the StopForumSpam.com API: whether the user name, the email address and the IP address are listed as spammers.
/// </summary>
public class StopForumSpamResponse
{
    /// <summary>
    /// Gets or sets the success value of the API (<c>1</c> if the request succeeded).
    /// </summary>
    /// <value>
    /// The success value.
    /// </value>
    [JsonPropertyName("success")]
    public int SuccessString { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the request succeeded.
    /// </summary>
    /// <value>
    ///   <c>true</c> if the request succeeded; otherwise, <c>false</c>.
    /// </value>
    [JsonIgnore]
    public bool Success
    {
        get => this.SuccessString == 1;

        set => this.SuccessString = value ? 1 : 0;
    }

    /// <summary>
    /// Gets or sets the result for the user name.
    /// </summary>
    /// <value>
    /// The result for the user name.
    /// </value>
    [JsonPropertyName("username")]
    public UserName UserName { get; set; }

    /// <summary>
    /// Gets or sets the result for the email address.
    /// </summary>
    /// <value>
    /// The result for the email address.
    /// </value>
    [JsonPropertyName("email")]
    public Email Email { get; set; }

    /// <summary>
    /// Gets or sets the result for the IP address.
    /// </summary>
    /// <value>
    /// The result for the IP address.
    /// </value>
    [JsonPropertyName("ip")]
    public Ip IpAddress { get; set; }
}

/// <summary>
/// The StopForumSpam.com result for a user name.
/// </summary>
[DataContract(Namespace = "username")]
public class UserName
{
    /// <summary>
    /// Gets or sets how often the value was reported as spammer.
    /// </summary>
    /// <value>
    /// The number of reports.
    /// </value>
    [JsonPropertyName("frequency")]
    public int Frequency { get; set; }

    /// <summary>
    /// Gets or sets the appears value of the API (<c>1</c> if the value is listed).
    /// </summary>
    /// <value>
    /// The appears value.
    /// </value>
    [JsonPropertyName("appears")]
    public int AppearsString { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the value is listed in the StopForumSpam.com database.
    /// </summary>
    /// <value>
    ///   <c>true</c> if the value is listed; otherwise, <c>false</c>.
    /// </value>
    [JsonIgnore]
    public bool Appears
    {
        get => this.AppearsString == 1;

        set => this.AppearsString = value ? 1 : 0;
    }
}

/// <summary>
/// The StopForumSpam.com result for an email address.
/// </summary>
[DataContract(Namespace = "email")]
public class Email
{
    /// <summary>
    /// Gets or sets how often the value was reported as spammer.
    /// </summary>
    /// <value>
    /// The number of reports.
    /// </value>
    [JsonPropertyName("frequency")]
    public int Frequency { get; set; }

    /// <summary>
    /// Gets or sets the appears value of the API (<c>1</c> if the value is listed).
    /// </summary>
    /// <value>
    /// The appears value.
    /// </value>
    [JsonPropertyName("appears")]
    public int AppearsString { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the value is listed in the StopForumSpam.com database.
    /// </summary>
    /// <value>
    ///   <c>true</c> if the value is listed; otherwise, <c>false</c>.
    /// </value>
    [JsonIgnore]
    public bool Appears
    {
        get => this.AppearsString == 1;

        set => this.AppearsString = value ? 1 : 0;
    }
}

/// <summary>
/// The StopForumSpam.com result for an IP address.
/// </summary>
[DataContract(Namespace = "ip")]
public class Ip
{
    /// <summary>
    /// Gets or sets how often the value was reported as spammer.
    /// </summary>
    /// <value>
    /// The number of reports.
    /// </value>
    [JsonPropertyName("frequency")]
    public int Frequency { get; set; }

    /// <summary>
    /// Gets or sets the appears value of the API (<c>1</c> if the value is listed).
    /// </summary>
    /// <value>
    /// The appears value.
    /// </value>
    [JsonPropertyName("appears")]
    public int AppearsString { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the value is listed in the StopForumSpam.com database.
    /// </summary>
    /// <value>
    ///   <c>true</c> if the value is listed; otherwise, <c>false</c>.
    /// </value>
    [JsonIgnore]
    public bool Appears
    {
        get => this.AppearsString == 1;

        set => this.AppearsString = value ? 1 : 0;
    }
}