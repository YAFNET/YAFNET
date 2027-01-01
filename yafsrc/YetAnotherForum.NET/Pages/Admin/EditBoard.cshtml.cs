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

namespace YAF.Pages.Admin;

using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Rendering;
using YAF.Core.Extensions;
using YAF.Core.Helpers;
using YAF.Core.Model;
using YAF.Core.Services;
using YAF.Types.Extensions;
using YAF.Types.Interfaces.Identity;
using YAF.Types.Models;
using YAF.Types.Models.Identity;
using YAF.Types.Objects;

/// <summary>
/// Admin Edit Board Page
/// </summary>
public class EditBoardModel : AdminPage
{
    /// <summary>
    /// Gets or sets the input.
    /// </summary>
    [BindProperty]
    public EditBoardInputModel Input { get; set; }

    /// <summary>
    /// Gets or sets the cultures.
    /// </summary>
    /// <value>The cultures.</value>
    public SelectList Cultures { get; set; }

    /// <summary>
    /// Initializes a new instance of the <see cref="EditBoardModel"/> class.
    /// </summary>
    public EditBoardModel()
        : base("ADMIN_EDITBOARD", ForumPages.Admin_EditBoard)
    {
    }

    /// <summary>
    /// Only the host admin can use this page (like the list of the boards): it creates boards
    /// and changes any board, it can't be granted to the admins of a board.
    /// </summary>
    /// <param name="context">The context.</param>
    public override void OnPageHandlerExecuting(Microsoft.AspNetCore.Mvc.Filters.PageHandlerExecutingContext context)
    {
        if (!this.PageBoardContext.PageUser.UserFlags.IsHostAdmin)
        {
            context.Result = this.Get<ILinkBuilder>().AccessDenied();
        }
    }

    /// <summary>
    /// Creates page links for this page.
    /// </summary>
    public override void CreatePageLinks()
    {
        this.PageBoardContext.PageLinks.AddAdminIndex();
        this.PageBoardContext.PageLinks.AddLink(
            this.GetText("ADMIN_BOARDS", "TITLE"),
            this.Get<ILinkBuilder>().GetLink(ForumPages.Admin_Boards));
        this.PageBoardContext.PageLinks.AddLink(this.GetText("ADMIN_EDITBOARD", "TITLE"), string.Empty);
    }

    /// <summary>
    /// Creates the new Board.
    /// </summary>
    /// <param name="adminName">The admin name.</param>
    /// <param name="adminPassword">The admin password.</param>
    /// <param name="adminEmail">The admin email.</param>
    /// <param name="boardName">The board name.</param>
    /// <param name="boardDescription">Description of the board.</param>
    /// <param name="createUserAndRoles">Create user and roles.</param>
    /// <returns>Returns if the board was created or not</returns>
    private async Task<(bool Result, IdentityError Error)> CreateBoardAsync(
        string adminName,
        string adminPassword,
        string adminEmail,
        string boardName,
        string boardDescription,
        bool createUserAndRoles)
    {
        int newBoardId;
        var cult = StaticDataHelper.Cultures();
        var langFile = "english.json";

        cult.Where(c => c.CultureTag == this.Input.Culture).ForEach(c => langFile = c.CultureFile);

        if (createUserAndRoles)
        {
            var user = new AspNetUsers {
                Id = Guid.NewGuid().ToString(),
                ApplicationId = this.PageBoardContext.BoardSettings.ApplicationId,
                UserName = adminName,
                LoweredUserName = adminName.ToLower(),
                Email = adminEmail,
                LoweredEmail = adminEmail.ToLower(),
                IsApproved = true,

                // the host admin entered the address (sign-ins that require a confirmed account refused the admin)
                EmailConfirmed = true
            };

            // Create new admin users
            var result = await this.Get<IAspNetUsersHelper>().CreateUserAsync(user, adminPassword);

            if (!result.Succeeded)
            {
                return (false, result.Errors.FirstOrDefault());
            }

            // Create groups required for the new board
            await this.Get<IAspNetRolesHelper>().CreateRoleAsync("Administrators");
            await this.Get<IAspNetRolesHelper>().CreateRoleAsync("Registered Users");

            // Add new admin users to group
            this.Get<IAspNetRolesHelper>().AddUserToRole(user, "Administrators");

            // Create Board
            newBoardId = await this.DbCreateBoardAsync(boardName, boardDescription, langFile, user);
        }
        else
        {
            // new admin
            var newAdmin = this.PageBoardContext.MembershipUser;

            // Create Board
            newBoardId = await this.DbCreateBoardAsync(boardName, boardDescription, langFile, newAdmin);
        }

        if (newBoardId <= 0 || !this.Get<BoardConfiguration>().MultiBoardFolders)
        {
            return (true, null);
        }

        // Successfully created the new board (the root of the static files is not set by default, the board was
        // created but the page failed)
        var boardFolder = Path.Combine(
            this.Get<IWebHostEnvironment>().WebRootPath,
            this.Get<BoardConfiguration>().StaticFilesRoot ?? string.Empty,
            $"{newBoardId}/");

        // Create New Folders.
        if (!Directory.Exists(Path.Combine(boardFolder, "Images")))
        {
            // Create the Images Folders
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images"));

            // Create Sub Folders
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images", "Avatars"));
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images", "Categories"));
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images", "Forums"));
            Directory.CreateDirectory(Path.Combine(boardFolder, "Images", "Medals"));
        }

        if (!Directory.Exists(Path.Combine(boardFolder, "Uploads")))
        {
            Directory.CreateDirectory(Path.Combine(boardFolder, "Uploads"));
        }

        return (true, null);
    }

    /// <summary>
    /// Handles the Load event of the Page control.
    /// </summary>
    public IActionResult OnGet(int b)
    {
        this.Input = new EditBoardInputModel();

        this.BindCultures(this.PageBoardContext.BoardSettings.Culture);

        if (b > 0)
        {
            var board = this.GetRepository<Board>().GetById(b);

            if (board is null)
            {
                return this.Get<ILinkBuilder>().RedirectInfoPage(InfoMessage.Invalid);
            }

            this.Input.Id = board.ID;

            this.Input.Name = board.Name;
            this.Input.Description = board.Description;

            // the culture of the edited board (not of the current board)
            var culture = this.GetRepository<Registry>().GetSingle(r => r.Name == "culture" && r.BoardID == board.ID)?.Value;

            if (culture.IsSet())
            {
                this.BindCultures(culture);
            }
        }
        else
        {
            this.Input.UserName = this.AspNetUser.UserName;
            this.Input.UserEmail = this.AspNetUser.Email;
        }

        return this.Page();
    }

    /// <summary>
    /// Save Current board / Create new Board
    /// </summary>
    public async Task<IActionResult> OnPostSaveAsync()
    {
        // the page is shown again with a warning
        this.BindCultures(this.Input.Culture);

        int? b = this.Input.Id == 0 ? null : this.Input.Id;

        // the browser accepts spaces for a required field
        var missing = this.GetMissingField(!b.HasValue && this.Input.CreateAdminUser);

        if (missing is not null)
        {
            return this.PageBoardContext.Notify(this.GetText("ADMIN_EDITBOARD", missing), MessageTypes.warning);
        }

        if (!b.HasValue && this.Input.CreateAdminUser && this.Input.UserPass1 != this.Input.UserPass2)
        {
            return this.PageBoardContext.Notify(
                this.GetText("ADMIN_EDITBOARD", "MSG_PASS_MATCH"),
                MessageTypes.warning);
        }

        if (b.HasValue)
        {
            var cult = StaticDataHelper.Cultures();

            // the language file of the culture (like a new board), "en-US" is no language file
            var langFile = "english.json";

            cult.Where(dataRow => dataRow.CultureTag == this.Input.Culture).ForEach(row => langFile = row.CultureFile);

            // Save current board settings (the description is optional, an empty field is not sent)
            this.GetRepository<Board>().Save(b.Value, this.Input.Name.Trim(), this.Input.Description?.Trim() ?? string.Empty, langFile,
                this.Input.Culture);
        }
        else
        {
            bool boardCreated;
            IdentityError error;

            // Create board
            if (this.Input.CreateAdminUser)
            {
                var result = await this.CreateBoardAsync(
                    this.Input.UserName.Trim(),
                    this.Input.UserPass1,
                    this.Input.UserEmail.Trim(),
                    this.Input.Name.Trim(),
                    (this.Input.Description?.Trim() ?? string.Empty),
                    true);

                boardCreated = result.Result;
                error = result.Error;
            }
            else
            {
                // create admin user from logged-in user...
                var result = await this.CreateBoardAsync(null, null, null, this.Input.Name.Trim(), (this.Input.Description?.Trim() ?? string.Empty), false);

                boardCreated = result.Result;
                error = result.Error;
            }

            if (!boardCreated)
            {
                return this.PageBoardContext.Notify(
                    $"Create User Failed: {error.Description}",
                    MessageTypes.danger);
            }
        }

        // Done
        this.PageBoardContext.BoardSettings = null;

        return this.Get<ILinkBuilder>().Redirect(ForumPages.Admin_Boards);
    }

    /// <summary>
    /// Creates the board in the database.
    /// </summary>
    /// <param name="boardName">
    /// Name of the board.
    /// </param>
    /// <param name="boardDescription">
    /// Description of the board.
    /// </param>
    /// <param name="langFile">
    /// The language file.
    /// </param>
    /// <param name="newAdmin">
    /// The new admin.
    /// </param>
    /// <returns>
    /// Returns the New Board ID
    /// </returns>
    private void BindCultures(string selectedCulture)
    {
        this.Cultures = new SelectList(
            StaticDataHelper.Cultures().OrderBy(x => x.CultureNativeName),
            "CultureTag",
            "CultureNativeName",
            selectedCulture);
    }

    private async Task<int> DbCreateBoardAsync(string boardName, string boardDescription, string langFile, AspNetUsers newAdmin)
    {
        var newBoardId = await this.GetRepository<Board>().CreateAsync(
            boardName,
            boardDescription,
            this.PageBoardContext.BoardSettings.ForumEmail,
            this.Input.Culture,
            langFile,
            newAdmin.UserName,
            newAdmin.Email,
            newAdmin.Id,
            this.PageBoardContext.PageUser.UserFlags.IsHostAdmin,
            string.Empty,
            this.HttpContext.GetUserRealIPAddress());

        // load default bbcode if available...
        await using (var stream = this.OpenResource("bbCodeExtensions.xml"))
        {
            if (stream is not null)
            {
                await this.Get<IDataImporter>().BBCodeExtensionImportAsync(newBoardId, stream, true);
            }
        }

        // load default spam word if available...
        await using (var stream = this.OpenResource("SpamWords.xml"))
        {
            if (stream is not null)
            {
                this.Get<IDataImporter>().SpamWordsImport(newBoardId, stream);
            }
        }

        return newBoardId;
    }

    /// <summary>
    /// Opens a file of the resources folder, null if there is none.
    /// </summary>
    /// <param name="file">The name of the file.</param>
    private FileStream OpenResource(string file)
    {
        var path = Path.Combine(this.Get<IWebHostEnvironment>().WebRootPath, this.Get<BoardFolders>().Resources, file);

        return System.IO.File.Exists(path) ? System.IO.File.OpenRead(path) : null;
    }

    /// <summary>
    /// Gets the message of the first required field without a value, null if all are filled.
    /// </summary>
    /// <param name="withAdminUser">The board gets a new admin user, its fields are required too.</param>
    private string GetMissingField(bool withAdminUser)
    {
        if (this.Input.Name.IsNotSet())
        {
            return "MSG_NAME_BOARD";
        }

        if (!withAdminUser)
        {
            return null;
        }

        if (this.Input.UserName.IsNotSet())
        {
            return "MSG_NAME_ADMIN";
        }

        if (this.Input.UserEmail.IsNotSet())
        {
            return "MSG_EMAIL_ADMIN";
        }

        return this.Input.UserPass1.IsNotSet() ? "MSG_PASS_ADMIN" : null;
    }
}