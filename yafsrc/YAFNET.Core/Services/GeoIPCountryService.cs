/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2026 Ingo Herbote
 * https://www.yetanotherforum.net/
 *
 * Licensed under the Apache License, Version 2.0 (the "License");
 * you may not use this file except in compliance with the License.
 * See the NOTICE file distributed with this work for additional
 * information regarding copyright ownership.
 * You may obtain a copy of the License at
 *
 *     https://www.apache.org/licenses/LICENSE-2.0
 *
 * Unless required by applicable law or agreed to in writing, software
 * distributed under the License is distributed on an "AS IS" BASIS,
 * WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
 * See the License for the specific language governing permissions and
 * limitations under the License.
 */

namespace YAF.Core.Services;

using System;
using System.Globalization;
using System.IO;
using System.Net;

using Microsoft.AspNetCore.Hosting;

using YAF.Types.Objects;

/// <summary>
/// Gets the country of an IP address from the file <c>GeoIP.dat</c> in the web root, a country database for IPv6 in the
/// GeoIP Legacy format (the IPv4 addresses are stored as <c>::ffff:a.b.c.d</c>).
/// </summary>
/// <remarks>
/// The file is a binary tree: a node has two records (for the next bit 0 and 1 of the address) of three bytes (little endian).
/// A record is the number of the next node, or from <see cref="FirstCountry"/> on the number of a country.
/// </remarks>
public class GeoIpCountryService : IGeoIpCountryService, IHaveServiceLocator
{
    /// <summary>
    /// The name of the database file.
    /// </summary>
    private const string FileName = "GeoIP.dat";

    /// <summary>
    /// The size of a record in bytes.
    /// </summary>
    private const int RecordSize = 3;

    /// <summary>
    /// The records from this value on are countries, the lower ones are nodes.
    /// </summary>
    private const int FirstCountry = 0xFFFF00;

    /// <summary>
    /// The code of an address without a country.
    /// </summary>
    private const string UnknownCode = "--";

    /// <summary>
    /// The country codes in the order of their numbers in the database.
    /// </summary>
    private static readonly string[] Codes =
        """
        -- AP EU AD AE AF AG AI AL AM CW AO AQ AR AS AT AU AW AZ BA
        BB BD BE BF BG BH BI BJ BM BN BO BR BS BT BV BW BY BZ CA CC
        CD CF CG CH CI CK CL CM CN CO CR CU CV CX CY CZ DE DJ DK DM
        DO DZ EC EE EG EH ER ES ET FI FJ FK FM FO FR SX GA GB GD GE
        GF GH GI GL GM GN GP GQ GR GS GT GU GW GY HK HM HN HR HT HU
        ID IE IL IN IO IQ IR IS IT JM JO JP KE KG KH KI KM KN KP KR
        KW KY KZ LA LB LC LI LK LR LS LT LU LV LY MA MC MD MG MH MK
        ML MM MN MO MP MQ MR MS MT MU MV MW MX MY MZ NA NC NE NF NG
        NI NL NO NP NR NU NZ OM PA PE PF PG PH PK PL PM PN PR PS PT
        PW PY QA RE RO RU RW SA SB SC SD SE SG SH SI SJ SK SL SM SN
        SO SR ST SV SY SZ TC TD TF TG TH TJ TK TM TN TO TL TR TT TV
        TW TZ UA UG UM US UY UZ VA VC VE VG VI VN VU WF WS YE YT RS
        ZA ZM ME ZW A1 A2 O1 AX GG IM JE BL MF BQ SS
        """.Split([' ', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries);

    /// <summary>
    /// Initializes a new instance of the <see cref="GeoIpCountryService"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    public GeoIpCountryService(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the service locator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets the path of the database file.
    /// </summary>
    private string FilePath => Path.Combine(this.Get<IWebHostEnvironment>().WebRootPath, FileName);

    /// <inheritdoc />
    public bool DatabaseExists()
    {
        return this.Get<IDataCache>().GetOrSet(Constants.Cache.GeoIpDataCheck, () => File.Exists(this.FilePath));
    }

    /// <inheritdoc />
    public GeoIpData GetCountry(string ipAddress)
    {
        return this.GetCountry(IPAddress.TryParse(ipAddress, out var address) ? address : null);
    }

    /// <inheritdoc />
    public GeoIpData GetCountry(IPAddress ipAddress)
    {
        var code = ipAddress is null ? UnknownCode : FindCode(this.LoadDatabase(), ipAddress);

        return new GeoIpData { CountryCode = code, CountryName = GetName(code) };
    }

    /// <summary>
    /// Follows the bits of the address through the tree until a country is found.
    /// </summary>
    /// <param name="database">The content of the database file.</param>
    /// <param name="ipAddress">The IP address.</param>
    /// <returns>The country code, <c>--</c> if the address has no country or the database is empty or damaged.</returns>
    private static string FindCode(ReadOnlySpan<byte> database, IPAddress ipAddress)
    {
        var address = ipAddress.MapToIPv6().GetAddressBytes();
        var node = 0;

        for (var bit = 0; bit < address.Length * 8; bit++)
        {
            var branch = (address[bit / 8] >> (7 - (bit % 8))) & 1;
            var offset = ((node * 2) + branch) * RecordSize;

            if (offset + RecordSize > database.Length)
            {
                return UnknownCode;
            }

            var record = database[offset] | (database[offset + 1] << 8) | (database[offset + 2] << 16);

            if (record >= FirstCountry)
            {
                var country = record - FirstCountry;

                return country < Codes.Length ? Codes[country] : UnknownCode;
            }

            node = record;
        }

        return UnknownCode;
    }

    /// <summary>
    /// Gets the English name of a country.
    /// </summary>
    /// <param name="code">The country code.</param>
    /// <returns>The name, the code if it is no country (e.g. <c>EU</c>), <c>N/A</c> for an unknown country.</returns>
    private static string GetName(string code)
    {
        if (code == UnknownCode)
        {
            return "N/A";
        }

        try
        {
            return new RegionInfo(code).EnglishName;
        }
        catch (ArgumentException)
        {
            return code;
        }
    }

    /// <summary>
    /// Loads the database file, all requests share the cached content (it is only read).
    /// </summary>
    /// <returns>The content of the file, empty if it does not exist.</returns>
    private byte[] LoadDatabase()
    {
        return this.Get<IDataCache>().GetOrSet(
            Constants.Cache.GeoIpData,
            () => File.Exists(this.FilePath) ? File.ReadAllBytes(this.FilePath) : []);
    }
}
