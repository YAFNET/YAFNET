/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
 * Copyright (C) 2006-2013 Jaben Cargman
 * Copyright (C) 2014-2027 Ingo Herbote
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

using Microsoft.AspNetCore.Identity;

namespace YAF.Pages.Admin.EditUser;

using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

using YAF.Core.Context;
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
/// Class UsersProfileModel.
/// Implements the <see cref="YAF.Core.BasePages.AdminPage" />
/// </summary>
/// <seealso cref="YAF.Core.BasePages.AdminPage" />
public class UsersProfileModel : AdminPage
{
    /// <summary>
    /// Gets or sets the User Data.
    /// </summary>
    public Tuple<User, AspNetUsers, Rank, VAccess> EditUser { get; set; }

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
                this.EditUser.Item1);

            return field;
        }
    }

    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public UsersProfileInputModel Input { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="UsersProfileModel"/> class.
    /// </summary>
    public UsersProfileModel()
        : base("ADMIN_EDITUSER", ForumPages.Admin_EditUser)
    {
    }

    /// <summary>
    /// Called when [get].
    /// </summary>
    /// <param name="userId">The user identifier.</param>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnGetAsync(int userId)
    {
        this.Input = new UsersProfileInputModel
        {
                         UserId = userId
                     };

        this.UserProfileCustom = await this.GetRepository<ProfileCustom>()
            .GetAsync(p => p.UserID == userId);

        return await this.BindDataAsync(userId);
    }

    /// <summary>
    /// Updates the User Info
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync(int userId)
    {
        if (this.Get<IDataCache>()[string.Format(Constants.Cache.EditUser, $"{this.Input.UserId}-{this.PageBoardContext.PageUserID}")] is not
            Tuple<User, AspNetUsers, Rank, VAccess> user)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = this.Input.UserId
                });
        }

        this.EditUser = user;

        if (this.Input.HomePage.IsSet())
        {
            // add http:// by default
            if (!Regex.IsMatch(
                    this.Input.HomePage.Trim(),
                    @"^(http|https|ftp|ftps|git|svn|news)\://.*",
                    RegexOptions.NonBacktracking))
            {
                this.Input.HomePage = $"https://{this.Input.HomePage.Trim()}";
            }

            if (!ValidationHelper.IsValidUrl(this.Input.HomePage))
            {
                this.PageBoardContext.SessionNotify(this.GetText("PROFILE", "BAD_HOME"), MessageTypes.warning);
                return this.Get<ILinkBuilder>().Redirect(
                    ForumPages.Admin_EditUser,
                    new { u = this.Input.UserId, tab = "View3" });
            }
        }

        if (this.Input.Blog.IsSet() && !ValidationHelper.IsValidUrl(this.Input.Blog.Trim()))
        {
            this.PageBoardContext.SessionNotify(this.GetText("PROFILE", "BAD_WEBLOG"), MessageTypes.warning);
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
        }

        string displayName = null;

        if (this.PageBoardContext.BoardSettings.EnableDisplayName && this.PageBoardContext.BoardSettings.AllowDisplayNameModification)
        {
            // an empty field is a too short name
            var newDisplayName = this.Input.DisplayName?.Trim() ?? string.Empty;

            // Check if name matches the required minimum length
            if (newDisplayName.Length < this.PageBoardContext.BoardSettings.DisplayNameMinLength)
            {
                this.PageBoardContext.SessionNotify(
                    this.GetTextFormatted("USERNAME_TOOSMALL", this.PageBoardContext.BoardSettings.DisplayNameMinLength),
                    MessageTypes.warning);
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
            }

            // Check if name matches the required maximum length
            if (newDisplayName.Length > this.PageBoardContext.BoardSettings.UserNameMaxLength)
            {
                this.PageBoardContext.SessionNotify(
                    this.GetTextFormatted("USERNAME_TOOLONG", this.PageBoardContext.BoardSettings.UserNameMaxLength),
                    MessageTypes.warning);
                return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
            }

            if (newDisplayName != this.EditUser.Item1.DisplayName)
            {
                // the same rules as for the registration (e.g. the guest can't be impersonated)
                if (!await UserHelper.IsAllowedNameAsync(newDisplayName, this.PageBoardContext.PageBoardID))
                {
                    this.PageBoardContext.SessionNotify(this.GetText("COMMON", "BAD_USERNAME"), MessageTypes.warning);
                    return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
                }

                if (this.Get<IUserDisplayName>().FindUserByName(newDisplayName) != null)
                {
                    this.PageBoardContext.SessionNotify(
                        this.GetText("REGISTER", "ALREADY_REGISTERED_DISPLAYNAME"),
                        MessageTypes.warning);
                    return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
                }

                displayName = newDisplayName;
            }
        }

        if (this.Input.Interests.IsSet() && this.Input.Interests.Trim().Length > 4000)
        {
            this.PageBoardContext.SessionNotify(
                this.GetTextFormatted("FIELD_TOOLONG", this.GetText("EDIT_PROFILE", "INTERESTS"), 4000),
                MessageTypes.warning);
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
        }

        if (this.Input.Occupation.IsSet() && this.Input.Occupation.Trim().Length > 400)
        {
            this.PageBoardContext.SessionNotify(
                this.GetTextFormatted("FIELD_TOOLONG", this.GetText("EDIT_PROFILE", "OCCUPATION"), 400),
                MessageTypes.warning);
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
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
            this.PageBoardContext.SessionNotify(
                this.GetTextFormatted("FIELD_TOOLONG", this.GetText("EDIT_PROFILE", tooLongField), 255),
                MessageTypes.warning);
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
        }

        // the types are taken from the database, the admin doesn't have to fill the required fields of the user
        var invalidField = CustomProfileHelper.FindInvalidField(
            await this.GetRepository<ProfileDefinition>().GetByBoardIdAsync(),
            this.Input.CustomProfile,
            false,
            out _);

        if (invalidField is not null)
        {
            this.PageBoardContext.SessionNotify(
                string.Format(this.GetText("EDIT_PROFILE", "NEED_CUSTOM_NUMBER"), this.HtmlEncode(invalidField.Name)),
                MessageTypes.warning);
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
        }

        await this.UpdateUserProfileAsync();

        // save display name
        await this.GetRepository<User>().UpdateDisplayNameAsync(this.EditUser.Item1, displayName);

        this.SaveCustomProfile(userId);

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(userId));

        this.Get<IDataCache>().Clear();

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId, tab = "View3" });
    }

    /// <summary>
    /// Get Location via IP Address: the form is shown again with the posted values and the found country and city.
    /// </summary>
    public async Task<IActionResult> OnPostGetLocationAsync()
    {
        if (this.Get<IDataCache>()[string.Format(Constants.Cache.EditUser, $"{this.Input.UserId}-{this.PageBoardContext.PageUserID}")] is not
            Tuple<User, AspNetUsers, Rank, VAccess> user)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId });
        }

        this.EditUser = user;

        // the last address of the user, not the one of the admin
        var userIpLocator = await this.Get<IIpInfoService>().GetUserIpLocatorAsync(this.EditUser.Item1.IP);

        if (userIpLocator is not null)
        {
            if (userIpLocator.CountryCode.IsSet() && !userIpLocator.CountryCode.Equals("-"))
            {
                this.Input.Country = userIpLocator.CountryCode;

                // the form shows the found value, not the posted one
                this.ModelState.Remove("Input.Country");
            }

            if (userIpLocator.CityName.IsSet() && !userIpLocator.CityName.Equals("-"))
            {
                this.Input.City = userIpLocator.CityName;
                this.ModelState.Remove("Input.City");
            }
        }

        await this.ShowPostedFormAsync();

        return userIpLocator is null
                   ? this.PageBoardContext.Notify(this.GetText("EDIT_PROFILE", "LOCATION_NOT_FOUND"), MessageTypes.warning)
                   : this.Page();
    }

    /// <summary>
    /// Another country was selected (the form is sent without a button): shows the regions of the country, the entered
    /// values stay.
    /// </summary>
    /// <returns>IActionResult.</returns>
    public async Task<IActionResult> OnPostAsync()
    {
        if (this.Get<IDataCache>()[string.Format(Constants.Cache.EditUser, $"{this.Input.UserId}-{this.PageBoardContext.PageUserID}")] is not
            Tuple<User, AspNetUsers, Rank, VAccess> user)
        {
            return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_EditUser, new { u = this.Input.UserId });
        }

        this.EditUser = user;

        await this.ShowPostedFormAsync();

        return this.Page();
    }

    /// <summary>
    /// Loads the lists and the custom fields for the posted values.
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
    private async Task<IActionResult> BindDataAsync(int userId)
    {
        if (this.Get<IDataCache>()[string.Format(Constants.Cache.EditUser, $"{userId}-{this.PageBoardContext.PageUserID}")] is not Tuple<User, AspNetUsers, Rank, VAccess> user)
        {
            return this.Get<ILinkBuilder>().Redirect(
                ForumPages.Admin_EditUser,
                new {
                    u = userId
                });
        }

        this.EditUser =
            user;

        this.Input.Birthday =
            this.EditUser.Item2.Profile_Birthday.HasValue && this.EditUser.Item2.Profile_Birthday.Value >
            DateTimeHelper.SqlDbMinTime()
                ? this.EditUser.Item2.Profile_Birthday.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                : string.Empty;

        this.Input.DisplayName = this.EditUser.Item1.DisplayName;
        this.Input.City = this.EditUser.Item2.Profile_City;
        this.Input.Location = this.EditUser.Item2.Profile_Location;
        this.Input.HomePage = this.EditUser.Item2.Profile_Homepage;
        this.Input.RealName = this.EditUser.Item2.Profile_RealName;
        this.Input.Occupation = this.EditUser.Item2.Profile_Occupation;
        this.Input.Interests = this.EditUser.Item2.Profile_Interests;
        this.Input.Blog = this.EditUser.Item2.Profile_Blog;

        this.LoadCountriesAndRegions(this.EditUser.Item2.Profile_Country);

        this.LoadGenders(this.EditUser.Item2.Profile_Gender);

        await this.LoadCustomProfileAsync();

        return this.Page();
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

        // an unknown value is shown as the first one
        genders[genderSelectedItem >= 0 && genderSelectedItem < genders.Count ? genderSelectedItem : 0].Selected = true;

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

            if (this.EditUser.Item2.Profile_Region.IsSet())
            {
                regions.ForEach(
                    region =>
                    {
                        if (region.Value == this.EditUser.Item2.Profile_Region.Trim())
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
    private async Task UpdateUserProfileAsync()
    {
        // the account as it is now: the one of the editor is older, saving it would restore the old password, address, ...
        var account = await this.Get<IAspNetUsersHelper>().GetUserAsync(this.EditUser.Item1.ProviderUserKey);

        if (account is null)
        {
            return;
        }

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

        // the minimum date is "no birthday" (the empty field showed it and it was saved)
        if (DateTimeHelper.TryReadDateField(
                this.Input.Birthday,
                this.PageBoardContext.BoardSettings.UseFarsiCalender && this.CurrentCultureInfo.IsFarsiCulture(),
                this.CurrentCultureInfo,
                out var userBirthdate) && userBirthdate > DateTimeHelper.SqlDbMinTime().Date)
        {
            // Attention! This is stored in profile in the user timezone date
            userProfile.Birthday = userBirthdate.Date;
        }

        account.Profile_Birthday = userProfile.Birthday;
        account.Profile_Blog = userProfile.Blog;
        account.Profile_Gender = userProfile.Gender;
        account.Profile_Homepage = userProfile.Homepage;
        account.Profile_Interests = userProfile.Interests;
        account.Profile_Location = userProfile.Location;
        account.Profile_Country = userProfile.Country;
        account.Profile_Region = userProfile.Region;
        account.Profile_City = userProfile.City;
        account.Profile_Occupation = userProfile.Occupation;
        account.Profile_RealName = userProfile.RealName;

        await this.Get<IAspNetUsersHelper>().UpdateUserAsync(account);
    }

    /// <summary>
    /// Saves the custom profile.
    /// </summary>
    private void SaveCustomProfile(int userId)
    {
        if (this.Input.CustomProfile.NullOrEmpty())
        {
            return;
        }

        this.GetRepository<ProfileCustom>().Delete(x => x.UserID == userId);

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
                    case DataType.Text:
                    case DataType.Number:
                    {
                        if (item.Value.IsSet())
                        {
                            this.GetRepository<ProfileCustom>().Insert(
                                new ProfileCustom
                                {
                                    UserID = userId,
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
                                UserID = userId,
                                ProfileDefinitionID = item.ID,
                                Value = item.Value
                            });

                        break;
                    }
                }
            });
    }
}