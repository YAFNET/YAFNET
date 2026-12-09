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

using System.Text.Json.Serialization;

/// <summary>
/// The location of an IP address, as the IP lookup service returns it.
/// </summary>
public class IpLocator
{
    /// <summary>
    /// Gets or sets the status code of the lookup.
    /// </summary>
    [JsonPropertyName("statusCode")]
    public string StatusCode { get; set; }

    /// <summary>
    /// Gets or sets the status message of the lookup.
    /// </summary>
    [JsonPropertyName("statusMessage")]
    public string StatusMessage { get; set; }

    /// <summary>
    /// Gets or sets the IP address.
    /// </summary>
    [JsonPropertyName("ipAddress")]
    public string IpAddress { get; set; }

    /// <summary>
    /// Gets or sets the country code.
    /// </summary>
    [JsonPropertyName("countryCode")]
    public string CountryCode { get; set; }

    /// <summary>
    /// Gets or sets the name of the country.
    /// </summary>
    [JsonPropertyName("countryName")]
    public string CountryName { get; set; }

    /// <summary>
    /// Gets or sets the name of the region.
    /// </summary>
    [JsonPropertyName("RegionName")]
    public string RegionName { get; set; }

    /// <summary>
    /// Gets or sets the name of the city.
    /// </summary>
    [JsonPropertyName("cityName")]
    public string CityName { get; set; }

    /// <summary>
    /// Gets or sets the zip code.
    /// </summary>
    [JsonPropertyName("zipCode")]
    public string ZipCode { get; set; }

    /// <summary>
    /// Gets or sets the latitude.
    /// </summary>
    [JsonPropertyName("latitude")]
    public string Latitude { get; set; }

    /// <summary>
    /// Gets or sets the longitude.
    /// </summary>
    [JsonPropertyName("longitude")]
    public string Longitude { get; set; }

    /// <summary>
    /// Gets or sets the time zone.
    /// </summary>
    [JsonPropertyName("timeZone")]
    public string TimeZone { get; set; }
}