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
namespace YAF.Core.Identity;

using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Identity;

/// <summary>
/// The passkeys of the users (table <c>AspNetUserPasskeys</c>; a passkey is found by the SHA-256 hash of its
/// credential id, the other data of the passkey is stored as JSON).
/// </summary>
public partial class UserStore
{
    /// <summary>
    /// Adds the passkey to the user or updates it (the name, the sign count and the flags after a sign-in).
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="passkey">The passkey.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    public async Task AddOrUpdatePasskeyAsync(AspNetUsers user, UserPasskeyInfo passkey, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var hash = HashCredentialId(passkey.CredentialId);
        var repository = this.GetRepository<AspNetUserPasskeys>();
        var existing = await repository.GetSingleAsync(p => p.CredentialHash == hash && p.UserId == user.Id, cancellationToken);

        if (existing is null)
        {
            await repository.InsertAsync(
                new AspNetUserPasskeys
                    {
                        UserId = user.Id,
                        CredentialHash = hash,
                        CredentialId = Base64UrlEncode(passkey.CredentialId),
                        Name = passkey.Name,
                        Created = passkey.CreatedAt.UtcDateTime,
                        Data = PasskeyData.From(passkey)
                    },
                token: cancellationToken);

            return;
        }

        existing.Name = passkey.Name;
        existing.Data = PasskeyData.From(passkey);

        await repository.UpdateAsync(existing, token: cancellationToken);
    }

    /// <summary>
    /// Gets the passkeys of the user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The passkeys.</returns>
    public async Task<IList<UserPasskeyInfo>> GetPasskeysAsync(AspNetUsers user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var passkeys = await this.GetRepository<AspNetUserPasskeys>().GetAsync(p => p.UserId == user.Id, cancellationToken);

        return [.. passkeys.OrderBy(p => p.Created).Select(ToPasskeyInfo)];
    }

    /// <summary>
    /// Finds the user of a passkey.
    /// </summary>
    /// <param name="credentialId">The credential id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The user or null.</returns>
    public async Task<AspNetUsers> FindByPasskeyIdAsync(byte[] credentialId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var hash = HashCredentialId(credentialId);
        var passkey = await this.GetRepository<AspNetUserPasskeys>().GetSingleAsync(p => p.CredentialHash == hash, cancellationToken);

        return passkey is null
                   ? null
                   : await this.GetRepository<AspNetUsers>().GetSingleAsync(u => u.Id == passkey.UserId, cancellationToken);
    }

    /// <summary>
    /// Finds a passkey of the user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="credentialId">The credential id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The passkey or null.</returns>
    public async Task<UserPasskeyInfo> FindPasskeyAsync(AspNetUsers user, byte[] credentialId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var hash = HashCredentialId(credentialId);
        var passkey = await this.GetRepository<AspNetUserPasskeys>()
                          .GetSingleAsync(p => p.CredentialHash == hash && p.UserId == user.Id, cancellationToken);

        return passkey is null ? null : ToPasskeyInfo(passkey);
    }

    /// <summary>
    /// Removes a passkey of the user.
    /// </summary>
    /// <param name="user">The user.</param>
    /// <param name="credentialId">The credential id.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
    public Task RemovePasskeyAsync(AspNetUsers user, byte[] credentialId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var hash = HashCredentialId(credentialId);

        return this.GetRepository<AspNetUserPasskeys>().DeleteAsync(p => p.CredentialHash == hash && p.UserId == user.Id, token: cancellationToken);
    }

    /// <summary>
    /// Gets the SHA-256 hash of a credential id (hex, lower case).
    /// </summary>
    /// <param name="credentialId">The credential id.</param>
    /// <returns>The hash.</returns>
    public static string HashCredentialId(byte[] credentialId)
    {
        return Convert.ToHexStringLower(SHA256.HashData(credentialId));
    }

    /// <summary>
    /// Encodes bytes as base64url (no padding), the encoding of credential ids in WebAuthn.
    /// </summary>
    /// <param name="bytes">The bytes.</param>
    /// <returns>The base64url text.</returns>
    public static string Base64UrlEncode(byte[] bytes)
    {
        return System.Buffers.Text.Base64Url.EncodeToString(bytes);
    }

    private static UserPasskeyInfo ToPasskeyInfo(AspNetUserPasskeys row)
    {
        var data = JsonSerializer.Deserialize<PasskeyData>(row.Data);

        return new UserPasskeyInfo(
                   System.Buffers.Text.Base64Url.DecodeFromChars(row.CredentialId),
                   data.PublicKey,
                   new DateTimeOffset(DateTime.SpecifyKind(row.Created, DateTimeKind.Utc)),
                   data.SignCount,
                   data.Transports,
                   data.IsUserVerified,
                   data.IsBackupEligible,
                   data.IsBackedUp,
                   data.AttestationObject,
                   data.ClientDataJson)
                   {
                       Name = row.Name
                   };
    }

    /// <summary>
    /// The data of a passkey that is stored as JSON.
    /// </summary>
    private sealed class PasskeyData
    {
        public byte[] PublicKey { get; init; }

        public uint SignCount { get; init; }

        public string[] Transports { get; init; }

        public bool IsUserVerified { get; init; }

        public bool IsBackupEligible { get; init; }

        public bool IsBackedUp { get; init; }

        public byte[] AttestationObject { get; init; }

        public byte[] ClientDataJson { get; init; }

        public static string From(UserPasskeyInfo passkey)
        {
            return JsonSerializer.Serialize(
                new PasskeyData
                    {
                        PublicKey = passkey.PublicKey,
                        SignCount = passkey.SignCount,
                        Transports = passkey.Transports,
                        IsUserVerified = passkey.IsUserVerified,
                        IsBackupEligible = passkey.IsBackupEligible,
                        IsBackedUp = passkey.IsBackedUp,
                        AttestationObject = passkey.AttestationObject,
                        ClientDataJson = passkey.ClientDataJson
                    });
        }
    }
}
