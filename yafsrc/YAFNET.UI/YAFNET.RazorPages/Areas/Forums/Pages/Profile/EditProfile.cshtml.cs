/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bj�rnar Henden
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

 * http://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

using Microsoft.AspNetCore.Identity;

namespace YAF.Pages.Profile;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using FarsiLibrary.Core.Utils;

using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Logging;

using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Types.EventProxies;
using YAF.Types.Extensions;
using YAF.Types.Interfaces.Events;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models;
using YAF.Types.Models.Identity;

/// <summary>
/// The edit profile page
/// </summary>
public class EditProfileModel : ProfilePage
{
    /// <summary>
    ///   Initializes a new instance of the <see cref = "EditProfileModel" /> class.
    /// </summary>
    public EditProfileModel()
        : base("EDIT_PROFILE", ForumPages.Profile_EditProfile)
    {
    }

    /// <summary>
    /// Gets or sets the genders.
    /// </summary>
    [BindProperty]
    public List<SelectListItem> Genders { get; set; }

    /// <summary>
    /// Gets or sets the countries.
    /// </summary>
    public List<SelectListItem> Countries { get; set; }

    /// <summary>
    /// Gets or sets the regions.
    /// </summary>
    public List<SelectListItem> Regions { get; set; }

    /// <summary>
    /// Gets or sets the user profile custom.
    /// </summary>
    [BindProperty]
    public IEnumerable<ProfileCustom> UserProfileCustom { get; set; }

    /// <summary>
    /// Gets a value indicating whether this instance is farsi culture.
    /// </summary>
    /// <value><c>true</c> if this instance is farsi culture; otherwise, <c>false</c>.</value>
    public bool IsFarsiCulture => this.CurrentCultureInfo.IsFarsiCulture();

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditProfileInputModel Input { get; set; }

    /// <summary>
    /// Gets the current Culture information.
    /// </summary>
    /// <value>
    /// The current Culture information.
    /// </value>
    private CultureInfo CurrentCultureInfo {
        get {
            if (field != null)
            {
                return field;
            }

            field = CultureInfoHelper.GetCultureByUser(
                this.PageBoardContext.BoardSettings,
                this.PageBoardContext.PageUser);

            return field;
        }
    }

    /// <summary>
    /// Create the Page links.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddLink(this.PageBoardContext.PageUser.DisplayOrUserName(), this.Get<ILinkBuilder>().GetLink(ForumPages.MyAccount));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("EDIT_PROFILE", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Page Load
    /// </summary>
    public async Task<IActionResult> OnGetAsync()
    {
        this.Input = new EditProfileInputModel();

        this.UserProfileCustom = await this.GetRepository<ProfileCustom>()
            .GetAsync(p => p.UserID == this.PageBoardContext.PageUserID);

        await this.BindDataAsync();

        return this.Page();
    }

    /// <summary>
    /// Update Country
    /// </summary>
    public void OnPost()
    {
        this.UserProfileCustom = this.GetRepository<ProfileCustom>()
            .Get(p => p.UserID == this.PageBoardContext.PageUserID);

        this.LoadCountriesAndRegions(this.Input.Country);
    }

    /// <summary>
    /// Save the Profile
    /// </summary>
    public async Task<IActionResult> OnPostUpdateProfileAsync()
    {
        var userName = this.PageBoardContext.PageUser.DisplayOrUserName();

        if (this.Input.HomePage.IsSet())
        {
            // add http:// by default
            if (!Regex.IsMatch(this.Input.HomePage.Trim(), @"^(http|https|ftp|ftps|git|svn|news)\://.*",
                    RegexOptions.NonBacktracking))
            {
                this.Input.HomePage = $"https://{this.Input.HomePage.Trim()}";
            }

            if (!ValidationHelper.IsValidUrl(this.Input.HomePage))
            {
                return await this.ShowInvalidAsync(this.GetText("PROFILE", "BAD_HOME"));
            }

            // Check for spam
            if (this.PageBoardContext.PageUser.NumPosts <
                this.PageBoardContext.BoardSettings.IgnoreSpamWordCheckPostCount &&
                this.Get<ISpamWordCheck>().CheckForSpamWord(this.Input.HomePage, out _))
            {
                switch (this.PageBoardContext.BoardSettings.BotHandlingOnRegister)
                {
                    // Log and Send Message to Admins
                    case 1:
                        this.Get<ILogger<EditProfileModel>>().Log(
                            null,
                            "Bot Detected",
                            $"Internal Spam Word Check detected a SPAM BOT: (user name : '{userName}', user id : '{this.PageBoardContext.PageUserID}') after the user changed the profile Homepage url to: {this.Input.HomePage}",
                            EventLogTypes.SpamBotDetected);
                        break;
                    case 2:
                    {
                        this.Get<ILogger<EditProfileModel>>().Log(
                            null,
                            "Bot Detected",
                            $"Internal Spam Word Check detected a SPAM BOT: (user name : '{userName}', user id : '{this.PageBoardContext.PageUserID}') after the user changed the profile Homepage url to: {this.Input.HomePage}, user was deleted and the name, email and IP Address are banned.",
                            EventLogTypes.SpamBotDetected);

                        // Kill user
                        await this.Get<IAspNetUsersHelper>().DeleteAndBanUserAsync(
                            this.PageBoardContext.PageUser,
                            this.PageBoardContext.MembershipUser,
                            this.PageBoardContext.PageUser.IP);

                        // the user is deleted and logged out, nothing is saved
                        return this.Get<ILinkBuilder>().Redirect(ForumPages.Index);
                    }
                }
            }
        }

        if (this.Input.Blog.IsSet() && !ValidationHelper.IsValidUrl(this.Input.Blog.Trim()))
        {
            return await this.ShowInvalidAsync(this.GetText("PROFILE", "BAD_WEBLOG"));
        }

        string displayName = null;

        if (this.PageBoardContext.BoardSettings.EnableDisplayName &&
            this.PageBoardContext.BoardSettings.AllowDisplayNameModification)
        {
            // an empty field is a too short name
            var newDisplayName = this.Input.DisplayName?.Trim() ?? string.Empty;

            // Check if name matches the required minimum length
            if (newDisplayName.Length < this.PageBoardContext.BoardSettings.DisplayNameMinLength)
            {
                return await this.ShowInvalidAsync(this.GetTextFormatted("USERNAME_TOOSMALL", this.PageBoardContext.BoardSettings.DisplayNameMinLength));
            }

            // Check if name matches the required maximum length
            if (newDisplayName.Length > this.PageBoardContext.BoardSettings.UserNameMaxLength)
            {
                return await this.ShowInvalidAsync(this.GetTextFormatted("USERNAME_TOOLONG", this.PageBoardContext.BoardSettings.UserNameMaxLength));
            }

            if (newDisplayName != this.PageBoardContext.PageUser.DisplayName)
            {
                // the same rules as for the registration (e.g. the guest can't be impersonated)
                if (!await UserHelper.IsAllowedNameAsync(newDisplayName, this.PageBoardContext.PageBoardID))
                {
                    return await this.ShowInvalidAsync(this.GetText("COMMON", "BAD_USERNAME"));
                }

                if (this.Get<IUserDisplayName>().FindUserByName(newDisplayName) != null)
                {
                    return await this.ShowInvalidAsync(this.GetText("REGISTER", "ALREADY_REGISTERED_DISPLAYNAME"));
                }

                displayName = newDisplayName;
            }
        }

        if (this.Input.Interests.IsSet() && this.Input.Interests.Trim().Length > 4000)
        {
            return await this.ShowInvalidAsync(this.GetTextFormatted("FIELD_TOOLONG", this.GetText("EDIT_PROFILE", "INTERESTS"), 4000));
        }

        if (this.Input.Occupation.IsSet() && this.Input.Occupation.Trim().Length > 400)
        {
            return await this.ShowInvalidAsync(this.GetTextFormatted("FIELD_TOOLONG", this.GetText("EDIT_PROFILE", "OCCUPATION"), 400));
        }

        // the columns have 255 characters (the homepage with the "https://" added above)
        var tooLongField = new[]
                               {
                                   (this.Input.RealName, "REALNAME2"), (this.Input.Location, "WHERE"),
                                   (this.Input.City, "CITY"), (this.Input.HomePage, "HOMEPAGE2"),
                                   (this.Input.Blog, "WEBLOG2")
                               }.FirstOrDefault(f => f.Item1.IsSet() && f.Item1.Trim().Length > 255).Item2;

        if (tooLongField is not null)
        {
            return await this.ShowInvalidAsync(this.GetTextFormatted("FIELD_TOOLONG", this.GetText("EDIT_PROFILE", tooLongField), 255));
        }

        // the required fields and the types are taken from the database (the client can leave out fields)
        var invalidField = CustomProfileHelper.FindInvalidField(
            await this.GetRepository<ProfileDefinition>().GetByBoardIdAsync(),
            this.Input.CustomProfile,
            true,
            out var isNumberError);

        if (invalidField is not null)
        {
            return await this.ShowInvalidAsync(string.Format(this.GetText("EDIT_PROFILE", isNumberError ? "NEED_CUSTOM_NUMBER" : "NEED_CUSTOM"), this.HtmlEncode(invalidField.Name)));
        }

        await this.UpdateUserProfileAsync();

        // save display name
        await this.GetRepository<User>().UpdateDisplayNameAsync(this.PageBoardContext.PageUser, displayName);

        this.SaveCustomProfile();

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.PageBoardContext.PageUserID));

        this.Get<IDataCache>().Clear();

        // the page stays open (it went to the account without a message)
        return this.PageBoardContext.SessionNotify(
            this.GetText("EDIT_PROFILE", "PROFILE_SAVED"),
            MessageTypes.success,
            ForumPages.Profile_EditProfile);
    }

    /// <summary>
    /// Get Location via IP Address: the form is shown again with the posted values and the found country and city.
    /// </summary>
    public async Task<IActionResult> OnPostGetLocationAsync()
    {
        var userIpLocator = await this.Get<IIpInfoService>().GetUserIpLocatorAsync(this.Request.GetUserRealIPAddress());

        if (userIpLocator is null)
        {
            return await this.ShowInvalidAsync(this.GetText("EDIT_PROFILE", "LOCATION_NOT_FOUND"));
        }

        if (userIpLocator.CountryCode.IsSet() && !userIpLocator.CountryCode.Equals("-"))
        {
            this.Input.Country = userIpLocator.CountryCode;

            // the form shows the found value, not the posted one
            this.ModelState.Remove("Input.Country");
        }

        if (userIpLocator.CityName.IsSet() && !userIpLocator.CityName.Equals("-"))
        {
            this.Input.City = userIpLocator.CityName;

            // the form shows the found value, not the posted one
            this.ModelState.Remove("Input.City");
        }

        await this.ShowPostedFormAsync();

        return this.Page();
    }

    /// <summary>
    /// Shows the form again with the posted values and the message (a redirect to the page lost all changes).
    /// </summary>
    /// <param name="message">The message.</param>
    /// <returns>The page.</returns>
    private async Task<IActionResult> ShowInvalidAsync(string message)
    {
        await this.ShowPostedFormAsync();

        return this.PageBoardContext.Notify(message, MessageTypes.warning);
    }

    /// <summary>
    /// Loads the lists and the custom fields of the form for the posted values.
    /// </summary>
    private async Task ShowPostedFormAsync()
    {
        // the custom fields are posted without their definitions (name, type, required)
        this.UserProfileCustom =
        [
            .. (this.Input.CustomProfile ?? []).Where(p => p.Value.IsSet())
                .Select(p => new ProfileCustom { ProfileDefinitionID = p.ID, Value = p.Value })
        ];

        await this.LoadCustomProfileAsync();

        this.LoadCountriesAndRegions(this.Input.Country);

        this.LoadGenders(Math.Max(0, StaticDataHelper.Gender().ToList().FindIndex(g => g.Value == this.Input.Gender)));
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private Task BindDataAsync()
    {
        this.Input.Birthday =
            this.PageBoardContext.MembershipUser.Profile_Birthday.HasValue && this.PageBoardContext.MembershipUser.Profile_Birthday.Value >
            DateTimeHelper.SqlDbMinTime()
                ? this.PageBoardContext.MembershipUser.Profile_Birthday.Value.Date.ToString("yyyy-MM-dd")
                : string.Empty;

        this.Input.DisplayName = this.PageBoardContext.PageUser.DisplayName;
        this.Input.City = this.PageBoardContext.MembershipUser.Profile_City;
        this.Input.Location = this.PageBoardContext.MembershipUser.Profile_Location;
        this.Input.HomePage = this.PageBoardContext.MembershipUser.Profile_Homepage;
        this.Input.RealName = this.PageBoardContext.MembershipUser.Profile_RealName;
        this.Input.Occupation = this.PageBoardContext.MembershipUser.Profile_Occupation;
        this.Input.Interests = this.PageBoardContext.MembershipUser.Profile_Interests;
        this.Input.Blog = this.PageBoardContext.MembershipUser.Profile_Blog;

        this.LoadCountriesAndRegions(this.PageBoardContext.MembershipUser.Profile_Country);

        this.LoadGenders(this.PageBoardContext.MembershipUser.Profile_Gender);

        return this.LoadCustomProfileAsync();
    }

    /// <summary>
    /// Load the custom profile.
    /// </summary>
    private async Task LoadCustomProfileAsync()
    {
        this.Input.CustomProfile = [.. await this.GetRepository<ProfileDefinition>().GetByBoardIdAsync()];

        if (this.Input.CustomProfile is null || this.Input.CustomProfile.Count == 0)
        {
            return;
        }

        foreach (var profileDef in this.Input.CustomProfile)
        {
            var userValue = this.UserProfileCustom.FirstOrDefault(p => p.ProfileDefinitionID == profileDef.ID);

            if (userValue != null)
            {
                profileDef.Value = userValue.Value;
            }
            else
            {
                if (profileDef.DefaultValue.IsSet())
                {
                    profileDef.Value = profileDef.DefaultValue;
                }
            }
        }
    }

    /// <summary>
    /// The load genders.
    /// </summary>
    /// <param name="genderSelectedItem">
    /// The gender selected item.
    /// </param>
    private void LoadGenders(int genderSelectedItem)
    {
        var genders = StaticDataHelper.Gender().ToList();

        try
        {
            genders[genderSelectedItem].Selected = true;
        }
        catch (Exception)
        {
            genders[0].Selected = true;
        }

        this.Genders = genders;
    }

    /// <summary>
    /// The load countries and regions.
    /// </summary>
    /// <param name="countryCode">
    /// The country code.
    /// </param>
    private void LoadCountriesAndRegions(string countryCode)
    {
        var countries = StaticDataHelper.Countries().ToList();

        if (countryCode.IsSet())
        {
            countries.ForEach(
                country =>
                {
                    if (country.Value == countryCode)
                    {
                        country.Selected = true;
                    }
                });

            var regions = LookForNewRegionsBind(countryCode);

            if (this.PageBoardContext.MembershipUser.Profile_Region.IsSet())
            {
                regions.ForEach(
                    region =>
                    {
                        if (region.Value == this.PageBoardContext.MembershipUser.Profile_Region.Trim())
                        {
                            region.Selected = true;
                        }
                    });
            }

            this.Regions = regions;
        }
        else
        {
            this.Regions = [];
        }

        this.Countries = countries;
    }

    /// <summary>
    /// Looks for new regions bind.
    /// </summary>
    /// <param name="country">
    /// The country.
    /// </param>
    private static List<SelectListItem> LookForNewRegionsBind(string country)
    {
        return [.. StaticDataHelper.Regions(country)];
    }

    /// <summary>
    /// Update user Profile Info.
    /// </summary>
    private Task<IdentityResult> UpdateUserProfileAsync()
    {
        var genders = StaticDataHelper.Gender().ToList();

        // only known countries and regions are saved, the values are sent by the client
        var country = this.Input.Country.IsSet()
                      && StaticDataHelper.Countries().Any(c => c.Value.IsSet() && c.Value == this.Input.Country.Trim())
                          ? this.Input.Country.Trim()
                          : null;

        var region = country != null && this.Input.Region.IsSet()
                     && StaticDataHelper.Regions(country).Any(r => r.Value.IsSet() && r.Value == this.Input.Region.Trim())
                         ? this.Input.Region.Trim()
                         : string.Empty;

        var userProfile = new ProfileInfo {
                                              Country = country,
                                              Region = region,
                                              City = this.Input.City.IsSet() ? this.Input.City.Trim() : null,
                                              Location =
                                                  this.Input.Location.IsSet() ? this.Input.Location.Trim() : null,
                                              Homepage =
                                                  this.Input.HomePage.IsSet() ? this.Input.HomePage.Trim() : null,
                                              RealName =
                                                  this.Input.RealName.IsSet() ? this.Input.RealName.Trim() : null,
                                              Occupation =
                                                  this.Input.Occupation.IsSet() ? this.Input.Occupation.Trim() : null,
                                              Interests = this.Input.Interests.IsSet()
                                                              ? this.Input.Interests.Trim()
                                                              : null,
                                              Gender = genders.FindIndex(g => g.Value == this.Input.Gender),
                                              Blog = this.Input.Blog.IsSet() ? this.Input.Blog.Trim() : null
                                          };

        DateTime userBirthdate;

        if (this.PageBoardContext.BoardSettings.UseFarsiCalender && this.CurrentCultureInfo.IsFarsiCulture())
        {
            try
            {
                var persianDate = new PersianDate(this.Input.Birthday.PersianNumberToEnglish());

                userBirthdate = PersianDateConverter.ToGregorianDateTime(persianDate);
            }
            catch (Exception)
            {
                userBirthdate = DateTimeHelper.SqlDbMinTime().Date;
            }

            // the minimum date is "no birthday" (the empty field showed it and it was saved)
            if (userBirthdate > DateTimeHelper.SqlDbMinTime().Date)
            {
                userProfile.Birthday = userBirthdate.Date;
            }
        }
        else
        {
            DateTime.TryParse(this.Input.Birthday, this.CurrentCultureInfo, DateTimeStyles.None, out userBirthdate);

            // the minimum date is "no birthday" (the empty field showed it and it was saved)
            if (userBirthdate > DateTimeHelper.SqlDbMinTime().Date)
            {
                // Attention! This is stored in profile in the user timezone date
                userProfile.Birthday = userBirthdate.Date;
            }
        }

        var user = this.PageBoardContext.MembershipUser;

        user.Profile_Birthday = userProfile.Birthday;
        user.Profile_Blog = userProfile.Blog;
        user.Profile_Gender = userProfile.Gender;
        user.Profile_Homepage = userProfile.Homepage;
        user.Profile_Interests = userProfile.Interests;
        user.Profile_Location = userProfile.Location;
        user.Profile_Country = userProfile.Country;
        user.Profile_Region = userProfile.Region;
        user.Profile_City = userProfile.City;
        user.Profile_Occupation = userProfile.Occupation;
        user.Profile_RealName = userProfile.RealName;

        return this.Get<IAspNetUsersHelper>().UpdateUserAsync(user);
    }

    /// <summary>
    /// Saves the custom profile.
    /// </summary>
    private void SaveCustomProfile()
    {
        if (this.Input.CustomProfile.NullOrEmpty())
        {
            return;
        }

        this.GetRepository<ProfileCustom>().Delete(x => x.UserID == this.PageBoardContext.PageUserID);

        // the fields of the board are taken from the database, the ids, types and lengths are sent by the client
        var definitions = this.GetRepository<ProfileDefinition>().GetByBoardId();

        this.Input.CustomProfile.ForEach(
            item =>
            {
                var definition = definitions.FirstOrDefault(d => d.ID == item.ID);

                if (definition is null)
                {
                    return;
                }

                if (definition.Length > 0 && item.Value?.Length > definition.Length)
                {
                    item.Value = item.Value[..definition.Length];
                }

                var type = definition.DataType.ToEnum<DataType>();

                switch (type)
                {
                    case DataType.Number:
                    case DataType.Text:
                    {
                        if (item.Value.IsSet())
                        {
                            this.GetRepository<ProfileCustom>().Insert(
                                new ProfileCustom
                                {
                                    UserID = this.PageBoardContext.PageUserID,
                                    ProfileDefinitionID = item.ID,
                                    Value = item.Value
                                });
                        }

                        break;
                    }

                    case DataType.Check:
                    {
                        this.GetRepository<ProfileCustom>().Insert(
                            new ProfileCustom
                            {
                                UserID = this.PageBoardContext.PageUserID,
                                ProfileDefinitionID = item.ID,
                                Value = item.Value
                            });

                        break;
                    }
                }
            });
    }
}