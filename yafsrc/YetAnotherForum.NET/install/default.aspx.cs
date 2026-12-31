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

namespace YAF.Install;

using System.Configuration;
using System.Security.Permissions;
using System.Web.UI;

using YAF.Core.Context;
using YAF.Types.Interfaces.Data;
using YAF.Types.Models.Identity;
using YAF.Types.Models;

/// <summary>
///     The Install Page.
/// </summary>
public partial class install : BasePage, IHaveServiceLocator
{
    /// <summary>
    ///     The _config.
    /// </summary>
    private readonly ConfigHelper config = new ();

    /// <summary>
    ///     The _load message.
    /// </summary>
    private string loadMessage = string.Empty;

    public ILocalization Localization => this.Get<ILocalization>();

    /// <summary>
    ///     Gets the install service.
    /// </summary>
    public InstallService InstallService => this.Get<InstallService>();

    /// <summary>
    /// Gets a value indicating whether is forum installed.
    /// </summary>
    /// <remarks>
    /// A database that can't be opened (e.g. the connection string selected in the wizard) has no forum. The database
    /// of the forum itself is checked before (<see cref="Page_Init"/>).
    /// </remarks>
    public bool IsForumInstalled => this.DbAccess.TestConnection(out _) && this.InstallService.IsForumInstalled;

    /// <summary>
    ///     Gets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    /// Gets the database access.
    /// </summary>
    /// <value>
    /// The database access.
    /// </value>
    public IDbAccess DbAccess => this.Get<IDbAccess>();

    /// <summary>
    ///     Gets CurrentConnString.
    /// </summary>
    private string CurrentConnString
    {
        get
        {
            var connName = this.lbConnections.SelectedValue;

            return connName.IsSet()
                       ? ConfigurationManager.ConnectionStrings[connName].ConnectionString
                       : string.Empty;
        }
    }

    /// <summary>
    ///     Gets or sets CurrentWizardStepID.
    /// </summary>
    private string CurrentWizardStepID
    {
        get => this.InstallWizard.WizardSteps[this.InstallWizard.ActiveStepIndex].ID;

        set
        {
            var index = this.IndexOfWizardId(value);
            if (index >= 0)
            {
                this.InstallWizard.ActiveStepIndex = index;
            }
        }
    }

    /// <summary>
    /// Handles the Initialize event of the Page control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void Page_Init(object sender, EventArgs e)
    {
        // the installed forum keeps its connection (the wizard is closed): the connection string provider is shared
        // by all requests, every request of the wizard wrapped the provider of the forum again
        if (Config.IsAnyPortal)
        {
            return;
        }

        // the wizard stays closed while the database of the forum can't be opened: it is maybe installed
        if (Config.ConnectionString.IsSet() && !this.DbAccess.TestConnection(out var errorString))
        {
            this.Session["StartupException"] = errorString;
            this.Get<HttpResponseBase>().Redirect($"{BoardInfo.ForumClientFileRoot}error.aspx");
            return;
        }

        if (this.IsForumInstalled)
        {
            return;
        }

        // set the connection string provider...
        var information = this.DbAccess.Information;
        var previousProvider = information.ConnectionString;

        string DynamicConnectionString() => this.CurrentConnString.IsSet() ? this.CurrentConnString : previousProvider();

        information.ConnectionString = DynamicConnectionString;

        // only for this request (the next request of the wizard sets it again)
        this.Unload += (_, _) => information.ConnectionString = previousProvider;
    }

    /// <summary>
    /// Test's the DB Connection
    /// </summary>
    /// <param name="sender">
    /// The source of the event.
    /// </param>
    /// <param name="e">
    /// The <see cref="System.EventArgs"/> instance containing the event data.
    /// </param>
    protected void TestDBConnectionManual_Click(object sender, EventArgs e)
    {
        // attempt to connect DB...
        if (!this.InstallService.TestDatabaseConnection(out var message))
        {
            UpdateInfoPanel(
                this.ManualConnectionInfoHolder,
                this.lblConnectionDetailsManual,
                this.Localization.GetText("ConnectionDetails"),
                $"{this.Localization.GetText("ConnectionFailed")} {message}",
                "danger");
        }
        else
        {
            UpdateInfoPanel(
                this.ManualConnectionInfoHolder,
                this.lblConnectionDetailsManual,
                this.Localization.GetText("ConnectionDetails"),
            this.Localization.GetText("ConnectionSuccess"),
                "success");
        }
    }

    /// <summary>
    /// Test's the DB Connection
    /// </summary>
    /// <param name="sender">
    /// The source of the event.
    /// </param>
    /// <param name="e">
    /// The <see cref="System.EventArgs"/> instance containing the event data.
    /// </param>
    protected void TestDBConnection_Click(object sender, EventArgs e)
    {
        if (!this.InstallService.TestDatabaseConnection(out var message))
        {
            UpdateInfoPanel(
                this.ConnectionInfoHolder,
                this.lblConnectionDetails,
                this.Localization.GetText("ConnectionDetails"),
                $"{this.Localization.GetText("ConnectionFailed")} {message}",
                "danger");
        }
        else
        {
            UpdateInfoPanel(
                this.ConnectionInfoHolder,
                this.lblConnectionDetails,
                this.Localization.GetText("ConnectionDetails"),
            this.Localization.GetText("ConnectionSuccess"),
                "success");
        }
    }

    /// <summary>
    /// Test's the Application Permissions
    /// </summary>
    /// <param name="sender">
    /// The source of the event.
    /// </param>
    /// <param name="e">
    /// The <see cref="System.EventArgs"/> instance containing the event data.
    /// </param>
    protected void TestPermissions_Click(object sender, EventArgs e)
    {
        this.CheckWritePermission();
    }

    /// <summary>
    /// Send a test email
    /// </summary>
    /// <param name="sender">
    /// The source of the event.
    /// </param>
    /// <param name="e">
    /// The <see cref="System.EventArgs"/> instance containing the event data.
    /// </param>
    protected void TestSmtp_Click(object sender, EventArgs e)
    {
        try
        {
            this.Get<IMailService>().Send(
                this.txtTestFromEmail.Text.Trim(),
                this.txtTestToEmail.Text.Trim(),
                this.txtTestFromEmail.Text.Trim(),
                this.Localization.GetText("SmtpTestSubject"),
            this.Localization.GetText("SmtpTestBody"));

            // success
            UpdateInfoPanel(
                this.SmtpInfoHolder,
                this.lblSmtpTestDetails,
                this.Localization.GetText("SmtpTestDetails"),
            this.Localization.GetText("SmtpTestSuccess"),
                "success");
        }
        catch (Exception x)
        {
            UpdateInfoPanel(
                this.SmtpInfoHolder,
                this.lblSmtpTestDetails,
                this.Localization.GetText("SmtpTestDetails"),
                $"{this.Localization.GetText("ConnectionFailed")} {x.Message}",
                "danger");
        }
    }

    /// <summary>
    /// Handles the ActiveStepChanged event of the Wizard control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="EventArgs"/> instance containing the event data.</param>
    protected void Wizard_ActiveStepChanged(object sender, EventArgs e)
    {
        var previousVisible = false;

        switch (this.CurrentWizardStepID)
        {
            case "WizDatabaseConnection":
                previousVisible = true;

                // fill with connection strings...
                this.FillWithConnectionStrings();
                break;
            case "WizManualDatabaseConnection":
                this.lblAppSettingsFile.Text = "app.config";

                previousVisible = true;
                break;
            case "WizTestSettings":
                previousVisible = true;
                break;
            case "WizValidatePermission":
                break;
            case "WizMigratingUsers":

                // disable the next button...
                var btnNext =
                    this.InstallWizard.FindControlAs<Button>("StepNavigationTemplateContainerID$StepNextButton");
#pragma warning disable S1121 // false positive, a null-conditional assignment
                btnNext?.Enabled = false;
#pragma warning restore S1121

                break;
        }

        var btnPrevious =
            this.InstallWizard.FindControlAs<Button>("StepNavigationTemplateContainerID$StepPreviousButton");

#pragma warning disable S1121 // false positive, a null-conditional assignment
        btnPrevious?.Visible = previousVisible;
#pragma warning restore S1121
    }

    /// <summary>
    /// Handles the FinishButtonClick event of the Wizard control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="WizardNavigationEventArgs"/> instance containing the event data.</param>
    protected void Wizard_FinishButtonClick(object sender, WizardNavigationEventArgs e)
    {
        this.Get<HttpResponseBase>().Redirect("~/");
    }

    /// <summary>
    /// The wizard_ next button click.
    /// </summary>
    /// <param name="sender">
    /// The source of the event.
    /// </param>
    /// <param name="e">
    /// The <see cref="System.Web.UI.WebControls.WizardNavigationEventArgs"/> instance containing the event data.
    /// </param>
    protected void Wizard_NextButtonClick(object sender, WizardNavigationEventArgs e)
    {
        e.Cancel = true;

        switch (this.CurrentWizardStepID)
        {
            case "WizValidatePermission":
                e.Cancel = false;
                break;
            case "WizDatabaseConnection":

                // save the database settings...
                var type = this.UpdateDatabaseConnection();
                e.Cancel = false;

                switch (type)
                {
                    case UpdateDBFailureType.None:
                        this.CurrentWizardStepID = "WizTestSettings";
                        break;
                    case UpdateDBFailureType.AppSettingsWrite:
                        this.NoWriteAppSettingsHolder.Visible = true;
                        break;
                }

                break;
            case "WizManualDatabaseConnection":
                e.Cancel = false;
                break;
            case "WizTestSettings":
                e.Cancel = false;
                break;
            case "WizCreateForum":
                if (this.CreateForum())
                {
                    e.Cancel = false;
                }

                break;
            case "WizInitDatabase":
                if (this.InstallService.InitializeDatabase())
                {
                    e.Cancel = false;
                }

                break;
            case "WizWelcome":

                e.Cancel = false;

                this.CheckWritePermission();

                // move to upgrade..
                this.CurrentWizardStepID = "WizValidatePermission";
                break;
            case "WizFinished":
                break;
            default:
                throw new ArgumentNullException(
                    $"Installation Wizard step not handled: {this.InstallWizard.WizardSteps[e.CurrentStepIndex].ID}");
        }
    }

    /// <summary>
    /// The wizard_ previous button click.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="WizardNavigationEventArgs" /> instance containing the event data.</param>
    protected void Wizard_PreviousButtonClick(object sender, WizardNavigationEventArgs e)
    {
        if (this.CurrentWizardStepID == "WizTestSettings")
        {
            this.CurrentWizardStepID = "WizDatabaseConnection";
        }

        e.Cancel = false;
    }

    /// <summary>
    /// Validates write permission in a specific directory. Should be moved to YAF.Classes.Utils.
    /// </summary>
    /// <param name="directory">
    /// The directory.
    /// </param>
    /// <returns>
    /// The directory has write permission.
    /// </returns>
    private static bool DirectoryHasWritePermission(string directory)
    {
        bool hasWriteAccess;

        try
        {
            // see if we have permission
            var fp = new FileIOPermission(FileIOPermissionAccess.Write, directory);
            fp.Demand();

            hasWriteAccess = true;
        }
        catch
        {
            hasWriteAccess = false;
        }

        return hasWriteAccess;
    }

    /// <summary>
    /// The update info panel.
    /// </summary>
    /// <param name="infoHolder">The info holder.</param>
    /// <param name="detailsLiteral">The details literal.</param>
    /// <param name="detailsTitle">The details title.</param>
    /// <param name="info">The info.</param>
    /// <param name="cssClass">The CSS class.</param>
    private static void UpdateInfoPanel(
        Control infoHolder,
        ITextControl detailsLiteral,
        string detailsTitle,
        string info,
        string cssClass)
    {
        infoHolder.Visible = true;

        detailsLiteral.Text =
            $"<div class=\"alert alert-{cssClass}\"><span class=\"badge text-bg-{cssClass}\">{detailsTitle}</span> {info}</div>";
    }

    /// <summary>
    /// Updates the status label.
    /// </summary>
    /// <param name="theLabel">The label that's gone be updated.</param>
    /// <param name="status">The status.</param>
    private void UpdateStatusLabel(Label theLabel, bool status)
    {
        switch (status)
        {
            case false:
                theLabel.Text = this.Localization.GetText("No");
                theLabel.CssClass = "badge text-bg-danger float-end";
                break;
            case true:
                theLabel.Text = this.Localization.GetText("Yes");
                theLabel.CssClass = "badge text-bg-success float-end";
                break;
        }
    }

    /// <summary>
    /// Shows the error message.
    /// </summary>
    /// <param name="msg">The message.</param>
    private void ShowErrorMessage(string msg)
    {
        // the message is html of the page (it was escaped for a script: quotes were shown with a backslash, html in an
        // error message was rendered)
        msg = HttpUtility.HtmlEncode(msg);
        msg = msg.Replace("\r\n", "<br /><br />");
        msg = msg.Replace("\n", "<br />");
        this.loadMessage += msg;

        if (!this.loadMessage.IsSet())
        {
            return;
        }

        var errorMessage = this.InstallWizard.FindControlAs<PlaceHolder>("ErrorMessage");
        var errorMessageContent = this.InstallWizard.FindControlAs<Literal>("ErrorMessageContent");

        errorMessage.Visible = true;
        errorMessageContent.Text = this.loadMessage;

        this.loadMessage = string.Empty;
    }

    /// <summary>
    ///     Creates the forum.
    /// </summary>
    /// <returns>
    ///     The create forum.
    /// </returns>
    private bool CreateForum()
    {
        if (this.TheForumName.Text.IsNotSet())
        {
            this.ShowErrorMessage(this.Localization.GetText("ErrorBoardName"));
            return false;
        }

        if (this.ForumEmailAddress.Text.IsNotSet())
        {
            this.ShowErrorMessage(this.Localization.GetText("ErrorForumEmail"));
            return false;
        }

        var applicationId = Guid.NewGuid();

        if (this.UserName.Text.IsNotSet())
        {
            this.ShowErrorMessage(this.Localization.GetText("ErrorUserName"));
            return false;
        }

        if (this.AdminEmail.Text.IsNotSet())
        {
            this.ShowErrorMessage(this.Localization.GetText("ErrorUserEmail"));
            return false;
        }

        if (this.Password1.Text.IsNotSet())
        {
            this.ShowErrorMessage(this.Localization.GetText("ErrorPassword"));
            return false;
        }

        if (this.Password1.Text != this.Password2.Text)
        {
            this.ShowErrorMessage(this.Localization.GetText("PasswordNoMatch"));
            return false;
        }

        // fake the board settings
        BoardContext.Current.BoardSettings ??= new BoardSettings();

        // create the admin user...
        AspNetUsers user = new() {
                                     Id = Guid.NewGuid().ToString(),
                                     ApplicationId = applicationId,
                                     UserName = this.UserName.Text,
                                     LoweredUserName = this.UserName.Text,
                                     Email = this.AdminEmail.Text,
                                     IsApproved = true
                                 };

        var result = this.Get<IAspNetUsersHelper>().Create(user, this.Password1.Text);

        if (!result.Succeeded)
        {
            this.ShowErrorMessage($"{this.Localization.GetText("ErrorUserCreate")} - {result.Errors.FirstOrDefault()}");
            return false;
        }

        try
        {
            var prefix = Config.CreateDistinctRoles && Config.IsAnyPortal ? "YAF " : string.Empty;

            // add administrators and registered if they don't already exist...
            if (!this.Get<IAspNetRolesHelper>().RoleExists($"{prefix}Administrators"))
            {
                this.Get<IAspNetRolesHelper>().CreateRole($"{prefix}Administrators");
            }

            if (!this.Get<IAspNetRolesHelper>().RoleExists($"{prefix}Registered Users"))
            {
                this.Get<IAspNetRolesHelper>().CreateRole($"{prefix}Registered Users");
            }

            if (!this.Get<IAspNetRolesHelper>().IsUserInRole(user, $"{prefix}Administrators"))
            {
                this.Get<IAspNetRolesHelper>().AddUserToRole(user, $"{prefix}Administrators");
            }

            // logout administrator...
            this.Get<IAspNetUsersHelper>().SignOut();

            // init forum...
            this.InstallService.InitializeForum(
                applicationId,
                this.TheForumName.Text,
                this.Cultures.SelectedValue,
                this.ForumEmailAddress.Text,
                "YAFLogo.svg",
                this.ForumBaseUrlMask.Text,
                user.UserName,
                user.Email,
                user.Id);
        }
        catch (Exception x)
        {
            this.ShowErrorMessage(x.Message);
            return false;
        }

        return true;
    }

    /// <summary>
    ///     The fill with connection strings.
    /// </summary>
    private void FillWithConnectionStrings()
    {
        if (this.lbConnections.Items.Count != 0)
        {
            return;
        }

        ConfigurationManager.ConnectionStrings.Cast<ConnectionStringSettings>().ForEach(
            connectionString => this.lbConnections.Items.Add(connectionString.Name));

        var item = this.lbConnections.Items.FindByText("yafnet");

#pragma warning disable S1121 // false positive, a null-conditional assignment
        item?.Selected = true;
#pragma warning restore S1121
    }

    /// <summary>
    /// Indexes the of wizard ID.
    /// </summary>
    /// <param name="id">
    /// The id.
    /// </param>
    /// <returns>
    /// The index of wizard id.
    /// </returns>
    private int IndexOfWizardId(string id)
    {
        if (this.InstallWizard.FindWizardControlRecursive(id) is WizardStepBase step)
        {
            return this.InstallWizard.WizardSteps.IndexOf(step);
        }

        return -1;
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    /// <param name="sender">The source of the event.</param>
    /// <param name="e">The <see cref="System.EventArgs"/> instance containing the event data.</param>
    private void Page_Load(object sender, EventArgs e)
    {
        if (Config.IsAnyPortal)
        {
            this.Get<HttpResponseBase>().Redirect("~/");
            return;
        }

        if (this.IsForumInstalled)
        {
            this.Get<HttpResponseBase>().Redirect("~/");
            return;
        }

        var errorMessage = this.InstallWizard.FindControlAs<PlaceHolder>("ErrorMessage");

        if (this.loadMessage.IsNotSet())
        {
            errorMessage.Visible = false;
        }

        this.Localization.TransPage = "INSTALL";

        if (this.IsPostBack)
        {
            this.DataBind();
            return;
        }

        var languages = this.InstallWizard.FindControlAs<DropDownList>("Languages");

#pragma warning disable S1121 // false positive, a null-conditional assignment
        languages.Items.FindByValue(CultureInfo.CurrentCulture.Name)?.Selected = true;
#pragma warning restore S1121

        if (this.Session["InstallWizardFinal"] != null)
        {
            this.CurrentWizardStepID = "WizFinished";
            this.Session.Remove("InstallWizardFinal");
        }
        else
        {
            this.Cache[Constants.Cache.Version] = this.GetRepository<Registry>().GetDbVersion();

            this.CurrentWizardStepID = "WizWelcome";

            if (!this.IsForumInstalled)
            {
                // fake the board settings
                BoardContext.Current.BoardSettings = new BoardSettings();
            }

            this.Cultures.DataSource = StaticDataHelper.Cultures();
            this.Cultures.DataValueField = "CultureTag";
            this.Cultures.DataTextField = "CultureNativeName";

            this.DataBind();

            if (this.Cultures.Items.Count > 0)
            {
                this.Cultures.Items.FindByValue("en-US").Selected = true;
            }

            this.ForumBaseUrlMask.Text = BaseUrlBuilder.GetBaseUrlFromVariables();

            // Connection string parameters text boxes
            Enumerable.Range(1, 20).ForEach(
                paramNumber =>
                    {
                        var param = this.DbAccess.Information.DbConnectionParameters().Find(
                            p => p.ID == paramNumber);

                        var label = this.FindControlRecursiveAs<Label>($"Parameter{paramNumber}_Name");
#pragma warning disable S1121 // false positive, a null-conditional assignment
                        label?.Text = param != null ? param.Name : string.Empty;
#pragma warning restore S1121

                        var control = this.FindControlRecursive($"Parameter{paramNumber}_Value");

                        switch (control)
                        {
                            case TextBox textBox when param != null:
                                textBox.Text = param.Value;
                                textBox.Visible = true;
                                break;
                            case TextBox textBox:
                                textBox.Text = string.Empty;
                                textBox.Visible = false;
                                break;
                            case CheckBox checkBox when param != null:
                                checkBox.Checked = param.Value.ToType<bool>();
                                checkBox.Visible = true;
                                break;
                            case CheckBox checkBox:
                                checkBox.Checked = false;
                                checkBox.Visible = false;
                                break;
                        }
                    });
        }
    }

    /// <summary>
    ///     Updates the database connection.
    /// </summary>
    /// <returns>
    ///     The update database connection.
    /// </returns>
    private UpdateDBFailureType UpdateDatabaseConnection()
    {
        var selectedConnection = this.lbConnections.SelectedValue;
        if (selectedConnection == Config.ConnectionStringName)
        {
            return UpdateDBFailureType.None;
        }

        try
        {
            // have to write to the appSettings...
            if (!this.config.WriteAppSetting("YAF.ConnectionStringName", selectedConnection))
            {
                this.lblConnectionStringName.Text = selectedConnection;

                // failure to write App Settings ..
                return UpdateDBFailureType.AppSettingsWrite;
            }
        }
        catch
        {
            return UpdateDBFailureType.AppSettingsWrite;
        }

        return UpdateDBFailureType.None;
    }

    private void CheckWritePermission()
    {
        this.UpdateStatusLabel(this.lblPermissionApp, DirectoryHasWritePermission(this.Server.MapPath("~/")));

        this.UpdateStatusLabel(
            this.lblPermissionUpload,
            DirectoryHasWritePermission(this.Server.MapPath(this.Get<BoardFolders>().Uploads)));

        this.UpdateStatusLabel(
            this.PermissionAppData,
            DirectoryHasWritePermission(AppDomain.CurrentDomain.GetData("DataDirectory").ToString()));
    }
}