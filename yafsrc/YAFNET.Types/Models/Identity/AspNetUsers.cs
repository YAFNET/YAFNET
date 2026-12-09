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

using ServiceStack.Model;

/// <summary>
/// A class which represents the AspNetUsers table: the login data of a user (ASP.NET Core Identity) with a string id.
/// The forum data of the user is in <see cref="YAF.Types.Models.User"/>.
/// </summary>
[Serializable]
public class AspNetUsers : AspNetUsers<string>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AspNetUsers"/> class.
    /// </summary>
    public AspNetUsers()
    {
        this.Id = Guid.NewGuid().ToString();
        this.CreateDate = DateTime.Now;
        this.IsApproved = false;
        this.LastLoginDate = DateTime.Now;
        this.LastActivityDate = DateTime.Now;
        this.LastPasswordChangedDate = DateTime.Now;
        this.LastLockoutDate = DateTime.MinValue.AddYears(1902);
        this.FailedPasswordAnswerAttemptWindowStart = DateTime.MinValue.AddYears(1902);
        this.FailedPasswordAttemptWindowStart = DateTime.MinValue.AddYears(1902);
        this.Profile_Birthday = DateTime.MinValue.AddYears(1902);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AspNetUsers"/> class.
    /// </summary>
    /// <param name="name">
    /// The name.
    /// </param>
    public AspNetUsers(string name)
        : base(name)
    {
        this.Id = Guid.NewGuid().ToString();
        this.CreateDate = DateTime.Now;
        this.IsApproved = false;
        this.LastLoginDate = DateTime.Now;
        this.LastActivityDate = DateTime.Now;
        this.LastPasswordChangedDate = DateTime.Now;
        this.LastLockoutDate = DateTime.MinValue.AddYears(1902);
        this.FailedPasswordAnswerAttemptWindowStart = DateTime.MinValue.AddYears(1902);
        this.FailedPasswordAttemptWindowStart = DateTime.MinValue.AddYears(1902);
        this.Profile_Birthday = DateTime.MinValue.AddYears(1902);
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AspNetUsers"/> class.
    /// </summary>
    /// <param name="id">
    /// The id.
    /// </param>
    /// <param name="name">
    /// The name.
    /// </param>
    public AspNetUsers(string id, string name)
        : base(id, name)
    {
    }
}

/// <summary>
/// A class which represents the AspNetUsers table: the login data of a user (ASP.NET Core Identity).
/// </summary>
/// <typeparam name="TKey">
/// The type of the id.
/// </typeparam>
[Serializable]
public class AspNetUsers<TKey> : IEntity, IHasId<TKey>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AspNetUsers{TKey}"/> class.
    /// </summary>
    public AspNetUsers()
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AspNetUsers{TKey}"/> class.
    /// </summary>
    /// <param name="userName">
    /// The user name.
    /// </param>
    public AspNetUsers(string userName)
        : this()
    {
        this.UserName = userName;
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="AspNetUsers{TKey}"/> class.
    /// </summary>
    /// <param name="id">
    /// The id.
    /// </param>
    /// <param name="userName">
    /// The user name.
    /// </param>
    public AspNetUsers(TKey id, string userName)
        : this(userName)
    {
        this.Id = id;
    }

    /// <summary>
    /// Gets or sets the user id.
    /// </summary>
    [StringLength(56)]
    [Required]
    public TKey Id { get; set; }

    /// <summary>
    /// Gets or sets the user name.
    /// </summary>
    [StringLength(50)]
    [Index(Unique = true)]
    [Required]
    public string UserName { get; set; }

    /// <summary>
    /// Gets or sets the email address.
    /// </summary>
    [StringLength(100)]
    [Required]
    public virtual string Email { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the email address is confirmed.
    /// </summary>
    public virtual bool EmailConfirmed { get; set; }

    /// <summary>
    ///  Gets or sets the salted and hashed password.
    /// </summary>
    [StringLength(100)]
    public virtual string PasswordHash { get; set; }

    /// <summary>
    ///  Gets or sets a random value that changes whenever the credentials of the user change (password changed, login removed).
    /// </summary>
    [StringLength(100)]
    public virtual string SecurityStamp { get; set; }

    /// <summary>
    ///  Gets or sets the phone number.
    /// </summary>
    [StringLength(40)]
    public virtual string PhoneNumber { get; set; }

    /// <summary>
    ///  Gets or sets a value indicating whether the phone number is confirmed.
    /// </summary>
    public virtual bool PhoneNumberConfirmed { get; set; }

    /// <summary>
    ///  Gets or sets a value indicating whether the two-factor authentication is enabled.
    /// </summary>
    public virtual bool TwoFactorEnabled { get; set; }

    /// <summary>
    ///  Gets or sets the time (UTC) when the lockout ends; a time in the past means the user is not locked out.
    /// </summary>
    public virtual DateTime? LockoutEndDateUtc { get; set; }

    /// <summary>
    ///  Gets or sets a value indicating whether the user can be locked out.
    /// </summary>
    public virtual bool LockoutEnabled { get; set; }

    /// <summary>
    ///  Gets or sets the number of failed sign-ins (for the lockout).
    /// </summary>
    public virtual int AccessFailedCount { get; set; }

    /// <summary>
    /// Gets or sets the application id of the board the user belongs to.
    /// </summary>
    /// <value>The application id of the board.</value>
    public Guid ApplicationId { get; set; }

    /// <summary>
    /// Gets or sets the mobile alias (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value>The mobile alias.</value>
    public string MobileAlias { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is anonymous (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value><c>true</c> if this instance is anonymous; otherwise, <c>false</c>.</value>
    public bool IsAnonymous { get; set; }

    /// <summary>
    /// Gets or sets the last activity date (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value>The last activity date.</value>
    public DateTime? LastActivityDate { get; set; }

    /// <summary>
    /// Gets or sets the secret key of the two-factor authenticator app.
    /// </summary>
    /// <value>The secret key of the authenticator app.</value>
    public string MobilePIN { get; set; }

    /// <summary>
    /// Gets or sets the email address in lower case (for the look-up).
    /// </summary>
    /// <value>The lowered email.</value>
    public string LoweredEmail { get; set; }

    /// <summary>
    /// Gets or sets the user name in lower case (for the look-up).
    /// </summary>
    /// <value>The user name in lower case.</value>
    public string LoweredUserName { get; set; }

    /// <summary>
    /// Gets or sets the normalized user name of ASP.NET Core Identity (not stored, the forum uses <see cref="LoweredUserName"/>).
    /// </summary>
    [Ignore]
    public string NormalizedUserName { get; set; }

    /// <summary>
    /// Gets or sets the normalized email of ASP.NET Core Identity (not stored, the forum uses <see cref="LoweredEmail"/>).
    /// </summary>
    [Ignore]
    public string NormalizedEmail { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the account is approved (the email address was verified or an admin approved it).
    /// </summary>
    /// <value><c>true</c> if this instance is approved; otherwise, <c>false</c>.</value>
    public bool IsApproved { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the user is locked out (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value><c>true</c> if this instance is locked out; otherwise, <c>false</c>.</value>
    public bool IsLockedOut { get; set; }

    /// <summary>
    /// Gets or sets the time the account was created.
    /// </summary>
    /// <value>The create date.</value>
    public DateTime? CreateDate { get; set; }

    /// <summary>
    /// Gets or sets the time of the last sign-in.
    /// </summary>
    /// <value>The last login date.</value>
    public DateTime? LastLoginDate { get; set; }

    /// <summary>
    /// Gets or sets the time the password was last changed.
    /// </summary>
    /// <value>The last password changed date.</value>
    public DateTime? LastPasswordChangedDate { get; set; }

    /// <summary>
    /// Gets or sets the last lockout date (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value>The last lockout date.</value>
    public DateTime? LastLockoutDate { get; set; }

    /// <summary>
    /// Gets or sets the failed password attempt count (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value>The failed password attempt count.</value>
    public int FailedPasswordAttemptCount { get; set; }

    /// <summary>
    /// Gets or sets the failed password attempt window start (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value>The failed password attempt window start.</value>
    public DateTime? FailedPasswordAttemptWindowStart { get; set; }

    /// <summary>
    /// Gets or sets the failed password answer attempt count (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value>The failed password answer attempt count.</value>
    public int FailedPasswordAnswerAttemptCount { get; set; }

    /// <summary>
    /// Gets or sets the failed password answer attempt window start (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value>The failed password answer attempt window start.</value>
    public DateTime? FailedPasswordAnswerAttemptWindowStart { get; set; }

    /// <summary>
    /// Gets or sets the comment (from the former ASP.NET membership, not used by the forum).
    /// </summary>
    /// <value>The comment.</value>
    public string Comment { get; set; }

    /// <summary>
    /// Gets or sets the birthday.
    /// </summary>
    public DateTime? Profile_Birthday { get; set; }

    /// <summary>
    /// Gets or sets the blog URL.
    /// </summary>
    [StringLength(255)]
    public string Profile_Blog { get; set; }

    /// <summary>
    /// Gets or sets the gender (a <see cref="YAF.Types.Constants.Gender"/> value).
    /// </summary>
    public int Profile_Gender { get; set; }

    /// <summary>
    /// Gets or sets the homepage URL.
    /// </summary>
    [StringLength(255)]
    public string Profile_Homepage { get; set; }

    /// <summary>
    /// Gets or sets the interests.
    /// </summary>
    [StringLength(4000)]
    public string Profile_Interests { get; set; }

    /// <summary>
    /// Gets or sets the location.
    /// </summary>
    [StringLength(255)]
    public string Profile_Location { get; set; }

    /// <summary>
    /// Gets or sets the country code.
    /// </summary>
    [StringLength(2)]
    public string Profile_Country { get; set; }

    /// <summary>
    /// Gets or sets the region or state.
    /// </summary>
    [StringLength(255)]
    public string Profile_Region { get; set; }

    /// <summary>
    /// Gets or sets the city.
    /// </summary>
    [StringLength(255)]
    public string Profile_City { get; set; }

    /// <summary>
    /// Gets or sets the occupation.
    /// </summary>
    [StringLength(400)]
    public string Profile_Occupation { get; set; }

    /// <summary>
    /// Gets or sets the real name.
    /// </summary>
    [StringLength(255)]
    public string Profile_RealName { get; set; }
}