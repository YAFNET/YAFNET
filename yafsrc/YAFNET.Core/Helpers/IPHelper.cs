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

namespace YAF.Core.Helpers;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Net.Sockets;

using Microsoft.Extensions.Logging;

/// <summary>
///     Gets the IP address of the client and checks IP addresses against bans and reserved networks.
/// </summary>
public static class IPHelper
{
    /// <summary>
    /// The non routable IP v4 networks.
    /// </summary>
    private readonly static List<string> NonRoutableIPv4Networks = [
        "10.0.0.0/8",
        "172.16.0.0/12",
        "192.168.0.0/16",
        "169.254.0.0/16",
        "127.0.0.0/8",
        "0.0.0.0/8"
    ];

    /// <summary>
    /// The non routable IP v6 networks.
    /// </summary>
    private readonly static List<string> NonRoutableIPv6Networks = [
        "::/128",
        "::1/128",
        "2001:db8::/32",
        "fc00::/7",
        "::ffff:0:0/96"
    ];

    private readonly static char[] separator = ['/'];

    /// <summary>
    /// Resolves the address or host name (DNS) and prefers the IPv4 address - falls back to IPv6, then localhost.
    /// A ban mask with <c>*</c> is returned as it is.
    /// </summary>
    /// <param name="inputIpAddress">The input IP Address.</param>
    /// <returns>
    /// IPv4 address if found, else IPv6 address, else localhost; an empty string if it can't be resolved.
    /// </returns>
    public static string GetIpAddressAsString(string inputIpAddress)
    {
        var ipAddressAsString = string.Empty;

        // don't resolve ip regex
        if (inputIpAddress.IsSet() && inputIpAddress.ToLower().Contains('*'))
        {
            return inputIpAddress;
        }

        try
        {
            var hostAddresses = Dns.GetHostAddresses(inputIpAddress);
            // attempt to find IPv4 address from input IP - may fail because IPv6 does not map to IPv4 under most circumstances
            var address =
                Array.Find(hostAddresses,
                    ipAddress => ipAddress.AddressFamily == AddressFamily.InterNetwork);

            if (address != null)
            {
                return address.ToString();
            }

            // return IPv6 if IPv4 not found
            address = Array.Find(hostAddresses, ipAddress => ipAddress.AddressFamily == AddressFamily.InterNetworkV6);

            return address != null ? address.ToString() : "127.0.0.1";
        }
        catch (Exception ex)
        {
            BoardContext.Current.Get<ILogger<IPAddress>>().Error(ex, "Exception in GetIpAddressAsString");
        }

        return ipAddressAsString;
    }

    /// <param name="httpRequest">The HTTP request.</param>
    extension(HttpRequest httpRequest)
    {
        /// <summary>
        /// Gets the IP address of the client of the request, see the extension of <see cref="HttpContext"/>.
        /// </summary>
        /// <returns>
        /// Client IP
        /// </returns>
        /// <see href="http://wiki.nginx.org/HttpRealipModule"/>
        /// <see href="http://en.wikipedia.org/wiki/X-Forwarded-For"/>
        /// <see href="http://dev.opera.com/articles/view/opera-mini-request-headers/#x-forwarded-for"/>
        public string GetUserRealIPAddress()
        {
            ArgumentNullException.ThrowIfNull(httpRequest);

            return httpRequest.HttpContext.GetUserRealIPAddress();
        }
    }

    /// <param name="httpContext">The HTTP context.</param>
    extension(HttpContext httpContext)
    {
        /// <summary>
        /// Gets the IP address of the client: the remote address of the connection (the forwarded headers
        /// middleware sets it from X-Forwarded-For for trusted proxies), or the X-Real-IP header when the request
        /// comes from a trusted proxy (see <see cref="ForwardedHeadersHelper.IsTrustedProxy"/>).
        /// </summary>
        /// <returns>
        /// The client IP address (an IPv4 address mapped to IPv6 as IPv4), an empty string if it is unknown.
        /// </returns>
        /// <see href="http://wiki.nginx.org/HttpRealipModule"/>
        /// <see href="http://en.wikipedia.org/wiki/X-Forwarded-For"/>
        /// <see href="http://dev.opera.com/articles/view/opera-mini-request-headers/#x-forwarded-for"/>
        public string GetUserRealIPAddress()
        {
            ArgumentNullException.ThrowIfNull(httpContext);

            // the forwarded headers middleware already set the client address of requests of trusted proxies
            // (X-Forwarded-For), the headers of other clients are ignored: they could send any address
            var remoteAddress = httpContext.Connection.RemoteIpAddress;

            if (remoteAddress is { IsIPv4MappedToIPv6: true })
            {
                remoteAddress = remoteAddress.MapToIPv4();
            }

            // proxies that only send X-Real-IP (e.g. nginx), also only trusted ones
            var realIp = httpContext.Request.Headers["X-Real-IP"].ToString();

            if (realIp.IsSet() && ForwardedHeadersHelper.IsTrustedProxy(remoteAddress)
                               && IPAddress.TryParse(
                                   realIp.Split(',', StringSplitOptions.TrimEntries).LastOrDefault() ?? string.Empty,
                                   out var realIpAddress))
            {
                return realIpAddress.ToString();
            }

            return remoteAddress?.ToString() ?? string.Empty;
        }
    }

    /// <summary>
    /// Checks whether an IP address matches a ban: the same address, or an IPv4 mask whose <c>*</c> parts match
    /// any value (e.g. 192.168.1.*). Invalid masks never match.
    /// </summary>
    /// <param name="ban">
    /// Banned IP or mask
    /// </param>
    /// <param name="chk">
    /// IP to Check
    /// </param>
    /// <returns>
    /// true if it's banned
    /// </returns>
    public static bool IsBanned(string ban, string chk)
    {
        ArgumentNullException.ThrowIfNull(ban);
        ArgumentNullException.ThrowIfNull(chk);

        var bannedIp = ban.Trim();
        var ip = chk.Trim();

        if (ip == "::1")
        {
            ip = "127.0.0.1";
        }

        if (bannedIp == "::1")
        {
            bannedIp = "127.0.0.1";
        }

        // masks are compared exactly (a wildcard * matches one part of an ipv4 address), invalid masks never match
        if (bannedIp.Contains('*'))
        {
            return TryGetIpV4Parts(ip, out var ipParts) && IsValidIpV4Mask(bannedIp)
                                                       && bannedIp.Split('.').Select((part, index) => part == "*" || part == ipParts[index])
                                                           .All(match => match);
        }

        return TryParseExact(bannedIp, out var banned) && TryParseExact(ip, out var address)
                                                       && Normalize(banned).Equals(Normalize(address));
    }

    /// <summary>
    /// Checks if the value is a valid ip address (v4 or v6) or ipv4 mask with * parts (e.g. 192.168.1.*).
    /// </summary>
    /// <param name="mask">The mask.</param>
    /// <returns>Returns if the mask can be used to ban ip addresses.</returns>
    public static bool IsValidBanMask(string mask)
    {
        if (mask.IsNotSet())
        {
            return false;
        }

        mask = mask.Trim();

        return mask.Contains('*') ? IsValidIpV4Mask(mask) : TryParseExact(mask, out _);
    }

    private static bool IsValidIpV4Mask(string mask)
    {
        var parts = mask.Split('.');

        return parts.Length == 4 && parts.All(part => part == "*" || byte.TryParse(part, out _));
    }

    private static bool TryGetIpV4Parts(string ip, out string[] parts)
    {
        parts = null;

        if (!TryParseExact(ip, out var address))
        {
            return false;
        }

        address = Normalize(address);

        if (address.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            return false;
        }

        parts = address.ToString().Split('.');
        return true;
    }

    /// <summary>
    /// Parses only complete addresses (IPAddress.TryParse also accepts e.g. "1.2.3" as 1.2.0.3).
    /// </summary>
    private static bool TryParseExact(string value, out IPAddress address)
    {
        address = null;

        if (value.IsNotSet())
        {
            return false;
        }

        if (!value.Contains(':') && value.Split('.').Length != 4)
        {
            return false;
        }

        return IPAddress.TryParse(value, out address);
    }

    private static IPAddress Normalize(IPAddress address)
    {
        return address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
    }

    /// <summary>
    /// Converts a bit array to bytes (the first bit is the lowest bit of the first byte).
    /// </summary>
    /// <param name="bitArray">The bit array.</param>
    /// <returns>Returns the byte array</returns>
    private static byte[] ConvertToByteArray(BitArray bitArray)
    {
        // pack (in this case, using the first bool as the lsb - if you want
        // the first bool as the msb, reverse things ;-p)
        var bytes = (bitArray.Length + 7) / 8;
        var arr2 = new byte[bytes];
        var bitIndex = 0;
        var byteIndex = 0;

        for (var i = 0; i < bitArray.Length; i++)
        {
            if (bitArray[i])
            {
                arr2[byteIndex] |= (byte)(1 << bitIndex);
            }

            bitIndex++;

#pragma warning disable S2583 // Conditionally executed code should be reachable
            if (bitIndex != 8)
            {
                continue;
            }
#pragma warning restore S2583 // Conditionally executed code should be reachable

            bitIndex = 0;
            byteIndex++;
        }

        return arr2;
    }

    /// <summary>
    /// Checks whether the address is in a network.
    /// </summary>
    /// <param name="ipAddressBytes">The ip address bytes.</param>
    /// <param name="reservedIpAddress">The network in CIDR notation (e.g. <c>10.0.0.0/8</c>).</param>
    /// <returns>
    /// <see langword="true"/> if the address is in the network.
    /// </returns>
    /// <see href="http://stackoverflow.com/questions/8230728/is-there-a-function-that-can-take-an-ipaddress-as-string-and-tell-me-if-its-a-no"/>
    private static bool IsIpAddressInRange(byte[] ipAddressBytes, string reservedIpAddress)
    {
        if (reservedIpAddress.IsNotSet())
        {
            return false;
        }

        if (ipAddressBytes == null)
        {
            return false;
        }

        var ipAddressSplit = reservedIpAddress.Split(separator, StringSplitOptions.RemoveEmptyEntries);

        if (ipAddressSplit.Length != 2)
        {
            return false;
        }

        var ipAddressRange = ipAddressSplit[0];

        if (!IPAddress.TryParse(ipAddressRange, out var ipAddress))
        {
            return false;
        }

        var ipBytes = ipAddress.GetAddressBytes();
        if (!int.TryParse(ipAddressSplit[1], out var bits))
        {
            bits = 0;
        }

        byte[] maskBytes = null;

        switch (ipAddress.AddressFamily)
        {
            case AddressFamily.InterNetwork:
            {
                var mask = ~(uint.MaxValue >> bits);
                maskBytes = [.. BitConverter.GetBytes(mask)];

                Array.Reverse(maskBytes);
            }

                break;
            case AddressFamily.InterNetworkV6:
            {
                var bitArray = new BitArray(128, false);
                ShiftRight(bitArray, bits, true);
                maskBytes = [.. ConvertToByteArray(bitArray)];

                Array.Reverse(maskBytes);
            }

                break;
        }

        var result = true;
        for (var i = 0; i < ipBytes.Length; i++)
        {
            result &= (byte)(ipAddressBytes[i] & maskBytes[i]) == ipBytes[i];
        }

        return result;
    }

    /// <summary>
    /// Checks whether the IP address is routable (not in a private, loopback or other reserved network).
    /// </summary>
    /// <param name="ipAddress">
    /// The ip address.
    /// </param>
    /// <returns>
    /// <see langword="true"/> if the address is a public IPv4 or IPv6 address.
    /// </returns>
    public static bool IsRoutable(this IPAddress ipAddress)
    {
        ArgumentNullException.ThrowIfNull(ipAddress);

        // Reference: http://en.wikipedia.org/wiki/Reserved_IP_addresses
        var ipAddressBytes = ipAddress.GetAddressBytes();

        return ipAddress.AddressFamily switch
            {
                AddressFamily.InterNetwork => !NonRoutableIPv4Networks.Exists(
                                                  network => IsIpAddressInRange(ipAddressBytes, network)),
                AddressFamily.InterNetworkV6 => !NonRoutableIPv6Networks.Exists(
                                                    network => IsIpAddressInRange(ipAddressBytes, network)),
                _ => false
            };
    }

    /// <summary>
    /// Shifts the bits of the array to lower indexes and fills the freed bits at the end.
    /// </summary>
    /// <param name="bitArray">The bit array.</param>
    /// <param name="shiftN">The number of bits to shift.</param>
    /// <param name="fillValue">The value of the freed bits.</param>
    private static void ShiftRight(BitArray bitArray, int shiftN, bool fillValue)
    {
        for (var i = shiftN; i < bitArray.Count; i++)
        {
            bitArray[i - shiftN] = bitArray[i];
        }

        for (var index = bitArray.Count - shiftN; index < bitArray.Count; index++)
        {
            bitArray[index] = fillValue;
        }
    }
}