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

namespace YAF.Controls;

using System.Text.RegularExpressions;

using FarsiLibrary.Utils;

using YAF.Types.EventProxies;
using YAF.Types.Interfaces.Events;
using YAF.Types.Models.Identity;
using YAF.Web.Controls;
using YAF.Types.Models;

/// <summary>
/// The edit users profile.
/// </summary>
public partial class EditUsersProfile : BaseUserControl
{
    private List<ProfileCustom> userProfileCustom;

    /// <summary>
    /// Gets the current Culture information.
    /// </summary>
    /// <value>
    /// The current Culture information.
    /// </value>
    private CultureInfo CurrentCultureInfo
    {
        get
        {
            if (field != null)
            {
                return field;
            }

            field = CultureInfo.CreateSpecificCulture(this.GetCulture(true));

            return field;
        }
    }

    /// <summary>
    /// Gets the User Data.
    /// </summary>
    public Tuple<User, AspNetUsers, Rank, VAccess> User { get; set; }

    private IEnumerable<ProfileCustom> UserProfileCustom =>
        this.userProfileCustom ??= this.GetRepository<ProfileCustom>().Get(p => p.UserID == this.User.Item1.ID);

    private IList<ProfileDefinition> ProfileDefinitions =>
        field ??= this.GetRepository<ProfileDefinition>().GetByBoardId();

    /// <summary>
    /// Handles the Click event of the Cancel control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void CancelClick(object sender, EventArgs e)
    {
        this.Get<LinkBuilder>().Redirect(
            this.PageBoardContext.CurrentForumPage.IsAdminPage ? ForumPages.Admin_Users : ForumPages.MyAccount);
    }

    /// <summary>
    /// Gets the posted values of the custom profile fields (the ids and the texts).
    /// </summary>
    /// <returns>The posted values.</returns>
    private List<ProfileDefinition> GetPostedCustomProfile()
    {
        return
        [
            .. this.CustomProfile.Items.Cast<RepeaterItem>()
                .Where(x => x.ItemType is ListItemType.Item or ListItemType.AlternatingItem).Select(item =>
                    new ProfileDefinition
                    {
                        ID = item.FindControlAs<HiddenField>("DefID").Value.ToType<int>(),
                        Value = item.FindControlAs<TextBox>("DefText").Text
                    })
        ];
    }

    /// <summary>
    /// Limits the value to the length of the field (0 = no limit).
    /// </summary>
    /// <param name="profileDef">The field definition.</param>
    /// <param name="value">The value.</param>
    /// <returns>The value of the allowed length.</returns>
    private static string LimitToLength(ProfileDefinition profileDef, string value)
    {
        return profileDef.Length > 0 && value.Length > profileDef.Length ? value.Substring(0, profileDef.Length) : value;
    }

    /// <summary>
    /// Handles the OnItemDataBound event of the CustomProfile control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="RepeaterItemEventArgs"/> instance containing the event data.</param>
    protected void CustomProfile_OnItemDataBound(object sender, RepeaterItemEventArgs e)
    {
        if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
        {
            return;
        }

        var profileDef = (ProfileDefinition)e.Item.DataItem;

        var hidden = e.Item.FindControlAs<HiddenField>("DefID");
        var label = e.Item.FindControlAs<Label>("DefLabel");
        var textBox = e.Item.FindControlAs<TextBox>("DefText");
        var requiredMessage = e.Item.FindControlAs<LocalizedLabel>("RequiredMessage");

        var checkPlaceHolder = e.Item.FindControlAs<PlaceHolder>("CheckPlaceHolder");
        var check = e.Item.FindControlAs<CheckBox>("DefCheck");

        hidden.Value = profileDef.ID.ToString();

        label.Text = this.HtmlEncode(profileDef.Name);

        var userValue = this.UserProfileCustom.FirstOrDefault(p => p.ProfileDefinitionID == profileDef.ID);

        var type = profileDef.DataType.ToEnum<DataType>();

        if (profileDef.Required)
        {
            requiredMessage.Param0 = this.HtmlEncode(profileDef.Name);
        }

        switch (type)
        {
            case DataType.Text:
                {
                    textBox.MaxLength = profileDef.Length;
                    textBox.CssClass = "form-control";
                    textBox.Visible = true;

                    if (profileDef.DefaultValue.IsSet())
                    {
                        textBox.Text = profileDef.DefaultValue;
                    }

                    if (profileDef.Required)
                    {
                        textBox.Attributes.Add("required", "required");
                    }

                    if (userValue != null)
                    {
                        textBox.Text = userValue.Value;
                    }

                    label.AssociatedControlID = textBox.ID;

                    break;
                }
            case DataType.Number:
                {
                    textBox.TextMode = TextBoxMode.Number;
                    textBox.MaxLength = profileDef.Length;
                    textBox.CssClass = "form-control";
                    textBox.Visible = true;

                    if (profileDef.DefaultValue.IsSet())
                    {
                        textBox.Text = profileDef.DefaultValue;
                    }

                    if (profileDef.Required)
                    {
                        textBox.Attributes.Add("required", "required");
                    }

                    if (userValue != null)
                    {
                        textBox.Text = userValue.Value;
                    }

                    label.AssociatedControlID = textBox.ID;

                    break;
                }
            case DataType.Check:
                {
                    checkPlaceHolder.Visible = true;

                    if (profileDef.DefaultValue.IsSet())
                    {
                        check.Checked = profileDef.DefaultValue.ToType<bool>();
                    }

                    if (userValue != null)
                    {
                        check.Checked = userValue.Value.ToType<bool>();
                    }

                    check.Text = this.HtmlEncode(profileDef.Name);
                    label.Visible = false;

                    break;
                }
        }
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void Page_Load(object sender, EventArgs e)
    {
        this.PageBoardContext.PageElements.RegisterJsBlockStartup(
            nameof(JavaScriptBlocks.FormValidatorJs),
            JavaScriptBlocks.FormValidatorJs(this.UpdateProfile.ClientID));

        this.Gender.DataSource = StaticDataHelper.Gender();
        this.Gender.DataValueField = "Value";
        this.Gender.DataTextField = "Name";

        // End Modifications for enhanced profile
        this.DisplayNamePlaceholder.Visible = this.PageBoardContext.BoardSettings.EnableDisplayName &&
                                              this.PageBoardContext.BoardSettings.AllowDisplayNameModification;

        // override placeholders for DNN, dnn users should only see the forum settings but not the profile page
        if (Config.IsAnyPortal)
        {
            this.ProfilePlaceHolder.Visible = false;

            this.IMServicesPlaceHolder.Visible = false;
        }

        this.BindData();
    }

    /// <summary>
    /// Saves the Updated Profile
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void UpdateProfileClick(object sender, EventArgs e)
    {
        var userName = this.User.Item1.DisplayOrUserName();

        if (this.HomePage.Text.IsSet())
        {
            // add http:// by default
            if (!Regex.IsMatch(this.HomePage.Text.Trim(), @"^(http|https|ftp|ftps|git|svn|news)\://.*"))
            {
                this.HomePage.Text = $"https://{this.HomePage.Text.Trim()}";
            }

            if (!ValidationHelper.IsValidURL(this.HomePage.Text))
            {
                this.PageBoardContext.Notify(this.GetText("PROFILE", "BAD_HOME"), MessageTypes.warning);
                return;
            }

            // the bot check is for the own profile: a homepage saved by an admin (Admin > Edit User) logged the user as a
            // spam bot ("user was deleted and ... banned")
            if (!this.PageBoardContext.CurrentForumPage.IsAdminPage
                && this.User.Item1.NumPosts < this.PageBoardContext.BoardSettings.IgnoreSpamWordCheckPostCount
                && this.Get<ISpamWordCheck>().CheckForSpamWord(this.HomePage.Text, out _))
            {
                // Check for spam
                switch (this.PageBoardContext.BoardSettings.BotHandlingOnRegister)
                {
                    // Log and Send Message to Admins
                    case 1:
                        this.Logger.Log(
                            null,
                            "Bot Detected",
                            $"Internal Spam Word Check detected a SPAM BOT: (user name : '{userName}', user id : '{this.User.Item1.ID}') after the user changed the profile Homepage url to: {this.HomePage.Text}",
                            EventLogTypes.SpamBotDetected);
                        break;
                    case 2:
                    {
                        this.Logger.Log(
                            null,
                            "Bot Detected",
                            $"Internal Spam Word Check detected a SPAM BOT: (user name : '{userName}', user id : '{this.User.Item1.ID}') after the user changed the profile Homepage url to: {this.HomePage.Text}, user was deleted and the name, email and IP Address are banned.",
                            EventLogTypes.SpamBotDetected);

                        // Kill user
                        this.Get<IAspNetUsersHelper>().DeleteAndBanUser(
                            this.User.Item1,
                            this.User.Item2,
                            this.User.Item1.IP);

                        // the user is deleted: logged out, nothing is saved
                        this.Get<IAspNetUsersHelper>().SignOut();
                        System.Web.Security.FormsAuthentication.SignOut();
                        this.Get<LinkBuilder>().Redirect(ForumPages.Board);
                        return;
                    }
                }
            }
        }

        if (this.Weblog.Text.IsSet() && !ValidationHelper.IsValidURL(this.Weblog.Text.Trim()))
        {
            this.PageBoardContext.Notify(this.GetText("PROFILE", "BAD_WEBLOG"), MessageTypes.warning);
            return;
        }

        if (this.Xmpp.Text.IsSet() && !ValidationHelper.IsValidXmpp(this.Xmpp.Text))
        {
            this.PageBoardContext.Notify(this.GetText("PROFILE", "BAD_XMPP"), MessageTypes.warning);
            return;
        }

        // the profile shows it as link (a javascript: address was run by the visitors of the profile)
        if (this.Facebook.Text.IsSet() && !ValidationHelper.IsLinkUrl(this.Facebook.Text))
        {
            this.PageBoardContext.Notify(this.GetText("PROFILE", "BAD_FACEBOOK"), MessageTypes.warning);
            return;
        }

        string displayName = null;

        if (this.PageBoardContext.BoardSettings.EnableDisplayName && this.PageBoardContext.BoardSettings.AllowDisplayNameModification)
        {
            // Check if name matches the required minimum length
            if (this.DisplayName.Text.Trim().Length < this.PageBoardContext.BoardSettings.DisplayNameMinLength)
            {
                // the "too short" message (it showed the "too long" message)
                this.PageBoardContext.Notify(
                    string.Format(
                        this.GetText("REGISTER", "USERNAME_TOOSMALL"),
                        this.PageBoardContext.BoardSettings.DisplayNameMinLength),
                    MessageTypes.warning);

                return;
            }

            // Check if name matches the required minimum length
            if (this.DisplayName.Text.Length > this.PageBoardContext.BoardSettings.UserNameMaxLength)
            {
                this.PageBoardContext.Notify(
                    this.GetTextFormatted("USERNAME_TOOLONG", this.PageBoardContext.BoardSettings.UserNameMaxLength),
                    MessageTypes.warning);

                return;
            }

            if (this.DisplayName.Text.Trim() != this.User.Item1.DisplayName)
            {
                // the same rules as at the registration (no guest name, bad word or semicolon)
                if (!UserHelper.IsAllowedName(this.DisplayName.Text, this.PageBoardContext.PageBoardID))
                {
                    this.PageBoardContext.Notify(this.GetText("REGISTER", "BAD_USERNAME"), MessageTypes.warning);

                    return;
                }

                if (this.Get<IUserDisplayName>().FindUserByName(this.DisplayName.Text.Trim()) != null)
                {
                    this.PageBoardContext.Notify(
                        this.GetText("REGISTER", "ALREADY_REGISTERED_DISPLAYNAME"),
                        MessageTypes.warning);

                    return;
                }

                displayName = this.DisplayName.Text.Trim();
            }
        }

        if (this.Interests.Text.Trim().Length > 4000)
        {
            this.PageBoardContext.Notify(
                this.GetTextFormatted("FIELD_TOOLONG", this.GetText("EDIT_PROFILE", "INTERESTS"), 4000),
                MessageTypes.warning);

            return;
        }

        if (this.Occupation.Text.Trim().Length > 400)
        {
            this.PageBoardContext.Notify(
                this.GetTextFormatted("FIELD_TOOLONG", this.GetText("EDIT_PROFILE", "OCCUPATION"), 400),
                MessageTypes.warning);

            return;
        }

        // the other fields have to fit into their columns too (the homepage with the added "https://"), saving
        // failed with an error on SQL Server, MySQL and PostgreSQL
        var tooLong = new[]
                          {
                              (this.Realname.Text, "REALNAME2", 255), (this.City.Text, "CITY", 255),
                              (this.Location.Text, "WHERE", 255), (this.HomePage.Text, "HOMEPAGE2", 255),
                              (this.Weblog.Text, "WEBLOG2", 255), (this.Xmpp.Text, "XMPP", 255),
                              (this.Facebook.Text, "FACEBOOK", 400)
                          }.Find(field => (field.Text ?? string.Empty).Trim().Length > field.Item3);

        if (tooLong.Item2 != null)
        {
            this.PageBoardContext.Notify(
                this.GetTextFormatted("FIELD_TOOLONG", this.GetText("EDIT_PROFILE", tooLong.Item2), tooLong.Item3),
                MessageTypes.warning);

            return;
        }

        this.UpdateUserProfile();

        // the required fields and the types are taken from the database, number fields must be numbers
        if (this.CustomProfile.Visible)
        {
            var invalidField = CustomProfileHelper.FindInvalidField(
                this.ProfileDefinitions,
                this.GetPostedCustomProfile(),
                true,
                out var isNumberError);

            if (invalidField != null)
            {
                this.PageBoardContext.Notify(
                    string.Format(
                        this.GetText("EDIT_PROFILE", isNumberError ? "NEED_CUSTOM_NUMBER" : "NEED_CUSTOM"),
                        HttpUtility.HtmlEncode(invalidField.Name)),
                    MessageTypes.warning);

                return;
            }
        }

        // save display name
        this.GetRepository<User>().UpdateDisplayName(this.User.Item1, displayName);

        // Save Custom Profile
        if (this.CustomProfile.Visible)
        {
            this.GetRepository<ProfileCustom>().Delete(x => x.UserID == this.User.Item1.ID);

            this.CustomProfile.Items.Cast<RepeaterItem>().Where(x => x.ItemType is ListItemType.Item or ListItemType.AlternatingItem).ForEach(
                item =>
                    {
                        var id = item.FindControlAs<HiddenField>("DefID").Value.ToType<int>();
                        var profileDef = this.ProfileDefinitions.FirstOrDefault(x => x.ID == id);

                        // only the fields of the board (the id is sent by the client)
                        if (profileDef == null)
                        {
                            return;
                        }

                        var textBox = item.FindControlAs<TextBox>("DefText");
                        var check = item.FindControlAs<CheckBox>("DefCheck");

                        var type = profileDef.DataType.ToEnum<DataType>();

                        switch (type)
                        {
                            case DataType.Text:
                            case DataType.Number:
                            {
                                    if (textBox.Text.IsSet())
                                    {
                                        this.GetRepository<ProfileCustom>().Insert(
                                            new ProfileCustom
                                                {
                                                    UserID = this.User.Item1.ID,
                                                    ProfileDefinitionID = profileDef.ID,
                                                    Value = LimitToLength(profileDef, textBox.Text)
                                                });
                                    }

                                    break;
                                }
                            case DataType.Check:
                                {
                                    this.GetRepository<ProfileCustom>().Insert(
                                        new ProfileCustom
                                            {
                                                UserID = this.User.Item1.ID,
                                                ProfileDefinitionID = profileDef.ID,
                                                Value = check.Checked.ToString()
                                            });

                                    break;
                                }
                        }
                    });
        }

        // clear the cache for this user...
        this.Get<IRaiseEvent>().Raise(new UpdateUserEvent(this.User.Item1.ID));

        this.Get<IDataCache>().Clear();

        if (!this.PageBoardContext.CurrentForumPage.IsAdminPage)
        {
            this.Get<LinkBuilder>().Redirect(ForumPages.MyAccount);
        }
        else
        {
            this.BindData();
        }
    }

    /// <summary>
    /// Check if the Selected Country has any Regions
    /// and if yes load them.
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    protected void LookForNewRegions(object sender, EventArgs e)
    {
        if (this.Country.SelectedValue != null)
        {
            if (this.Country.SelectedValue.IsSet())
            {
                this.LookForNewRegionsBind(this.Country.SelectedValue);
                this.Region.DataBind();
            }
            else
            {
                this.Region.DataSource = null;
                this.RegionTr.Visible = false;
            }
        }
        else
        {
            this.Region.DataSource = null;
            this.Region.DataBind();
        }
    }

    /// <summary>
    /// Set the Location Info (Country and City) based on the users last IP
    /// </summary>
    /// <param name="sender">The sender.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void GetLocationOnClick(object sender, EventArgs e)
    {
        var userIpLocator = this.Get<IIpInfoService>().GetUserIpLocator(
            this.PageBoardContext.CurrentForumPage.IsAdminPage
                ? this.User.Item1.IP
                : this.Get<HttpRequestBase>().GetUserRealIPAddress());

        // the service is not reachable or does not know the address
        if (userIpLocator == null)
        {
            return;
        }

        if (userIpLocator.CountryCode.IsSet() && !userIpLocator.CountryCode.Equals("-"))
        {
            var countryItem = this.Country.Items.FindByValue(userIpLocator.CountryCode);

            if (countryItem != null)
            {
                this.Country.ClearSelection();
                countryItem.Selected = true;
            }
        }

        if (userIpLocator.CityName.IsSet() && !userIpLocator.CityName.Equals("-"))
        {
            this.City.Text = userIpLocator.CityName;
        }
    }

    /// <summary>
    /// Binds the data.
    /// </summary>
    private void BindData()
    {
        this.Country.DataSource = StaticDataHelper.Country();
        this.Country.DataValueField = "Value";
        this.Country.DataTextField = "Name";

        if (this.User.Item2.Profile_Country.IsSet())
        {
            this.LookForNewRegionsBind(this.User.Item2.Profile_Country);
        }

        this.DataBind();

        if (this.PageBoardContext.BoardSettings.UseFarsiCalender && this.CurrentCultureInfo.IsFarsiCulture())
        {
            this.Birthday.Text =
                this.User.Item2.Profile_Birthday.HasValue &&
                this.User.Item2.Profile_Birthday.Value > DateTimeHelper.SqlDbMinTime()
                    ? PersianDateConverter.ToPersianDate(this.User.Item2.Profile_Birthday.Value).ToString("d")
                    : string.Empty; // the smallest persian date (1/01/02) was saved as 1401/01/02 (2022)
        }
        else
        {
            this.Birthday.Text =
                this.User.Item2.Profile_Birthday.HasValue &&
                this.User.Item2.Profile_Birthday.Value > DateTimeHelper.SqlDbMinTime()
                    ? this.User.Item2.Profile_Birthday.Value.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
                    : string.Empty; // the minimum date is "no birthday" (it was shown and saved)

            this.Birthday.TextMode = TextBoxMode.Date;
        }

        this.DisplayName.Text = this.User.Item1.DisplayName;
        this.City.Text = this.User.Item2.Profile_City;
        this.Location.Text = this.User.Item2.Profile_Location;
        this.HomePage.Text = this.User.Item2.Profile_Homepage;
        this.Realname.Text = this.User.Item2.Profile_RealName;
        this.Occupation.Text = this.User.Item2.Profile_Occupation;
        this.Interests.Text = this.User.Item2.Profile_Interests;
        this.Weblog.Text = this.User.Item2.Profile_Blog;

        this.Facebook.Text = ValidationHelper.IsNumeric(this.User.Item2.Profile_Facebook)
                                 ? $"https://www.facebook.com/profile.php?id={this.User.Item2.Profile_Facebook}"
                                 : this.User.Item2.Profile_Facebook;

        this.Xmpp.Text = this.User.Item2.Profile_XMPP;
        // a gender of an older version that is no longer in the list is "other"
        this.Gender.SelectedIndex = this.User.Item2.Profile_Gender < this.Gender.Items.Count
                                        ? this.User.Item2.Profile_Gender
                                        : 0;

        if (this.User.Item2.Profile_Country.IsSet())
        {
            var countryItem = this.Country.Items.FindByValue(this.User.Item2.Profile_Country.Trim());
#pragma warning disable S1121 // false positive, a null-conditional assignment
            countryItem?.Selected = true;
#pragma warning restore S1121
        }

        if (this.User.Item2.Profile_Region.IsSet())
        {
            var regionItem = this.Region.Items.FindByValue(this.User.Item2.Profile_Region.Trim());
#pragma warning disable S1121 // false positive, a null-conditional assignment
            regionItem?.Selected = true;
#pragma warning restore S1121
        }

        if (!this.ProfileDefinitions.Any())
        {
            return;
        }

        this.CustomProfile.DataSource = this.ProfileDefinitions;
        this.CustomProfile.DataBind();

        if (!Config.IsAnyPortal)
        {
            this.CustomProfile.Visible = true;
        }
    }

    /// <summary>
    /// Update user Profile Info.
    /// </summary>
    private void UpdateUserProfile()
    {
        var country = this.Country.SelectedItem != null ? this.Country.SelectedItem.Value.Trim() : string.Empty;

        // the posted region of the selected country (the region list of the page has the regions of the saved country)
        var region = this.Get<HttpRequestBase>().Form[this.Region.UniqueID]?.Trim();

        if (country.IsNotSet() || region.IsNotSet() || StaticDataHelper.Region(country).All(r => r.Value != region))
        {
            region = string.Empty;
        }

        var userProfile = new ProfileInfo
                              {
                                  Country = country,
                                  Region = region,
                                  City = this.City.Text.Trim(),
                                  Location = this.Location.Text.Trim(),
                                  Homepage = this.HomePage.Text.Trim(),
                                  Facebook = this.Facebook.Text.Trim(),
                                  XMPP = this.Xmpp.Text.Trim(),
                                  RealName = this.Realname.Text.Trim(),
                                  Occupation = this.Occupation.Text.Trim(),
                                  Interests = this.Interests.Text.Trim(),
                                  Gender = this.Gender.SelectedIndex,
                                  Blog = this.Weblog.Text.Trim()
                              };

        DateTime userBirthdate;

        if (this.PageBoardContext.BoardSettings.UseFarsiCalender && this.CurrentCultureInfo.IsFarsiCulture())
        {
            try
            {
                var persianDate = new PersianDate(this.Birthday.Text.PersianNumberToEnglish());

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
            DateTimeHelper.TryReadDateField(this.Birthday.Text, this.CurrentCultureInfo, out userBirthdate);

            // the minimum date is "no birthday" (the empty field showed it and it was saved)
            if (userBirthdate > DateTimeHelper.SqlDbMinTime().Date)
            {
                // Attention! This is stored in profile in the user timezone date
                userProfile.Birthday = userBirthdate.Date;
            }
        }

        this.User.Item2.Profile_Birthday = userProfile.Birthday;
        this.User.Item2.Profile_Blog = userProfile.Blog;
        this.User.Item2.Profile_Gender = userProfile.Gender;
        this.User.Item2.Profile_Homepage = userProfile.Homepage;
        this.User.Item2.Profile_Facebook = userProfile.Facebook;
        this.User.Item2.Profile_Interests = userProfile.Interests;
        this.User.Item2.Profile_Location = userProfile.Location;
        this.User.Item2.Profile_Country = userProfile.Country;
        this.User.Item2.Profile_Region = userProfile.Region;
        this.User.Item2.Profile_City = userProfile.City;
        this.User.Item2.Profile_Occupation = userProfile.Occupation;
        this.User.Item2.Profile_RealName = userProfile.RealName;
        this.User.Item2.Profile_XMPP = userProfile.XMPP;

        this.Get<IAspNetUsersHelper>().Update(this.User.Item2);
    }

    /// <summary>
    /// Looks for new regions bind.
    /// </summary>
    /// <param name="country">The country.</param>
    private void LookForNewRegionsBind(string country)
    {
        var dt = StaticDataHelper.Region(country);

        // The first row is empty
        if (dt.Count > 1)
        {
            this.Region.DataSource = dt;
            this.Region.DataValueField = "Value";
            this.Region.DataTextField = "Name";
            this.RegionTr.Visible = true;
        }
        else
        {
            this.Region.DataSource = null;
            this.Region.DataBind();
            this.RegionTr.Visible = false;
            this.RegionTr.DataBind();
        }
    }

    /// <summary>
    /// Gets the culture.
    /// </summary>
    /// <param name="overrideByPageUserCulture">if set to <c>true</c> [override by page user culture].</param>
    /// <returns>
    /// The get culture.
    /// </returns>
    private string GetCulture(bool overrideByPageUserCulture)
    {
        // Language and culture
        var languageFile = this.PageBoardContext.BoardSettings.Language;
        var culture4Tag = this.PageBoardContext.BoardSettings.Culture;

        if (overrideByPageUserCulture)
        {
            if (this.PageBoardContext.PageUser.LanguageFile.IsSet())
            {
                languageFile = this.PageBoardContext.PageUser.LanguageFile;
            }

            if (this.PageBoardContext.PageUser.Culture.IsSet())
            {
                culture4Tag = this.PageBoardContext.PageUser.Culture;
            }
        }
        else
        {
            if (this.User.Item1.LanguageFile.IsSet())
            {
                languageFile = this.User.Item1.LanguageFile;
            }

            if (this.User.Item1.Culture.IsSet())
            {
                culture4Tag = this.User.Item1.Culture;
            }
        }

        // Get first default full culture from a language file tag.
        var langFileCulture = StaticDataHelper.CultureDefaultFromFile(languageFile);
        return langFileCulture.Substring(0, 2) == culture4Tag.Substring(0, 2) ? culture4Tag : langFileCulture;
    }
}