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
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

/// <summary>
/// Checks user input: email addresses, urls, numbers, regular expressions and ban masks.
/// </summary>
public static class ValidationHelper
{
    /// <summary>
    /// Checks if string is a valid email address.
    /// </summary>
    /// <param name="email">
    /// The email string to check
    /// </param>
    /// <returns>
    /// Returns indicating whether the value is a valid email
    /// </returns>
    public static bool IsValidEmail(string email)
    {
        return Regex.IsMatch(
            email,
            "^([0-9a-z]+[-._+&])*[0-9a-z]+@([-0-9a-z]+[.])+[a-z]{2,6}$",
            RegexOptions.IgnoreCase,Constants.RegexTimeout);
    }

    /// <summary>
    /// Checks if string is an valid Url.
    /// </summary>
    /// <param name="url">
    /// The url string to check
    /// </param>
    /// <returns>
    /// Returns indicating whether the value is a valid Url
    /// </returns>
    public static bool IsValidUrl([StringSyntax(StringSyntaxAttribute.Uri)] string url)
    {
        // quotes, angle brackets and white space are not valid in an url and would break out of html attributes
        if (url.IsNotSet() || url.Any(c => c is '"' or '<' or '>' || char.IsWhiteSpace(c)))
        {
            return false;
        }

        try
        {
            _ = new Uri(url, UriKind.Absolute);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Checks if the url is a web address that can be shown as link (a javascript: or data: address of a stored
    /// profile, e.g. of an imported user or an older version, would run in the page of the visitor).
    /// </summary>
    /// <param name="url">The url.</param>
    /// <returns>Returns if the url can be used as link.</returns>
    public static bool IsLinkUrl(string url)
    {
        if (url.IsNotSet() || !Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri))
        {
            return false;
        }

        return uri.Scheme is "http" or "https" or "ftp" or "ftps" or "git" or "svn" or "news";
    }

    /// <summary>
    /// Checks if string is an valid integer
    /// </summary>
    /// <param name="input">
    /// The value to check.
    /// </param>
    /// <returns>
    /// Returns indicating whether the value is a valid Integer
    /// </returns>
    public static bool IsValidInt(string input)
    {
        return int.TryParse(input, out _);
    }

    /// <summary>
    /// Check if String is a Number
    /// </summary>
    /// <param name="valueToCheck">The value to check.</param>
    /// <returns>
    /// Returns indicating whether the value is a valid Number
    /// </returns>
    public static bool IsNumeric(string valueToCheck)
    {
        return double.TryParse(valueToCheck, NumberStyles.Any, null, out _);
    }

    /// <summary>
    /// Check if pattern is a valid Regex
    /// </summary>
    /// <param name="pattern">
    /// The pattern.
    /// </param>
    /// <returns>
    /// Returns indicating whether the value is valid Regex String.
    /// </returns>
    public static bool IsValidRegex(string pattern)
    {
        if (pattern.IsNotSet())
        {
            return false;
        }

        try
        {
            _ = Regex.Match(string.Empty, pattern, RegexOptions.None, Constants.RegexTimeout);
        }
        catch (ArgumentException)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// Creates a ban mask (regular expression) that only matches the given value (the ban checks match
    /// a mask anywhere in the input, so a plain user name would ban every name that contains it).
    /// </summary>
    /// <param name="value">The user name or e-mail address.</param>
    /// <returns>The mask, or <c>null</c> when there is no value or the mask does not fit the mask column.</returns>
    public static string ExactBanMask(string value)
    {
        if (value.IsNotSet())
        {
            return null;
        }

        var mask = $"^{Regex.Escape(value)}$";

        return mask.Length <= 255 ? mask : null;
    }

    /// <summary>
    /// Checks if a ban mask (a regular expression) matches the input like the ban checks do:
    /// not case sensitive, an invalid or too slow mask never matches.
    /// </summary>
    /// <param name="input">The input (e.g. an email address).</param>
    /// <param name="pattern">The mask.</param>
    /// <returns>True if the mask matches.</returns>
    public static bool IsBanMatch(string input, string pattern)
    {
        if (input.IsNotSet() || pattern.IsNotSet())
        {
            return false;
        }

        try
        {
            return Regex.Match(input, pattern.Trim(), RegexOptions.IgnoreCase, Constants.RegexTimeout).Success;
        }
        catch (Exception ex) when (ex is ArgumentException or RegexMatchTimeoutException)
        {
            return false;
        }
    }
}
