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

namespace YAF.Types.Interfaces.Services;

using Google.Authenticator;

using YAF.Types.Models;

/// <summary>
/// Sets up and checks the two-factor authentication (TOTP authenticator apps).
/// </summary>
public interface ITwoFactorAuthService
{
    /// <summary>
    /// Creates the setup code (QR code and manual entry key) for the authenticator app of the current user.
    /// </summary>
    /// <param name="twoFactorKey">The account secret key.</param>
    /// <returns>
    /// The setup code.
    /// </returns>
    SetupCode GenerateSetupCode(string twoFactorKey);

    /// <summary>
    /// Given a PIN from a client, check if it is valid at the current time.
    /// </summary>
    /// <param name="twoFactorKey">Account Secret Key</param>
    /// <param name="inputCode">The PIN from the client</param>
    /// <returns><c>true</c> if the PIN is currently valid.</returns>
    bool ValidatePin(string twoFactorKey, string inputCode);

    /// <summary>
    /// Creates a new account secret key for the user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <returns>The account secret key.</returns>
    string CreateAccountSecretKey(User user);
}