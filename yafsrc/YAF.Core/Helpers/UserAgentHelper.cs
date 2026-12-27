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

using System.Text.RegularExpressions;

namespace YAF.Core.Helpers;

/// <summary>
/// Helper for Figuring out the User Agent.
/// </summary>
public static class UserAgentHelper
{
    /// <summary>
    /// The (parts of the) names of the spiders
    /// </summary>
    private const string SpiderNames =
        "bot|spider|yandex|crawler|appie|atomz|slurp|archiver|nutch|larbin|mediapartners-google|w3c_validator";

    /// <summary>
    /// The spiders detection regex
    /// </summary>
    private readonly static Regex spiders = new($"{SpiderNames}|curl/|wget/", RegexOptions.None, RegexHelper.Timeout);

    /// <summary>
    /// The name and the version of a spider, a name inside an address (e.g. http://www.google.com/bot.html) is skipped
    /// </summary>
    private readonly static Regex spiderName = new(
        $@"(?<![\w/.@:+\-])(?<name>(?:yahoo! )?[\w\-]*(?:{SpiderNames}|curl(?=/)|wget(?=/))[\w\-]*)(?:/v?(?<version>\d+(?:\.\d+)*))?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexHelper.Timeout);

    /// <summary>
    /// The name and the version of a spider that has none of the known names, e.g. "(compatible; Name/1.0; +http://...)"
    /// </summary>
    private readonly static Regex compatibleName = new(
        @"\(compatible; (?!MSIE)(?<name>[^;/()]+)(?:/v?(?<version>\d+(?:\.\d+)*))?",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        RegexHelper.Timeout);

    /// <summary>
    /// Microsoft Edge (Windows and Mac, Android, iOS and the old Edge)
    /// </summary>
    private readonly static Regex edge = new(@"\bEdg(?:e|A|iOS)?/(?<version>\d+(?:\.\d+)?)", RegexOptions.None, RegexHelper.Timeout);

    /// <summary>
    /// Opera (Windows, Mac and Android, iOS)
    /// </summary>
    private readonly static Regex opera = new(@"\bOP(?:R|T)/(?<version>\d+(?:\.\d+)?)", RegexOptions.None, RegexHelper.Timeout);

    /// <summary>
    /// Validates if the user agent is a search engine spider
    /// </summary>
    /// <param name="userAgent">The user agent.</param>
    /// <returns>
    /// The is search engine spider.
    /// </returns>
    public static bool IsSearchEngineSpider(string userAgent)
    {
        return userAgent.IsSet() && spiders.Match(userAgent.ToLowerInvariant()).Success;
    }

    /// <summary>
    /// Returns the name and the version of the browser or the search engine. ASP.NET does not know most of the search
    /// engines, and reports Edge and Opera as Chrome.
    /// </summary>
    /// <param name="userAgent">The user agent.</param>
    /// <param name="isSearchEngine">if set to <c>true</c> [is search engine].</param>
    /// <param name="defaultName">The name and version of the browser capabilities, used if nothing better is found.</param>
    /// <returns>
    /// The name and the version, e.g. "Googlebot 2.1"
    /// </returns>
    public static string BrowserName(string userAgent, bool isSearchEngine, string defaultName)
    {
        if (userAgent.IsNotSet())
        {
            return defaultName;
        }

        if (isSearchEngine)
        {
            var spider = spiderName.Match(userAgent);

            if (!spider.Success)
            {
                spider = compatibleName.Match(userAgent);
            }

            return spider.Success
                       ? $"{spider.Groups["name"].Value} {spider.Groups["version"].Value}".Trim()
                       : defaultName;
        }

        var match = edge.Match(userAgent);

        if (match.Success)
        {
            return $"Edge {match.Groups["version"].Value}";
        }

        match = opera.Match(userAgent);

        return match.Success ? $"Opera {match.Groups["version"].Value}" : defaultName;
    }

    /// <summary>
    /// Returns a platform user friendly name.
    /// </summary>
    /// <param name="userAgent">The user agent.</param>
    /// <param name="isCrawler">if set to <c>true</c> [is crawler].</param>
    /// <param name="platform">The platform.</param>
    /// <param name="isSearchEngine">if set to <c>true</c> [is search engine].</param>
    public static void Platform(
        string userAgent,
        bool isCrawler,
        ref string platform,
        out bool isSearchEngine)
    {
        isSearchEngine = false;

        if (userAgent.IsNotSet())
        {
            platform = "[Empty]";

            return;
        }

        isSearchEngine = isCrawler || IsSearchEngineSpider(userAgent);

        if (userAgent.Contains("Windows NT "))
        {
            if (userAgent.Contains("Windows NT 10"))
            {
                platform = "Windows 10";
            }
            else if (userAgent.Contains("Windows NT 6.3"))
            {
                platform = "Windows 8.1";
            }
            else if (userAgent.Contains("Windows NT 6.2"))
            {
                platform = "Windows 8";
            }
            else if (userAgent.Contains("Windows NT 6.1"))
            {
                platform = "Windows 7";
            }
            else if (userAgent.Contains("Windows NT 6.0"))
            {
                platform = "Windows Vista";
            }
            else if (userAgent.Contains("Windows NT 5.1"))
            {
                platform = "Windows XP";
            }
            else if (userAgent.Contains("Windows NT 5.2"))
            {
                platform = "Windows 2003";
            }
        }
        // an Android phone has "Linux" in the user agent, an iPod "iPhone OS": the special names are checked first
        else if (userAgent.Contains("Android"))
        {
            platform = "Android";
        }
        else if (userAgent.Contains("Linux"))
        {
            platform = "Linux";
        }
        else if (userAgent.Contains("FreeBSD"))
        {
            platform = "FreeBSD";
        }
        else if (userAgent.Contains("iPad"))
        {
            platform = "iPad(iOS)";
        }
        else if (userAgent.Contains("iPod"))
        {
            platform = "iPod(iOS)";
        }
        else if (userAgent.Contains("iPhone"))
        {
            platform = "iPhone(iOS)";
        }
        else if (userAgent.Contains("WindowsMobile"))
        {
            platform = "WindowsMobile";
        }
        else if (userAgent.Contains("Windows Phone OS"))
        {
            platform = "Windows Phone";
        }
        else if (userAgent.Contains("webOS"))
        {
            platform = "WebOS";
        }
        else if (userAgent.Contains("Mac OS X"))
        {
            platform = "Mac OS X";
        }
    }
}