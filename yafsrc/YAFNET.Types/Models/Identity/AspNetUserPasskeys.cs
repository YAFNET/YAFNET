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

namespace YAF.Types.Models.Identity;

/// <summary>
/// The passkeys of the users (WebAuthn credentials of ASP.NET Core Identity): a member signs in with the
/// fingerprint, the face or the PIN of a device or a security key instead of a password.
/// </summary>
public class AspNetUserPasskeys : IEntity, IHaveID
{
    /// <summary>
    /// Gets or sets the id.
    /// </summary>
    [AutoIncrement]
    [Alias("PasskeyID")]
    public int ID { get; set; }

    /// <summary>
    /// Gets or sets the user id (no foreign key: the identity tables of an upgraded MySQL database can have another
    /// character set, the user store deletes the passkeys of a deleted user).
    /// </summary>
    [StringLength(56)]
    [Index]
    [Required]
    public string UserId { get; set; }

    /// <summary>
    /// Gets or sets the SHA-256 hash of the credential id (hex), to find the passkey of a sign-in (the credential id
    /// itself is too long for an index on every database).
    /// </summary>
    [StringLength(64)]
    [Index(Unique = true)]
    [Required]
    public string CredentialHash { get; set; }

    /// <summary>
    /// Gets or sets the credential id (base64url).
    /// </summary>
    [StringLength(2048)]
    [Required]
    public string CredentialId { get; set; }

    /// <summary>
    /// Gets or sets the name the member gave the passkey (e.g. the device).
    /// </summary>
    [StringLength(255)]
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the date the passkey was added.
    /// </summary>
    [Required]
    public DateTime Created { get; set; }

    /// <summary>
    /// Gets or sets the date of the last sign-in with the passkey.
    /// </summary>
    public DateTime? LastUsed { get; set; }

    /// <summary>
    /// Gets or sets the other data of the passkey (public key, sign count, flags, ...) as JSON.
    /// </summary>
    [CustomField(OrmLiteVariables.MaxTextUnicode)]
    [Required]
    public string Data { get; set; }
}
