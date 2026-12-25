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

using System.Collections.Generic;

using YAF.Core.Logger;
using YAF.Types.Objects;

namespace YAF.Core.Services.Import;

using System;
using System.Data;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.Extensions.Logging;

using YAF.Core.Model;
using YAF.Types.Models;

/// <summary>
/// Imports data from files: BB code extensions, banned emails, IPs, names and user agents, spam words and users.
/// </summary>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="boardInfo">The board info.</param>
/// <param name="boardFolders">The board folders.</param>
/// <param name="logger">The logger.</param>
/// <param name="aspNetUsersHelper">Gets the asp net users helper.</param>
/// <param name="aspNetRolesHelper">Gets the asp net roles helper.</param>
/// <param name="sendNotification">The send notification.</param>
/// <param name="bbCodeRepository">The BB code repository.</param>
/// <param name="registryRepository">The registry repository.</param>
/// <param name="bannedEmailRepository">The banned email repository.</param>
/// <param name="bannedIPRepository">The banned ip repository.</param>
/// <param name="bannedNameRepository">The banned name repository.</param>
/// <param name="bannedUserAgentRepository">The banned user agent repository.</param>
/// <param name="spamWordsRepository">The spam words repository.</param>
/// <param name="userRepository">The user repository.</param>
public class DataImporter(
    BoardContext boardContext,
    BoardInfo boardInfo,
    BoardFolders boardFolders,
    ILogger<DataImporter> logger,
    Func<IAspNetUsersHelper> aspNetUsersHelper,
    Func<IAspNetRolesHelper> aspNetRolesHelper,
    ISendNotification sendNotification,
    IRepository<BBCode> bbCodeRepository,
    IRepository<Registry> registryRepository,
    IRepository<BannedEmail> bannedEmailRepository,
    IRepository<BannedIP> bannedIPRepository,
    IRepository<BannedName> bannedNameRepository,
    IRepository<BannedUserAgent> bannedUserAgentRepository,
    IRepository<SpamWords> spamWordsRepository,
    IRepository<User> userRepository) : IDataImporter
{
    /// <summary>
    /// Imports the BB code extensions of an xml file.
    /// </summary>
    /// <param name="boardId">
    ///     The board id.
    /// </param>
    /// <param name="inputStream">
    ///     The input stream.
    /// </param>
    /// <returns>
    /// The number of new extensions.
    /// </returns>
    /// <param name="isDefaultFile">
    ///     The file is the BBCodeExtensions.xml of the forum (install, new board, upgrade): an extension the admin
    ///     changed is kept. An import of the admin replaces the extensions.
    /// </param>
    /// <exception cref="Exception">Import stream is not expected format.
    /// </exception>
    public async Task<int> BBCodeExtensionImportAsync(int boardId, Stream inputStream, bool isDefaultFile = false)
    {
        return (await this.ImportBBCodeExtensionsAsync(boardId, inputStream, isDefaultFile, null)).ImportedCount;
    }

    /// <summary>
    /// Restores a BBCode extension to the version of the forum (BBCodeExtensions.xml), also when an admin
    /// changed or deleted it.
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="name">The name of the extension.</param>
    /// <returns><see langword="false"/> if the forum has no extension of that name.</returns>
    public async Task<bool> BBCodeExtensionRestoreAsync(int boardId, string name)
    {
        await using var stream = this.OpenDefaultBBCodeExtensions();

        if (stream is null || name.IsNotSet())
        {
            return false;
        }

        return (await this.ImportBBCodeExtensionsAsync(boardId, stream, true, name.Trim())).Found;
    }

    /// <summary>
    /// Gets the names of the BBCode extensions of the forum (BBCodeExtensions.xml).
    /// </summary>
    /// <returns>The names (empty without the file).</returns>
    public List<string> DefaultBBCodeExtensionNames()
    {
        using var stream = this.OpenDefaultBBCodeExtensions();

        if (stream is null)
        {
            return [];
        }

        var dataSet = new DataSet();
        dataSet.ReadXml(stream);

        return dataSet.Tables["YafBBCode"]?.Columns["Name"] is null
                   ? []
                   : [.. dataSet.Tables["YafBBCode"].Rows.Cast<DataRow>().Select(row => row["Name"].ToString())];
    }

    /// <summary>
    /// Opens the BBCodeExtensions.xml of the forum (the file of the install and the upgrade).
    /// </summary>
    /// <returns>The stream, or <see langword="null"/> if the file does not exist.</returns>
    private FileStream OpenDefaultBBCodeExtensions()
    {
        var file = Path.Combine(
            boardInfo.WebRootPath,
            boardFolders.Resources,
            "BBCodeExtensions.xml");

        return File.Exists(file) ? File.OpenRead(file) : null;
    }

    /// <summary>
    /// Imports the BBCode extensions of a file.
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <param name="isDefaultFile">The file is the BBCodeExtensions.xml of the forum.</param>
    /// <param name="restoreName">Only this extension is imported, also when an admin changed it (restore).</param>
    /// <returns>The number of new extensions, and if the restored extension is in the file.</returns>
    private async Task<(int ImportedCount, bool Found)> ImportBBCodeExtensionsAsync(
        int boardId,
        Stream inputStream,
        bool isDefaultFile,
        string restoreName)
    {
        var importedCount = 0;
        var found = false;

        var repository = bbCodeRepository;

        // import extensions...
        var dsBBCode = new DataSet();
        dsBBCode.ReadXml(inputStream);

        if (dsBBCode.Tables["YafBBCode"]?.Columns["Name"] != null && dsBBCode.Tables["YafBBCode"].Columns["SearchRegex"] != null && dsBBCode.Tables["YafBBCode"].Columns["ExecOrder"] != null)
        {
            var bbcodeList = await repository.GetByBoardIdAsync(boardId);

            // import any extensions that don't exist...
            foreach (var row in dsBBCode.Tables["YafBBCode"].Rows.Cast<DataRow>())
            {
                var name = row["Name"].ToString();

                if (restoreName != null)
                {
                    if (!name.Equals(restoreName, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    found = true;
                }

                // an invalid search expression would break the rendering of the posts
                if (row["SearchRegex"].ToString().IsSet() && !ValidationHelper.IsValidRegex(row["SearchRegex"].ToString()))
                {
                    continue;
                }

                var bbCodeExtension = bbcodeList.Find(b => b.Name.Equals(name));

                var updateEntry = new BBCode
                {
                    BoardID = boardId,
                    Name = name,
                    Description = row["Description"].ToString(),
                    OnClickJS = row["OnClickJS"].ToString(),
                    DisplayJS = row["DisplayJS"].ToString(),
                    EditJS = row["EditJS"].ToString(),
                    DisplayCSS = row["DisplayCSS"].ToString(),
                    SearchRegex = row["SearchRegex"].ToString(),
                    ReplaceRegex = row["ReplaceRegex"].ToString(),
                    Variables = row["Variables"].ToString(),
                    UseModule = row["UseModule"].ToType<bool>(),
                    UseToolbar = row["UseToolbar"].ToType<bool>(),
                    ModuleClass = row["ModuleClass"].ToString(),
                    ExecOrder = row["ExecOrder"].ToType<int>()
                };

                if (bbCodeExtension != null)
                {
                    if (BBCode.Equals(updateEntry, bbCodeExtension))
                    {
                        if (isDefaultFile)
                        {
                            this.SaveDefaultHash(boardId, updateEntry);
                        }

                        continue;
                    }

                    // the upgrade replaced the extensions the admin changed: only an extension that is still the
                    // installed one (the hash of the last installed version) is updated, a changed one is kept
                    if (isDefaultFile && restoreName is null && this.IsChangedByAdmin(boardId, bbCodeExtension))
                    {
                        logger.BBCodeExtensionNotUpdated(name);

                        continue;
                    }

                    updateEntry.ID = bbCodeExtension.ID;

                    // update this bbcode...
                    await repository.UpdateAsync(updateEntry);

                    if (isDefaultFile)
                    {
                        this.SaveDefaultHash(boardId, updateEntry);
                    }
                }
                else
                {
                    // add this bbcode...
                    await repository.SaveAsync(
                        null,
                        row["Name"].ToString(),
                        row["Description"].ToString(),
                        row["OnClickJS"].ToString(),
                        row["DisplayJS"].ToString(),
                        row["EditJS"].ToString(),
                        row["DisplayCSS"].ToString(),
                        row["SearchRegex"].ToString(),
                        row["ReplaceRegex"].ToString(),
                        row["Variables"].ToString(),
                        row["UseModule"].ToType<bool>(),
                        row["UseToolbar"].ToType<bool>(),
                        row["ModuleClass"].ToString(),
                        row["ExecOrder"].ToType<int>(),
                        boardId);

                    if (isDefaultFile)
                    {
                        this.SaveDefaultHash(boardId, updateEntry);
                    }

                    importedCount++;
                }
            }
        }
        else
        {
            throw new FormatException("Import stream is not expected format.");
        }

        return (importedCount, found);
    }

    /// <summary>
    /// Gets the hash of a BBCode extension (all fields of the definition, an empty field is the same as null).
    /// </summary>
    /// <param name="code">The code.</param>
    /// <returns>The hash.</returns>
    public static string DefinitionHash(BBCode code)
    {
        var definition = string.Join(
            "\u001f",
            code.Name ?? string.Empty,
            code.Description ?? string.Empty,
            code.OnClickJS ?? string.Empty,
            code.DisplayJS ?? string.Empty,
            code.EditJS ?? string.Empty,
            code.DisplayCSS ?? string.Empty,
            code.SearchRegex ?? string.Empty,
            code.ReplaceRegex ?? string.Empty,
            code.Variables ?? string.Empty,
            code.UseModule ?? false,
            code.UseToolbar ?? false,
            code.ModuleClass ?? string.Empty,
            code.ExecOrder);

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(definition)));
    }

    /// <summary>
    /// The registry name of the hash of the installed version of a BBCode extension.
    /// </summary>
    /// <param name="name">The name of the extension.</param>
    /// <returns>The registry name.</returns>
    private static string DefaultHashName(string name)
    {
        return $"bbcodedefault.{name}".ToLowerInvariant();
    }

    /// <summary>
    /// Saves the hash of the installed version of a BBCode extension (of BBCodeExtensions.xml).
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="code">The code.</param>
    private void SaveDefaultHash(int boardId, BBCode code)
    {
        registryRepository.Save(DefaultHashName(code.Name), DefinitionHash(code), boardId);
    }

    /// <summary>
    /// Is the extension different from the version the forum installed (an admin changed it)? Without a hash
    /// (installed by an older version) it is not known, the extension is updated like before.
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="code">The extension in the database.</param>
    /// <returns><see langword="true"/> if an admin changed it.</returns>
    private bool IsChangedByAdmin(int boardId, BBCode code)
    {
        var name = DefaultHashName(code.Name);

        var installed = registryRepository
            .GetSingle(r => r.Name == name && r.BoardID == boardId)?.Value;

        return installed.IsSet() && installed != DefinitionHash(code);
    }

    /// <summary>
    /// Import List of Banned Email Addresses
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>
    /// Returns the Number of Imported Items.
    /// </returns>
    /// <exception cref="Exception">
    /// Import stream is not expected format.
    /// </exception>
    public async Task<int> BannedEmailAddressesImportAsync(int boardId, Stream inputStream)
    {
        var importedCount = 0;

        var repository = bannedEmailRepository;
        var existingBannedEmailList = await repository.GetAsync(x => x.BoardID == boardId);

        using var streamReader = new StreamReader(inputStream);

        while (await streamReader.ReadLineAsync() is { } line)
        {
            // the masks are regular expressions like the banned names (an invalid one never matched)
            if (line.IsNotSet() || !line.Contains('@') || !ValidationHelper.IsValidRegex(line))
            {
                continue;
            }

            if (existingBannedEmailList.Exists(b => b.Mask == line))
            {
                continue;
            }

            if (repository.Save(null, line, "Imported Email Address", boardId))
            {
                importedCount++;
            }
        }

        return importedCount;
    }

    /// <summary>
    /// Import List of Banned IP Addresses
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>
    /// Returns the Number of Imported Items.
    /// </returns>
    /// <exception cref="Exception">
    /// Import stream is not expected format.
    /// </exception>
    public async Task<int> BannedIpAddressesImportAsync(int boardId, int userId, Stream inputStream)
    {
        var importedCount = 0;

        var repository = bannedIPRepository;
        var existingBannedIpList = await repository.GetAsync(x => x.BoardID == boardId);

        using var streamReader = new StreamReader(inputStream);

        while (await streamReader.ReadLineAsync() is { } line)
        {
            if (line.IsNotSet())
            {
                continue;
            }

            line = line.Trim();

            // only ip addresses and masks like 192.168.1.*
            if (!IPHelper.IsValidBanMask(line) || existingBannedIpList.Exists(b => b.Mask == line))
            {
                continue;
            }

            if (repository.Save(null, line, "Imported IP Address", userId, boardId))
            {
                importedCount++;
            }
        }

        return importedCount;
    }

    /// <summary>
    /// Import the most recent Ip Addresses from AbuseIpDb.com
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="userId">The user id.</param>
    /// <param name="blackListData">The black list data.</param>
    /// <returns>Returns how many address where imported.</returns>
    public async Task<int> BannedIpAddressesImportAsync(int boardId, int userId, List<BlackListEntry> blackListData)
    {
        var importedCount = 0;

        var repository = bannedIPRepository;
        var existingBannedIpList = await repository.GetAsync(x => x.BoardID == boardId);

        foreach (var data in blackListData)
        {
            if (!IPAddress.TryParse(data.IpAddress, out var importAddress))
            {
                continue;
            }

            if (existingBannedIpList.Exists(b => b.Mask == importAddress.ToString()))
            {
                continue;
            }

            if (repository.Save(null, importAddress.ToString(), $"Imported IP Address from AbuseIpDb.com with {data.AbuseConfidenceScore} confidence", userId, boardId))
            {
                importedCount++;
            }
        }

        return importedCount;
    }

    /// <summary>
    /// Import List of Banned Usernames
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>
    /// Returns the Number of Imported Items.
    /// </returns>
    /// <exception cref="Exception">
    /// Import stream is not expected format.
    /// </exception>
    public async Task<int> BannedNamesImportAsync(int boardId, Stream inputStream)
    {
        var importedCount = 0;

        var repository = bannedNameRepository;
        var existingBannedNameList = await repository.GetAsync(x => x.BoardID == boardId);

        using var streamReader = new StreamReader(inputStream);

        while (await streamReader.ReadLineAsync() is { } line)
        {
            if (line.IsNotSet())
            {
                continue;
            }

            // the masks are regular expressions
            if (!ValidationHelper.IsValidRegex(line) || existingBannedNameList.Exists(b => b.Mask == line))
            {
                continue;
            }

            if (repository.Save(null, line, "Imported User Name", boardId))
            {
                importedCount++;
            }
        }

        return importedCount;
    }

    /// <summary>
    /// Import List of Banned UserAgents
    /// </summary>
    /// <param name="boardId">The board id.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>
    /// Returns the Number of Imported Items.
    /// </returns>
    /// <exception cref="Exception">
    /// Import stream is not expected format.
    /// </exception>
    public async Task<int> BannedUserAgentsImportAsync(int boardId, Stream inputStream)
    {
        var importedCount = 0;

        var repository = bannedUserAgentRepository;
        var existingBannedNameList = await repository.GetAsync(x => x.BoardID == boardId);

        using var streamReader = new StreamReader(inputStream);

        while (await streamReader.ReadLineAsync() is { } line)
        {
            if (line.IsNotSet())
            {
                continue;
            }

            // the user agents are regular expressions
            if (!ValidationHelper.IsValidRegex(line) || existingBannedNameList.Exists(b => b.UserAgent == line))
            {
                continue;
            }

            if (repository.Save(null, line, boardId))
            {
                importedCount++;
            }
        }

        return importedCount;
    }

    /// <summary>
    /// Import List of Spam Words
    /// </summary>
    /// <param name="boardId">The board identifier.</param>
    /// <param name="inputStream">The input stream.</param>
    /// <returns>Returns the Number of Imported Items.</returns>
    public int SpamWordsImport(int boardId, Stream inputStream)
    {
        var repository = spamWordsRepository;

        // import spam words...
        var spamWords = new DataSet();
        spamWords.ReadXml(inputStream);

        if (spamWords.Tables["YafSpamWords"]?.Columns["spamword"] == null)
        {
            return 0;
        }

        var spamWordsList = repository.Get(x => x.BoardID == boardId);

        var imports = new List<SpamWords>();

        // import any extensions that don't exist...
        spamWords.Tables["YafSpamWords"].Rows.Cast<DataRow>()
            .Where(row => spamWordsList.TrueForAll(s => s.SpamWord != row["SpamWord"].ToString())).ForEach(
                row =>
                    {
                        // add this...
                        imports.Add(new SpamWords { BoardID = boardId, SpamWord = row["SpamWord"].ToString() });
                    });

        repository.BulkInsert(imports);

        return imports.Count;
    }

    /// <summary>
    /// Import Users from the InputStream
    /// </summary>
    /// <param name="inputStream">
    ///     The input stream.
    /// </param>
    /// <param name="isXml">
    ///     Indicates if input Stream is Xml file
    /// </param>
    /// <returns>
    /// Returns How Many Users where imported.
    /// </returns>
    /// <exception cref="Exception">
    /// Import stream is not expected format.
    /// </exception>
    public async Task<int> ImportingUsersAsync(Stream inputStream, bool isXml)
    {
        var importedCount = 0;

        if (isXml)
        {
            var usersDataSet = new DataSet();
            usersDataSet.ReadXml(inputStream);

            if (usersDataSet.Tables["User"] != null)
            {
                foreach (DataRow row in usersDataSet.Tables["User"].Rows)
                {
                    if (await aspNetUsersHelper().GetUserByNameAsync(Value(row, "Name")) == null)
                    {
                        importedCount = await this.ImportUserAsync(row, importedCount);
                    }
                }
            }
            else
            {
                throw new FormatException("Import stream is not expected format.");
            }
        }
        else
        {
            var usersTable = new DataTable();

            var streamReader = new StreamReader(inputStream);

            var headers = (await streamReader.ReadLineAsync())?.Split(',').Select(h => h.Trim()).ToArray() ?? [];

            if (!headers.Contains("Name", StringComparer.OrdinalIgnoreCase)
                || !headers.Contains("Email", StringComparer.OrdinalIgnoreCase))
            {
                throw new FormatException("Import stream is not expected format.");
            }

            headers.ForEach(header => usersTable.Columns.Add(header));

            var regex = new Regex(",(?=(?:[^\"]*\"[^\"]*\")*(?![^\"]*\"))",
                RegexOptions.None,
                Constants.RegexTimeout);

            while (await streamReader.ReadLineAsync() is { } line)
            {
                if (line.IsNotSet())
                {
                    continue;
                }

                // rows with fewer values than headers get empty values, surrounding quotes are removed
                var values = regex.Split(line).Take(headers.Length).Select(Unquote).ToList();

                while (values.Count < headers.Length)
                {
                    values.Add(string.Empty);
                }

                var dr = usersTable.NewRow();
                dr.ItemArray = [.. values];

                usersTable.Rows.Add(dr);
            }

            streamReader.Close();

            foreach (DataRow row in usersTable.Rows)
            {
                if (await aspNetUsersHelper().GetUserByNameAsync(Value(row, "Name")) == null)
                {
                    importedCount = await this.ImportUserAsync(row, importedCount);
                }
            }
        }

        return importedCount;
    }

    /// <summary>
    /// Import the User From the Current Table Row
    /// </summary>
    /// <param name="row">
    /// The row with the User Information.
    /// </param>
    /// <param name="importCount">
    /// The import Count.
    /// </param>
    /// <returns>
    /// Returns the Imported User Count.
    /// </returns>
    private async Task<int> ImportUserAsync(DataRow row, int importCount)
    {
        // rows without user name or e-mail can not be imported
        if (Value(row, "Name").IsNotSet() || Value(row, "Email").IsNotSet())
        {
            return importCount;
        }

        // Also Check if the Email is unique and exists
        if (await aspNetUsersHelper().GetUserByEmailAsync(Value(row, "Email")) != null)
        {
            return importCount;
        }

        var pass = PasswordGenerator.GeneratePassword(true, true, true, true, false, 16);

        // create empty profile just so they have one
        var userProfile = new ProfileInfo
                          {
                              // the values have to fit into the columns of the profile
                              RealName = Limited(row, "RealName", 255),
                              Blog = Limited(row, "Blog", 255),
                              Location = Limited(row, "Location", 255),
                              City = Limited(row, "City", 255),
                              Interests = Limited(row, "Interests", 4000),
                              Homepage = Limited(row, "Homepage", 255),
                              Occupation = Limited(row, "Occupation", 400)
                          };

        if (Value(row, "Gender").IsSet())
        {
            _ = int.TryParse(Value(row, "Gender"), out var gender);

            userProfile.Gender = gender;
        }

        if (Value(row, "Birthday").IsSet())
        {
            _ = DateTime.TryParse(Value(row, "Birthday"), CultureInfo.CurrentCulture, out var userBirthdate);

            if (userBirthdate > DateTimeHelper.SqlDbMinTime())
            {
                userProfile.Birthday = userBirthdate;
            }
        }

        // only known countries (the code, e.g. "DE") and regions of the country, like the profile page
        var country = Value(row, "Country")?.Trim();

        if (country.IsSet() && StaticDataHelper.Countries().Any(c => c.Value.IsSet() && c.Value == country))
        {
            userProfile.Country = country;

            var region = Value(row, "Region")?.Trim();

            if (region.IsSet() && StaticDataHelper.Regions(country).Any(r => r.Value.IsSet() && r.Value == region))
            {
                userProfile.Region = region;
            }
        }

        var user = new AspNetUsers
        {
            Id = Guid.NewGuid().ToString(),
            ApplicationId = boardContext.BoardSettings.ApplicationId,
            UserName = Value(row, "Name"),
            LoweredUserName = Value(row, "Name").ToLower(),
            Email = Value(row, "Email"),
            IsApproved = true,

            Profile_Birthday = userProfile.Birthday,
            Profile_Blog = userProfile.Blog,
            Profile_Gender = userProfile.Gender,
            Profile_Homepage = userProfile.Homepage,
            Profile_Interests = userProfile.Interests,
            Profile_Location = userProfile.Location,
            Profile_Country = userProfile.Country,
            Profile_Region = userProfile.Region,
            Profile_City = userProfile.City,
            Profile_Occupation = userProfile.Occupation,
            Profile_RealName = userProfile.RealName
        };

        var result = await aspNetUsersHelper().CreateUserAsync(user, pass);

        // refused by the identity (e.g. a name with characters that are not allowed or an invalid e-mail)
        if (!result.Succeeded)
        {
            logger.UserNotImported(user.UserName, result.Errors.Select(e => e.Description).ToDelimitedString(", "));

            return importCount;
        }

        // setup initial roles (if any) for this user
        await aspNetRolesHelper().SetupUserRolesAsync(boardContext.PageBoardID, user);

        // create the user in the YAF DB as well as sync roles...
        var userId = await aspNetRolesHelper().CreateForumUserAsync(user, boardContext.PageBoardID);

        if (userId == null)
        {
            // something is seriously wrong here -- redirect to failure...
            return importCount;
        }

        // send user register notification to the new users
        await sendNotification.SendRegistrationNotificationToUserAsync(
            user, pass, "NOTIFICATION_ON_REGISTER");

        var autoWatchTopicsEnabled = boardContext.BoardSettings.DefaultNotificationSetting
                                     == UserNotificationSetting.TopicsIPostToOrSubscribeTo;

        var newUser = await userRepository.GetByIdAsync(userId.Value);

        // the time zone id of the export (e.g. "W. Europe Standard Time"), otherwise the default of the new user
        var timeZone = newUser.TimeZone;

        if (Value(row, "Timezone") is { } timeZoneId
            && TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZoneInfo))
        {
            timeZone = timeZoneInfo.Id;
        }

        await userRepository.SaveAsync(
            userId.Value,
            newUser.UserFlags,
            timeZone,
            Value(row, "LanguageFile"),
            Value(row, "Culture"),
            Value(row, "ThemeFile"),
            false,
            true,
            5);

        // save the settings...
        await userRepository.SaveNotificationAsync(
            userId.Value,
            autoWatchTopicsEnabled,
            boardContext.BoardSettings.DefaultNotificationSetting.ToInt(),
            boardContext.BoardSettings.DefaultSendDigestEmail);

        importCount++;

        return importCount;
    }

    /// <summary>
    /// Gets the text of a column, <c>null</c> when the column is missing or empty.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="column">The column name.</param>
    /// <returns>Returns the value</returns>
    private static string Value(DataRow row, string column)
    {
        if (!row.Table.Columns.Contains(column) || row[column] is DBNull)
        {
            return null;
        }

        var value = row[column].ToString();

        return value.IsSet() ? value : null;
    }

    /// <summary>
    /// Gets the value of a column, shortened to the length of the column it is stored in.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="column">The column.</param>
    /// <param name="maxLength">The length of the column.</param>
    /// <returns>The value or null.</returns>
    private static string Limited(DataRow row, string column, int maxLength)
    {
        var value = Value(row, column)?.Trim();

        return value.IsSet() ? value.Truncate(maxLength) : null;
    }

    /// <summary>
    /// Removes the quotes around a csv value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>Returns the value without quotes</returns>
    private static string Unquote(string value)
    {
        value = value.Trim();

        return value.Length >= 2 && value.StartsWith('"') && value.EndsWith('"')
                   ? value[1..^1].Replace("\"\"", "\"")
                   : value;
    }
}
