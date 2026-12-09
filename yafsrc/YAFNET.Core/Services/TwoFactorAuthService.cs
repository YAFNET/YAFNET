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

using System;

using Google.Authenticator;

using YAF.Types.Models;

/// <summary>
/// The two factor authentication with an authenticator app (TOTP): the setup code, the secret key and the check
/// of a PIN.
/// </summary>
/// <seealso cref="YAF.Types.Interfaces.IHaveServiceLocator" />
public class TwoFactorAuthService : IHaveServiceLocator, ITwoFactorAuthService
{
    /// <summary>
    /// Initializes a new instance of the <see cref="TwoFactorAuthService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public TwoFactorAuthService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;

        this.twoFactorAuthenticator = new TwoFactorAuthenticator();
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    private readonly TwoFactorAuthenticator twoFactorAuthenticator;

    /// <summary>
    /// Creates the setup code of the authenticator app for the current user (the QR code and the manual entry key).
    /// </summary>
    /// <param name="twoFactorKey">The account secret key.</param>
    /// <returns>
    /// The setup code.
    /// </returns>
    public SetupCode GenerateSetupCode(string twoFactorKey)
    {
        return this.twoFactorAuthenticator.GenerateSetupCode(
            this.Get<BoardSettings>().Name,
            BoardContext.Current.PageUser.Email,
            twoFactorKey,
            false,
            10);
    }

    /// <summary>
    /// Given a PIN from a client, check if it is valid at the current time.
    /// </summary>
    /// <param name="twoFactorKey">Account Secret Key</param>
    /// <param name="inputCode">The PIN from the client</param>
    /// <returns><see langword="true"/> if the PIN is currently valid.</returns>
    public bool ValidatePin(string twoFactorKey, string inputCode)
    {
        return this.twoFactorAuthenticator.ValidateTwoFactorPIN(twoFactorKey, inputCode);
    }

    /// <summary>
    /// Creates a new account secret key for a user (a new GUID and the email of the user).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <returns>The account secret key.</returns>
    public string CreateAccountSecretKey(User user)
    {
        return $"{Guid.NewGuid()}+{user.Email}";
    }
}