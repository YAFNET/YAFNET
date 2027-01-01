YetAnotherForum.NET Changelog
====================

# YetAnotherForum.NET v4.2.5
## 🐞 Bug fixes
* Lists with pages (members, dashboard...): an address with an unreadable page number (e.g. `?p=abc` of a broken link) was an error page
* New topic, reply: a member could make the own topic or reply persistent with a changed form (the option is only shown to admins and moderators), the prune of the forum did not delete the topic then
* Polls: the member who created a poll could still change it with the address of the edit page after the first vote (although the host setting forbids it) and after it was closed, only the button was hidden
* Unapproved posts: "Delete" erased a post that another moderator had approved in the meantime
* Login: the verification mail was not sent again when the email address has capital letters
* Edit settings: a new email address with capital letters could not be confirmed, the link of the mail was always refused
* Edit profile, Admin > Edit User > Profile: when another country was selected, the genders and the names of the custom fields were missing (own profile), and the page failed with an error (admin)
* Admin > Edit User > Profile: saving the profile restored the old password, email address and lock of the user if they were changed while the editor was open
* An account without roles in the board (the forum treats it as a guest) could open the pages that are only for members, as the guest user
* Passkeys: a new passkey and the login with a passkey always failed in a browser with the default settings (the browser hides the origin of the form because of the referrer policy `no-referrer`)
* Admin > Prune Topics: "{0} days" was shown behind the number of days
* Admin > Edit Forum: on a board without a category the page for a new forum was an error page
* Replace words: a word without a replacement (it should only be removed) was never replaced
* Banned names, email addresses, user agents and countries: the question before an entry is deleted showed only the name of the text
* Unapproved posts: the text of a post was shown as HTML code instead of formatted
* Moderate forum: the button that removes a member was called "Remove bookmark"
* Reported posts: the author had always the generated avatar with the initials, not the own one
* Accounts with a user name the forum does not allow anymore (e.g. with a space or an umlaut, of an upgraded forum or after the setting was changed) can be saved again: ASP.NET Core Identity checked the name with every change, so the profile was not saved although the forum said so, the password could not be changed and wrong passwords were not counted (no lockout). The name and the e-mail address are only checked if they are new
* Admin > BB Code Extensions: the title of the page for a new BB code was "Edit"
* Settings: a setting that was saved while a background task was running (search index, digest, mail with the errors of the event log) could get its old value back; the tasks save only their own values now
* Settings history: the format of the search index was listed as a change of the admin who saved the settings next
* Admin > Edit Language: saving a page with many texts (e.g. the host settings) ended with the error 400, the form had too many fields
* Spam check of posts: the address of a link or an image in BB code ([url=address]text[/url]) was not checked in a new topic, a reply and an edited post, only in a quick reply
* Scheduled topics were not checked for spam; a scheduled topic that is found as spam is refused when the host setting is to reject it or to flag it as unapproved
* Scheduled topics that need the approval of a moderator: the moderators got no email when the topic was published
* A guest could watch a topic with a changed form (all guests are the same user)
* The page of a single post (the link of a post, e.g. in a notification) didn't show which posts were changed since the last visit
* Polls: when a poll was closed, the members who had voted didn't see its choices and results, only the number of votes
* Move a post into a new topic: the title was not checked like the title of other topics (bad words, spaces at the start and end, at most 100 characters)
* Post history: an older version restored by a moderator was not in the moderation log
* Moderate forum, move topics: the warnings that no forum is selected or that the days of the link are missing were shown as an internal name instead of a text
* Edit poll: the field "days" showed one day more than left (5 days entered were 6), each save extended the poll
* Edit poll: with one free choice left the field for it was missing
* Private messages: the number of unread messages in the menu was up to 10 minutes late for the recipient, also for the welcome message and the message of a warning
* My drafts: the name of a topic or forum was still shown after the user lost the access to the forum
* Friends: taking back or denying a request that was accepted in the meantime removed the friendship only for one of the two
* Profile, team: the buttons for a private message and an email were shown although the member ignores the user (or the user can't send private messages yet), the pages behind them refused it
* Login box: after too many failed attempts "wrong password" was shown too, next to the message that the account is locked
* Members: the name of the filter was ignored when a letter was selected
* Profile: a friend who doesn't accept friend requests any more could not be removed on the profile page
* Active users: the word "Country" was shown instead of the name of the country
* Email to a member: the address of "Cancel" had the unchanged user name in it
* Albums: the title and the captions of an own album could still be changed with a changed form after the albums were turned off
* Admin > Edit User > Avatar: nothing was shown when the file is no image or no file was selected
* Admin > Edit User > Settings: an email address that another user has was called invalid
* Edit profile: the address of the blog was not checked for spam words, only the one of the home page
* Edit profile: a custom field with a default value could not be shown empty again after an entry was refused
* Edit signature: a signature that is too long after the bad words were replaced was saved, only the admin page refused it
* Avatar: the uploaded file stayed on the server when an image of the gallery was selected afterwards
* Admin > Spam protection: after an entry was deleted the searched text was still in the field, but the list showed all entries (only the spam words kept the search). The search stays now
* Admin > Banned IPs: deleting a ban that another admin had already deleted ended on an "access denied" page
* Admin > Banned Names, Banned User Agents: the exported file was called BannedEmailsExport.txt
* Admin > Banned Countries: saving without a country failed with an error
* Admin > Banned IPs: the log entry of a saved ban had no user (the one of a deleted ban had)
* Admin > Replace Words: the import took words that are no valid regular expression
* Admin > Edit User: when the editor was open for a long time, the changes of a tab were lost (the editor was only opened again)
* Admin > Edit User > Kill User: a suspended user was not in the moderation log and the event log
* Admin > Edit User > Suspend: the message was always in English, and the user got the mail about the end of the suspension again when the page was sent twice
* Admin > Edit User > Roles: with a changed form a user could lose the last role of the board
* Admin dashboard: an IP address that is banned in another board could not be banned, and the ban was not in the event log
* Admin dashboard: "Approve all" was not in the event log
* Dashboard: "Edit" in the menu of a banned visitor opened an empty dialog for a new ban
* Dashboard: the chosen number of entries of the unverified users was ignored, always the page size of the user was used
* Admin > Edit Forum: with a changed form an admin could give a role of another board, or an access mask of another board, access to a forum
* Admin > Edit Forum: a forum without a description could not be saved
* Admin > Edit Role: a new role could get an access mask of another board with a changed form
* Admin > Roles: adding a role twice (e.g. a double click) showed an error page
* Admin > New Board: the page did not wait until the default BB codes were imported
* Admin > Edit Medal: the mail about an award took the name of the medal from the sent form
* Admin > Audit Log: with a changed form an admin who can only open the audit log could delete the entries of the event log
* Admin > Board Settings: with a changed form a theme, culture or logo that does not exist, or the access mask of another board, could be saved
* The buttons add friend, remove friend, ignore and vote for the author of a post did nothing when the session was expired or another topic was opened in a second tab
* The pages of a topic no longer save all shown posts in the session of the user
* Topic: a member saw the buttons edit and delete at a guest post that was written from the same IP address, but the edit page refused the access
* The name of a guest (e.g. above a post, in the last posts below a reply) is no longer a link to the profile of the guest account
* New topic: the preview didn't save the draft, a text entered just before was lost when the page was closed; offline, "Cancel" was blocked
* BB code editor: the menu of the fonts was inside of its button (invalid HTML)
* Notifications, account: a filter that was changed while the list was still loading was ignored
* Account: the list of the own activities had empty entries when another member had mentioned the user
* Conversation of a post: the buttons of the editor (bold, link ...) in the dialog of the quick reply did nothing
* Moderation log: the tabs (all, about me, open appeals) on the second or a later page kept the page number and could show an empty list

# YetAnotherForum.NET v4.2.4
## 💫 New Features
* Topic status: a topic can have a status, e.g. "Resolved" in a support forum or "Implemented" for a feature request, shown as a badge next to the title in the topic lists and in the topic. The administrator defines the statuses of the board in Admin > Settings > Topic Statuses (name, color and icon of the badge, order); the member who started the topic and the moderators set it with "Edit Topic" or when editing the first post, a status can be for moderators only (the starter can then neither set nor remove it)
* Themes: new page Admin > Settings > Themes with all installed themes, each with a preview image (light and dark, split diagonally), version, author and website. "Preview" shows the whole forum in the theme, only to the admin, "Set theme for this board" makes it the theme of the board, "Download" creates a ZIP file of the theme; host admins can upload themes as ZIP files and delete uploaded themes
* Themes: with the new [Theme Builder](https://yafnet.github.io/YAFNET.ThemeBuilder/) a theme can be created in the browser (colors, shape and fonts, with a live preview in light and dark), "Create theme" on the page Themes opens it
* Right-to-left languages (Arabic, Hebrew, Persian): the pages are mirrored now, every style sheet of the forum and of all 29 themes has a second one for these languages (e.g. bootstrap-forum.rtl.min.css); before, only the text direction was changed, the margins, borders and the close buttons were on the wrong side. The arrows (e.g. previous and next topic) point into the reading direction, the text in the editor starts at the right side (also the list of the users for a mention, SCEditor 3.2.27), and the sub menus and the context menu open to the left. Source code, addresses and the BB codes in the text of a post are still shown from left to right, and a long entry of a select box (e.g. the time zone) is cut off at its end. An own theme without this file is shown as before, the theme kit creates it with the next build of the theme
* Themes: a theme folder can contain a package.json (name, version, description, author, homepage, license) and the preview images preview-light.webp and preview-dark.webp, the included themes have them; the theme kit creates the package.json of a new theme and copies both to the built theme
* Forum rules: a forum can have its own rules, a text with BB code that is entered in Admin > Edit Forum (empty: no rules). They are shown above the topics of the forum and when a new topic or a reply is written in it
* Private messages: a single message can be deleted by its author with the menu (three dots) in front of the message, it is deleted for the other member too and disappears immediately from the open pages of both

## 🛠️ Improvements
* Code blocks in posts ([code=csharp]): the syntax highlighter is TanStack Highlight now instead of Prism (no longer maintained in version 1), the scripts of the pages are smaller. The code has the colors of the theme (light and dark) instead of always a dark box, the line numbers stay visible when a long line is scrolled, and the copy button is translated; a theme can set its own colors with the CSS variables --yaf-code-*
* Board index: new look of the "Most Active Users" with the rank (gold, silver and bronze for the first three, members with the same number of posts share a rank), the avatar and a bar that compares the number of posts; the own row is highlighted, and the list uses several columns if there is room
* Images in posts and albums: the lightbox has a new look in the colors of the theme (light and dark) and uses the whole window, with the caption or file name (also on phones), previews of the other images, zoom to the original size, "Open original", "Download" and translated labels; only the shown image and its neighbours are loaded; the previews of attached images and album images in posts have the colors of the theme too
* Topic: an error (e.g. of the database) while adding or removing a friend, ignoring a user, changing the reputation or marking an answer was hidden, the user only came back to the topic; the error page is shown now and the error is in the event log. The same for "Report Post", which said that the post is moderated
* Event log: a feed that could not be created, and the number or the positions of the posts of a topic that could not be updated after a post was deleted or restored, are logged now (these errors were hidden)
* Exceptions are no longer used for expected cases (e.g. the page name of every request to a controller, an unknown time zone, a quote of a deleted post); for extensions: `ToPageName` is `TryGetPageName` now
* NuGet packages: Autofac 10.0.0 and Autofac.Extensions.DependencyInjection 12.0.0; for extensions: a plugin that calls RegisterDecorator or RegisterGenericDecorator of Autofac must be compiled again
* Integration in to a site (the package YAFNET.RazorPages): a site no longer needs its own copy of the forum layout that had to be compared with every new version. It has only a small file with its own frame (Areas/Forums/Pages/Shared/_SiteLayout.cshtml: html, head, body, its header and footer), the head tag, the menu, the footer and the scripts of the forum come with the sections HeaderContent and Scripts and are always the ones of the installed version. The navbar, the footer, the board logo and the light/dark switch are own files that can be replaced one by one. The chat (YAFNET.UI.Chat) works the same way. A site with its own copy of _Layout.cshtml still works
* Side menus on phones: the menus of the help and of Admin > Host Settings look and work like the one of the account pages now, a button with the current page (or section) opens the menu; the button of the help always showed "Index", and in the host settings the menu was a select box
* Select boxes: the same setting has the same control on every page (e.g. the page size, the priority of a topic, the role and rank filter of the members, the access mask), short lists are the native select box of the browser, long lists and lists with images can still be searched; both have the same height, distances and arrow now, also the small ones in the toolbar of the topic list
* Tooltips: every title is shown as a tooltip in the look of the theme now (e.g. also the buttons of menus and of the editor, and content that is loaded later), before, many were the plain tooltip of the browser; they are also shown for the keyboard focus and, for texts and icons that are no links or buttons, for a tap on touch devices; for extensions: a `title` is enough, `JavaScriptBlocks.ToolTipJs` was removed

## 🐞 Bug fixes
* Select boxes with search: the arrow was dark on a dark background in the dark mode
* Admin > Access Masks, Admin > Settings History: on phones the page could be scrolled sideways into an empty area
* Forum opened with http (without https): the session cookie was refused by the browser, the messages after an action were not shown (e.g. Admin > Edit User: whether the password was changed or why not) and everything else that is kept in the session was lost; the cookie is still a secure cookie with https
* Images in posts and albums: a click could open another image of the post or album (e.g. image 12 instead of image 1), and an image with "instagram" in its address was opened as a page
* Posts: a code block inside of [noparse] was shown as an internal placeholder (e.g. "÷ñÒ496584534êÖ0õæ÷") instead of its text, now the [code] tags and the code are shown as text; [noparse] inside of a code block is still part of the code
* Search: BB codes were shown as text in the results if a found word was also the name or a value of the BB code (e.g. a search for "quote", "list" or "red"), and in long posts that were cut inside of a BB code; the code blocks in the results have the colors, line numbers and the copy button now
* Album images in posts ([albumimg]): the title and the alternative text were the number of the image, now its caption or file name
* Attachments and avatars: photos of phones lay on their side after the upload (an avatar always, an attachment if it was made smaller), very flat images could not be made smaller
* Suspended users: the end of the suspension in the tooltip of the status dot was not in the time zone and date format of the reader
* Mentioned users: the own name was not highlighted in the posts
* Avatar: an uploaded file that is no image was logged as an error in the event log, the user gets the message as before
* Topic links (URL mode "Translit") and text avatars: the last character of 41 Unicode blocks (e.g. U+02FF) was an error; the title in the link was not transliterated, and a user with such a character in the name had no text avatar
* Ranks: a user whose rank belongs to another board was promoted to a ladder rank of that other board, now to the highest ladder rank of the own board the number of posts allows
* Upgrade from YAF.NET 2.x, 3.0.0 and 3.0.1: the users with the old option "daylight saving time" (on by default in the registration of 2.x) were shown as disabled after the upgrade and were missing in the members list, the mentions and the digest; the upgrade removes the old flag now. In a forum that was already upgraded these users are enabled again, the users that are really disabled stay disabled
* Upgrade from YAF.NET 3.0.0 - 3.1.2 (SQLite): the upgrade stopped with "index idx_topictag_topicid already exists" (migration 84) or "SQLite can't change a column of an existing table" (migration 86); the table of the topic tags is created again with its rows, a tag that is there twice for a topic is kept once, and the text columns stay as they are (SQLite does not limit their length)
* Upgrade from old versions: the column DarkMode of the users (of versions before database version 92) was only removed on SQL Server, now on all databases
* Upgrade from YAF.NET 0.9.9 - 1.0.2 (SQL Server): the upgrade stopped with "Invalid column name 'Points'"; these versions can be upgraded directly now. From 0.9.9 also the approved users and host admins, the administrator group and the locked topics are kept (they were columns of their own), the posts are no longer marked as deleted and reported, and a setting can be longer than 400 characters
* Upgrade from YAF.NET 3.0.0 - 3.1.2 (all databases): the upgrade stopped with "Invalid column name 'Description'" of the board table; the missing roles of the users, and the old role "Registered" when "Registered Users" exists too, are repaired after the tables have all their columns now
* Admin > Database Maintenance: "Shrink" showed the id of the database in front of the message on SQL Server (e.g. "5 Shrink operation was Successful"), and an error after a successful shrink when the database user is not allowed to read the size of the database
* Admin > Database Maintenance: the index statistics showed "Not Supported by Microsoft SQL Server Server" when the query failed (e.g. the database user is not allowed to read them), now the error of the database
* Forum in an area (BoardConfiguration:Area, the package YAFNET.RazorPages): the redirects to the error page (the database can't be opened), to the login (an action after the login has expired) and to the new forum at the end of the install went to pages without the area that do not exist, and an unknown page was empty instead of showing the error page
* Forum in an area of an application with its own pipeline (UseYafCoreForArea): the links to a category (/Forums/category/...) were not found, and an unknown forum page was empty instead of the error page of the forum
* Forum in an application with its own pipeline (UseYafCoreForArea) that uses the output cache itself: the text avatars, the search and the user info of the hover card failed with "Another instance of OutputCacheFeature already exists"
* Install: without a connection string the forum showed an error (500, "Object reference not set to an instance of an object") instead of the install wizard, which shows now what is missing; a wrong connection string (e.g. a typing error) shows the error page with the reason instead of an error on every page
* Search: if another process wrote the search index for more than 10 seconds (e.g. two instances of the forum with the same folder), its write lock was removed, on Linux two writers could then damage the index; the lock is never removed now
* Search: an update of the search index that failed (e.g. the disk was full, the folder was not writable or the database was not available) was saved as done, the posts were missing in the search; it is done again after 10 minutes now
* Search: a damaged search index (e.g. after a crash of the server or a full disk) was an error on every search and every topic page with similar topics, and "Re-Index" could not repair it; nothing is found until the search index task creates it again from all posts (within a minute)
* Messages: if an action left more than one message for the next page (e.g. an error and the result), only the first one was shown and the others were lost, now all of them are shown
* Admin > Edit User > Kill User: if a post of the user had no IP address (e.g. an imported post), an empty address was reported to StopForumSpam.com instead of the address of the other posts
* Admin > Edit User > Kill User: if StopForumSpam.com could not be reached, the posts were deleted but the user was not suspended or deleted; and if it refused the report (e.g. a wrong API key) the admin was not told. The user is suspended or deleted now in both cases, and the admin gets a message that the report failed
* Help: the search marked the word also inside of the HTML tags and entities of the help (e.g. "help" or "strong"), links and formats were broken, and it found topics that only have the word in a tag; only the text is searched and marked now
* Posts: an image of a post ([img]) did not open in the lightbox but left the page, and the images of all posts had the gallery of the first shown post; the images open in the lightbox now, with the images of the same post as the gallery
* Admin > Host Settings: the maximum height of the images in posts, "Open links in a new window" and the enter mode of the editor were only used after a restart of the application (or after the cache was cleared), also after a rollback in the settings history
* Admin > BBCode Extensions: a code with a module that has "inner" (or the same name twice) in "Replace Variables" was an error on every page with a post that uses it; these names are allowed now
* Scheduled topics: the topic of a member who was suspended (or whose account was deleted) in the meantime was published; it waits until the suspension is over now, the topic of a deleted account is not published
* Warnings: a warning that reached the limit of the warning points replaced a longer suspension of the member (e.g. a year, by an admin) with the shorter one of the warnings, the longer one stays now
* Admin > Forums: if a forum was added to an empty category while the list was open, "Delete" deleted the category and the forum was lost in the lists (SQLite) or showed an error (the other databases), now the message that the category still has a forum
* Login: the login with a deleted account only showed the login page again without a message, now the message of a failed login
* Roles: a role without a group gets a new group with the forum access of the start groups; if that failed, the error was hidden and the group got a mask with reply access (for wrong forums) instead, now the error is shown and the group has no access
* Roles: a group that is created for a role had no access entries if the board has no start group, no forum was listed on the page of the group to set the access; it gets the access mask without rights ("No Access") in every forum now
* Albums: the placeholder of an empty title or caption (e.g. "Titel hinzufügen") was saved as the title if it was typed in again or only a space was added, in the languages where the text has an umlaut or an accent (e.g. German, French, Spanish)
* Edit Profile, Admin > Edit User > Profile: "Get location" showed an error if the answer of the IP locator service has no status (e.g. a wrong address of the service), now the message that no location was found
* Admin > Edit User > Profile: "Get location" used the IP address of the admin and not the one of the user, the country and city of the admin were filled in; the last IP address of the user is used now
* Personal data export: "last login" and "last password change" showed the time of the registration, the two dates were never updated; they are saved now with every login (also with an external login, a passkey or two-factor authentication) and every change or reset of the password

# YetAnotherForum.NET v4.2.3
## 💫 New Features
* Topics: the title and the options of a topic (description, tags, priority and its end, style, version, event, persistent) can be edited in a dialog on the topic page (the pen next to the title, or Manage Topic > Edit Topic), without editing the first post; for moderators and the topic starter (as long as the first post can be edited). The moderation log lists the topics of other members a moderator edited
* Event log: the IP addresses and user agents of the visitors can be removed from the older entries (Admin > Host Settings > Log: "Remove IP addresses after (days)", off by default), also the IP addresses in the messages (e.g. of a failed login or a banned IP address), for privacy laws such as the GDPR; the entries themselves are kept
* OpenTelemetry (optional): with an endpoint in the configuration ("OpenTelemetry": { "Endpoint", "Protocol", "ServiceName" } or the OTEL_EXPORTER_OTLP_* environment variables) the forum sends its traces (the requests, the http client and every run of a background task), its metrics (ASP.NET Core, the http client, the runtime and the forum: the event log entries by type, the dropped entries, the mails by outcome) and its log entries with OTLP to a collector, e.g. Grafana, Jaeger, Seq or the .NET Aspire dashboard; off without an endpoint
* Admin > Event Log: the details of an error or a warning have a "Copy as issue report" button, it copies the entry as Markdown text for a bug report (e.g. on GitHub) with the versions of YAF.NET, the database provider, .NET and the operating system, the source, the path of the url, the message and the exception; without the IP address, the user agent, the user and the host of the forum
* Admin > Audit Log: what the administrators did (roles assigned and removed, users approved, suspended, unsuspended and deleted, passwords and e-mail addresses changed by an admin, IP bans) and the failed logins are listed on a page of their own and no longer between the errors of the event log; the entries can't be deleted in the admin pages ("delete all" of the event log keeps them), they are kept for their own number of days (Admin > Host Settings > Log: "Days the audit log is kept", 365 by default) and don't count for the number of event log entries that are kept
* Daily mail with the errors (Admin > Host Settings > Log, off by default): the administrators of the board get a mail once a day with the most frequent errors and warnings of the event log of the last day (grouped by type, source and message, with the number of occurrences, the 10 most frequent) and a link to the event log, in their own language; no mail is sent on a day without errors and warnings
* Health check: /health answers with "Healthy" (status 200) if the database answers, otherwise with "Unhealthy" (status 503), for Docker, load balancers and monitors; it is not blocked by bans or the rate limit and never installs or upgrades the forum. The Docker images use it, "docker ps" shows the state of the forum

## 🛠️ Improvements
* Docker: the compose files store the keys of the login cookies in a volume (yaf-keys); without it every update of the container logged out all users, add the volume to an existing compose file (see the Docker page of the docs)
* For developers: a site with its own Program.cs maps the health check itself (app.UseHealthChecks("/health") before UseYafCore); all background tasks have a clock (BaseBackgroundTask.TimeProvider), and TimeProvider can be used as a constructor parameter
* Logging: the entries of the forum are structured entries now ([LoggerMessage] methods with named values, e.g. the user name, the e-mail address or the task), so a log tool (e.g. Seq or Application Insights) can search and group them by these values; the event log also writes the warnings and errors of the forum it did not get before (e.g. a BB code rule that timed out or a failed install from the configuration), and the classes with an injected logger log to all loggers of ASP.NET Core (before only to the event log)
* Event log: the entries are written in the background (in batches of up to 100, at most 10,000 are waiting, more are dropped instead of using up the memory), a request no longer waits for the database to write its log entries; the waiting entries are written when the application stops, the Event Log and Spam Log pages wait for them before they list the entries
* Event log: every entry saves the trace id of its request (the W3C trace id the other loggers and tracing tools such as OpenTelemetry show, without a trace the identifier of the request); the error page shows it as "Reference", Admin > Event Log lists the entries of one request by it (the new "Reference (Trace ID)" filter, or the link of the trace id in the details of an entry, also in the Spam Log)
* Event log: the old entries are deleted every hour by a background task with the settings of each board (EventLogMaxDays, EventLogMaxMessages); before they were only deleted when an admin opened the Event Log or the Spam Log, with the settings of that board for the entries of all boards, and the table grew while nobody opened these pages
* Event log: the same error or warning within an hour is saved once, with the number of occurrences and the time of the first one (Admin > Event Log shows them, e.g. "4×"), the entry has the details and the trace id of the last occurrence and the reference of an earlier one still finds it; one broken page or bot no longer fills the event log with thousands of copies of one error and pushes the other entries out. The list is sorted by the time of the (last) occurrence, the trace id is a column of its own (with an index, migration 1009)
* Background tasks: they start with the application (a hosted service of ASP.NET Core) as soon as the forum is installed and its database is up to date; before they waited for the first visitor, so after a restart no mails were sent, no scheduled topics were published and no backup was made until someone opened a page. When the application stops, it waits for the runs in progress (up to the shutdown timeout), and an update of the search index that is interrupted is done again after the start. For plugins: a class that implements IStartTasks is called every minute instead of with every request, ITaskModuleManager has a new method StopAsync, and the modules in YAF.Core.ForumModules that started the tasks are removed
* Cache: the data cache and the board settings use the memory cache of ASP.NET Core (Microsoft.Extensions.Caching.Memory) instead of the old static cache of the process (System.Runtime.Caching, the package is no longer needed), reading it is faster and every application has its own cache. For developers: IDataCache is unchanged; CacheItemRemovedEvent (nothing in the forum handled it) and MemoryCacheExtensions were removed
* For developers: a repository gets the repositories of other tables (IRepository.GetRepository) and raises its events (DbEvent, DbAsyncEvent) itself instead of over the global BoardContext.Current; an own implementation of IRepository needs the two new members. The user ids are parameters now instead of the current user: DeviceSubscription.AddSubscriptionAsync and DeleteSubscriptionAsync, Buddy.RemoveRequest, EventLog.ListPaged and CountByType, User.DeleteAsync and Board.DeleteBoardAsync (the guest user). The data cache, the link builder and the board settings are parameters too: Forum.ListAllSorted and SortModeratorList, Registry.ValidateVersion, GetCurrentVersion, UpdateMaxStats, IncrementDeniedRegistrations, IncrementBannedUsers and IncrementReportedSpammers; the new MemberInitialsChangedEvent clears the cached letters of the members page. Moved out of the repositories: IScheduledTopicPublisher publishes the scheduled topics (was ScheduledTopic.PublishAsync and PublishDueAsync), IAvatars.DeleteAvatarAsync deletes an avatar with its file (User.ClearAvatarAsync only clears the database), IFriends.ApproveRequest adds the activities of new friends, User.ApproveAsync returns if the user was approved and the caller sends the welcome notification; TopicTag.AddTagsToTopicAsync gets the common words and Board.CreateAsync the IP address. New events, raised by the repositories: MessageSavedEvent, MessageDeletedEvent and TopicDeletedEvent (their handlers update the search index and write the event log) and AttachmentDeletedEvent (its handler deletes the file)
* For developers: the services AchievementService, ActivityStream, Album, Avatars, BadWordReplace, BBCodeService, BoardInfo, BoardSettingsService, CommunityHealth, Conversations, DatabaseBackupService, DataBroker, DataImporter, DateTimeService, DefaultUserDisplayName, DigestService, FormatMessage, ForumExperts, Friends, GeoIpCountryService, InstallService, IpInfoService, LatestInformationService, LinkBuilder, MailQueueProcessor, MailService, ModerationLog, Permissions, PollService, Reactions, ReadTrackCurrentUser, Reputation, ScheduledTopicPublisher, Search, SendNotification, SendPushNotification, SettingsHistory, SpamCheck, SpamWordCheck, SyndicationFeeds, TwoFactorAuthService, UpgradeService, UserIgnored and UserMedalService get what they need with their constructor instead of the service locator (they no longer implement IHaveServiceLocator); a plugin that creates one of these classes itself or derives from it needs the new constructor parameters, a plugin that uses the interfaces (e.g. IFriends) needs no change; the mail templates (TemplateEmail) are created as before
* For developers: the event handlers of YAF.Core (YAF.Core.Events) and the task manager get what they need with their constructor instead of the service locator; the event handlers of a plugin need no change
* For developers: the middleware and the SignalR hubs get what they need with their constructor instead of the service locator; the AdminAuthorization and Authorization attributes have no ServiceLocator property anymore
* For developers: YAF.Configuration has nullable reference types, the compiler shows which settings can be null (e.g. BoardSettings.BaseUrlMask)
* Release zips: the SQL Server and PostgreSQL versions no longer contain the sources of the scripts and styles (wwwroot/lib), the forum does not use them; the other versions never had them. For developers: the versions of all NuGet packages are in one file (yafsrc/Directory.Packages.props), and the YAF-*.csproj projects share their settings (YAF-Common.props)
* Licenses: a NOTICE file with the copyright holders and the licenses of the third-party components that are part of YAF.NET; it is included in the NuGet packages, the theme kit and the release zips (the zips also have the LICENSE.md now)
* Database: the forum uses our own library YAFNET.Orm (Apache License) for all queries, migrations and tables instead of the fork of ServiceStack.OrmLite; the tables, columns, indexes and stored values stay the same. For plugins and extensions: IDbAccess.Execute passes the connection instead of a command, the attributes of the models are in YAF.Orm.Attributes, and OrmLiteConfig.DialectProvider is replaced by IDbAccess.Dialect
* Push notifications and the installable app (PWA): the forum uses its own code (YAF.Core.WebPush and YAF.Core.Pwa in YAFNET.Core, the encryption with the cryptography of .NET) instead of the bundled libraries WebPush and WebEssentials.AspNetCore.Pwa; the VAPID keys and the subscriptions of the users stay valid. A failed notification is logged with the answer of the push service, and wrong VAPID keys are logged with a clear message. For developers: VapidHelper.GenerateVapidKeys() is in the namespace YAF.Core.WebPush now, WebEssentials.AspNetCore.Pwa.dll is no longer part of the YAFNET.Core package
* MySQL: the driver is MySqlConnector 3.0 (before MySql.Data); an existing provider name "MySql.Data.MySqlClient" in the configuration still works, but a few options of the connection string are different, e.g. "SslMode" instead of "ssl-mode", an unknown option is an error (see https://mysqlconnector.net/connection-options/)
* SQLite: System.Data.SQLite was updated to version 2.0.5 (with SQLite 3.55)
* Admin > Database: the statements for the size, the fragmentation and the re-indexing of the database are new; SQL Server rebuilds the indexes with ALTER INDEX instead of the outdated DBCC DBREINDEX

## 🐞 Bug fixes
* Edit post: the option "Is this topic persistent?" had no effect on an existing topic, it was only saved for the post but the prune checks the topic (so a topic was still pruned, or was still kept after the option was turned off); the first post shows and changes the option of the topic now
* A culture of the board or of a user that does not exist (e.g. "de-xyz!", saved directly in the database): loading the texts failed with "Culture is not supported"; the culture of the language file is used now
* Posts: a right click on a post opened an empty context menu when it had no items (e.g. for a guest), the menu of the browser opens now; the items for a selected text (copy, search, quote) stayed in the menu after the text was no longer selected
* Admin > Event Log: an error only showed the message and the stack trace of the outer exception, the inner exceptions (often the real cause, e.g. the error of the database) were missing; the whole exception with its inner exceptions is saved now
* Logging: the entries of the forum were passed to the other loggers of ASP.NET Core (console, Windows event log, Application Insights, ...) with the wrong level, e.g. a failed login, a banned IP address or a suspended user as an error and some errors as information (the Windows event log only keeps warnings and errors, so these errors were missing there), and without their exception; the level of the event type and the exception are passed now
* Upgrade from 2.x: the passwords of a forum whose YAF membership provider had useSalt="false" did not work (the provider hashed the password without salt, e.g. with SHA1 of the recommended web.config, 4.x only tried MD5 for a hash without salt); a hash without salt is now verified with the algorithm of its length (MD5, SHA1, SHA256, SHA384, SHA512), as hex or base64, also when the user has an old salt that was not used; a missing salt (NULL) no longer empties the migrated password
* GeoIP: visitors from South Sudan and the Caribbean Netherlands had no country, the ones from Curaçao and Sint Maarten were shown as "Netherlands Antilles" and "France, Metropolitan" (the list of countries was older than the database), so a ban of these countries did not work; the country lookup is a new implementation of our own under the Apache License (before it was based on code of MaxMind under the GPL)
* Team page: the uploaded avatar images of the moderators were not shown (only the default avatar)
* Admin > Event Log: the stack trace of an error was hardly readable in dark mode (the types of the parameters were not visible at all), its colors were made for a light background; in dark mode it has the lighter colors of the theme now
* Host > Mail Queue: "Send now" and "Send all now" did not send the mails at once on SQL Server and PostgreSQL, they waited up to a minute for the next run of the background task
* Deleting a topic permanently: the topic was deleted twice (again with its last post) and the event log had two entries for it
* With more than about 100 simultaneous requests (e.g. a wave of crawlers) the forum hardly answered anymore, pages took up to a minute or failed with "The connection pool has been exhausted": since v4.2.0 every request kept its database connection until its end, so the requests could use up the whole connection pool; they keep only half of it now, further requests open a connection for each command
* Admin > Host Settings: saving failed ("Null object cannot be converted to a value type") if the database had a value of the board for a number or yes/no setting of the host settings (e.g. from an old version); the value of the board is removed now
* Move topic: the dialog failed with an error if the topic was erased in the meantime
* Delete or restore post, post history and edit poll: the buttons failed with an error if the post or topic was erased in the meantime
* Admin: an access mask, category, forum, role or new board with a name of spaces failed with an error, and an existing board was saved without a name, a warning is shown now
* Admin > Host Settings: saving failed with an error if the field with the allowed file extensions was empty, an empty field is the default list now
* Security: the default pages of ASP.NET Core Identity (/Identity/Account/Register, Login...) were reachable next to the pages of the forum, a guest could create an account there without the checks of the forum and also with registrations turned off, the pages are removed now
* Upgrade from 3.0.0 - 3.1.2: the upgrade stopped with an error if a login without roles had no forum user or its forum user was in another board; the users of all boards get their missing roles now
* Move post: moving a post with its replies stopped with an error if it had all visible posts of the topic and the topic also had deleted replies (the posts were moved, but the last post and the number of posts of the topics and forums were not updated)
* Admin > Edit User: the tab "Suspend User" failed if the user was suspended with "Kill User" or the admin who suspended the user was deleted, so the suspension could not be removed there; "Kill User" saves who suspended the user now
* Event Log, Audit Log and Spam Log: an entry that was written after its user was deleted was not listed, e.g. "User ... was deleted by the automatic spam check system"; it is listed without a user now
* Admin > Edit User: the tab "Kill User" failed when the editor was open for a longer time (the cached user was gone), it opens the editor again now like the other tabs
* My Account: the page failed for a member who had thanked a member that was deleted with an old version (before March 2023 the activities with a user were kept when the user was deleted); these activities are skipped now
* Security: a member could read the topics of a forum without access with the Atom feed of the posts, if the address also had the id of a post the member can read (with the feed open for everyone also guests; only with "Show Atom link" turned on, GHSA-3xm6-vr7h-vch9), the topic must be the topic the access was checked for now
* Security: Moderate > Reported Posts and Unapproved Posts: a moderator of one forum could see the reported and unapproved posts of other forums, if the address also had the id of a post, topic or forum the moderator has access to; only the posts of the forum the access was checked for are shown now
* Real-time updates: the page of a post (/post/..., the page a member gets to after posting a reply or a quick reply) did not show new replies without reloading, only the page of the topic did; so two members who replied to each other did not see the next reply
* Admin > Delete Forum: deleting a forum could be refused with "You can't delete forum while blocking ForumDeleteTask tasks are running" right after another forum was deleted, although that was finished already


# YetAnotherForum.NET v4.2.2
## 💫 New Features
* Search: the results can be sorted by relevance (the default, a match in the title counts more) or by date (newest first, as before)
* Search: other forms of a word are found in the language of the board (e.g. "Haus" finds "Häuser"), for the languages Arabic, Bulgarian, Czech, Danish, Dutch, English, Finnish, French, German, Italian, Norwegian, Persian, Portuguese, Romanian, Russian, Spanish, Swedish and Turkish; "Match All Words" is the default now, "Match Exact Phrase" only finds the words as they are written
* Search: if nothing is found, misspelled words are corrected and the results of the corrected search are shown with a notice; only words of posts the user can see are used
* Search index: the folder was moved out of the web root, from wwwroot/Search_Data to App_Data/Search_Data (new setting SearchIndexFolder in the BoardConfiguration of the appsettings.json); an existing index is moved, it stays in the old folder if the new one can't be written. All posts are indexed again once after the update, and when the index is missing or the language of the board is changed

## 🐞 Bug fixes
* Search: posts in forums the user can't read (search in a single field), unapproved and deleted posts counted for the maximum number of search results, so posts the user can see could be missing in the results
* Pages failed with "The Regex engine has timed out while trying to match a pattern to an input string" when the server was busy (the values of the sub queries were written into the SQL text with a Regex that had a limit of 100 ms), no Regex is used now
* Sub queries: a text value that contained the name of a parameter (e.g. "@1") was changed and broke the SQL text
* Upgrade: when the forum was opened by several visitors (or the page was reloaded) while the database was upgraded, every request started the upgrade again and it stopped with errors, e.g. "Transaction was deadlocked on lock | communication buffer resources"; only one request upgrades the database now, the others wait for it
* Upgrade from YAF.NET 1.x and 2.x: the posts of guests could get the name of another guest if the forum had posts without a display name; they keep the name the guest entered now, only missing display names are filled, which is also much faster in a forum with many posts
* Upgrade: the search index of a board without one was not created after the upgrade but only in the next night (the search found only new posts until then): the upgrade saved the setting that starts it for the whole installation, but it is a setting of the board; every board without a search index gets it now
* Upgrade from YAF.NET 1.x and 2.x (SQL Server): the upgrade stopped with "Cannot create more than one clustered index on table 'yaf_MessageReportedAudit'" if a table without a primary key had a clustered index created by the admin (migration 1008); the primary key is added next to it now. It also stopped with "There are no primary or candidate keys in the referenced table 'yaf_MessageReported'" if a post was in the table of the reported posts twice; the upgrade continues with the next start of the forum
* Security: the html of a BB code that was used inside of another BB code could end the html attribute it was written into and add own attributes to the post (stored cross-site scripting, GHSA-j4fq-mf6w-6fpg); all values are encoded in html attributes now, also in the BB code extensions of the admins, and the extensions AUDIO, FACEBOOK and DAILYMOTION only accept an address
* Security: html in the caption parameter of an image address was added to the page when the image was opened in the lightbox (stored cross-site scripting), the caption is shown as text now (bs5-lightbox 1.8.8)

# YetAnotherForum.NET v4.2.1
## 🐞 Bug fixes
* Upgrade to 4.2.0 (SQL Server): the upgrade stopped with "Incorrect syntax near '('" and the forum did not start when the database has the compatibility level 100 (SQL Server 2008, a database that was moved to a newer server keeps it) or the server is older than SQL Server 2017 (migration 1008 read the unique indexes with `STRING_AGG`); the upgrade continues with the next start of the forum
* Admin > Dashboard > Unverified Users: with a long who is online list the card was stretched to the height of that list and had big gaps between the users, the buttons and the footer; the card is only as high as its content now, and the plus button is next to the number of days (it was behind the delete button)
* Number fields: the plus button did nothing in many fields (e.g. Admin > Host Settings, Prune, Users and the unverified users of the dashboard), the script looked for the number in the wrong element
* Admin > Host Settings: the plus and minus buttons of the maximum negative reputation value (-100 by default) set it to 1; they count up and down now, also below 0
* WYSIWYG editor: the BB codes inside a note ([note=warning][b]text[/b][/note]) were shown as text in the editor (the saved post was right), they are shown formatted like in the post now (SCEditor 3.2.26)
* Upgrade from YAF.NET 1.x and 2.x: the old version of the database could be saved again after the upgrade (the settings that were cached during the upgrade contain it, e.g. the search index task saved them 30 seconds after the first request), the next start of the forum upgraded the database again; saving the settings never changes the version of the database now, and the settings are loaded again after the upgrade
* Background tasks: a task that was stopped while it waited for its start ran nevertheless

# YetAnotherForum.NET v4.2.0
## 💫 New Features
* Drafts: a new topic or a reply (also the quick reply) is saved as a draft while the member writes it (every few seconds and when the page is left, with both editors), opening the page again restores it ("Your draft from ... was restored" and a "Discard draft" button below the editor), posting it deletes it; the new page My Drafts (user menu) lists the drafts with "Continue writing" and "Delete"; new table Draft (migration 1008), the drafts are deleted with their user, topic or forum and moved with the topics of a forum; new texts POSTMESSAGE DRAFT_*, TOOLBAR MYDRAFTS, ACTIVELOCATION MYDRAFTS and the page DRAFTS in all languages, the help "Starting a New Topic" explains it
* Bookmarks: a member saves single posts for later with the bookmark button next to the number of a post (filled when the post is bookmarked, a second click removes the bookmark, without reloading the page); the new page My Bookmarks (user menu) lists the bookmarked posts (newest first, only posts the member can still read) with topic, forum, author, the beginning of the text and a note for each bookmark, they can be removed there; new table Bookmark (migration 1008), the bookmarks are deleted with their post, topic, forum or user; new texts TOOLBAR MYBOOKMARKS, ACTIVELOCATION MYBOOKMARKS and the page BOOKMARKS in all languages, the help "Topic Tools" explains it
* Merge and split topics: moderators find Merge Topic and Split Topic in Manage Topic. Merge Topic moves all posts of the topic into another topic (also in another forum they moderate), sorted by their dates; the watchers, tags and reply drafts go with them, the poll and the answer too if the other topic has none, and the merged topic can stay as a link to the other topic for some days (opening the link or the old address of the topic shows the other topic). Split Topic lists the posts of the topic: the selected posts (the first post stays) are moved to a new topic or to another topic; "Split topic from here" in the menu of a post selects it and the following posts. New pages MERGETOPIC and SPLITTOPIC and ACTIVELOCATION texts in all languages, the help "Moderator Guide" explains it
* Warnings: moderators warn the author of a post with "Warn User" in the menu of the post (not guests, admins or themselves; other moderators only by admins): a reason, points and the days the points count (Admin > Host Settings > Warnings: 30 by default, 0: always); the page lists the earlier warnings of the member with their active points, a warning can be removed there; the member gets a private message (can be switched off) and sees the warning below the post, like the moderators. When a warning reaches the warning points of the board (10 by default, 0: never) the member is suspended for the days of the setting (7 by default) and gets the suspension e-mail; new table UserWarning (migration 1008), the warnings are deleted with their user and kept without the post when the post is erased; new host settings WarningSuspendPoints, WarningSuspendDays and WarningExpireDays, new page WARNUSER, ADMIN_HOSTSETTINGS and ACTIVELOCATION texts in all languages, the help "Moderator Guide" explains it
* Unread topics: My Topics has the new tab Unread Topics with the topics that have posts the member has not read yet (the last post is newer than the time the member read the topic or its forum, the same as the icons of the topics; the last month by default, the time filter chooses another one), "Mark all topics as read" empties it; the new button Unread Topics on the start page opens the list (MyTopics?mode=4), a topic opens at its first unread post; when the read tracking is kept in the session instead of the database, the list checks the active topics of the time (at most 1000); new texts MYTOPICS UNREADTOPICS, UNREADTOPICS_TITLE and EMPTY_UNREAD in all languages, the help "Viewing New Posts" explains it
* Scheduled topics and timed sticky topics: admins, moderators and members with the priority access choose "Publish later" in the options of a new topic (in their time zone): the topic is saved as a scheduled topic and the new background task ScheduledTopics publishes it at that time in the name of the member, with the same checks as a new topic (access to the forum, moderation, priority access) and the notifications to the watchers; until then My Drafts lists it under Scheduled Topics, where it can be published at once, edited (it becomes the draft of the forum again) or deleted. A sticky topic or an announcement gets "Pinned until" on the new topic and the edit page: the task makes it a normal topic again at that time; new table ScheduledTopic and the new column PriorityEnd of the table Topic (migration 1008), the scheduled topics are deleted with their user and forum; a new topic of a member now gets the points and the name of the member also when it is posted in the name of another member (e.g. the welcome topic of the installation); new POSTTOPIC, POSTMESSAGE and DRAFTS texts in all languages, the help "Announcements and Sticky Topics" explains it
* Auto-lock of topics: Admin > Edit Forum has two new settings in the moderation section, "Lock topics after days without a post" (sticky topics and announcements stay open) and "Lock solved topics after days" (topics with a marked answer, counted from their last post); empty or 0 switches them off. The new background task AutoLockTopics locks the matching topics every hour (deleted, moved and already locked topics are skipped, the other flags of a topic stay); new columns AutoLockDays and AutoLockSolvedDays of the table Forum (migration 1008), new ADMIN_EDITFORUM texts in all languages, the help "Replying and Quoting" mentions it
* Wiki posts: the author of a post or a moderator chooses "Make Wiki Post" in the menu of the post, then every member with the reply and edit access of the forum can edit the post (not in a locked topic or forum, without the time limit for editing own posts), e.g. a list of links or a guide the members keep up to date; the post shows the badge Wiki and "edited by" the name of the member, the versions are kept in the message history; the subject and the tags of the topic stay with the topic starter and the moderators. "Remove Wiki" makes it a normal post again. New message flag IsWiki (2048), new action Posts/ToggleWiki, new POSTS texts in all languages, the help "Editing and Deleting Posts" explains it
* Events and calendar: a new topic can carry an event ("Add an event" in the options: start, optional end, all day, location as address or link; the topic starter and the moderators change it when they edit the first post); the event card above the posts shows the time in the time zone of the member, "I'm going" with the list of the members who go and "Add to calendar" (an iCalendar file); the new Calendar page (link in the header) shows the events of the forums the member can read in a month view and as a list; new host setting "Show Calendar" (default: everyone), new tables TopicEvent and EventAttendee (migration 1008), new CALENDAR texts in all languages, help "Starting a New Topic"
* Passkeys: members sign in without a password with the fingerprint, the face or the PIN of their device or with a security key ("Sign in with a passkey" on the login page); Edit Settings has the new card Passkeys to add a passkey (the current password is asked), see when it was last used and remove it; a passkey without the PIN or biometrics of the device still asks for the two factor code; only when the forum manages the accounts itself, new table AspNetUserPasskeys (migration 1008), new texts in all languages, help "Logging In and Account Security"
* Download my data: Edit Settings has the new card "Your data", "Download my data" gives the member a ZIP file with all data the forum keeps about the member as JSON (account, profile, topics, posts, private messages, attachments, albums, bookmarks, drafts, subscriptions, friends, ignored users, reactions, poll votes, events, warnings, achievements, medals, passkeys) and the uploaded files (attachments, album images, avatar), the download is noted in the event log; new texts in all languages, help "Edit Settings"
* Limits for new members: Host Settings > Features has the new section "New Members": a member is new until a number of posts or for a number of days after the registration (admins and moderators never are, both 0: off, the default), new members can write a number of posts a day and (each a switch) can not post links or images from other sites (posts, edits, signature), send private messages or upload attachments; new NEW_MEMBER texts in all languages
* New member notice: a new member sees the limits of the forum at the top of every page (below the board announcement): a welcome with the name, a card for each limit that is on (no links, the posts a day with the posts left today, no private messages, no attachments) and a quiet line that it is no warning and when the limits end (the posts still needed and/or the date the days end); the member can hide it until the browser is closed; new host setting "Show the limits" in Host Settings > New Members (on by default, shown only when a limit is on), new NEW_MEMBER NOTICE_* and ADMIN_HOSTSETTINGS NEW_MEMBER_NOTICE texts in all languages
* Moderation queue: the unapproved posts of a forum can be selected ("Select all on this page") and approved or deleted at once; the unapproved and the reported posts show the posts of the author, since when the author is a member, the badge "New member" (the new member limits), the unapproved posts also the IP address (for admins and moderators who can see IPs); new MODERATE_FORUM texts in all languages
* Admin dashboard: the new chart "Posts in the last 30 days" shows the posts and the new topics of every day (approved and not deleted, updated every 10 minutes); new ADMIN_ADMIN texts in all languages
* Moderator notes: admins and moderators write notes about a member on the profile of the member (card "Moderator notes", the member and other members do not see it), a note is deleted by its author or an admin; the moderation queue shows the number of notes of the author of a post; new table UserNote (migration 1008), new texts in all languages
* Canned replies: admins and moderators keep answers they use often on the new page Moderate > Canned Replies (title and BB code text, shared by all moderators of the forum, at most 100), the reply page has the button "Canned Replies" for them that inserts a reply at the cursor of the editor; new table CannedReply (migration 1008), new texts CANNED_REPLIES in all languages
* Admin dashboard: the new chart "Most active forums (30 days)" next to the posts of the last 30 days shows the ten forums with the most posts; new ADMIN_ADMIN texts in all languages
* Moderation queue: the single Approve and Delete buttons of the unapproved posts and the Delete and Resolved buttons of the reported posts redirect after the action, the notice ("Post approved.", "Post deleted.") is shown at once and not only on the next page, a reload of the page does not send the action again
* My Drafts and My Bookmarks: without drafts or bookmarks the pages show the same empty view as the other pages (big icon, heading "No drafts" / "No bookmarks yet" and the hint); new DRAFTS and BOOKMARKS texts EMPTY_HEADER in all languages
* Generated avatars: Host Settings > Avatars has the new setting "Avatar of users without an avatar" with a preview of every style: the initials of the name (as before, the default), an identicon (GitHub style), pixels, marble, Bauhaus, rings, sunset or a face; each user always gets the same picture (from the user key), the pattern avatars are square; saving another style removes the cached avatars, so the new style is shown at once; new host setting AvatarStyle, new ADMIN_HOSTSETTINGS texts AVATAR_STYLE in all languages
* Mail queue: every mail of the forum is saved in the new table MailQueue first and sent in the background (a post no longer waits for the mail server), so no mail is lost when the mail server is not reachable, fails for a while or throttles the sending: a mail the mail server can't take now is sent again later (after 1, 5, 15 and 30 minutes, then every 1 to 4 hours, for 3 days), a mail it refuses for good (e.g. an unknown address) is not sent again, and when the mail server throttles the sending (e.g. the hourly limit of the hoster) the waiting mails are paused for an hour (also after a restart of the application); the new optional MailConfiguration setting "MaxMailsPerHour" keeps the forum below the limit of the hoster; the new background task MailSendTask sends the due mails every minute and deletes the sent mails after 2 days and the failed ones after 30 days; the test mails of Admin > Mail, Admin > Digest and the installation are still sent at once and show the error of the mail server; the waiting and failed mails to a deleted user are deleted with the user (migration 1008)
* Mail queue page (Host > Mail Queue): shows the waiting, failed and sent mails with the error of the mail server and the next attempt, a mail can be sent again at once or deleted, "Send all now" sends all waiting and failed mails (e.g. after the mail settings were fixed), "Delete failed mails" deletes the failed ones; shows when the mail server throttles the sending and how many mails were sent in the last hour (with MaxMailsPerHour); the admin dashboard warns the host admin about failed mails and a throttled mail server
* Custom profile fields: the edit dialog of Admin > Profile Definitions has the new setting "Visible to" (Administrators only, Registered Users or All Users, the default as before): it decides who sees the value of the field in the profile and in the user info of the posts, the member always sees the own value; the list shows the setting of the fields that are not visible to all users; new column ProfileDefinition.ViewPermission (migration 1008); the choice "Forbidden" of the permissions in Host Settings is renamed "Administrators only" (the administrators always had the access); new ADMIN_EDIT_PROFILEDEFINITION texts VIEW_PERMISSION in all languages
* Mark as unread: a member marks a topic as unread again, like in a mail program: "Mark as unread from here" in the menu of a post (also in the right-click menu) makes this post and the posts after it unread, "Mark topic as unread" in Tools of the topic makes all posts unread (the member gets back to the topics of the forum), the envelope button of a read topic in the topic lists (forum and My Topics) makes all posts unread without reloading the page (new api/ReadTracking/MarkUnread); the topic is in My Topics > Unread Topics again and opening it jumps to the first unread post; when the forum was marked as read later, the other topics of the forum stay read; works with the read tracking of the database and of the session (Host Settings), not for guests; new POSTS texts MARK_UNREAD, MARK_TOPIC_UNREAD and MARKED_UNREAD in all languages
* Board logo upload: Admin > Board Settings has the new button "Upload logo" next to the board logo, its dialog uploads a PNG, JPG, GIF or WebP image (at most 5 MB and 5000 × 5000 pixels, the format is checked from the file, no SVG) into images/Logos with a safe file name and makes it the logo of the board; host admins can create the favicon, the apple touch icon, the maskable icons of the web manifest and the 40 start screens of the installed app (PWA) in the folder assets from the logo, with a background color of their choice (the empty border of the logo is cut off, a preview shows the icon); the links of the icons get a version (?v=) so the browsers load the new icons; new api/BoardLogo/Upload, the import dialogs send the other fields of their form too; new ADMIN_BOARDSETTINGS texts in all languages
* App icons from the current logo: host admins find the new button "Create app icons" next to the board logo in Admin > Board Settings, its dialog creates the favicon, the app icons and the start screens of the installed app from the current logo of the board with a background color of their choice, without uploading the logo again (an SVG logo like the one of YAF.NET can not be used, the dialog says so); new api/BoardLogo/CreateIcons, new ADMIN_BOARDSETTINGS texts in all languages
* SVG logos: the dialog "Upload logo" of Admin > Board Settings also takes SVG images; the image is built again from the elements and attributes of drawings only (scripts, event attributes like onload, links to other files or to javascript:, foreignObject, animations, css `@import` and urls to other files, comments, processing instructions and the DTD with its entities are left out, links only to elements of the image or embedded PNG, JPEG, GIF or WebP images), svg files are served with a Content-Security-Policy without scripts (sandbox) and nosniff; the app icons can not be created from an SVG logo (the dialog says so); the texts UPLOAD_LOGO_FILE_HELP and MSG_LOGO_INVALID name SVG in all languages
* Plugins: a class library (dll) in the new folder Plugins (BoardConfiguration:PluginsFolder) adds Razor pages that inherit from ForumPage (layout, breadcrumb and access checks of the forum; the new ForumPage constructor without a page name is for them, ForumPages.Custom), links in the main menu, the user menu and the host menu (IForumMenuItemProvider), controllers, event handlers and Autofac modules without changing the forum; the static files of a plugin (its wwwroot folder) are served at /plugins/{name}/, copies of the forum assemblies in the folder are ignored; the README explains how to write a plugin
* Changed since your last visit: a post that another member or a moderator edited after the reader's last visit of the topic shows the note "Changed since your last visit to this topic" above its text (not for the reader's own edits, the first visit, new posts or edits in the first seconds of a post), "Show changes" opens the message history with the changes between the version the reader saw and the current text (MessageHistory?m=...&since=...); a reply that quotes a post ([quote=name;post id]) which was edited after the reply was written shows "The post of ... quoted here was changed after this reply" below the reply with the same link; the message history keeps each version with the time it was written, its editor and the reason of its edit (before, a version had the time, the editor and the reason of the edit that replaced it, so the reason of the last edit was shown twice); new texts POSTS CHANGED_SINCE_VISIT, SHOW_CHANGES, QUOTE_CHANGED and MESSAGEHISTORY CHANGES_SINCE in all languages, the help "Message History" explains it
* Access Check (Admin > Users and Roles > Access Check): shows what a member or the members of a role can do in every forum, and why: a table of all forums with the nine permissions of the access masks (read, post, reply, priority, poll, vote, moderate, edit, delete), a click on a forum shows for every permission the access masks that give it (the masks of the roles of the member in the forum and the own access masks of the member), and explains a forum without any mask (invisible to the member), a locked forum (posting needs the moderator access) and a moderated forum; the summary lists the roles of the member (each role opens its own check), how many forums the member can read, the administrator role, a suspension, an account that is not approved yet, the limits for new members and whether the roles allow uploads and downloads; Admin > Edit User and Admin > Edit Role have an "Access Check" button; the page can be given to board admins in the page access like the other admin pages; new page ADMIN_ACCESSCHECK and texts ADMINMENU ADMIN_ACCESSCHECK and ACTIVELOCATION ADMIN_ACCESSCHECK in all languages
* Moderation log and appeals: every decision of a moderator about the post, topic or account of another member is written to the new moderation log (Team > Moderation Log, /ModerationLog): deleted and restored posts, deleted, locked, unlocked, moved, merged and split topics, moved and edited posts, warnings, suspensions and their end, with the reason; the member gets a notification ("Moderation" in the notifications and the bell); the log shows the actions in the forums the reader can read, warnings and suspensions only to the member and the moderators, the names of the moderators only to moderators (Host Settings: "Show the moderation log to" members by default, "Show the names of the moderators in the moderation log" off); the tab "Concerning me" lists the decisions about the own posts, topics and account, and the member can appeal once against a decision within 14 days (Host Settings "Days to appeal", 0 turns appeals off); another moderator of the forum decides the appeal on the new page Moderate > Appeals (not the moderator who made the decision; suspensions only administrators, administrators always), the Moderate page shows the number of open appeals; accepting an appeal restores the deleted post or topic, unlocks the topic, removes the warning or ends the suspension (moves, merges, splits and edits are undone by hand), rejecting it needs an answer; the member gets a notification with the answer; deleting a topic on the topic page deletes it like Moderate > Forums does (it can be restored in Admin > Restore) instead of erasing it; new text page MODERATION_LOG and texts ADMIN_HOSTSETTINGS SHOW_MODERATION_LOG(_HELP), SHOW_MODERATOR_NAMES(_HELP), APPEAL_DAYS(_HELP), NOTIFICATION MODERATION, MODERATION_MSG, APPEAL_ACCEPTED_MSG, APPEAL_REJECTED_MSG and ACTIVELOCATION MODERATIONLOG, MODERATE_APPEALS in all languages, the help "Moderators and Administrators" and "Moderating" explain it
* Settings History (Admin > Settings > Settings History): every save of the host settings, the board settings (also the logo) and the board announcement that changes a value is kept as a version with who saved it, when, on which page and the value of each changed setting before and after the save (a setting that was never saved before has its default value; the statistics and the values the forum changes itself, like the time of the last digest, are not kept); the page shows the versions, the newest first, with the name of each setting, switches as yes/no and lists by the names of their values, long texts as a block and passwords and keys as "hidden", and can be searched by the name of a setting; "Undo" gives the settings of a version their old values back and "Restore" one value of it, a setting that was changed again after the version keeps its value (the page tells which), the undo is a new version marked "Undo of" with a link to the version; board admins who have the page see and undo only the settings of their board; the Host Settings and Board Settings pages have a "History" button; new tables SettingsVersion and SettingsChange (migration 1008), new texts ADMIN_SETTINGSHISTORY, ADMINMENU ADMIN_SETTINGSHISTORY and ACTIVELOCATION ADMIN_SETTINGSHISTORY in all languages
* Community Health (Admin > Community Health): shows how the community of the board did in the last 7, 30 or 90 days compared with the period before: the new topics, the replies, the members who posted and the new members with their change in percent, how many new topics got a reply of another member and how many within 24 hours, the median time to the first reply (the own replies of the starter don't count), the open topics without a reply by their age (less than a day, 1–3 days, 3–7 days, 7–30 days, older), the topics of the period that wait longest for a first reply, the new topics, the answered share and the time to the first reply of each forum, and the regular posters who stopped posting (at least 5 posts in the period before and none since) with their last post, last visit and a button to send them a message; the page can be given to board admins in the page access like the other admin pages; new text page ADMIN_COMMUNITYHEALTH and texts ADMINMENU ADMIN_COMMUNITYHEALTH and ACTIVELOCATION ADMIN_COMMUNITYHEALTH in all languages
* Forum experts: the members whose replies were accepted most often as the answer and whose posts got the most reactions of other members in a forum in the last 12 months are the experts of the forum (an accepted answer counts as much as five reactions, at least a score of 10, up to 5 experts per forum; the own answers and reactions, guests and deleted members don't count); their posts in the forum have an "Expert" badge with the numbers in its tooltip, the topics list of the forum shows the experts below the topics, and the profile of a member shows "Known for" with the forums (only the ones the reader can read) where the member has accepted answers and reactions, and whether the member is an expert there; the experts are cached for an hour, accepting or removing an answer updates them at once; Host Settings "Show the experts of the forums" (on by default); new text page EXPERTS and texts ADMIN_HOSTSETTINGS SHOW_FORUM_EXPERTS(_HELP) in all languages, the help "Reactions and Reputation" explains it
* Conversations in a topic: a reply to a post (with the reply or quote button of the post) a quote of a post ([quote=name;id]) or a mention of a member (it answers the last post of the member before) shows "In reply to" with the name of the author and a link to the post above its text; the posts that reply to or quote each other are a conversation (the replies to the first post of the topic are not), each of its posts has the link "Conversation" with the number of its posts; the new conversation page (/Conversation/{topic}/{post}) shows only these posts as a reply tree, each reply indented below the post it answers (on small screens less), with the "Reply map" above them (number, author and time of each post, linked to the post); the conversations of a topic are cached until it gets a new post; new text page CONVERSATION and text ACTIVELOCATION CONVERSATION in all languages, the help "Replying" explains it
* Version-aware topics: a forum about a product can have its versions (Admin > Edit Forum "Product versions", separated by commas, the oldest first, the last one is the current version); a new topic tells which version it applies to ("Applies to version", the current version by default, or "Any version"; also scheduled topics, the starter or a moderator can change it when editing the first post), the topic lists and the topic show the version as a badge; when a newer version is added, a topic about an older version is marked as "Outdated" and shows a notice that its answers may no longer apply, the starter of the topic, the author of its accepted answer (not in a locked topic) and the moderators can confirm with "Still applies to ..." that it applies to the current version, a reply to an outdated topic asks the member to tell the version of the answer; new columns Forum.Versions, Topic.Version and ScheduledTopic.Version (migration 1008), new text page VERSIONS and texts ADMIN_EDITFORUM VERSIONS(_HELP, _PLACEHOLDER) in all languages, the help "Posting" explains it
* Reading offline: while a member is signed in and online, the browser keeps the print view of the topics the member watches (up to 30, the ones with the newest posts, updated every 10 minutes and when the browser is online again, a topic that is no longer watched is removed); the topic tools have "Save for reading offline" / "Remove from this device" for any other topic; without a connection the service worker of the forum serves the saved copy of a topic (with a notice when it was saved), and any other page shows the list of the saved topics; a text written offline in a new topic or a reply is kept on the device (posting it offline keeps it instead of failing) and saved as a draft as soon as the member is online again, the member posts it from the drafts; signing out removes the saved topics from the browser; new API api/Offline/Topics (the watched topics the member can read), new text page OFFLINE in all languages, the help "Subscriptions" explains it
* Print view permission: Host Settings > Permissions has the new setting "Print View Permissions" (who can open the print view of a topic, which shows all posts of a topic on one page and is used by bots to read the content of the forum; registered users by default, before everyone could open it); the print link of the topic tools and saving a topic for reading offline (it saves the print view) follow it; new ADMIN_HOSTSETTINGS texts VIEWPRINTTOPIC_PERMISSION(_HELP) in all languages

## 🛠️ Improvements
* YAFNET.RazorPages: the project links the pages, view components and web files (css, scripts, images, languages, resources, fonts) of YetAnotherForum.NET in its project file instead of keeping copies of them (npm run copy is removed), the built scripts are committed in YetAnotherForum.NET
* Help: nine new topics for the new features, Limits for New Members and Passkeys (Getting Started), Events and Calendar and Bookmarks (Reading), Drafts and Scheduled Topics and Wiki Posts (Writing), Download Your Data (Your Account), Warnings and Canned Replies and Moderator Notes (Moderators and Administrators); the topics that explained these features in a few sentences link to them now, My Account lists My Drafts and My Bookmarks, Viewing New Posts explains Mark as unread, the Moderator Guide the bulk actions and the author information of the moderation queue; in all languages
* MySQL: the install and the upgrade widen the Description column of the migration table to TEXT (OrmLite creates it as VARCHAR(255) there, a longer description of a migration stopped the install or the upgrade); the other databases already had a long enough column
* Upgrade from YAF.NET 1.x and 2.x (SQL Server): the users, roles and role memberships of the membership provider (of YAF.NET or of ASP.NET) are imported by the upgrade itself, the upgrade.sql script is removed; the identity tables are now the same as the ones of a new install (before, the script created them with other column sizes and keys), a column is only widened where the data of the forum needs it (e.g. a user name longer than 50 characters, a longer password hash), and role memberships of deleted users or roles are no longer imported
* Upgrade from YAF.NET 1.x and 2.x (SQL Server): the upgrade adds the keys and unique indexes that the tables of 1.x and 2.x did not have and a new install has: the primary key and the foreign keys of the role memberships (memberships of deleted users or roles and duplicates are removed), unique user names (the column is changed from NVARCHAR(MAX) to NVARCHAR(256)), role names, e-mail verification hashes, forum names in a category and group names of a board; the primary keys of the read tracking of forums and topics (replacing their unique constraints, the tracking of deleted users, forums and topics and duplicates are removed), the active users, the medals of users and groups, the edit history, the reports, the report history and the reputation votes (replacing their unique constraint), and the foreign keys of the read tracking, the medals, the report history, the reputation votes and the attachments (their users); each is skipped when the data does not allow it (migration 1008)
* Single post page (/post/...): removed the page handlers that nothing called (the buttons of the page send the topic page): reply, previous / next topic, watch, lock, delete, e-mail, Reddit, quick reply and move topic dialogs
* Admin > Edit user > User Details: shows the number of failed logins of the user and whether the account is locked out (after 10 failed logins, with the time until the lockout ends); a locked account has an Unlock button that resets the failed logins and ends the lockout; new texts ADMIN_EDITUSER USERINFO_FAILED_LOGINS, USERINFO_LOCKED_OUT, USERINFO_LOCKED_UNTIL and USERINFO_UNLOCK in all languages
* Signature editor (own signature and Admin > Edit user > Signature): Ctrl+Enter saves the signature, like it posts on the post pages
* Removed the package Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation (obsolete in .NET 10) and its hosting startup in the launch settings; while debugging, Hot Reload applies changed Razor views
* Newtonsoft.Json is no longer used, the forum uses System.Text.Json everywhere (removed the packages Newtonsoft.Json, Microsoft.AspNetCore.Mvc.NewtonsoftJson and the unused Microsoft.AspNet.WebApi.Client, OEmbed.Core 2.1.0): the language files are read and written in the same format as before (a save in Admin > Edit language only changes the edited texts), the event log entries are saved in the same format, the answers of the api no longer have the $id of every object (no script used it)
* Search: the links of the search results open the topic or the post with the search words highlighted (new link parameter "highlight"; only the text of the posts is marked, not their links, code blocks or the signature). The highlighting existed but was always switched off, and it marked the BB code before it was formatted, which could break links and tags
* The dialogs (quick reply, the edit dialogs of the admin pages, Move Topic, moderators of a forum) send their fields with the new formSerialize.ts instead of the fork of the npm package form-serialize (last release 9 years ago, removed): a check box is a boolean by its type, empty fields are left out, files are not sent
* Offline page: the page of the installed app (PWA) when there is no internet connection is styled like the YAF theme (a card with an icon, the colors of the theme, also in dark mode, and a "Try again" button), without loading any css files; the same page is used when the service worker has no stored copy of offline.html (before, it showed only an unstyled line of text)
* XML comments: every public type and member of YAFNET.Types, YAFNET.Configuration, YAFNET.Core, YAFNET.Web and YAFNET.UI.Chat has an XML comment, the projects generate the XML documentation file and a missing or broken comment fails the build (wrong parameter names, crefs that could not be resolved, comments that were separated from their member)
* API documentation: the new docs folder builds a DocFX site with the API reference of YAFNET.Types, YAFNET.Configuration, YAFNET.Core, YAFNET.Web and YAFNET.UI.Chat (from the compiled libraries and their XML comments, so the members of the C# 14 extension blocks are included) and articles (getting started, plugins); the new workflow docs.yml publishes it to GitHub Pages when the libraries or the docs change on master
* Documentation site: the guide of the GitHub wiki is part of the site (menu Guide with the sections of the wiki sidebar, search across the guide, the developer articles and the API); docs/scripts/import-wiki.mjs imports the wiki pages and makes their links links between the pages, the workflow docs.yml clones the wiki and also runs after every change of the wiki (gollum event); the site is titled YAF.NET Documentation
* XML comments review: the comments of YAFNET.Types, YAFNET.Configuration, YAFNET.Core, YAFNET.Web and YAFNET.UI.Chat say what the code does (the generated texts that only repeated the names, the empty tags and the comments that were copied from other members or no longer matched the code are rewritten), so the API documentation explains the members
* Ad post: the ad post passed the text "Ads" (AD_SIGNATURE) as its signature; it was never shown because the ad has no author, the ad post has no signature, the attribute and the unused text are removed
* Members: the letters of the letter bar without members are disabled (no user name or display name starts with the letter, "#" when all names start with a letter); the first characters of the member names are read with a "select distinct" per name column and cached (cleared when a member is added, approved, renamed or changed by an admin)
* Relative times: the relative times (e.g. "5 minutes ago") are updated in the browser every few seconds without reloading the page (posts, topic lists, notifications, search results, private message conversations, also the ones added by live updates); they have the same texts as the server (RELATIVE_TIME), are calculated with the clock of the server and are not updated while the tab is hidden; the help text of the host setting "Show Relative Time" no longer mentions the old "Time Ago" library (all languages)
* Logo: refreshed YAF.NET logo, the same three speech bubbles in the colors of the YAF theme with one line weight, even gaps where they overlap and calmer angles, the wordmark in Quicksand (as paths, no font needed); the favicon and the icon of the NuGet packages show the filled speech bubbles (readable at 16 px), the app icons (apple touch icon, maskable icons of the web manifest) the speech bubbles alone, the start screens of iOS the whole logo; also the logo of the installation and of the documentation site
* Dark mode logo: a logo for the dark mode is the file "`<logo>-dark.<extension>`" next to the board logo in images/Logos (YAFLogo-dark.svg for the YAF.NET logo, the light colors of the logo), the forum shows it instead of the board logo while the dark mode is on (also when the mode is switched without reloading the page); it is not listed as a logo of its own in Admin > Board Settings; the documentation site shows the dark logo in its dark theme too
* Topic list and My Topics: the row of a topic is redesigned: the status badge, the title and the badge of the new posts in one line (the badge follows the title, the titles start at the same place), the starter with the links to the pages of the topic below the description, the replies and views as their own column (on small screens next to the starter), the last post with the avatar of the poster; topics with new posts have a green bar and a bold title, sticky topics and announcements a light background; on small screens a topic needs about half the height (the last post in one line without the box)
* Forum list (board index, category, sub forums of a forum): the row of a forum is redesigned like the row of a topic: the icon in its own column, the name with the description and the sub forums in one quiet line below it, the topics and posts as their own column (a line below the description on small screens), the last post with the avatar of the poster; forums with new posts have a green bar and a bold name; the sub forum list no longer shows the name of a sub forum twice
* User card (the popup of a user name): redesigned like the forum and topic lists: the avatar with the online status, the name, the real name and the rank as header, the posts, the reputation and the achievement points as counts with their labels, the trophies the user shows with their names, the location, the join date, the interests and the home page as quiet lines and the medals; a placeholder while the card is loaded, a card that can't be loaded is closed and loaded again with the next hover
* Active users: a guest is an active user from the second request on, when the browser sends the session cookie back; bots that keep no cookies (e.g. headless browsers behind changing proxy addresses) started a new session with every request and filled the active users and the most users online with guests that were no visitors; signed in users and search engines are counted from the first request
* OrmLite: the rows of a query are read faster and with less memory: the numbers, strings, bools and Guids of a row are read with the typed getters of the reader (GetInt32(), GetString()...) and set without boxing in a compiled delegate for each column mapping, instead of reading every field with reader.GetValue() and its converter; the null check is skipped for columns of non-nullable value types (the readers give 0 or throw, then every column is checked again); dates, enums, JSON and the converters of the dialects and of YAF are read like before; 500 rows on SQLite: 924 µs -> 751 µs and 356 KB -> 215 KB (EF Core 762 µs, 300 KB), OrmLiteConfig.DisableRowMaterializer switches it off
* OrmLite: queries are built faster and with less memory: the values of a query (captured variables and their fields and properties, e.g. x => x.Id == id or x.UserID == this.User.ID) are read by a getter compiled once for each member, instead of building and looking up a lambda for each value; the expression visitor no longer allocates its node type lists for each member and compares names ordinal; a projection into another class (`db.Select<Into>(q)`) uses the parameters of the query as they are instead of creating them again from a dictionary; building SELECT ... WHERE Id = `@0` 1.68 µs -> 1.34 µs and 6.2 KB -> 5.0 KB
* OrmLite: the dates of a row are read typed too: the DateTime converters (the base one, SQL Server, SQLite; PostgreSQL and MySqlConnector use the base one) read a date with reader.GetDateTime() and give it the kind of their DateStyle without boxing it (new interface `IOrmLiteTypedValueReader<T>` for converters, used while no subclass overrides GetValue() or FromDbValue()), the null check is skipped for a non-nullable DateTime; 500 rows on SQLite: 751 µs -> 706 µs and 215 KB -> 168 KB (EF Core 780 µs, 300 KB)
* Push notifications: the payload is encrypted with the content coding aes128gcm of the web push standard (RFC 8291, RFC 8188) instead of the older draft aesgcm, and the VAPID token is sent in the Authorization header of RFC 8292 (vapid t=..., k=...) instead of WebPush + Crypto-Key (WebEssentials.PWA); the encryption gives the result of the example of RFC 8291
* Topic page: the friend menu of the posts loads the friends of the page user once per request instead of two queries for each post (IFriends.IsBuddy())
* Topic page: the reactions of all posts of a page (and of the posts loaded while reading) are loaded with one query instead of one query for each post, no query when no post of the page has reactions (new IReactions.LoadReactions())
* Localization: a text without [ is returned without the two regular expressions that replace [b] and [/b]; they ran for every text of a page and took about a fifth of the CPU time of a page
* Sign-in: the user of a request is found by the stored user name with the index of the user names; the case insensitive search (lower(UserName)) read all users on every request of a signed in member, it is only used when the name isn't found as it is (e.g. a name typed with other cases at login)
* Database: indexes for the notifications of a user (Activity.UserID, read and updated on every topic view of a member, TopicID and MessageID for deleting topics and posts), the private messages of a user (PrivateMessage.FromUserId, ToUserId), the attachments of a user and of a post (Attachment.UserID, MessageID) and the user of a sign-in (User.ProviderUserKey); each query read the whole table. Migration 1008 adds the indexes of the model a database doesn't have and replaces an index on the same columns under another name (the IX_yaf_User_... indexes of YAF.NET 1.x and 2.x on SQL Server, which also get the other indexes of the users now)
* Access rights: the rights of one user (rebuilt for each member after the active time and for all members after a change of the rights, the profile, the user card, the notifications, mentions, scheduled topics) are read with the index of the user instead of the view vaccess, which the database (SQLite) computed for all users first: 1.5 s instead of 0.3 ms for a board with 20,000 members (new `IRepository<VAccess>.GetUserAccess()`)
* SQLite: a commit is not synced to the disk anymore (PRAGMA synchronous=NORMAL with the WAL journal of the forum, Synchronous=Normal in the connection string of System.Data.SQLite, set at the opening of a connection with Microsoft.Data.Sqlite); every write (who is online, read topics, views, last visit: 3 to 4 on each page) took about 2.5 ms instead of a few microseconds. The database can't get corrupted, a power loss or a crash of the system can lose the last commits. An own Synchronous or Journal Mode in the connection string is kept
* Search: a saved, edited or deleted post is written to the search index in the background, the request doesn't wait for it anymore (about 100 ms for opening, committing and closing the index for each post, up to 10 seconds while the index task wrote); one worker writes the changes of all requests with one writer and one commit, in the order they were made, the write lock is only held while it writes. A request still finds what it has written itself, the changes in the queue are written when the application stops (at most 10 seconds)
* Languages: the lists of the cultures and languages (admin settings, edit board, edit user, the settings of the profile, the culture of a user) read only the language and the code at the start of each language file, once and again when a file has changed; every call read all language files completely (about 19 MB of json, 150 ms, twice on the board settings page). The translation progress of the languages page is computed again only when a language file has changed
* Localization: the index of the texts of a language file is cached with the file and shared by all requests; it was built again for each request (every page, about 4% of the time of an admin page)
* BoardContext: BoardContext.Current gets the context of the request from its provider (when BoardContext has the registration of the provider) instead of three Autofac resolves for each call, and the service locator of a context is resolved once; a page called them more than a thousand times (the resolve operations of the forum index: 3,824 instead of 8,178)
* Board settings: the lists of the settings by type (BoardSettingCollection) are built once; the host settings and the board settings pages read them for each setting and built them again from all properties every time
* Dependency injection: the board settings of BoardContext are read from their provider (when BoardSettings has the registration of the provider), the id of the board is read from the control settings that CurrentBoardId gets once, and the registrations that return a value of another service (localization, theme, board settings, database, configurations) resolve it directly instead of resolving IComponentContext first; the resolve operations of the forum index went from 3,824 to about 2,000
* Links, dates, read tracking, user links: the services they need for each call are resolved once (the link builder its configuration, link generator and http context accessor, the read tracking its session service, the dates and the online status of user links their localization once per call instead of twice); the resolve operations of the forum index went from about 2,000 to 1,390
* Similar topics: the hits of the search are posts, a post of a topic that is already in the result is skipped before its links are built; every topic page mapped up to 1000 hits (the maximum of search results) and built two links for each to show 5 topics
* Emoji: the regular expressions that convert the short names and the ascii emoji of a message are built once; the pattern has all short names and was parsed again for most messages of a page (the cache of Regex.Replace has 15 entries), about 7% of a topic page
* Search: the searcher of the index is shared by all requests and refreshed when the index was written (and every 5 seconds), a new reader of the index was opened for every search; the similar topics of a topic page stop at the 5 topics they show and read only the topic, forum and flags of the posts they skip; every search releases its searcher (the number of hits never did, an error neither); a topic page takes half the time (member: 29 instead of 52 ms)
* Custom BBCodes: the type of the module of a custom BBCode is looked up only for a post that contains the code, and once (cached); every post looked up the types of all custom BBCodes by their names, about a fifth of the time of a topic page
* Board settings: the provider of the settings of the current board keeps the settings it has read until the cached settings change (removed, replaced, cleared or trimmed), a page read them from the memory cache hundreds of times (about 5% of a topic page); setting them to null resets them, it was ignored
* Search: the shared searchers find a written change as soon as it is committed, not only after the writer was closed (which waits for merges); the search scenario test waits for the background writes of its posts
* Database: the commands of a request run on one connection, which is opened with the first command and closed at the end of the request; every command opened its own connection (the topic page of a guest opened 19). The connection is lent to one command at a time, a nested or parallel command opens its own connection as before, a command that fails or leaves a transaction open closes it; the hubs and the install wizard open a connection for each command
* Profile menu: the menu of the account pages has the pages with the own content too (inbox, friends, topics, drafts, bookmarks, albums, achievements) and is shown on these pages (on the albums only for the owner); the links are in the groups My Account, My Content and My Settings, with the number of unread notifications, unread messages and friend requests; on small screens a button with the current page opens the menu (it was a row of icons without text); My Friends is always in the menu (it was missing without friends), the notifications have their own link; new text ACCOUNT MENU_CONTENT in all languages
* User menu: the dropdown of the user in the header shows the avatar and the name, the links to the account, the profile and the notifications, and the groups My Content and My Settings next to each other (the settings were a submenu); it has the same links as the menu of the account pages, with the number of unread notifications, unread messages and friend requests, opens below the name and fits on small screens; the profile and the albums of another member are no longer marked as the own page; the log out link is read as "Logout" by screen readers (it was "sign-out-alt")
* Private messages: a hint below the text box of a conversation shows the keys (Enter to send, Shift+Enter for a new line; not on small screens); new text PM SEND_HINT in all languages
* Private messages: the text box of a conversation grows with the text (up to 12rem, then it scrolls), the list of the messages gets smaller by the same height
* Icons: a forum has its own icon (fa-layer-group, as in the statistics) on all pages, in the menus, the forum selects and the search results; it had the icon of the topics (fa-comments), in Admin > Restore and the subscriptions the one of the categories (fa-folder)
* Icons: the number of posts in the board statistics and on the user profile has the icon of the posts (fa-comment) as on the other pages, it was fa-comment-dots
* Icons: a topic has the icon fa-comments on all pages (topic lists and their legend, My Topics, notifications, the profile, moderation), it was often fa-comment, the icon of the posts; a locked, popular or moved topic shows it as a badge in the corner of the icon

## 🐞 Bug fixes
* Search: when a change of the search index could not be written (e.g. the folder Search_Data is not writable) it was completed before its error was logged, the error could be missing in the event log when the application stopped at that moment
* Private messages: an own message with a long line in a code block was wider than the conversation and cut on the left, the code scrolls inside of the message
* Forum list: the lock of a locked forum was as big as the icon of the forum and covered it
* Email Topic, Admin > Forums, Admin > Reindex: three messages showed a written "\n" (e.g. "Failed to send email.\n\nThe mail server ..." when the mail could not be sent, the message that a category with forums can not be deleted and the confirmation of the database recovery mode), in all languages; the sentences are separated by a space now
* MySQL / MariaDB: a text with an emoji could not be saved in most fields, e.g. a mail about a topic with an emoji in its name failed ("Incorrect string value" for the column Subject of the mail queue), also user names, descriptions, edit reasons, notes and canned replies; the string columns were created as NVARCHAR, which is always utf8mb3 (3 bytes, no emoji) in MySQL; they are created with utf8mb4 now and the upgrade converts all tables of the forum to utf8mb4 (utf8mb4_unicode_ci, the collation of the topics)
* Forum list: "Edit" in the context menu of a forum (right click, admins only) opened the page for a new forum instead of the forum (the forum id was passed as the category id)
* Upgrade from YAF.NET 3.x or older: the upgrade stopped with "Invalid column name 'AutoLockDays'" (all databases), the migration 1005 read the forums with all columns of the current model before the migration 1008 added the new ones; it reads only the columns it needs now
* Upgrade from YAF.NET 1.x before the membership provider (e.g. 1.9.1): the upgrade stopped with a server error and the forum could not be opened (the upgrade script expected the tables of the membership provider, the users were created before the tables had their new columns, and a new user could not be saved because of the old Gender column); now the users get their accounts with their old passwords (replaced at the first login) and their profile (real name, occupation, location, home page, interests, blog, gender), and the old profile columns are removed
* Upgrade from YAF.NET 1.x or 2.x: when the file of an attachment could not be renamed (e.g. a missing file, or the uploads folder of the old forum was not copied yet), the upgrade stopped with a server error and the forum could not be opened (the error was written to the event log, which can only be written when the database is upgraded); the attachments that could not be renamed are now logged after the upgrade
* Upgrade from YAF.NET 2.x: the users could not sign in with their old password (until they reset it) when the LegacyMembershipHash settings were not set in the appsettings.json, the defaults (MD5, upper case) never matched the passwords of 2.x; the defaults are now the ones of 2.x (SHA1, Base64)
* Polls: in a forum upgraded from YAF.NET 3.x a user could vote for only one choice of a poll with multiple choices, the vote for another choice failed with a server error (the poll votes still had the unique constraint of 3.x on the poll and the user); the upgrade removes the constraint (new migration 1008)
* Identity: the user store did not implement IUserLoginStore, so the UserManager and SignInManager of ASP.NET Core Identity could not use external logins: a host application with its own login (useHostIdentity, e.g. OpenID Connect single sign-on) failed with "Store does not implement `IUserLoginStore<TUser>`" (#1922)
* Admin > Edit user > Profile: saving the profile deleted the values of the custom profile fields of the user (and a changed value was not saved), the fields were sent without their id
* Admin > Import dialogs (banned e-mails, IPs, names, user agents, BB codes, replace words, spam words, users): Import without a chosen file failed with a server error and reloaded the page (users: the error was logged), now the dialog asks for a file
* Delete post: after a user deleted the only post of a topic, the topic was opened again, which showed the "invalid" info page and logged the error "No posts were found for topic"; now the topics of the forum are shown
* Cookie notice: "Accept" posted the current page back, which failed with a server error on pages that load their data only when opened (e.g. a user profile, the search, the poll editor, Admin > Settings, Admin > Mail); the button now only sets the cookie and closes the notice
* BB code editor (when the WYSIWYG editor is off, and the quick reply): Undo, Redo and Ctrl+Z mixed up the text after a toolbar button, a dialog (link, image, note...), an attachment, a mention or a closed tag (e.g. Undo after Bold left parts of the earlier text), and the characters left below the editor were not updated after a dialog, an attachment or a mention
* BB code editor (when the WYSIWYG editor is off, and the quick reply): a user chosen from the mention list after @ kept the typed @ before the user link, the post showed the @ twice
* Quick reply dialog: typed tags were not closed and no users were shown after @ (only the editors of the page had it, the dialog is loaded later)
* BB code editor (when the WYSIWYG editor is off, and the quick reply): no users were shown for a mention right after or before a tag, e.g. `@name` typed in bold text (the tag was taken as part of the name)
* BB code editor (when the WYSIWYG editor is off, and the quick reply): a link or note for a selected text replaced the text (it was lost), now the text is the description of the link (or its address when it is one) and the text of the note; the link, image and note dialogs inserted empty tags without an address or text; Enter in a field of the dialog did nothing, now it inserts
* BB code editor (when the WYSIWYG editor is off): the list buttons made a list that the post did not show correctly: the last item was shown as text ("[*]one") and only the first selected line was an item; now each selected line is an item
* BB code editor (when the WYSIWYG editor is off): the font menu had the items "Georgia,Impact" and "Times New Roman,Trebuchet MS" instead of one item for each font
* BB code editor (when the WYSIWYG editor is off, and the quick reply): an item of a toolbar menu (font, size, color, code language, more BB codes) or of the mention list added a "#" to the address of the page, the back button then stayed on the page
* BB code editor (when the WYSIWYG editor is off): files dropped into the editor were not uploaded ("No File", the upload got the files under another name), now each file is uploaded and inserted as an attachment; a dragged text could not be dropped into the editor or another field of the post pages (the editor showed "No File" too)
* BB code editor (when the WYSIWYG editor is off, and the quick reply): the typed tags [s], [url], [email], [font], [note] and tags in capitals (e.g. [B]) were not closed like the other tags
* Admin > Edit user > Signature: the toolbar of the editor showed an error and did nothing, the keys (Ctrl+B, Ctrl+Enter...), mentions and the characters left did not work (the editor script of the tab waited for the page load that was already over)
* Post topic / Edit message: an existing tag chosen from the list of the tags input was saved with its id as the name (e.g. the tag "1"), now with its name
* Post topic / Edit message: a tag that was just added to a topic was not found in the tags input of other topics for up to 5 minutes, and a tag deleted in Admin > Tags was still listed (the tag list was cached)
* Admin > Dashboard > Who is Online: on phones the IP address and the "Add Banned IP Address" button were cut off at a long (IPv6) address, on large screens the address was next to the name or below the location depending on the length of the texts; now the address is always below the location, wraps when it is long, shows the active requests as a badge (the text is the tooltip) and the ban button shows only its icon on phones
* Admin > Host settings and Admin > Edit user: the page jumped after it was shown (the footer moved up and down), the open tab was only shown by the script after the page was drawn; now the server shows it, and the space of an Edit user tab is kept while it loads
* Active users: the page without a view in the address (/ActiveUsers) showed "access denied", also to admins; it now shows all active users, like the link of the active users stats
* Admin > Attachments and My Attachments (profile): with many posts the pages took a long time to load, the list of the posts that show the attachments searched all posts once for each attachment of the page (about a second for each attachment with 38000 posts, up to 50 seconds with 50 entries per page), now the posts are searched once; a post that shows an attachment only with spaces around the number ("[attach] 7 [/attach]") is listed too
* Admin > Attachments, My Attachments (profile), Admin > Edit User > Attachments and the attachment list of the editor: the lists read the files of all attachments of the page from the database (attachments stored in the database), now they read the attachments without the file data
* Admin > Attachments, My Attachments (profile) and Admin > Edit User > Attachments: opening the pages counted a download of every image shown in the list (the previews used the counted link), the previews no longer count; the previews of My Attachments and Edit User > Attachments load only when they are scrolled into view (like the admin list)
* Edit of the first post of a topic that the spam check flags as unapproved: the topic stayed in the topic lists and in the "next/previous topic" links, opening it showed the invalid page and logged "No posts were found for topic"; the topic is now hidden until a moderator approves the post, like a new topic that waits for the approval
* Search index: a post that was saved while another writer had the index open (another request or the task that updates the index) logged the error "The process cannot access the file ...write.lock because it is being used by another process"; the index writer no longer deletes the lock file of the other writer, it waits up to 10 seconds for it
* Edit Profile and Admin > Edit User > Profile: "Get Location from IP Address" showed an error page; without an answer of the IP locator (no address, no API key) the page failed, with an answer the form was shown without its lists and custom fields; the form is now shown again with the entered values and the found country and city, or with the message that no location was found (new EDIT_PROFILE text LOCATION_NOT_FOUND in all languages); the button on the admin page no longer requires the required fields of the form
* Install wizard: the admin was created with an unconfirmed e-mail address; a sign-in that requires a confirmed account (e.g. the sign-in of a host application with ASP.NET Identity) refused the only admin; the address entered in the wizard is now confirmed
* Admin > Edit User > Signature: a signature with a spam word that the admin saved for a member with few posts logged, with the bot handling "delete", that the member was deleted and the name, e-mail and IP address banned, but nothing was deleted (correctly, the admin wrote the text); the event log now only says that the admin included a spam word
* Admin > Boards: the admin of a new board (Create admin user) was created with an unconfirmed e-mail address, like the admin of the install wizard; the address entered by the host admin is now confirmed
* Deleting a user deleted all event log entries of the user, also the entry of the spam check that said why a spam bot was deleted and banned; the entries stay and are shown as entries of the guest
* Post New Topic: the event log entry of a rejected spam message started with "SSpam Check detected"
* Multi-Quote: when posts were selected with Multi-Quote and Quote was pressed on another post, only the selected posts were quoted, the post of the pressed button was missing
* Albums: an image with a long file name could not be uploaded (an error was shown and logged, the name of the file in the uploads was longer than a file name can be); a long name is cut, the extension stays
* Admin > Test Data: an unknown 'from' or 'to' user name of the private messages was not shown (the report of the created data replaced the warning); the warning is shown with the report
* Passkeys: a sign-in or a new passkey whose options were no longer known (e.g. expired after a long wait at the prompt of the browser, or a second tab) failed with an error page; it fails like a wrong passkey now (message, event log)
* Signatures: every BB code is checked against the BB codes the roles and the rank allow: the items [*] of an allowed list and text in brackets (e.g. [1]) were refused as forbidden BB codes, a list with spaces (e.g. "URL, IMG") did not match; without allowed BB codes the message says that the signature can't contain BB codes; the undocumented entry ALL no longer allows every BB code
* Event log, spam log: the date filter did not work with the persian calendar: the date fields were empty (they showed a persian date the date field of the browser can't show) and a chosen date was read as a persian date (2026-11-01 as the year 2647); the fields show the date as yyyy-MM-dd, a persian date is still read
* Profile, admin > edit user > profile: the birthday of a member with the persian language was saved in the wrong century: the date of the date field (e.g. 1990-05-17) was read as a persian date (the year 2611); with the persian calendar the persian date of the date picker is still read
* Calendar: the iCalendar file of an all-day event had the persian year (e.g. 14050928 for 2026-12-20) when the browser used the persian language
* Admin > backup: a backup that an admin made with a browser in the persian language got the persian year in its name, it counted as the oldest backup and was deleted at once when the number of kept backups was reached (the page showed that the backup failed)
* Post topic, edit message: the dates of an all-day event were saved in the wrong century when the browser used the persian language (2026-12-20 as the year 2648): the dates of the date fields are read as gregorian dates
* Edit avatar (profile and admin): with a folder per board (MultiBoardFolders) the upload of an avatar failed on Windows (Access denied): the path of the file is checked against the full path of the uploads folder
* Atom feed link: the title of the feed in the head of the pages (feed readers, browsers) showed "`Atom Feed &#183; <board name>`" (the entity was encoded again): the character is used
* Admin > Spam Words, Replace Words: the search field of the spam words had no placeholder and the titles of the replace words were cut, the texts have quotes ("Spam" Word...) that ended the attribute: the texts are encoded
* Admin > Banned Emails, Banned IPs, Banned Names, Banned User Agents, Spam Words: the clear button of the search listed all entries again but the search stayed in the field: the field is emptied
* My Friends, profile, post menu: a removed friend still listed the member as a friend (the friendship is stored for both members, only one side was removed): the friendship ends for both
* Admin > Edit User > Avatar with the avatars in the database: an uploaded image was stored in its own format with the type WebP, a GIF image was refused as not a proper image file: the image is converted to WebP
* [media]: a topic with a media whose provider sent a response without a known type and without html could not be opened (error page): the media is left out
* Help: a search of 3 letters was refused as too short, although the message asks for at least 3 letters
* Admin > Edit User > Attachments: the pager counted the attachments of the admin, not of the edited user (the other pages of the user were not reachable)
* Admin > Boards: a new board with a folder per board failed when the root of the static files was not set (the default), the board was created without its folders
* Profile page failed for a gender value that is not in the list (old or imported data)
* Board index: the image of a forum without read access showed its new posts (the icon of a forum without image did not)
* Upgrade: friendships that were removed by only one of the two members before the fix (the other member still listed the removed friend) are deleted (migration 1008)
* Dialogs: a text field with exactly "true" or "false" (e.g. a quick reply, a ban reason, a replaced word, the name of a profile definition) was sent as a boolean, the server refused it (400) and the dialog opened an invalid address instead of saving
* Error pages: a request the rate limiter refused (429 Too Many Requests) showed the empty error page of the browser, the error page of the forum had the same limit and was refused too; the error page has no limit now and shows "Too many requests" with "Please wait a minute and try again", the answer has the header Retry-After; the error page is redesigned (a card with an icon, the status code, a heading and the message, "Back to the forum" and "Try again" for a page that can be loaded again, a page title), a missing page (404) shows "Page not found" and access denied (403) its own text; new INFO texts 404_HEADER, 429_HEADER, 429_TITLE, BACK_TO_FORUM and TRY_AGAIN in all languages
* App icons: one start screen of the installed app (iPad Pro 12.9" in landscape) was linked with the wrong rel="appleStartupImage" instead of apple-touch-startup-image, iOS did not use it
* Posts: posts written with the HTML editor of older versions (IsHtml, in an upgraded forum) were shown as HTML code (the tags as text); they are converted to BBCode when they are shown (also in the search results, the feeds, the print page and the moderation pages), so their scripts and attributes are never rendered; the conversion (also used to edit and quote such posts) now handles `<i>`, `<strike>`, `<del>`, `<blockquote>` and images without a description, entities like `&amp;` were shown as text, the line breaks of the HTML source became empty lines and `&nbsp;` joined two words; the previews of new posts are never treated as HTML
* Registration: with "Disable registrations" on, the register page was denied, but a direct post to it (with the anti forgery token of another page) still created the account; the register page is an account page and skipped the check, which now runs before it for every request of the register page
* Board index: "load more" could leave out forums and show others twice when forums (or categories) have the same sort order (e.g. all 0), each page was ordered by the sort orders only and the database could return the tied forums in another order for each page (seen on PostgreSQL); the IDs break the ties now
* Admin > Edit User > Signature: the preview of an empty signature showed the error page (the empty field is bound as null, only the save checked it)
* My Topics > Watched topics: every topic showed the watching user as its starter (the user was joined on the user of the watch, not on the starter of the topic)
* Admin > Test Data: private messages created with "mark read" failed on PostgreSQL after they were created, the update used unquoted column names (PostgreSQL folds them to lower case and did not find Flags and ToUserId)
* Users browsing this topic: a member with the board index open in another tab dropped out of the list of the topic, the background requests of the index (the refresh of the forums, load more, the active discussions) counted as visits of the index; also the requests of the scripts to the api (e.g. the hover card of a user name in the topic itself) removed the member from the list; a request that is no visit of a page (the api, GET of a named page handler) updates the last activity of the active user but keeps the page, the forum and the topic
* Topics: a topic whose only posts wait for the approval of a moderator logged the error "No posts were found for topic" when it was opened (e.g. by its starter after posting in a moderated forum, or by a link); the poster is told that the post waits for the approval, the others get the invalid request page as before, nothing is logged
* Startup: a database of a newer version (e.g. a backup of a newer release) was used as the current version, the pages failed with server errors of missing or changed columns; the error page now says that the database belongs to a newer version and how to go on. The error page also shows the message when the database can't be reached (it was never shown)
* Posts: the code of a code block that was not saved encoded was shown as html, scripts in it ran (a [code] block in a post of the html editor of older versions, or in the board announcement); the code is always shown as text
* Admin > Banned IPs: an IP banned by the spam system showed the guest (bot at the registration) or the deleted bot as the user who reported it; the automatic bans have no reporter now, only the bans an admin adds show the admin
* Team, profile: the tooltip of the button "Email" was "E-mail address" (the text of another help page) instead of "`Send <name> an Email`"; a button title with a name (title-param0) uses the text of its own page (title-localized-page), like the text of the button
* Quick search: a search text with & or # (e.g. "C#", "Q&A") was cut at that character, a + became a space; the text is url encoded
* Help: the entry "Index" of the help menu had aria-expanded="True"/"False" (screen readers only know true/false); it has the lowercase values like the other entries
* Footer (debug build): the debug information closed one div too much, the footer and the page layout were closed early; the stray `</div>` is removed
* BB codes [hide-reply] and [hide-reply-thanks]: outside the topic (search results, the last posts of a profile) the content stayed hidden for a member who had replied in the topic; the reply is checked in the topic of the message
* Developer: the comment about the diff list (DiffMatchPatch) was a documentation comment and was merged into the documentation of the enum Operation; it is a normal comment
* BB code [hide]: the heading "Hidden Content" of the hidden content was always English; it is the new text BBCODEMODULE.HIDDENMOD_TITLE of the language (translated in all languages)
* Topics: with several boards, a new topic (or an edited subject) was refused as a duplicate when a topic of another board had the same subject (duplicate topic check on); only the topics of the own board count now
* Posts: the replies of an erased post (deleted for good) still pointed to the erased post, a later delete or move of the first post with its linked posts left them behind; the replies of an erased post become replies of the first post of the topic (like 1.9)
* Moderation: approving an older post that waited for the approval made it the last post of the topic although newer posts were shown (wrong last post and date in the topic list, the topic moved down); the last post of the topic stays the newest approved post
* Message history: the current version of a post edited by another user (e.g. a moderator) showed the author as the user who edited it; it shows the user who edited the post last
* Private messages: My Messages did not always open the conversation of the newest unread message (the sender found last by the database was used, without an order); it opens the conversation with the sender of the newest unread message
* Banned countries: after an admin changed the country of a ban, the forum still blocked the old country and let the new one in until the application was restarted (the cached list was not cleared); the change is used at once
* Roles: the users of a role (e.g. moved from the old "Registered" role by the upgrade) were found by loading all users of the database into the memory; only the users of the role are loaded
* Reputation: the bar of a user with the lowest reputation (0 %, "Hated") had no red color in the posts and on the profile page, the class bg-danger ran together with the class before it (e.g. progress-bar-stripedbg-danger); the bar is red again
* Notifications: a new topic in a watched forum or a reply in a watched topic did not update the notification count of the watching member at the next page view, the count was cached for up to 10 minutes (mentions, quotes and reactions cleared the cache); the count is up to date at the next page view
* Quoting: with "Remove nested quotes" on, quoting a post that contains a quote in a quote left the end tag and the text of the outer quote in the editor (e.g. "old[/quote]"); the quotes are removed completely
* Atom feeds: the self link (and the base address) of the feed of the topics of a forum and of the posts of a topic was the feed of the latest posts, a feed reader that follows the self link showed the latest posts of the board; the self link is the requested feed
* Board index and forums: when the forums could not be loaded (e.g. a database error) the page only showed no forums and the error was lost; the error is written to the event log
* Custom BB codes: the list of the custom BB codes was cached twice under the same key (as a list for the posts and the editor, as a task for the toolbar list of the editor), whichever came second never found its value and loaded the codes from the database again on every call; both use the same cached list
* Posts: the text between another BBCode tag and a following code block (e.g. [b]Tom & Jerry[/b] ... [code]...[/code]) was html encoded when the post was saved and showed `&amp;`, `&quot;` and `&lt;` (also quick reply, signatures and the chat); only the content of the code blocks is encoded
* Custom BBCodes: the display CSS of a custom BBCode was compressed with the JavaScript minifier, which removed the space of descendant selectors (".spoiler .title" became ".spoiler.title") and the rules didn't apply; the CSS is used as entered
* Atom feeds: the feeds of the latest posts, the topics of a forum and the posts of a topic are Atom 1.0 but were served as application/rss+xml (the links of the pages say application/atom+xml); they are served as application/atom+xml
* Events: the calendar file (.ics) of an event folded long lines after 75 characters instead of 75 octets, a topic name or location with umlauts or emojis gave too long lines and an emoji at the fold was split into two broken characters; the lines are folded at 75 octets without splitting a character
* Admin > Prune: starting a prune while another prune task was still running (e.g. started by another admin after the page was opened) said "Prune Task Scheduled" although no task was started; the page says that a prune task is running and a new one can be started when it is finished
* Notifications: the notifications of deleted topics, of topics in forums the user can't read (anymore) and of deleted achievements were left out after the paging, the pages of the notification list were short or empty and the total counted the hidden ones; they are left out before the paging and the count
* Admin > Event Log: with the theme "auto" (the system setting) the badge of the exception source always had the dark colors, the server took "auto" for dark; the badge follows the theme shown by the browser
* Reputation bar: the bar was full at 200 points although the highest reputation is 500, on the negative side -99 points showed 25 % and -100 points 0 %, and without negative reputation a new member was "Hated" in red and the first point jumped to 50 %; with negative reputation 0 points are the middle and each side is scaled to its own limit (lowest and highest reputation of the host settings), without it the bar goes from 0 points (empty, "Neutral") to the highest reputation; the levels are three even steps on each side (Hated, Hostile, Unfriendly - Neutral - Friendly, Honored, Exalted), the percentage and level are shown below the bar on the profile
* Admin > Restore: a deleted topic that was moved with a link in the old forum was restored without its link (the link stayed hidden) and the link was listed as a deleted topic of its own ("Delete all topics with no posts" erased it); the link is restored with its topic, it is not listed on its own anymore and it is erased with its topic
* Board settings: the host setting "Allow Users Hide Poll Results" (AllowUsersHidePollResults) was saved under the old registry name "AllowViewPollVotesIfNoPollAcces"; it is saved under its own name, the upgrade (migration 1008) moves the saved value of every board to the new name and deletes the old one
* Admin > Host Settings: the button "Clear Cache" cleared only the cache of the current board, the cached data of the other boards could not be cleared; there are two buttons now, "Clear cache current board" and "Clear cache all boards" (also removes the cached data of every other board), each shows its own message
* Members: the letter "#" of the letter bar listed all members, the members whose name starts with a digit, a symbol or a letter of another alphabet could not be listed alone; "#" lists only the members whose user name or display name starts with none of the letters of the bar (the letters of the language, in both cases), the new button "All" at the start of the letter bar lists all members and is active when no letter is chosen
* Signatures: the signature previews (Edit Signature, Admin > Edit User > Signature) and the `<message>` tag removed everything between "<" and ">" from the signature, a signature like "1 < 2 > 0" or with an HTML tag looked different than below the posts of the topic (where the text is shown as typed); all places format the signature in one way like the topic (IFormatMessage.FormatSignatureAsync: encoded text, BB codes, smilies), the `<message>` tag also shows the signature of the current message without a signature attribute (it failed with an error)
* Admin > Test Data: some fields of the form were ignored (the confirm password, the location and the home page of the users, 'Hide forums if no access' - the forums were always hidden -, the board of the private messages, 'Send To All' was a disabled checkbox); two different passwords are refused with "The passwords don't match.", the users get the location and the home page (https:// added, an invalid address is refused), the forums get the hidden flag of the checkbox, the private messages go from and to the users of the selected board, 'Send To All' sends them to all users of the board; the unused security question and answer of the old membership were removed from the input model
* Admin > Test Data: the checkbox 'Count topics and messages in statistics' was inverted, the forums created with it checked (the default) were test forums whose posts don't count to the post count of the users; the posts of the forums count when it is checked (label: 'Count the posts to the post count of the users')
* Admin > Host Settings: the help of "Allow Users Hide Poll Results" said that the results can also be hidden until all polls of a group are voted, poll groups don't exist anymore; the help says that the results can be hidden until the voting ends
* Members: on PostgreSQL a letter of the letter bar listed only the names that start with the capital letter ("A" didn't list "alice"), also on SQLite for the letters that aren't ASCII (e.g. "Б" didn't list "борис"); the names are listed in both cases
* Chat: the build of YAFNET.UI.Chat failed on Linux and macOS (the webpack command node_modules\.bin\webpack has Windows backslashes, "node_modules.binwebpack: not found"), the documentation workflow failed; webpack is run through node with a path for all systems, the workflow restores the npm packages of the chat
* Documentation site: the build showed 15 warnings "Duplicate parameter found in comments", the compiler merges the comments of the extension blocks with the same declaration (IRepositoryExtensions, MessageRepositoryExtensions, IServiceLocatorExtensions) and the parameter of the receiver was documented in each block; it is documented on the first block only, the build has no warnings
* Dark mode: the outline buttons in gray (e.g. "Unread Topics", "Watch all forums" and "Mark all forums as read" on the start page) had too little contrast to their background (3.95:1, at least 4.5:1 is needed to be readable for everyone); their text is lighter now
* Images in posts: screen readers read every image as "UserPostedImage", the description of an image ([img=url]description[/img]) was put on the link around the image instead of the image; the description is the alternative text of the image now, an image without a description is read as "Posted image" in the language of the reader (new text COMMON POSTED_IMAGE in all languages), also the images that the WYSIWYG editor saved with their address as the description
* Board logo: screen readers read the logo at the top of every page (the link to the start page) as "board logo"; its alternative text is the name of the board now
* Keyboard and screen reader users had to go through the whole header and its menus on every page to reach the content: the first Tab of a page shows the new link "Skip to main content", which jumps to the content; the content of the pages is the main area (landmark) of the page for screen readers (new text COMMON SKIP_TO_CONTENT in all languages)
* My Topics: screen readers announced the buttons Active Topics, Unread Topics, Favorite Topics... as a list of tabs without tabs (the list had the role of a tab list, the buttons not of tabs); they are a list of buttons that open the lists, the current one is marked
* Admin > Dashboard: the list of the background tasks scrolls when there are many tasks, but it could not be scrolled with the keyboard; it can be focused with Tab and scrolled with the arrow keys now
* Forum list, topic list and active discussions: the link to the topic of the last post was only 21 pixels high and close to the other links, hard to hit on a touch screen or with a shaky hand; it is 24 pixels high now (the minimum size of WCAG 2.2)
* Build: the restore of the SQL Server projects failed (warnings are errors) because of the high severity vulnerability GHSA-jhxf-6qff-p2jg of Microsoft.Bcl.Cryptography 10.0.15 (from Microsoft.Data.SqlClient 8.0.0); the projects reference the patched version 10.0.16
* Admin > Edit user: the page loaded all eleven tabs at once (the signature editor and the selects of every tab were created with the page), it was slow and blocked the browser for more than half a second (Lighthouse performance 0.84 to 0.95); now only the open tab is loaded and the others when they are opened the first time, as intended; the selects of the Profile and Avatar tabs were only created by chance (by the script of another tab)
* Plugins: a menu link of a plugin to a page that does not exist was shown with a wrong address (the start page with the page name as query value, e.g. /?page=%2FMyPage) and marked as the active link on the start page; such links are left out, as documented
* Error page: when the forum could not reach its database (e.g. the database server was not running) the error page that should show the reason failed itself with an error of its own (it loaded the user and the settings of the page from the database), the visitor saw a raw exception; the page is shown with the reason now, and the event log no longer fails a request when it can not write its entry
* Post page (/Post/{id}): its event log entries (e.g. "No posts were found for topic") were written with the name of the topic page (YAF.Pages.PostsModel) instead of its own
* Album images: the upload of a text file (e.g. notes.txt) or of an empty image file showed the page again without any message, now the file is refused with a message ('txt' is not an allowed file type / not a proper image file)
* PostgreSQL: the member search, the user list of a mention (`@name`) and the filter of the deleted topics found a text only with the same upper and lower case letters (OrmLite searched with LIKE, which is case sensitive on PostgreSQL, it uses ILIKE now)
* SQL Server: a search for a text with a [ (e.g. "[SOLVED]" in the filter of the deleted topics or in the member search) also found texts that only had one of its letters (the [ of the text was not escaped and started a set of characters of LIKE)
* SQLite: a date written with a bulk insert was read back shifted by the time zone of the server and without its fractions of a second (System.Data.SQLite) or without its fractions (Microsoft.Data.Sqlite), e.g. "Mark as unread" of a topic kept the other topics of the forum read until an hour earlier on a server in Central Europe, so their posts of that hour were unread again; OrmLite writes a date into the SQL text as it stores the date of a parameter
* Achievements: the achievements of a user were read without an index of their user (OrmLite took the first property of a table with a key of two columns as its primary key and did not create its index); the upgrade adds the index
* SQL Server: a list whose number of entries is set to 0 (e.g. the feed of the active discussions with "Active discussions" set to 0) showed all entries instead of none (OrmLite: Take(0) returned all rows, after a Skip() it was an error)
* MySQL: the upgrade of an old version that changed the key of the active users (yaf_Active) or of the topic tags failed or left the table without a primary key (OrmLite wrote the name of the table twice into ALTER TABLE ... ADD PRIMARY KEY)
* A user with the name or display name "null" was not found, e.g. could not log in (OrmLite wrote the text "null" of a comparison into the SQL as NULL)
* SQL Server: with a database owner (DatabaseOwner) that is not the default schema of the user of the connection string, the upgrade failed where it drops a column with a default value (OrmLite looked for the constraint of the default in the default schema and did not drop it)
* OrmLite: ColumnAsync(), ColumnDistinctAsync(), LookupAsync(), DictionaryAsync(), KeyValuePairsAsync(), SqlListAsync(), SqlColumnAsync() and SqlScalarAsync() of a query keep its Skip() and Take() like the sync methods (they returned all rows)
* OrmLite: a NULL read as a value type (e.g. an int) by ColumnDistinct(), ColumnLazy(), Lookup(), Dictionary(), KeyValuePairs() and the async Column, ColumnDistinct, Lookup, Dictionary, KeyValuePairs, SqlList and Select of a value type is its default like in Column(); it threw a NullReferenceException
* OrmLite SQLite: CREATE TABLE has the rules of SQLite for its columns: a row of a table with a RowVersion can be inserted (the column had no default, NOT NULL failed) and a long [AutoIncrement] primary key is INTEGER (BIGINT PRIMARY KEY AUTOINCREMENT was an error)
* OrmLite: UpdateAsync(object, where) with an outdated RowVersion throws an OptimisticConcurrencyException like Update(object, where); it updated no row without an error
* OrmLite: a query with !list.Contains(x.Column) of an empty list returns every row (NOT (x IN (NULL)) returned none), like !Sql.In() did
* OrmLite: the minus of a column (-x.Id < -2) and the length of an array of a value (x.Id <= ids.Length) are in the SQL; they were left out
* OrmLite: a ternary of conditions in && or || (x => (flag ? x.A > 1 : x.B < 3) && x.C != 2) is the condition it chose; it threw an InvalidCastException
* OrmLite: an enum on the left of a comparison (Kind.B == x.Kind) is its value like on the right; it was its quoted text and found nothing
* OrmLite: % is the operator of SQL Server (MOD() does not exist there) and ^ (bitwise exclusive or) is # on PostgreSQL (^ is its power) and (a | b) - (a & b) on SQLite (^ was an error)
* OrmLite SQL Server: a query with TagWith() and Take() is valid (TOP was added to the comment of the tag: SELECT TOP 1 SELECT)
* OrmLite: RowCount() of a query with Skip() and Take() counts the rows of the page like RowCountAsync(); it counted all rows
* OrmLite PostgreSQL: a bool column with the default "true" is DEFAULT TRUE; only "1" was TRUE, "true" was FALSE
* OrmLite: UpdateAllAsync() of a model without columns to update and InsertUsingDefaultsAsync() whose statement could not be prepared do not leave their transaction open (the table stayed locked for other connections)
* OrmLite: UpdateOnlyFields() of a dictionary with its primary key in another case (id) does not update the key column too, and a dictionary without the primary key throws a NotSupportedException (the exception was used as the value of the key)
* OrmLite SQL Server and PostgreSQL: AlterColumn() of a column with a default or of a primary key is valid SQL (ALTER COLUMN had the DEFAULT, PRIMARY KEY or IDENTITY of the column definition, PostgreSQL TYPE serial and DROP NOT NULL for a primary key)
* OrmLite SQL Server: Contains() or Sql.In() of a list of more than 2100 integers is valid (each was a parameter, SQL Server allows 2100); a list of more than 1000 integers has the numbers in the SQL
* OrmLite PostgreSQL: ChangeColumnName() is valid SQL (RENAME COLUMN was combined with ALTER COLUMN TYPE in one ALTER TABLE, which PostgreSQL does not allow)
* OrmLite SQL Server 2012: CREATE TABLE has the [Sequence] of an [AutoIncrement] key (it was IDENTITY) and the name of a [Default(WithConstraint = ...)] (it was left out)
* OrmLite: InsertAsync() with selectIdentity passes its cancellation token to the query of the new id
* OrmLite: the new id or the count of a statement is 0 for NULL (e.g. SCOPE_IDENTITY() of a table without IDENTITY) and a long for every integer type; NULL, short, uint or a numeric text threw
* OrmLite MySQL: a quote in a text value written into the SQL is doubled ('O''Brien'); \' did not escape it with the sql_mode NO_BACKSLASH_ESCAPES, the text ended there
* OrmLite: UpsertAsync(obj, references) of a new row with the default id inserts it without reading id 0 first (one SELECT less per new row) and throws in StrictMode when no row was updated, like Upsert()
* OrmLite: the anonymous params of SqlColumnAsync(), Column(), Scalar(), ExecuteSql() and the other queries with a dictionary of params are converted like the params of a typed query; an enum stored as its name was sent as its number and found no row (e.g. with Microsoft.Data.Sqlite); DBNull.Value stays NULL and a value of a type without a converter is sent as it is
* OrmLite SQLite: the compiled row reader checks the column types of each row: a SQLite column has the type of the value of the row, a DECIMAL column holds 5 as INTEGER and 5.5 as REAL, and a later row of 5.5 was read as 5 on Microsoft.Data.Sqlite
* OrmLite: Save(), SaveAll(), Upsert(), UpsertAll(), their async versions, Upsert(model, where) and UpdateOnlyFields(dictionary) find the row of a [CompositePrimaryKey] by all its fields: they read the row by the first key field, updated the row of the whole key (no row) and didn't insert a new row whose first key value was in another row; the dialects' upsert statements, which find the row by one key field, are not used for a composite key, and Upsert(model, where) inserts its key fields
* OrmLite: RowCount() and RowCountAsync() of a page count the rows of the query without its paging and take the page from the number (min(Take, rows - Skip)); the count of the page needed an ORDER BY, SQL Server's default ORDER BY of the primary key is an error in a grouped or DISTINCT query
* Push notifications: about one in 256 notifications could not be decrypted by the browser and was lost: the shared ECDH secret of the encryption lost its leading zero bytes (WebEssentials.PWA), now it always has its 32 bytes
* Push notifications: the VAPID signature always has 64 bytes; when both halves of the signature (r and s) started with a zero byte (1 of 65536 notifications) they were sent shorter and the push service refused the signature (WebEssentials.PWA)
* Push notifications: the audience of the VAPID token is the origin of the push service with its port; the port was left out, a push service on another port than 443 refused the token (WebEssentials.PWA)
* WebEssentials.PWA: the error of an unknown option of a web push request names the option; it said "False is an invalid options"
* WebEssentials.PWA: the response of the push service is disposed after a notification was sent, it was left to the garbage collector
* Web manifest (installed app): the icons keep their purpose, the maskable icons were served as normal icons; the manifest served by the forum keeps all members of wwwroot/manifest.json (e.g. id, display_override, the icons of the shortcuts), only the members known to WebEssentials.PWA were written
* Push notifications: a subscription whose browser keys are no valid keys is deleted like an expired subscription; it was tried again and logged for every notification
* Localization: under load a text could be the text of another page with the same tag (e.g. TITLE): the language file is shared by all requests and each request set its current page on it before reading the text; the page is now passed with each text. The texts are found in an index instead of searching the lists (a tag that is not on its page searched all pages), about 8% of the CPU time of a page
* OrmLite: `Db.DropIndex<T>(name)` drops an index on SQL Server, it ran ALTER TABLE DROP CONSTRAINT and failed for every index that isn't a primary key or unique constraint ('is not a constraint'); the constraint of a key is still dropped with ALTER TABLE, an index with DROP INDEX (the migrations the schema diff writes use DropIndex for indexes)
* OrmLite: the schema diff of PostgreSQL (GetSchemaDiff(), also of the migrations) waited until the command timed out when the transaction of the connection had changed the table before (e.g. ALTER TABLE in a migration): Npgsql reads the nullability and the keys of the columns (KeyInfo) with a second connection, which waited for the locks of the transaction; they are read from the catalog with the connection itself now
* Who is online: the access rows of a member who is still online are kept; they were deleted every active time minutes after they were created (the who is online list deletes the rows of inactive users and LastActive was only set when they were created) and built again from the access view on the next page of the member. Rows are deleted when they are older than the active time and the user has no session anymore

# YetAnotherForum.NET v4.1.1
## 🐞 Bug fixes
* Upgrade: the first request after updating a forum to 4.1.0 showed an error instead of upgrading the database ("No scope with a tag matching 'AutofacWebRequest' is visible"): the upgrade got the services of the application instead of those of the request, renaming the "Registered" role needs the role manager of the request

# YetAnotherForum.NET v4.1.0
## 💫 New Features
* Runs on .NET 10 or .NET 11: the application targets .NET 10 (LTS) and rolls forward to .NET 11 when only .NET 11 is installed (RollForward Major), the same release package works on both; the NuGet packages target net10.0 (also usable from .NET 11 projects)
* Real-time updates: new topics and posts are shown without reloading the page (also for guests): the active discussions and the last post of the forums on the board index, the topic list of a forum and my topics move the topic to the top, the last page of an open topic gets the new reply (on another page a notice links to it). Only readers of the forum get the update, posts waiting for the approval are shown after the approval. Can be switched off in the host settings (Enable Real-Time Updates)
* Private messages: the conversation list is sorted by the latest message (conversations with unread messages first) and shows the last message (preview) and its time
* Private messages: new conversation button with a user search (at least 3 letters), without conversations the page shows the button instead of redirecting to the account page
* Private messages: filter for the conversation list (with more than 5 conversations)
* Admin > Users: "Lock inactive accounts" writes an entry to the event log (type User Suspended) with the number of locked accounts, the years of inactivity and the admin who locked them
* BB code [img]: svg images are shown (the url must end with .svg), they were shown as bb code text
* Private messages: the conversation list shows the number of unread messages of each conversation (bold name and badge), a new message in another conversation updates the badge right away
* BoardConfiguration "HostManagesAccounts" (default false): for a forum inside another application (e.g. the Umbraco plugin) that manages the user accounts, like the DotNetNuke integration of YAF 3: the login links go to Account/Login with the ReturnUrl (instead of the login box, which is not available), and password recovery, password change, two-factor authentication, email change, account deletion, the admin password change and the user creation/import are hidden and blocked; the forum does not register its service worker (its scope would be the whole site) and its web manifest (no app install), the push notifications still work
* Achievements (trophies): the members unlock achievements automatically with their posts, topics, reactions received and given, membership days and reputation (one or two goals), each with points, a rarity (common, uncommon, rare, epic, legendary: the color of the trophy) and an icon; an animated dialog shows a new achievement (live when it is unlocked by the reaction of another member) and it is a notification (bell, notification page with its own filter), My Achievements (user menu) lists them with the progress of the locked ones, up to three can be shown in the profile and with the posts, the profile lists all of them and the help has a topic with all achievements of the board and the share of the members that have them. Admin > Users and Roles > Achievements adds, edits and deletes them (live preview of the trophy) and checks all members; new and upgraded boards get 25 default achievements whose texts are translated (until the admin changes them). Can be switched off in the host settings (Enable Achievements)
* New theme "bootstrap": the default look of Bootstrap without changes (also a starting point for an own theme with the theme kit)
* WYSIWYG editor: new toolbar button "Insert Markdown": paste or type Markdown (bold, italic, strikethrough, code, lists, links, images, quotes, headings as bold and larger text: BB codes have no headings) and it is inserted as BB codes, also in the source mode (Ctrl+Enter inserts)
* WYSIWYG editor: the attachments ([attach] BB code) are shown in the editor as the image or the name of the file instead of the BB code text, also when a post is edited or an attachment is uploaded or inserted from the attachments dialog; only the user's own attachments (a post only shows the attachments of its author), the others keep a placeholder with the id
* SQLite with Microsoft.Data.Sqlite (instead of System.Data.SQLite), e.g. for ARM64 (Windows on ARM, Apple silicon, Raspberry Pi): YAF.NET-SqliteData.slnx (YAF-SqliteData.csproj), the NuGet package YAFNET.Data.Sqlite.Data and ConnectionProviderName "Microsoft.Data.Sqlite" (see appsettings-SqliteData.json); both SQLite providers write the same database file format, a forum can switch between them
* Achievements: a member can turn off the "achievement unlocked" dialog in the settings (Edit Settings, also in Admin > Edit user > Settings), the new achievements are then only shown on My Achievements; the dialog has a link to the setting ("Turn off these popups in the settings"), the help topic of the achievements mentions it
* A forum inside of another application (e.g. the Umbraco plugin) (#1917): AddYafCore(configuration, routesToPreCache, useHostIdentity: true) leaves ASP.NET Core Identity to the application (its identity options and cookie, and its own IUserStore/IRoleStore for the forum users and roles if it registers them), the forum only adds the identity services it needs; UseYafCoreForArea is UseYafCore for an application with its own pipeline (called after its routing, authentication and authorization): the forum middlewares (security headers, session, install check, banned IPs/user agents/countries, forum languages, rate limiter, url rewrites) only run for the forum requests (the area and the controllers, pages and hubs of the forum, see YafRequestMatcher)
* Install without the wizard (#1919): the values of the install wizard (forum name and email, admin name, email and password; description, culture and address optional) can be set in the configuration section BoardConfiguration:Install (appsettings.json, user secrets or environment variables, e.g. BoardConfiguration__Install__AdminPassword), the forum installs itself on the first request before anyone can open the wizard; a missing value or an error is logged and the wizard is shown

## 🛠️ Improvements
* Private messages: the online status of the users in the conversation list is shown as a green border around the avatar instead of a red/green dot
* Private messages: Enter sends the message, Shift+Enter adds a new line (was the other way round)
* Private messages: deleting a conversation has to be confirmed
* Private messages: the height of the chat fits the screen (also on mobile devices in landscape mode), the conversation list is wider on the desktop
* Private messages: the page no longer shows the profile menu (like the my topics page), the conversations and the chat have more space
* Tests: the Lighthouse tests audit every page, also the pages that need a login (profile, moderate, admin and host settings, edit user tabs) as the admin user (LighthousePlaywright.Net 1.0.5 with a Playwright storage state), the pages that need an id are opened by a link on a list page; when Lighthouse could not load a page (e.g. the forum answered with an error because the database was not reachable) the test fails with the reason from the report (runtimeError) instead of empty scores (AuditResult.RuntimeError of LighthousePlaywright.Net 1.0.5)
* Tests: the test mail server netDumbster (no longer maintained) is replaced by TestSmtpServer (YAFNET.Tests.Utils), an in-process server based on the SmtpServer library (the SMTP engine of Papercut SMTP); the received mails are MimeKit MimeMessages
* Menu: the pages only the host admin can use (Languages, Database: ReIndex, Run SQL, Backup, Restart App, Test Generator) moved from the Admin menu to the Host menu
* Admin > Dashboard: new layout: key figures as tiles, the charts and the lists side by side (registrations and background tasks, who is online and unverified users) with counts in the headers, the charts and tiles follow the light/dark theme
* Admin: the task manager page is removed, the background tasks (running/finished, live duration) are shown on the dashboard
* Admin > Boards: new layout: the boards as cards with description, language and key figures (users, topics, posts, forums, since), the current board is marked; deleting a board shows what is deleted and needs the board name typed in (checked again on the server), the context menu (right click, long press) has the actions of the buttons
* Admin > Forums: new layout: each category as a card (image, forum count, inactive), its forums as a tree with status (locked, moderated, test, link), topics, posts and last post; all categories on one page (no paging); the order of the categories and of the forums of a level is changed with drag and drop and saved right away (SortableJS); deleting a forum shows its topics, posts and sub forums and needs the forum name typed in when the topics are not moved
* Admin > Edit Forum, Edit Category: new layout (sections general, options, moderation, access and appearance), the save and cancel buttons stay visible at the bottom of the window, the moderation options are shown with the switches (the page is no longer sent for it); a category has "+ forum" (also in its context menu) for a new forum in this category
* Admin > Users: new layout: the filter is shown above the list (collapsed on small screens), each user with avatar, status (not approved, disabled, suspended, guest, host admin), email, rank, posts, joined and last visit; deleting a user shows a dialog that says what is deleted and what is kept, "lock inactive accounts" has to be confirmed and shows the number of locked accounts
* Admin > Users: the users that are not approved yet (email not confirmed) are listed too, with the "not approved" badge (they were only shown in the unverified users of the dashboard); the user search of the forum still shows only approved users
* Admin > Edit User: new layout: the user with avatar, status (not approved, disabled, suspended, guest, host admin, rank) and key figures (posts, points, joined, last visit) at the top, the tabs as groups (account, profile, content, moderation) in a list next to the tab (a row that scrolls on small screens), "view profile" and back to the users
* Admin > Edit User, details, roles and password: new layout; the details show the account as text with the joined date and the last visit in the time zone of the admin (they were shown in UTC), the status with "approve" next to it; the confirmation of the new password has its own label
* Admin > Edit User, profile, settings, avatar and signature: new layout (sections, the actions at the end of the tab)
* Admin > Edit User, attachments, reputation, suspend and kill: new layout (the same as the other tabs)
* Admin > Register User: new layout (account and password sections, the actions stay visible at the bottom), the allowed length of the name (the field follows the maximum length of the settings), the password strength, localized messages for missing fields and passwords that do not match (they were shown in English); new option "approve right away" (no verification mail, the user can log in at once), the new user is opened in the user editor
* Admin > Roles: new layout: the roles as rows with the name in its style, badges (admin, moderator, start group, guest), the description and the limits (priority, signature, albums, upload, download); the number of members opens the users filtered by the role (Admin > Users?g=); the provider roles without a role of the board in a warning panel that can be opened
* Admin > Edit Role: new layout (sections general, rights, limits, display, forum access; the actions stay visible at the bottom), a preview of the name style, the access masks of the forums as the forum tree of each category with "set all forums to", the guest role has a note instead of the guest switch
* Admin > Access Masks: new layout: a table with the rights of the masks (one column per right), the roles and users that use a mask, the delete of a used mask is disabled; Admin > Edit Access Mask: new layout (sections reading & posting and moderation with the help of each right, the actions stay visible at the bottom) with presets (no access, read only, member, moderator)
* Admin > Admin Page Access: the admins with the number of pages they can open; the editor shows the pages with their titles in the sections of the admin menu, each section has a switch for all of its pages, the actions stay visible at the bottom
* Admin: the upgrade button of a new version links directly to the release package for the database of the forum (e.g. YAF.SqlServer-v4.0.12.zip) instead of the downloads page
* Admin > Board Settings: new layout with sections (general, appearance, new users, mails, digest, new forums) and the actions at the bottom of the window, a preview of the board logo, the digest options are shown with the digest turned on, after saving the settings stay open with a notice
* Admin > Spam Protection: one layout for the spam log, the spam words and the bans: tabs to switch between the pages, the number of entries, the actions in the header, the search is always shown (Enter searches) and finds the entries that contain the text, compact rows; the spam log shows the message, the ip address, the url and the user agent of each entry; new "Test" on the banned emails, ips, names and user agents shows which bans match a value
* Admin > Board Announcement, Replace Words, BBCodes: new layouts; the announcement has a live preview, the style as colored buttons, quick durations (1 day, 1 week, 1 month) and the current announcement with "Remove"; the replace words are shown as "bad -> good" with a new "Test" that shows a text after the replacements; the bb codes show the tag, the order and if they use the toolbar or a module, "select all" for the export; Edit BBCode has sections, the module class is only shown with "use module", the scripts and styles can be collapsed
* Admin menu: the icons of the replace words, the spam protection pages and the mail page are the icons of the headers of the pages
* Admin > Ranks, Edit Rank, Medals, Edit Medal: new layouts; the rank ladder shows the steps by their minimum posts with the users of each rank (linked to the users list), the start rank and ranks in use can't be deleted (the reason is shown); the edit rank page has sections and a style preview; the medals are listed by category with the number of awards, the delete dialog names the removed awards; the edit medal page shows a preview of the medal in the profile, suggests the categories and lists the awarded users and groups in cards
* Admin > Event Log, Recycle Bin, Attachments, Tags, Prune, Private Messages: new layouts, the event types as filter chips with their counts, the deleted topics and posts on tabs with confirmed deletes, attachment previews with size and downloads, the tags as a grid with a search, the prune and the private messages as danger zones
* Admin > Host: redesigned Languages (cards with progress, incomplete first), Edit language (page list with progress, only untranslated switch, copy english text), Restart app, Database maintenance (action cards, database size, recovery mode only for SQL Server), Run SQL (Ctrl+Enter, row count), Backup (backup list, delete dialog names the file), Test data and Host settings (sections as cards, one save button that stays on the page, cache cards with a message after clear, search index card)
* Admin > Users: bulk actions for the selected users of a page (approve, suspend with presets, remove suspension, add to / remove from a role, delete with a dialog that lists them), the server skips the guest, host admins, yourself and for delete/suspend the admins, a user keeps at least one role
* Admin: the version check is shown on the dashboard (running version, up to date or a link to the new version), the page Admin > Upgrade > Version was removed
* Admin > Digest, Mail, Profile Definitions and Edit Board redesigned: digest status card with the last send in the user's format and a confirm before sending, mail to a role with the number of recipients in the select and the question, profile fields with type, options and the number of users with a value (named in the delete question), board editor with sections, the fields of a new admin shown without a new page and a sticky save bar
* Moderate redesigned: the index with the totals and links to the unapproved and reported posts and the topics of a forum, a card per unapproved or reported post (author, message, reporters with their reasons, the delete question names the topic), the moderation of a forum with topic rows (badges, starter, replies, last post), select all and a bar for the selected topics: lock, unlock, move and delete (the dialog lists them); Enter no longer removes the first user of the forum
* My Topics redesigned: header with the count and mark all as read, the lists as tabs (active topics since the last visit, the other lists all topics, a time selected afterwards is kept), the time and the page size in view, an empty state with show all
* Albums redesigned: album cards with the cover, the number of images and the quota, a cover badge and copy BBCode on the album, the edit page with sections, a sticky bar and a message for an upload without a file
* My Messages, Notifications, My Account and My Friends redesigned: headers with counts, the conversation header with the profile and last visit, a new sender is added to the conversation list, filter chips, the friends lists as tabs that stay selected after an action
* Profile pages redesigned (Edit Profile, Edit Settings, Signature, Avatar, Attachments, Notification Preferences, Block Options, Change Password, Delete Account): page headers, sections as cards, a sticky save bar, the pages stay open after saving with a message, attachments show the posts they are used in
* Login, Register, Lost Password, Reset Password, Validate Email and the two-factor code redesigned: one centered card with an icon and a short explanation, the lost password link next to the password, the register and login links at the bottom, the register page in sections with a "check your email" result, the reset password page with the password strength and its own labels
* Delete Message, Move Message, Report Post, Message History, Email Topic, Email User and the poll editor redesigned: page headers, the post the action is for with its author above the form, a sticky action bar, the poll editor shows only the filled choices with "add choice", the version list of the history with the edit details, "email sent" messages, the report page shows the topic in the breadcrumb
* Team, Help, Info, Cookies and Privacy redesigned: page headers, the team members as cards with their contact buttons, the help search box stays on the results, the info messages as a card with an icon for the kind of message, the privacy accept and decline in a bar at the bottom
* Install wizard redesigned: an icon for each step, the database check as a status with the provider and the connection (without the password), "Next" disabled without a database connection, the mail test in its own card, the new board and the host admin side by side, the language of the board preselected with the language of the wizard, the confirmation of the password checked while typing, the step names on small screens only for the current step
* Topic list, topic, new topic, reply, edit post, print, members, active users, search, profile and board index redesigned: page headers with the counts and the main actions, the filters and the forum tools of the topic list in on
* Languages: 91 texts were in the language files twice, a second copy that was never used (the forum uses the first one) and was wrong or English, e.g. "Block Private Messages" for the friend requests of the block options; the copies are removed and a test checks the language files for duplicates
* Help: rewritten as a complete user guide in six sections (Getting Started, Reading, Writing, Your Account, Messages and Notifications, Moderators and Administrators) with 41 topics, 13 of them new (e.g. two-factor authentication, appearance and language, notifications, push notifications and app, mentions and tags, reporting, message history, ignoring and blocking, deleting the account, a moderator guide); the old topics described the forum before the redesign (User Control Panel, Thanks, a security question and captcha at the registration, several polls per topic, ...); the help names the buttons and menus with the real labels of the forum in every language ([[PAGE.TAG]] tokens), the BB code list shows every BB code with its live result (rendered like a post, also the custom BB codes of the board); translated in all languages (most translations were older than the English text)
* Admin > Users, Admin > Edit User, Admin > Page Access and Moderate: the avatars are squares with rounded corners like everywhere else (they were round)
* Private messages: the messages of a conversation look like the chat (bubbles, the messages of the other user on the left with the avatar, the own messages on the right, the messages of a user within 5 minutes are one group); the times are shown in the time zone and language of the reader (a new message had the time formatted in the time zone of the sender)
* Chat (YAFNET.UI.Chat): the texts of the chat page and its layout are translated (new language page CHAT in all languages; the texts were english only)
* Chat (YAFNET.UI.Chat) redesigned: messages with name, avatar and time, the messages of a member within 5 minutes are one group, own messages on the right; the times are shown in the time zone and language of the reader (they were formatted in the time zone of the sender for everybody); the latest 100 messages in the order they were sent (all messages were loaded, in the order of the database); the list scrolls to new messages unless older ones are read; connection state with automatic reconnect; empty state; messages up to 1000 characters; suspended members can read but not write; the layout of the package shows the board (it was the one of the sample application) with light/dark mode, user and logout; the chat styles are in css/yaf-chat.css (linked by the page, so the layout of an application works as well); README with the current setup
* BBCode extensions: the default description of [ATTACH] said "Enter a Album Image Number" (the translations already said attachment ID, it takes the ID of an attachment)
* Admin > Dashboard: the list of the not approved accounts shows the newest registrations first (they were in the order of the database, a new registration was on the last page)
* Admin > BBCode Extensions: the extensions the forum itself needs ([ATTACH] attachments, [MEDIA] the media button of the editor, [USERLINK] mentions, [ALBUMIMG] album images) are marked "Required" and can't be deleted or renamed (posts showed the raw BB code until the next upgrade added them again); every extension of the forum has "Restore Default", which replaces it with the version of BBCodeExtensions.xml (the upgrade keeps the extensions an admin changed); all languages
* Mail: uses MailKit 4.18.2 (MimeKit) instead of MailKit 5 (MimeKit.Core), so YAF can run inside applications that use MailKit 4 (e.g. Umbraco 18: only one MailKit can be loaded, the email sending of Umbraco failed with MailKit 5)
* Board index, sub forums, topic list and active discussions: the last post is shown right away (avatar of the poster, topic, user and time) instead of in a popover, with a button to the newest post of the topic (it went to the first unread post); the active discussions show the forum of each topic and "No Posts" when there are none, the feed button moved into the header
* Topic list and My Topics: who started a topic and when is shown below the topic instead of in a popover on the topic name
* Topics: the moderators of the forum are shown below the forum description (the first 5, the others in a tooltip) instead of in a popover of a button in the toolbar
* Admin > Dashboard: the list of the not approved accounts shows the newest registrations first (they were in the order of the database, a new registration was on the last page)
* Admin > BBCode Extensions: the extensions the forum itself needs ([ATTACH] attachments, [MEDIA] the media button of the editor, [USERLINK] mentions, [ALBUMIMG] album images) are marked "Required" and can't be deleted or renamed (posts showed the raw BB code until the next upgrade added them again); every extension of the forum has "Restore Default", which replaces it with the version of BBCodeExtensions.xml (the upgrade keeps the extensions an admin changed); all languages
* Install wizard: uses the colors and styles of the yaf theme (the logo blue, purple and red) instead of the plain Bootstrap look
* Install wizard: the header has the blue, purple and red stripe of the logo, like the navbar of the yaf theme
* WYSIWYG editor: the dialogs of the toolbar (link, image, e-mail, videos, media, note, colors, font...) have a header with their name and a close button and Cancel and Insert buttons; on phones a dialog takes the width of the editor below the row of its button, with large buttons, and the toolbar is one row that scrolls sideways (instead of five rows of buttons); bigger targets on touch screens, URL and e-mail keyboards without autocorrect, a URL that cannot be embedded is marked below the field and the dialog stays open (no browser alert anymore), long lists scroll, the font color button shows the color as a bar under the A; the dialog is above the sticky button bar of the post page
* Quotes redesigned: who wrote a quote is shown above the text instead of at the end (with a link to the quoted post), a bar on the side and alternating backgrounds instead of boxes in boxes with margins, so quotes in quotes stay readable on a phone; a quote in a quote in a quote is collapsed (click its title to show it); the WYSIWYG editor shows the quotes the same way (the name above the text); the quotes are blockquote elements (also better in feeds and e-mails); the help explains it, all languages
* Posts redesigned: a larger avatar with the name of the author, the badges (topic starter, answer) and below it the rank, trophies, profile fields, a slim reputation bar with its text and the IP (moderators) in one line; the date, the post number (the link to the post) and the tools on the right; the edit note, the link to the answer and the signature are small lines below the message instead of boxes; the answer has a green border, a deleted post a dashed one; the reactions and the reply actions share the footer; the post of an ignored user is hidden behind a bar that names the author; the tools menu and the right-click menu have the same items (now also the author items), the author items under the author's name; all languages
* Quick reply redesigned: the avatar of the user next to the editor, the watch switch and the Post button in one row below it (the button on the right), a header with an icon instead of the thick line above the box; the quick reply dialog of a post is wider (full screen on phones), has a Cancel button, the cursor is in the text and it shows the characters that are left
* Similar topics redesigned: the title of each topic on its own line, below it the forum, the author and the time; a header with an icon and the number of topics, the same header style for the users browsing the topic next to it
* Search results redesigned: one list instead of a card per result, each with the title and a link to the found post, a line with the forum, the author (a link to the profile like in the posts), the time and the tags, the description and the found text; the number of results next to the pager, no pager for a single page, a friendlier message when nothing was found
* Build: building the solution runs the npm build only for what changed: webpack is skipped when no script source changed and the css files when no scss file changed (a build without changes no longer takes ~75 seconds, now ~0.4 seconds); the scss files are compiled with the sync sass compiler, which is ~5 times faster, so npm run build takes ~30 instead of ~75 seconds

## 🐞 Bug fixes
* NuGet packages: YAFNET.Core, YAFNET.Data.SqlServer and YAFNET.RazorPages referenced .NET 11 versions of Microsoft.Extensions.DependencyInjection.Abstractions, System.Security.Cryptography.Pkcs and Microsoft.Extensions.FileProviders.Embedded (the first two inside the package without a declared dependency), a .NET 10 project could not compile against them (CS1705); they use the 10.0 versions now and the packages declare them. YAFNET.Core also declares BouncyCastle.Cryptography, which the included WebEssentials.AspNetCore.Pwa.dll needs (a project had to reference it itself)
* Private messages and the chat (YAFNET.UI.Chat): with a connection without WebSockets (a browser, proxy or network that only allows long polling) every call of the hubs failed (the hub methods ran without http context, the user of the call was not known); a hub filter gives them the http context of their connection
* Chat (YAFNET.UI.Chat): the chat page showed an error for every logged in user in an application without its own Pages/Shared/_LogoutConfirm.cshtml (the layout of the package looked for the logout dialog of the forum by its name only, the sample application has a copy); the layout takes the dialog of the forum by its path
* Chat (YAFNET.UI.Chat): Enter in the message field did nothing and the sent text stayed in the field (sending it again was one click away); Enter sends the message and the field is emptied after sending
* Chat (YAFNET.UI.Chat): an empty message (Send without text, only spaces or only html) was saved and shown as an empty bubble; it is not sent, the text is saved without the spaces around it
* Chat (YAFNET.UI.Chat): a new message was shown to everybody as their own message (on the right, in the color of the own messages, with the own avatar and without the sender); the hub sends the sender with the message and every page shows the messages of the others with their avatar and color
* Chat (YAFNET.UI.Chat): guests and suspended users could send messages by calling the chat hub directly (only the page sent guests to the login page), and one message of a guest broke the chat page for everybody (the guest user has no ProviderUserKey); the hub needs a login and checks the user, the page shows messages of guests that were sent before
* Chat (YAFNET.UI.Chat): the page showed an error (NullReferenceException) for every logged in user, the layout took the title from CurrentForumPage, which is not set on the chat page
* Install wizard: the background image was missing when the forum runs in an area (e.g. the YAF.NET Sample Application, StaticFilesRoot "Forums/"), the url was /images/Forums/InstallBackground.webp instead of /Forums/images/InstallBackground.webp
* Relative times: "30 seconds ago" was shown as "South Sudan ago", the texts were looked up on all language pages and the country code SS was found first
* Admin > Dashboard: numbers from 1,000 (posts, topics, users) counted up to 1 (the thousands separator stopped the number)
* Mails: when the mail server throttles the sending (e.g. the hourly mail limit of the hoster, "You have exceeded your session messaging limits"), every following mail (watch notifications, digest) wrote an error to the event log; now one warning with the number of mails not sent is written and no mails are sent for an hour
* Admin > Dashboard user stats: "Missing Translation For .PS" was written to the event log, the country names of Palestine, Kuwait, Serbia, South Sudan, Kosovo, Timor-Leste, Åland Islands, Saint Barthélemy, Caribbean Netherlands, Curaçao, Guernsey, Isle of Man, Jersey, Saint Martin and Sint Maarten were missing in all language files
* Admin > Medals: wrong help text of Allow Hiding (users can not hide medals, the medal can be hidden for single users or groups with the Hide option of the award), the help of Hide mentioned the no longer existing user box and that hiding needs Allow Hiding
* Modal dialogs (e.g. Admin > Medals > add/edit user or group, banned names/emails/IPs, replace words, spam words, profile definitions): the help (info button) of the fields was not shown, the tooltips of the loaded dialog were not initialized
* Medals: a medal hidden in a group award (or the user award) was still shown in the profile and user info when the user also had it from another award, and a medal awarded to several groups of the user was shown more than once
* Private messages: a message of the other user that arrived while the conversation was open was shown on your own side in your bubble color
* Private messages: the selected conversation lost its background color on hover
* BB code [img=url][/img] and [img=url]description[/img]: webp images were not shown, only [img]url[/img] accepted the webp extension
* Private messages / chat: links in your own messages were invisible because the link color and the message bubble were both the primary color; they now use the text color of the bubble and are underlined
* Profile menu (my account, profile pages): on mobile devices in landscape mode the icons were shown vertical (one below the other) instead of horizontal above the content
* NuGet: the packages YAFNET.Core, YAFNET.Types, YAFNET.Configuration, YAFNET.Web and YAFNET.Data.* used the README of the repository, its HTML (logo and badges) and relative links can not be shown on nuget.org; they now contain their own README (yafsrc/NuGet/README.md) in plain Markdown with absolute links
* Admin > Forums: "Copy" in the context menu (right click) of a forum opened an empty new forum instead of a copy of the forum
* Admin > Forums: the pages split the list of categories and forums by rows, a category with more forums than the page size was shown on several pages, each time with all its forums; now the categories are paged (each with all its forums), categories with the same name are no longer merged
* Admin > Forums: a sub forum with a lower sort order than its parent was shown above the parent, the third level was indented like the second; the forums of a category are shown as a tree (each forum followed by its sub forums at any depth)
* Forum select (move topics, delete forum, search, forum jump): a sub forum with a lower sort order than its parent was listed above the parent and apart from it, every level had the same indent; the forums are listed as a tree, indented per level
* Admin > Edit Forum: saving a forum removed its parent forum when the forum was not in the first category, was a forum of the third level or was in an inactive category (the parent list had the forums without parent of the first category); the parent list has all forums of the category of the forum as a tree, without the forum and its sub forums
* Admin > Users: "Import" opened the import of the spam words instead of the import of the users
* Admin > Users: "Edit" in the context menu (right click) of a user showed an error page (it sent the filter form to the user editor)
* Admin > Users: the texts of the "since" filter were not translated (English text in the code), the first option showed "Last Visit" without the date of the last visit
* Admin > Users: Enter in a field of the user filter locked the inactive accounts (no visit for 5 years) instead of searching, "lock inactive accounts" was the first button of the form
* Admin > Edit User: Enter in "add points" or "remove points" set the points of the user to the value of "set points", Enter in the suspend duration of a suspended user removed the suspension (the first button of the form was sent)
* Admin > Edit User: after changing the password of a user (or an error like passwords that do not match) only the password tab was shown, without the forum and the user editor around it; the user editor is shown again with the message
* Admin > Edit User: after saving a tab (e.g. the roles or the settings) the editor showed the first tab instead of the saved tab (the tab of the address was not read)
* Profile, Admin > Edit User: an empty birthday was shown as 1.1.1903 and saving the profile stored it, the profile showed the birthday "January 1, 1903"; the empty birthday stays empty and the profiles saved with it show no birthday
* Admin > Edit User: the homepage saved by the admin in the profile of a user went through the spam bot check of the own profile, with a spam word the event log reported the user as a spam bot ("user was deleted and the name, email and IP Address are banned", nothing of it was done); the profile of the admin is not checked anymore
* Admin > Register User: the name rules of the register page were not checked: the name of the guest was linked to the guest user (the guest got the roles of a new user like "Registered Users", the verification mail was saved for the guest), names with a bad word, too short or too long names were created
* Admin > Edit Group: the guest flag of the guest group was a switch of the editor, without it the board had no guest group; the flag was also saved from the form for other groups. The guest flag of a group is not changed anymore
* Admin > Edit Group: the admin flag of the only group with admin rights could be removed, the board had no admins anymore (the group can't be deleted for the same reason); the flag is kept with a message
* Admin > Edit Access Mask: "Cancel" was a submit button, the empty name of a new access mask stopped it, else the access masks page was shown without the access masks
* Admin > Board Settings: the default page size was a free number, a page size of 0 (or less) was saved and the lists of the new users were empty, now one of the page sizes of the user settings is chosen (5 to 50)
* Admin > Board Settings: the hours between the digests could be 0 or less, the digest was then sent on each run of the task, now at least 1 hour is needed
* Admin > Board Settings: an empty board name was only checked in the browser, without it the save stopped with an error (NOT NULL constraint) instead of the message, the message of the check in the browser was missing
* Admin > Board Settings (multi boards): the forum email, the base url mask, the board logo and the hours between the digests were saved for all boards, now they are saved for the board (a board without its own value uses the value of the install)
* Admin > Spam Protection (spam words, banned emails, ips, names, user agents): the pager of a search counted all entries (empty pages), a search on a later page showed no entries (also the date filter of the spam log)
* Admin > Spam Protection: a ban changed to the mask of another ban stopped with an error (banned emails, ips, names) or was saved twice (banned user agents), a spam word could be added twice, now the dialog shows "already exists"
* Admin > Spam Words: the spaces around a spam word were saved (it was checked without them)
* Spam protection: the banned emails and names were case sensitive, an address or a name in other case passed the ban
* Admin > Banned IPs: a failed import of the AbuseIPDB blacklist (e.g. an invalid api key) stopped with an error page, now a message is shown
* Admin > Banned Names: the imported names got the reason "Imported PageUser Name" (now "Imported User Name")
* Admin > Board Announcement: the end of the announcement was shown as the stored text (e.g. 11/22/2026 15:33:00, the time of the server), now as a date in the time zone of the user (it is saved in utc)
* Admin > Replace Words: the spaces around a bad word were saved (it was checked without them)
* Admin > Replace Words: the same bad word could be added twice (also by the import), now the dialog shows "already exists"
* Admin > Edit BBCode: "Cancel" was a submit button, the empty required fields of a new bb code stopped it
* Admin > Edit BBCode: a bb code without a name stopped the save with an error, now the message is shown
* Admin > Ranks: the start rank of a new board (Newbie) was not on the rank ladder, the new users were never promoted to Member and Advanced Member (existing boards: switch on "Ladder Group" of the start rank)
* Admin > Ranks: a new start rank kept the old start rank, the new users got one of them; now the old start rank loses the flag
* Admin > Ranks: the start rank could lose its flag, then the registration of new users failed with an error; now a warning is shown
* Admin > Edit Rank: the spaces around the name were saved, a name of spaces was saved too; now it is refused
* Admin > Edit Medal: the spaces around the name were saved, a name of spaces was saved too; now it is refused
* Admin > Recycle Bin: the selected page size of the deleted posts was always reset to the page size of the user, the pager of the posts used the page size of the topics
* Admin > Recycle Bin: the search of the deleted topics searched on the shown page, a search with less results showed nothing
* Admin > Event Log: the filter was applied on the shown page, a filter with less entries showed nothing
* Admin > Private Messages: the number of the deleted messages was not shown after the delete
* Admin > Host Settings: after a clear cache button or the search index task the selects were empty, a save then set the permissions, feeds and spam settings to forbidden or off
* Admin > Host Settings: a size that is no number (attachment, album image or avatar size) failed the save with an error
* Admin > Edit Language: saving after selecting another page (without loading it) failed with an error
* Admin > Edit Language: an emptied text was saved as null and the page of the language failed with an error every time
* Admin > Re-Index on SQLite: re-index and shrink only changed the vacuum mode, they now rebuild the indexes (REINDEX) and remove the unused space (VACUUM)
* Admin > Re-Index: a failed change of the recovery mode (e.g. missing rights, a database without recovery modes) was shown as a success
* Admin > Re-Index on SQL Server: the recovery mode could not be changed for a database name with a - or a space, the name is quoted (and only the recovery modes are accepted)
* Admin > Test Data: topics without a selected forum failed with an error (the forums are only listed after a category was selected); no topics are created then
* Admin > Test Data: messages without a selected topic failed with an error (the topics of the forum were not loaded)
* Admin > Test Data: forums of the categories of another board failed with an error (the start access mask of the current board was searched in that board)
* Admin > Test Data: the priority of the topics (sticky, announcement) was never used
* Admin > Test Data: all created topics had the same name
* Admin > Test Data: the selects were empty after the data was created, a second launch used no board
* Admin > Backup: a number of backups to keep that is too large was saved as 0 (all backups are kept)
* Admin > Mail: after the mail to a group was sent the subject and the message were shown again (a second click sent the mail again)
* Admin > Edit Board: the link Boards of the page links went to a new board instead of the list of the boards
* Admin > Edit Board: Cancel did nothing when the fields of a new board were empty (it sent the form, the form was checked)
* Admin > Edit Board: the switch for a new admin of a new board emptied the select of the cultures (the board was created without a culture)
* Admin > Edit Board: the message of a missing password of the new admin ended with ">"
* Moderate > Reported Posts: a report text with a "|" was split, the second part was shown as another report with the date "[error]"
* Topics: the button "Moderators" was shown in a forum without moderators (with an empty list)
* Admin > Attachments: the usages of an attachment were the hits of the search index (the number in any post, only after an update of the index) and "show topics" searched for the number; the usages are the posts with the attachment, "show posts" leads to them
* Topic: the dialog "move topic" showed no forums ("dialogFunctions is not a function"), the scripts of the page were a module and the functions of the dialogs not global
* My Topics: the title of the page was "Reset Password" (the texts of the page had no title), the German "my topics" was "no topics"
* My Topics: "mark all as read" marked only the topics of the first page (the list shows the next pages when it is scrolled)
* Albums: a new album was not counted (the number of the albums and the images of the user was cached), the albums page showed the number before it and "add new album" at the limit
* Messages: a conversation that was opened again before it was loaded showed the messages twice (a click on another conversation gave a script error)
* Messages: a message to a user that does not accept private messages from the user was removed without a message, now the user is told and the text stays
* Edit Profile: a field that was not accepted (e.g. a display name that is taken) loaded the page again and all changes were lost, now the form is shown again with the changes
* Attachments: the size of an attachment showed the bytes and "/1024kb" instead of the size in KB
* Edit Avatar: an upload without a file or with a file that is not an image showed the page again without a message
* Register, Reset Password and Change Password: a confirm password that differed was accepted and the password typed first was saved (the browser only marked the field, the server did not compare them)
* Login: Enter in a field sent the verification mail again instead of logging in when the "account not approved" message was shown
* Validate Email Address: the page without a key said that the verification failed before a key was entered
* Login: the "Register Instead" button was shown when registrations are disabled and led to an access denied page
* Register: the button stayed "Loading..." and disabled when the browser did not send the form (an empty or wrong field), the form could not be sent again
* Move Message: Enter in the name of the new topic moved the message to the selected topic (without a selected topic only a warning was shown) instead of creating the new topic
* Error page: the message and the stack trace of an error were shown to every visitor, now only host admins see them (the error is in the event log)
* Search: Enter in the "posted by" and the tags field did nothing, now it searches (a search by the user or the tag alone is possible)
* Help: the search showed the marks of the found words in the titles as text ("<mark>Avatars</mark>")
* Topics: the collapse button of the sub forums only reloaded the page, the sub forums stayed open and the icon did not change
* Topics: a change of the page size showed all topics again (the date filter was lost), a change of the date filter reset the page size
* Topics: the default date filter of the topic lists (board settings) was ignored, all topics were shown
* Index: "mark all read" and "watch all forums" on the page of a category acted on the forums of all categories and showed the whole board
* Index: the collapse button of a category on the page of the category showed the whole board
* Index: "load more" on the page of a category with more than 20 forums added the forums of the other categories
* Topics, Posts: "new topic" was shown to the members in a locked forum and led to "access denied"
* Posts: a guest who chose "email topic" (share menu shown to everyone) got an error page instead of the message to register
* New topic, reply, edit: a max post size of 0 (unlimited) did not accept any text in the editor
* New topic: the similar topics showed a script error instead of the topics, and a longer subject ran into the request limit (a search per typed key)
* New topic, reply, edit: a post found as spam (e.g. a new member with more than 10 links) failed with an error page, the logger of the pages was not registered
* Edit message: a post edited to spam stayed approved and visible with the spam handling "flag as not approved"
* New topic, reply, edit: Enter in a field (subject, reason of the edit, ...) showed the preview instead of saving
* New topic: a missing subject showed "You must enter an email subject.", the preview had the title "Message:"
* Active users: an empty page (e.g. the guests while only members were on the page, or a page after the last one) failed with an error
* Active users: the list of the hidden users always listed the admin who viewed it
* Active users: the guests and the hidden users were filtered after the paging, the guest list showed only the guests of the first sessions, pages had fewer entries and the count included the filtered users
* Members: the selected letter was lost by the pager and the sort
* Members, active users: a change of the page size on a later page showed an empty page without pager
* Profile: guests (profile view permission "everyone") got the PM and email buttons, which led to "access denied"
* Profile: the tooltips of the PM and email buttons showed the name of the user encoded twice (e.g. "O&#39;Brien")
* Print topic: the title of the page was "Reset Password" (the texts of the page had no title), now it is the name of the topic
* Topic list, My Topics, My Account, notifications: scrolling down loaded the first page again, the lists stopped after the first page (the page index was sent as "page", the route value of the pages); the real-time updates of a topic always compared the posts of the first page
* New topic, edit post: the tags input lost the focus after the third letter (the tags of the search were loaded and the input was disabled), the letters typed meanwhile were lost (Choices.js)
* Install: the confirmation of the admin password was never compared, a typo in the password created a host admin who could not log in; the values are checked on the server as well
* Install: an error when the board was created (e.g. a too short password) cleared all entered values and the selected language, the message of the error was shown as html
* Install: the test page showed the whole connection string with the password of the database to every visitor of a forum that was not installed yet, the password is hidden now
* Install: the mail test without a from or to address showed "Object reference not set to an instance of an object", the entered addresses were cleared after the test
* Install: the labels of the language, the forum email address and the base url were WebForms tags ("asp:Label"), they were not linked to their fields
* Install: a click on "Next" with an empty field turned the button into "Loading..." (in English) and it stayed so while the browser showed the missing field
* Install: the login cookie of an earlier install on the same address (e.g. a new database) made every page fail, also the install, the cookie is not valid anymore now
* Install: an install that stopped after the database step could not be continued, the pages showed "No data for board ID: 1" instead of the install and the database step failed with "view already exists" (SQLite, MySQL, PostgreSQL)e bar, the topic with its forum, replies and views above the posts, the editors with a preview card, switches for the options and the buttons in a bar at the bottom, the print page with the topic title and a print button, the members as cards with a filter panel, the active users with tabs for members, guests and hidden users, the last posts, friends and albums of the profile side by side
* Install: the background photo had no credit, the wizard shows "Photo by Luca Bravo on Unsplash" below the dialog now (Lago di Braies, Unsplash photo zAjdgNXsMeg)
* Cookie Policy: the text had empty lines between all paragraphs, showed "[br]" as text and its two links had no https:// (they opened a page of the forum); it listed poll cookies that do not exist (votes are stored in the database) and missed the login, security, message, collapsed categories, color mode and cookie notice cookies, all cookies are listed now with their name and lifetime, translated in all languages (it was English in all of them except Persian)
* Color mode selector: the options were machine translations of other meanings, e.g. "Auto" as car (Chinese, Hebrew, Norwegian, Swedish, Turkish, Persian; also the word for car in Finnish, Italian, Spanish, Portuguese, Dutch and Czech), "Light" as lamp light, lightweight (Italian, Lithuanian, Persian) or "switch on" (Romanian) and "Dark" as darkness; all languages use the light, dark and automatic mode now
* Forum Rules and Policies (Privacy page): the text had up to four empty lines between the paragraphs, showed "[br]" as text and a stray "[/b]", the section headings had the size of the text; it named BlogSpam.net (the service is closed, the forum does not use it), a contact form and a shopping cart the forum does not have, and did not mention IPInfoDB, embedded videos, push notifications, the stored IP addresses and the reports to StopForumSpam; the cookie section links to the Cookie Policy now; translated in all languages (it was English in all of them except Persian and a shortened Hebrew text)
* BBCode: a numbered list without a list type (e.g. in an older post) was changed to roman numerals ([list=i]) when the post was edited; numbered lists ([list=1]) use the list style "decimal" (it was "number", a counter style that does not exist, the browsers fell back to decimal)
* User menu: the "My Friends" link had a stray attribute "6" in its html
* Outdated texts: the attachments dialog without uploads named an "Upload New File(s)" button that does not exist (and showed the html tags as text in the editor; Bulgarian showed "Бордът Дон", Portuguese a translated "<forte>" tag), the tooltip of the topic "Tools" named e-mail and RSS subscriptions, the one of "Share it!" Facebook and Reddit, and "My Account" still the User Control Panel; all languages
* Languages: the labels of the buttons, menus and switches the help names (195 texts) were reviewed in all languages, 1740 of them corrected: machine translations of another meaning (e.g. the "PM" button as "afternoon" in Czech, Slovak and Vietnamese or "Prime Minister" in Turkish and Estonian, "Team" as a sports team, "Post" as mail, "Atom Feed" as atom fodder, "Undelete" as "delete"), a Slovak "Description:" label with an unrelated text about devices, texts still in English, the formal "Sie" in the informal German file, missing diacritics, and different words for the same thing (e.g. watch/subscribe); English: "Split Message into a new Topic", "Edited by a Moderator", "for comparing" and the activity stream switch (unclosed bracket, "Thanks" instead of reactions)
* Languages: all other texts of the forum (about 2980 per language, incl. the admin pages, the install and the e-mail templates) were reviewed in all languages, about 36000 corrected: machine translations of another meaning (e.g. "board" as board of directors, "watch" as wrist watch in the notification "New Topic in a Watched Forum", "prune" as plums, "digest" as digesting food, "redo" as the color red, months like "March" as marching, region names translated as words), texts cut off after the first sentence or still in English (most e-mail templates), broken placeholders and markup, the formal "Sie" in the informal German file, one word per term; the stop words for topic tags are real lists of the language; English: 246 typos and wrong words (e.g. the "who is online" text of the login page said "Registers on the forum", the hide BB codes and their help still talked about thanks)
* Dates: the date and time formats of the languages were translated as words, the forum showed the word instead of the date (Russian "Дюймовый", Spanish "GRA11O", Romanian "D.", Persian "جف", the time in Slovak "Tón" and Chinese "时间"; Arabic, Bulgarian and Hebrew used the default format), German, Dutch, Italian, Polish and Turkish showed the long date where the short one belongs, Vietnamese showed 12-hour times without AM/PM; a test checks the formats of all languages
* Languages: the texts whose English was corrected in meaning are updated in all languages: the hide BB codes and their descriptions (reactions instead of thanks), the "who is online" text of the login page (it said "registers"), the help of the share menu, "move the topic" (some said "post"), the medal e-mail subject, the button names in the empty medal list, the rank description help (some said "role") and the IP range message
* Admin > Edit User > Kill & Ban: the user name and the email address were banned as they are, a ban mask is a regular expression found anywhere in the value: banning the user "bob" banned every name that contains "bob" (and the dots of an email address matched any character); the masks only match the name and the address now, like the bans of the spam checks
* Registration: the "Default Notification Setting" and "Default Send Digest On for New Users" of the board settings were only used for users created by an admin or imported, users who registered themselves always had "Turn off notifications" and no digest; every new user gets the defaults of the board now
* Admin Page Access: a new admin got "Host Admin permissions required!" even on the Admin Index (the Admin menu offered it, the access editor shows it as always allowed) until the host admin saved the page access once; every admin can open the Admin Index now, its actions need the access of their page: approve, delete and resend the email of unverified users the access to Users (Edit User to Edit User), banning an IP the access to Banned IPs
* Host Settings > Spam: a forum with the former BlogSpam.NET service or the bot check "StopForumSpam.com & BotScout.com" showed "Disabled" (the options were missing), the next save of the host settings turned the spam or bot check off; BlogSpam.NET is the internal check now (as the forum already used it), the bot check "both services" is offered again
* Access masks of new forums and roles: "Add to YAF" (Admin > Roles, roles of the membership provider) gave the new role the access mask with the id 1 in all forums ("Admin Access" with moderator rights on the first board), and on a second board new forums preselected a mask of the first board (the default of "New Forum Default Access mask" is the id of its "Member Access"), its board settings showed the first mask; a new board gets its own "Member Access" as default, a mask of another board falls back to the member access of the board, new roles of the provider get the default mask
* Board Announcement: the message was shown as raw html on every page, an admin with the access to the page could put a script on the pages of all users (also of the host admin); the announcement is formatted like a post now (html is encoded, BB codes like [b] or [url] format it), also in the admin page and its preview
* Admin > Spam Check Words: the search box showed "Mask" and the edit dialog the label "Bad" (Find) Expression with the help of the replace words (the texts of the page did not exist, other pages were used); they show "Spam" Word (Find) Expression now
* Host > DB Maintenance: "Not Supported by ... Server" (e.g. shrink on PostgreSQL) was shown as a green success message; it is a warning now, like the recovery mode
* Admin > Digest: "Send Test" reported "Sent via Direct successfully." also when there were no new or active topics and nothing was sent, an error showed the whole stack trace, and "Last Digest Sent" was shifted by the time zone of the server (saved in server time, shown as utc); the test says it was sent to the address, or that the digest is empty, errors show their message; all languages
* Admin menu: an admin whose only page of the Maintenance section is "Private Messages" did not see the section (the check of the section left the page out)
* Admin > Admin Index: the right-click menu of an already banned IP address in "Who is Online" said "Add Banned IP Address", it opens the edit of the ban ("Edit Banned IP Address")
* Admin > Edit User > User Roles: all roles could be removed, the user had no role and could not read any forum; the last role is kept with a message (like the bulk action of the users list)
* Signature: the allowed BB codes of a user with several roles were the alphabetically last list of one role (e.g. only "URL" of one role instead of "B,I" and "URL" of two roles), and of the roles and the rank the longest list was used; all BB codes of the roles and the rank are allowed now
* Admin > Mail: "Mails queued." was shown although the mails are sent directly, also when the role had no users with an email address and nothing was sent; it says to how many recipients the mail was sent, or warns that nobody received it; all languages
* Host Settings > Features: the option "Show Similar Topics" of the new topic page had the label and help of "Use styled Topic Titles", and the card had the heading "Display Settings" of the Display tab; it has its own label and help and the heading "Feature Settings"; all languages
* Host Settings > Search and Log, Admin > Delete Forum: 14 labels were not linked to their field (a click on the label did not switch the option or focus the field, screen readers did not read the label for the field)
* Admin > Event Log: the type names (e.g. "Login Failure", "User Suspended", the type filter and the badges) were shown in english in every language; all languages
* Admin > Edit Language: a page or text missing in the language file stopped the list with an error in the log (the texts after it were not shown), and a missing text could not be added; missing texts are shown as not translated and saving adds them to the file
* Admin > Import dialogs: the user import said "(Must be a *.xml file)" although csv files are imported too, the Import button of the BBCode extensions said "Import List" and the BBCode import used texts of a page that does not exist (the texts of the banned lists or other pages were shown); they have their own texts now; all languages
* BBCode Extensions: the "Exec Order" of the extensions was not used, they were run in the order of the database; they run in their order now, lowest first
* Admin > Import of BBCode extensions, replace words and spam words: an xml file sent by the browser as "application/xml" (e.g. Firefox on Linux) was rejected as an invalid upload format
* Admin > Forums: a forum with "No posts count" had the badge "Test" (with a flask), which did not say what the option does; it says "Posts not counted" now; all languages
* Admin > Edit Forum: the "Styles" of a forum were saved but never used (the help even said "Leave it empty."); they are applied to the forum name in the forum lists (board index, sub-forums, forum page) now; all languages
* Admin > Event Log and Spam Log: "Clean Up" and deleting an entry also deleted the entries without a user, which are listed for every board, so an admin of one board deleted them for all boards; the entries have the board they were written on now (new BoardID column, the existing entries get the board of their user), every board lists and deletes its own entries, the entries without a board and user (e.g. of background tasks) are only deleted by a host admin
* Host Settings: the options "Max. File Size for User Poll Images" (poll images are links, not uploads) and "Allow Private Message Notifications" (private messages are a chat without mails) were shown but not saved and had no effect; they are removed; all languages
* Host Settings: "Abandon Sessions for 'Don't Track' Users" was shown but not saved and had no effect (not migrated from YAF.NET v3); search engines and bots without a session cookie get a session only for their request now, every crawler request started a session that was kept in the memory of the server for hours (with the forum list of the index, the page data of a topic...); all languages
* Admin > Board Announcement: the preview of the message did not change while typing any more (since the announcement is formatted like a post); the preview is formatted by the server while typing, like the announcement on the pages
* Registration: with the bot handling "Do nothing" a user found by the spam check got no verification email and could never log in (the email could not be sent again either), and with "Log User & Send Admin an Email" (it said "Approve User") the page said that a verification email was sent although the account waits for the approval of an admin; "Do nothing" registers the user as usual, the other option says that an admin has to approve the account; all languages
* Mail: a mail server on port 465 (SSL only, e.g. many hosters) could not be used, the connection always used STARTTLS; the encryption is chosen by the port now (SSL on port 465, otherwise STARTTLS when the server offers it), the new optional MailConfiguration setting "Security" (SslOnConnect, StartTls, StartTlsWhenAvailable, None) sets it for other servers
* Admin > Board Settings: the email to a user who was awarded a medal could not be turned off (the setting had no switch); it is in the email section of the board settings now; all languages
* Upgrade: every upgrade replaced the BBCode extensions an admin had changed with the version of BBCodeExtensions.xml; the forum remembers the installed version of each extension now, the upgrade only updates the unchanged ones and keeps the changed ones (with a warning in the event log that a new version exists, the import of the file replaces them); an extension installed by an older version is updated like before
* Admin lists (banned emails, IPs, names, user agents, countries, medals, profile definitions, replace words, spam words): the empty list said to use the add button "below", the button is at the top of the page; all languages
* Admin menu: the entries "Tags" and "Attachments" opened the pages "Topic Tags" and "User Attachments", and Edit Category and Delete Forum had the breadcrumb "Forums" instead of "Categories & Forums" like the menu and Edit Forum; the menu, the page access list and the breadcrumbs use the page names now (the unused text "File Extensions" of the menu is removed); all languages
* Admin texts that described the forum wrongly: the spam service help named BlogSpam.net, the IP ban of bots said it only applies when the registration is rejected (bots are always banned, also the name and email), the spam words note left out the signature, the prune confirmation said it is irreversible (topics not removed permanently can be restored), the digest help named web.config settings of old versions and "12:00 to 6:00am", private messages needed a permission per role (does not exist), "Is Forum Moderator" said "some admin access rights", "Lock inactive accounts" counted from the account creation (it is the last visit), "Host Admin" said "Host Settings" only (it is full host access), the new board admin help named a membership application, the BBCode JS help showed {{editorid}} (it is {editorid}), "YafBBCode" in titles and "Delete all Posts for User?" (no choice, the posts are always deleted); all languages
* Security: the html of a name was not encoded where a link is rendered as text (the user link BB code [userlink] in posts and the BB code help, the last post popovers of the forums and topics, the notifications, the moderator list): a display name with html ran as a script; the links are encoded like the pages now (an unrelated "]]" in such a text was removed as well)
* Short URLs: with a PageRouteTransformerConvention (e.g. kebab-case urls) the pages kept their old routes (e.g. /forums/posts/1/name) and the redirect to the short url returned 404; the convention replaces the page name in the page route metadata too
* Board settings: with the browser language Arabic, Hebrew or Persian (their negative sign has a direction mark) a negative setting could not be read, e.g. the topic pages with the reputation bar failed with an error page ("The input string '-100' was not in a correct format"); the settings are read and saved in the invariant culture
* The forum selects (forum jump, search, move topic or post, prune), the topic tags and the selects with icons or images (e.g. topic icon, country, avatar, forum and category image): the selected entry had no option role in its list, screen readers could not announce it (Lighthouse/axe: aria-allowed-attr, aria-required-children)
* Edit message: the preview did not show the attachments of the BB code [attach] (the preview has no message id, the author of the post was not passed)
* Edit message: a moderator who edits the post of another user could insert own attachments, which are not shown in the post (a post only shows the attachments of its author); the editor shows no attachments and no upload then. The WYSIWYG editor showed the attachments button also where uploads are switched off for the editor
* WYSIWYG editor: Enter in the YouTube, Vimeo, Instagram, Facebook or Media dialog reloaded the page and the post was lost; Enter inserts now (also in the e-mail dialog, where it did nothing)
* WYSIWYG editor: when the toolbar wraps into several rows (always on a phone) the dialogs opened below the first row and covered the toolbar, and a dialog of a button on the right ran off the screen
* WYSIWYG editor: a second click on a toolbar button did not close its dialog, Escape did not close a dialog and threw an error, and the arrow keys did not work in the note type select
* RSS/Atom feeds: a plain quote ([quote] without a name) showed the text "</blockquote>" and closed html elements that were never opened, the quote was lost
* Quotes: the empty lines before and after a quote, around a quote inside a quote and at the start and end of the quoted text were shown as large gaps (line breaks next to the quote box); the text of a quote was a paragraph with the inner quotes in it (invalid html, the browser ended the paragraph at the inner quote and left empty paragraphs)
* Quotes: a [quote] without its [/quote] opened html that was never closed and a [/quote] without its [quote] closed the html of the page, so a single tag in a post broke the layout of the topic page; a tag without its partner stays text
* WYSIWYG editor: the quote of a post ([quote=name;post id], e.g. "Reply with Quote") showed the post id with the name (admin;12)
* My Topics: with the browser language Arabic, Hebrew or Persian (their negative sign has a direction mark) the times "last hour", "last two hours" and "last 8 hours" did not work, the list showed the topics since the last visit and the time select did not show the selected time; the time is written and read in the invariant culture
* Admin > Users: with the browser language Arabic, Hebrew or Persian the filter "last hour" or "last two hours" showed all users; the time is read in the invariant culture
* Admin > Host Settings: with the browser language Arabic, Hebrew or Persian a negative server time correction that was typed in (e.g. -60) was not saved, the setting kept its old value; the field is a number field with - and + buttons now (from -720 to 720 minutes, the + button stopped at -720)
* Posts: the tools menu (...) of a post was missing when it only had the Undelete item or the items about the author: the author of a deleted post (shown to all users with the host setting) could not undelete it from there, and members who may not report posts and guests had no menu to view all posts of the author, ignore the author or add a friend
* Quick reply: a reply that was not saved (e.g. the flood delay) left the Post button on "Loading..." and disabled; an empty reply loaded the page again without a message, and a reply of only spaces showed the text of the achievements page; now an empty reply is marked in the form and the button can be used again after the message
* Quick reply dialog: the toolbar buttons (bold, link, quote...) changed the text of the quick reply below the posts instead of the text of the dialog, Ctrl+B, I, U and Q did nothing in the dialog and Ctrl+Enter posted neither the dialog nor the quick reply below the posts
* BB code editor (quick reply, and all editors when the WYSIWYG editor is off): "Characters remaining" below the editor showed no number since the editor scripts were converted to TypeScript
* Similar topics and search results: with a browser language that writes dates day first (e.g. German) the time of a similar topic was missing and the search results showed the raw stored date; the time of a similar topic was also off by the time zone of the server; the stored (invariant, utc) time is read as such
* Search: the pager of the results showed "..." between the first and the second page (e.g. 1 ... 2 3 4) and between the page before the last one and the last one, although no page was left out
* Number fields: the - and + buttons changed the value without notifying the page, so the live preview of Admin > Edit Achievement did not show new points set with them (only typed ones)
* Number fields: the - button never went below 1 and the + button ignored the maximum of the field, so e.g. 0 points of an achievement (or the other fields that allow 0) could only be typed; the buttons keep to the min and max of the field now
* Install: the installer connected to the database with the plain connection string, without the connection settings of the database provider (for SQLite the busy timeout and connection pooling)
* Number fields (e.g. admin settings, ranks, private message limits): the minus and plus buttons had no name, screen readers announced only "button" (Lighthouse/axe: button-name); they are named Decrease and Increase (new texts COMMON DECREASE and INCREASE)
* Cookie notice: the "More Details" link was hard to read on the dark notice (contrast 2.57, Lighthouse/axe: color-contrast), and its title was a heading that broke the heading order of the page (heading-order)
* Admin > Edit achievement: the icons to choose had no name, screen readers announced only "radio button" (Lighthouse/axe: label); each icon is named after the icon (like its tooltip)
* Achievements: the rarity names (e.g. Legendary, Common) were hard to read on the light cards (contrast 3.9, Lighthouse/axe: color-contrast), they are darker
* Search results, albums and the attachments dialog: the previous and next page links of the pager only showed an arrow and had no name for screen readers (Lighthouse/axe: link-name); they are named Prev Page and Next Page (also as tooltip) like the pager of the other pages
* Profile menu: on small screens the menu only shows icons, the links had no name for screen readers (the tooltip removes the title, Lighthouse/axe: link-name); they are named like on large screens
* Profile > Subscriptions: the checkboxes to select a forum or topic were too small to tap on touch screens (16px, Lighthouse/axe: target-size), they are 24px
* Posts: embedded media (e.g. Twitch, YouTube links and the [media] BB code) had no frame title, screen readers announced an unnamed frame (Lighthouse/axe: frame-title); the frame is named after the media title or its url (YouTube for YouTube links)
* Admin > Edit user: every tab showed a script error (Unexpected end of input) and the toolbar buttons of the signature editor did nothing: the page puts the editor script in one line and a // comment in it commented out the rest
* Selects with a search (e.g. category image, theme, move topic): the placeholder (None, Choose a theme, ...) was too light to read (contrast 2.8, Lighthouse/axe: color-contrast), it has the color of the placeholders of the other fields
* Admin > Boards: the text "No description" was too light to read (contrast 2.8, Lighthouse/axe: color-contrast)
* Board statistics: the number of denied registrations was yellow on the light tile and hard to read (contrast 1.6, Lighthouse/axe: color-contrast), it is dark yellow
* Admin > Board announcement and Edit user: the announcement types that are not selected were dimmed and their white text was hard to read (contrast 2.7 - 3.6), the selected one has a border; the active Kill & Ban tab of the edit user page showed red text on the blue tab (contrast 1.3), it is white on red (Lighthouse/axe: color-contrast)
* Search on small screens: the results are loaded after the page and pushed the search options (shown below the results) out of view, the page jumped (Lighthouse: layout shift 0.59); the options are above the results and collapsed (button in the header), the results area is a screen high; large screens are unchanged
* Profile > Subscriptions: on mobile devices the push notification hint was added by the script after the page was shown, the settings below it jumped down (Lighthouse: layout shift 0.16); the hint is part of the page, the install button is hidden until the browser offers the installation

# YetAnotherForum.NET v4.0.11
* Upgraded to .NET 11
* [NEW] Search: new option "Search for" with Posts (all matching posts), Topics (one result for each topic, with its latest matching post) and Forums (the forums with a matching name)
* [NEW] Short urls: the public pages have shorter lowercase urls (/topic/1/name, /forum/1/name, /post/1/name, /user/1/name, /category/1/name, /album, /albums, /members, /active-users and /team), the page number of a topic is in the path (/topic/1/name/2), the slugs are lowercase and at most 80 characters long, the old urls and urls with an outdated name redirect permanently to the new url
* [NEW] Reactions: the thanks button is replaced by reactions (like, love, haha, hooray, wow) as on Facebook or GitHub, each user can give one reaction to a post, change it, or remove it by clicking it again; the existing thanks are shown as love, and every reaction counts as a thanks for the profile statistics and the hide-thanks BB codes
* [NEW] Admin > Database > Backup (host admin): a zipped backup of the whole database every night (between 1 and 6 o'clock server time) or with "Backup now", the newest backups are kept (7 by default, 0 keeps all), the backups can be downloaded and deleted; the backups are stored outside wwwroot in the BackupFolder of the BoardConfiguration (default App_Data/Backups); the page is only shown when a backup is possible, Host Settings > Server Info shows why not; SQLite: a copy of the database file (VACUUM INTO)
* [NEW] Database backup for SQL Server: BACKUP DATABASE (COPY_ONLY, does not change the backup chain) into a folder that SQL Server and the application share, configured as SqlServerBackupFolder (the folder as SQL Server sees it) in the BoardConfiguration; the docker compose files share the volume yaf-backups between both containers; not available for Azure SQL, without the permission BACKUP DATABASE or when SQL Server doesn't see the folder of the application
* [NEW] Database backup for MySQL / MariaDB: a SQL dump made with MySqlBackup.NET over the connection of the forum (no mysqldump needed); the docker compose file stores the backups in the volume yaf-backups
* [NEW] Database backup for PostgreSQL: a SQL dump made with pg_dump (PgDumpPath in the BoardConfiguration, it must be the same or a newer version than the server); the docker image contains the newest PostgreSQL client tools, the docker compose file stores the backups in the volume yaf-backups
* [NEW] Database backup: the zip also contains the uploaded files and the images of the forum (wwwroot/uploads and wwwroot/images, of each board with MultiBoardFolders) in the folder wwwroot of the zip; files that can't be read are skipped and logged
* [NEW] Theme kit: the npm package @yafnet/theme-kit (same version as YAF.NET) contains the sources of all themes and the forum styles they import, its command line tool yafnet-theme creates a theme from one of them (npx yafnet-theme new mytheme --from cosmo) and builds it (npx yafnet-theme build: bootstrap-forum.min.css and the email templates, with bootstrap-email if installed, otherwise the prebuilt templates); custom themes no longer need the YAF.NET source code; npm run themeKit creates the package in yafsrc/YAFNET.ThemeKit, the GitHub action "Release YAF.NET v4.x.x" publishes it together with the release
* [CHANGES] Themes: bootstrap-forum.scss imports Bootstrap and the forum styles from the sass load paths (@import "bootstrap/scss/bootstrap", "forum/chat.scss", ...) instead of relative paths, so a theme folder can be built outside of the source; the compiled css is unchanged
* [CHANGES] Search: a clear button resets the search page
* [CHANGES] Build: npm run webp converts the images with webp-converter directly in build.js, simple-webp-converter is removed because it depends on a vulnerable glob version (GHSA-3g3m-2fjr-6pw4, GHSA-g3hv-75wg-m249); gif files are converted with gif2webp so animations are kept
* [CHANGES] Build: Grunt (only in maintenance mode) is replaced by the Node script build.js, the tasks are started with npm run (npm run build, npm run css, npm run updateVersionNumber, ...)
* [CHANGES] Search: the options (search for, keywords, titles only, results per page) are buttons instead of select lists, changing one updates the results
* [CHANGES] Responses are now compressed (Brotli or gzip, also over https), the css and js files of the forum (several hundred KB) were sent uncompressed
* [CHANGES] The icon font (Font Awesome solid) is preloaded, the browser found it only after the css was loaded, the icons appeared later
* [CHANGES] The forum css only contains the Font Awesome icons used by the forum (found by the new build task fontAwesomeIcons, part of the build and css task) instead of all ~2600 icons: forum.min.css is 52 KB instead of 169 KB (10 KB instead of 29 KB compressed), forum-admin.min.css 39 KB instead of 151 KB
* [CHANGES] The css files no longer contain vendor prefixes for outdated browsers (autoprefixer uses the browserslist defaults instead of the last 2 versions of every browser), each theme is ~40 KB smaller
* [CHANGES] Notify dropdown in the user menu: shows the latest 5 notifications as dropdown items (the whole item links to the post, with the time of the notification) and a "See all Notifications" link to the notification page, instead of the list with the pager that didn't work
* [CHANGES] Admin > Run SQL Query: the results of a select are shown as a table (one table for each result set, NULL values marked, at most 1000 rows each), the CSV text is still available on the CSV tab; the records affected and SQL errors are shown as messages
* [FIXED] Build: dotnet tool restore installed bootstrap-email 1.7.1, which looked for its sass files and templates in its own tool folder, so the email templates could only be built with a global bootstrap-email; the tool manifest now uses version 2.0.0
* [FIXED] Database backup SQL Server: a relative SqlServerBackupFolder (e.g. App_Data/Backups) was passed unresolved to SQL Server, so the backup was always "not supported" (SQL Server didn't find the folder); an absolute folder of SQL Server on another OS (e.g. /var/opt/mssql/backup with the application on Windows) was turned into a Windows path
* [FIXED] Search: the similar topics parsed the topic title as query syntax, so a title with special characters (e.g. the colon of a time) threw a ParseException on every topic view; the query is now built from the analyzed title without the QueryParser (no internal "read past eof" IOException either)
* [FIXED] user profile when there are no user albums
* [FIXED] NuGet packages: YAFNET.UI.Chat no longer contains tsconfig.json and package-lock.json, YAFNET.RazorPages no longer contains package-lock.json
* [FIXED] Cache: deleted and updated rows were announced before the change was written, a delete without rows cleared the caches, and every UpsertAsync raised its event twice
* [FIXED] Cache: a new row was announced before it was written, so the caches were cleared too early and could be filled again with the old data
* [FIXED] OrmLite: the SqlServer, MySql and Sqlite string converters ignored a custom MaxColumnDefinition
* [FIXED] OrmLite MySql: the temporary file of the bulk insert now has a random name and is created exclusively
* [FIXED] Cookies: the cookies of the last visit and the panel states had no HttpOnly flag and no Secure flag, they are HttpOnly now and Secure on https
* [FIXED] Theme Brite: the css file was not minified, it was 297 KB instead of 246 KB
* [FIXED] Search: "All Forums" was not selected in the forum select of the search page, a search url without a forum had no forum selected, a forum in the url was ignored without a search text
* [FIXED] Search: the search keyword was not highlighted in the text of the results, the mark tags were html encoded and shown as text (the title was highlighted correctly)
* [FIXED] Topics: marking a post as answer added the topic id to the url of the post (?t=1)
* [FIXED] Topics: every link to a topic or post was redirected to a longer url (with p, t or m in the query) just to set the page number, the right page is now shown at the requested url; a new topic opens at its topic url
* [FIXED] Admin edit user: the tab shown first was loaded twice, the second response replaced the tab, changes made in the meantime (e.g. moderated or the rank in the user info) were lost when saving
* [FIXED] Register: the page after the registration (the message to confirm the e-mail address) had a script error, the password strength script was added without the password fields
* [FIXED] Register: visiting the register page again after a registration showed the message of the registration again instead of the form
* [FIXED] Search index update task: the nightly update indexed every post of each forum with new posts again (and loaded them all into memory at once), which caused a high cpu load for a long time on bigger boards; only the posts posted or edited since the last update are indexed now
* [FIXED] Background tasks (search index update, digest send, forum delete, prune topics) ignored their start delay and ran immediately, the search index update and digest task ran in the first page request after the start instead of 30 seconds later
* [FIXED] Docker (SQL Server): the database volume was mounted to a wrong path (/var/lib/mssqlql/data instead of /var/opt/mssql), the forum database was not stored in the volume and was lost when the container was recreated
* [FIXED] Docker compose files: the empty mail settings (MailConfiguration__Host / __Port) overrode the defaults with empty values, they are now commented-out examples (with UserName and Password); the setting MailConfiguration__Mail was removed, it doesn't exist
* [FIXED] Docker (SQLite): the database file was stored inside the container and was lost when the container was recreated (e.g. on an update), it is now stored in the volume sqlite-data
* [FIXED] Docker compose files: the uploaded files (wwwroot/uploads) and the images (wwwroot/images: avatars, logos, category, forum and medal images) were stored inside the container and were lost when the container was recreated (e.g. on an update), they are now stored in the volumes yaf-uploads and yaf-images
* [FIXED] Behind a reverse proxy that terminates https (nginx, Caddy, Traefik, a Docker proxy container), the forum ignored X-Forwarded-Proto and saw every request as http: links in e-mails and feeds started with http://, and the cookies were not marked as secure; X-Forwarded-Proto is now used for requests of trusted proxies (same as X-Forwarded-For)
* [FIXED] Static files: the Cache-Control header was invalid (max-age: 31536000 instead of max-age=31536000), browsers didn't cache the css, js, font and image files; files with a version (?v=) are now cached for a year, all others for a week
* [FIXED] Chromium browsers (Chrome, Edge) requested the first page of every visit twice, the user agent client hint Sec-CH-UA-Platform-Version was sent as critical (Critical-CH)
* [FIXED] The board logo was loaded lazily although it is at the top of the page, it was loaded late and moved the page content down
* [FIXED] Accessibility: the icon buttons of a post (reply, quote) had no accessible name on small screens, the link to the quoted post in a quote had none at all
* [FIXED] Multi quote button: the posts selected on another page of the topic were shown as not selected (they could not be deselected), the selected state wasn't visible, and the small checkbox was hard to hit on touch screens; the whole button is now a toggle button
* [FIXED] Error page (e.g. a page that doesn't exist): the home icon of the "Try Again" button was missing, the page didn't load the icon font css
* [FIXED] Admin dashboard: the start date of the board (e.g. "<strong>Today</strong> at 6:25:59 AM") was shown with its html tags as text
* [FIXED] Admin dashboard: the number of categories was shown in white on the light theme (the span had two class attributes)
* [FIXED] Search index: when the Search_Data folder can't be created or written (e.g. on Linux when the forum user has no write access to wwwroot) the error log only showed "Lock obtain timed out" and editing or deleting a post failed; now the folder and the user the forum runs as are logged, and the post is saved without updating the search index
* [FIXED] Admin > Run SQL Query: running a second query still showed the result of the first query (the posted result textarea overwrote the new result)
* [FIXED] Admin > Run SQL Query: running a query on PostgreSQL threw a NotImplementedException (the result is now read the same way for all databases)

# YetAnotherForum.NET v4.0.10
* [NEW] Extended unit test suite including repository tests against an in-memory SQLite database
* [NEW] UI tests for changing the e-mail address, two-factor authentication, deleting the own account, the login of not approved accounts, password reset links, editing posts of other users and the history of deleted posts
* [NEW] Form UI tests: save the edit forms of the admin pages, the user editor and the profile without changes (the values must stay the same, no error, and the stored values must be accepted by the fields), and with changed text fields (the changes must be saved)
* [NEW] Crawl UI test: follows the links of the forum as admin, member, guest, forum moderator (no admin) and a member with an other language and time zone (with polls, albums, moved posts, tags, bb codes with scripts in their values, display names and new forums, categories, groups, ranks, medals and profile fields), calls every kind of page with invalid ids, and checks for server errors, error pages, errors in the event log and script of user input (html with a script in names, titles, tags and profile fields) running on any page
* [CHANGES] The client address behind a reverse proxy is taken from X-Forwarded-For / X-Real-IP only for requests of trusted proxies (ASP.NET Core forwarded headers middleware). Proxies in loopback and private networks (same host, LAN, docker) are trusted by default; a proxy or CDN with public addresses (e.g. Cloudflare) has to be added to the new setting BoardConfiguration:TrustedProxies (addresses or CIDR networks), otherwise its address is used as the client address
* [CHANGES] The BBCode rule engine is now async: IReplaceRule.ReplaceAsync, IProcessReplaceRules.ProcessAsync, IBBCodeService.MakeHtmlAsync and ConvertHtmlToBBCodeForEditAsync replace the synchronous methods (breaking change for custom rules that implement IReplaceRule directly, rules based on BaseReplaceRule keep working)
* [CHANGES] Html.LocalizedText with BBCode is now Html.LocalizedTextAsync
* [CHANGES] TopicRepository Prune is now PruneAsync(boardId, forumId, days, permDelete) and deletes the topics
* [CHANGES] Missing translations are shown as [PAGE.TAG] and logged to the event log
* [CHANGES] The unread private messages popup is shown only once per new message (like the pending friends popup), not on every page
* [CHANGES] The web service requests (StopForumSpam, BotScout, AbuseIPDB, IP locator, latest version check) use the IHttpClientFactory (registered with AddHttpClient) instead of a new HttpClient for every request
* [CHANGES] The login cookie contains the security stamp of the user now, after the update all users have to log in again once
* [CHANGES] Changing the own e-mail address needs the current password and is only done after the new address is confirmed with the link of the confirmation e-mail; suspending or deleting the own account needs the current password (accounts of external logins without a password are not asked)
* [CHANGES] "Email this topic" only lets the user choose the recipient (one address), the subject (topic name) and the text (link to the topic) are fixed, and a user can send at most 5 such emails per hour, so the forum can not be used to send spam
* [FIXED] Security: Admin > Languages / Edit Language are host admin pages now: the language files are used by all boards and their texts are html, the admin of one board could put script into the pages of all boards (also for the host admin); the pages can not be granted to board admins anymore
* [FIXED] Security: The test data generator (Admin > Test Data) was only hidden in release builds, its "create" handler still worked for admins with the page access and created boards, users, categories and private messages in any board; all handlers are refused in release builds now and the page is host admin only (also in debug builds)
* [FIXED] Security: Admin > Edit Board had no host admin check and could be granted to the admins of a board (unlike the list of the boards), they could create boards and rename any board; it is host admin only now
* [FIXED] Security: The select lists with icons (category and parent forum of Admin > Edit Forum, the forums of the moderators on the team page, the image, medal, avatar and country lists) showed the texts of the options as html, a forum or category name with html ran script for every user opening the page (on Edit Forum also for the host admin), a quote in a name broke the list; the texts are encoded now
* [FIXED] Security: The forum jump and the other forum selects (search, move topic/message, moderation, prune, delete forum) showed the names of the categories as html, a category name with html ran script on these pages for every user (the forum names were already encoded)
* [FIXED] Security: The tags of a topic were shown as html in the tags field (edit post, tag search of the post forms), a tag with an unclosed html tag (not removed when the topic is saved) ran script for the moderators editing the post and for the users finding the tag
* [FIXED] Security: The admin pages showed the names and descriptions of groups, ranks, access masks, medals (also the category and the messages of the awards) and profile fields, the styles of groups and ranks and the reasons of banned ips as html (also the group names on Edit Forum and Edit Medal), the admin of a board could run script in the pages of the host admin; they are encoded now
* [FIXED] Security: The name of the board was shown as html in the header of every page, in the login notice for guests, in the cookie notice and as the title of the notifications, the admin of a board could run script for all users (also the host admin)
* [FIXED] Security: The simple select lists (e.g. the rank and group filter of the members page, the groups of Admin > Mail, the access masks of Admin > Settings) showed the texts of the options as html
* [FIXED] Security: The names of the custom profile fields (set by the admin of the board) were shown as html in the messages of invalid or missing values (register page, edit profile, admin edit user), the user name of Admin > Register User, the file type of an album upload and the error of a failed attachment upload were shown as html in the notifications
* [FIXED] Security: With display names turned on, the display name of the last poster was shown as html in the topic lists ("by ..."), and the display name of the user in the header of the e-mail and albums pages, a member could run script for everybody viewing the topic list (display names can contain any character)
* [FIXED] Security: The style of a topic title (set by moderators) was written as html into the last topic link of the forum list, it could add attributes like event handlers (script for every visitor, also admins); it is encoded now and only used with "styled topic titles" enabled
* [FIXED] Security: The search index contained the hidden content of posts (hide, hide-reply, hide-thanks, group-hide, hide-posts): every user could find posts by words of hidden content and see them in the highlighted part of the result. Hidden content is not indexed anymore; run Admin > ReIndex to remove it from an existing index
* [FIXED] Security: The html part of the notification e-mails (topic and forum watch mails, reported posts, approval, medals, welcome...) contained the values of users as html and bb code: a topic name, a display name or the reason of a report could add links, images or forms (also disguised [url] links and html in [code] blocks) to the mails other users and the moderators get. The values are text in the html mail now (html encoded, their brackets are no bb codes), only the template text itself is formatted
* [FIXED] Security: Removing a thanks returned the users who thanked a message (names and avatars) for any message id, also of forums the user can't read
* [FIXED] Security: The page load took the forum (and so the access rights) from the forum and category ids of the address when both were set, a topic or message id of another forum was not checked against them; e.g. the print page showed a topic of a hidden forum with the ids of a readable forum in the address (PrintTopic/{hidden topic}?f={readable forum}&c={category}). The forum is now always the forum of the topic/message
* [FIXED] Security: The api of the admin dialogs (banned ips, e-mails, names, user agents and countries, bb code, spam word and replace word import, medals, profile definitions, user import, group access masks, the user statistics) only checked that the user is an admin, an admin of the board without the access to the admin page (Admin > Page Access) could use it anyway; "Grant all" of the page access could grant the pages of the host admin with a manipulated form
* [FIXED] Moderation pages (forum, unapproved posts, reported posts) failed with a server error for a forum that does not exist (e.g. /Moderate/Forums/0); the admin pages Edit BB Code, Rank, Access Mask, Category, Group and Medal failed for a negative id (it was not checked like the other ids)
* [FIXED] Active users (page and admin dashboard): the page failed when a visitor was at the albums of a user (/Albums/{id}, the name was expected in the address) or at an album that does not exist (anymore); the album link had no address (the user id was missing) and its title was shown the other way round (the id when a title is set); the name of a profile or albums location was the text of the address (any text could be shown), it is the name of the user now
* [FIXED] Profile: the birthday was converted like a point in time (from the time zone of the user into the time zone of the viewer), viewers west of the user saw the day before; it is shown as a date now (new IDateTimeService.FormatCalendarDate)
* [FIXED] RSS/Atom feeds: the times of the posts were wrong by the time zone of the user (the time of the user was marked with the time zone of the server); the feeds contain utc times now, the feed reader shows them in its time zone
* [FIXED] A plain url (without [url] bb code) in a post, signature or e-mail removed the text before it on its line, and of several urls on a line only the last one was shown (the rules to skip youtube urls matched the whole line)
* [FIXED] Push notifications of new topics and posts showed the topic name html encoded (e.g. "&amp;") and without the replaced bad words
* [FIXED] "Users browsing this forum/topic": users who hide themselves ("hide me") were listed for everyone; the topic list read the flags of the user as the flags of the visit, so approved users were treated as guests (the list was not shown) and users excluded from the captcha were shown as crawlers
* [FIXED] Message history: admins got a "restore" button for the current text of the post (no old version), which always ended on the "invalid" info page
* [FIXED] Admin > Edit Medal: removing a medal of a group asked with a missing translation ("Missing Translation For ADMIN_EDITMEDAL.REMOVE MEDAL FROM THIS USER?" in the log), it asks now "Remove medal from this group?" (new text ADMIN_EDITMEDAL.CONFIRM_REMOVE_GROUP); removing a medal of a user did not ask at all
* [FIXED] Error page: the error message and the stack trace were written as html (an exception message with user input could add html, the generic and async names like Task<IActionResult> were swallowed)
* [FIXED] Security: Install: after the installation the install steps could still be posted by anybody (also guests), this put the whole forum into the install mode (all pages redirected to the install), the steps that create the forum and its admin account could be run again and test e-mails could be sent to any address; the install pages only work while an installation is running now
* [FIXED] Security: Password reset: the reset link logged in users with two factor authentication without the code (the e-mail alone was enough), the code is asked now
* [FIXED] Security: Login with two factor authentication: the "remember me" choice of the login was ignored, the login was always kept for a month (also when it was unchecked, e.g. on a public computer)
* [FIXED] Moderated posts and quick replies: the mentioned and quoted users were never notified, they are notified when a moderator approves the post and for a quick reply like for the reply page
* [FIXED] Security: Notifications (page and popup): the notifications showed the topic names of topics the user can't read anymore (moved to a hidden forum, access removed) and of deleted topics
* [FIXED] New topic: the tags were only saved for approved topics of users with the activity stream enabled
* [FIXED] Moderate > Reported Posts: "View" redirected to any post with its topic name in the link (also of hidden forums), an unknown post failed with an error
* [FIXED] My Topics: a "since" value or a list mode that is not in the list (sent by the client) failed with an error
* [FIXED] The post count of a topic got wrong when a deleted post was deleted again (e.g. the form sent twice) or erased later (Admin > Restore), when a deleted post was moved and when a post or a deleted topic was restored with its replies (counted twice), a topic with a count of 0 was not listed anymore; restoring a post counted the posts of test forums for the author
* [FIXED] New topic / reply: quoting or mentioning a name without user (a guest post, a deleted user, a changed display name) failed with an error after the post was saved, mentioned and quoted users are only notified when they can read the forum
* [FIXED] Security: Polls: the images of the question and the choices (loaded from any site), multiple choices and hidden results were saved from a manipulated form although the settings only allow them for admins (and moderators)
* [FIXED] Profile > Edit Settings: a user could hide from the active users list with a manipulated form although "allow users to hide themselves" is disabled (the default)
* [FIXED] Avatars: with the avatar upload disabled (the default) an avatar could still be uploaded with a post (profile and admin edit user), only the form was hidden
* [FIXED] Albums: with the albums disabled the album images could still be uploaded with a post to the edit album page (only the get was denied)
* [FIXED] Security: Team page and help: the post (forum select of the team page, help search) did not check the "show team to" / "show help to" setting, it showed the team (admins and moderators) to everyone
* [FIXED] Security: Topics page: the post handlers (page size, show list, collapse, mark read) did not check the read access, they showed a hidden forum with its name, description, moderators and users
* [FIXED] Admin start page: a page of the active users list after the last one (e.g. a bookmark when fewer users are online) failed with an error, the "showing x to y" of the unverified users used the numbers of the active users list
* [FIXED] Paged lists: a page number of 0 or less (from the url) failed with an error, a huge page number overflowed to a negative offset (an error on SQL Server and PostgreSQL)
* [FIXED] Register: the user name, e-mail and display name were checked trimmed but saved as typed (a space after the user name gave an "invalid user name" error), the password was saved trimmed while the login uses it as typed (a password with a space at the start or end never worked), the same for the new password of Admin > Edit User > Change Password
* [FIXED] Login box: the user name was not trimmed like on the login page (a space added by autocomplete gave "wrong password"), a missing password (manipulated form) failed with an error
* [FIXED] Security: Team page: the forum select (the forum id is sent by the client) redirected to any forum with its name in the link, also hidden forums and forums of other boards, a forum id that is not a number or unknown failed with an error
* [FIXED] Message history: restoring an older version of a message always showed "Invalid", the time of the version was compared exactly with milliseconds while the database stores it more exact (and was read with the culture of the user); the version is now found by its time as shown on the page (a time range in the query also missed versions now and then)
* [FIXED] Message history: on MySQL a post edited in the second it was posted showed the edited version as "Original message" too (without its edit reason), MySQL stores whole seconds and only the time was compared; only the oldest version can be the original now
* [FIXED] Profile > Subscriptions: a notification type that is not a number (manipulated form) failed with an error, a number that is not in the list was saved
* [FIXED] Admin > Users: a "since" filter that is not a number or out of range and a huge number of years for "Lock inactive accounts" (manipulated form) failed with an error
* [FIXED] Security: Topic and forum watch e-mails and the digest e-mails contained the hidden content of posts (hide-reply, hide-thanks, hide-posts, group-hide, ...) as plain text, also for users who do not meet the condition; hidden content is removed from the e-mails now
* [FIXED] Active discussions: guests got the cached list of the page that filled the cache first, the index of a category showed the topics of all categories (or the other way round); the guest cache is kept per category now
* [FIXED] Security: My Topics (watched topics) listed the watched topics of forums the user can not read (anymore, e.g. after a group change or a move to a private forum), with the text of the last post
* [CHANGES] A user can send 5 emails per hour to other users (like "email this topic"), and can't send emails to a user who ignores them (like private messages)
* [FIXED] Requests for unknown album images or attachments wrote an event log entry each time (the event log could be flooded), they now only return "not found"
* [FIXED] "Next topic" / "Previous topic" without a further topic (and "Reply" in a locked topic) showed an error page instead of the message, the topic is now shown again with the message
* [CHANGES] Security: Admin > Run SQL and Admin > ReIndex work on the whole database (all boards), they are host admin only now and can no longer be granted to the admins of a board (also not with a manipulated form)
* [CHANGES] Security: Admin > Restart App stops the application of all boards, it is host admin only now and can no longer be granted to the admins of a board
* [FIXED] Attachments: the allowed file extensions setting is read with spaces and dots ("jpg, .png"), before such an entry never matched and the files were rejected as "Invalid File"
* [FIXED] Avatar upload (profile and admin edit user): an image file larger than the "Avatar size" setting was saved anyway and the warning was shown afterwards (in the profile without the avatar gallery); it is not saved now. The "image was resized" message was lost on the profile page, and the admin page went to the own avatar page of the admin after an upload instead of back to the user
* [FIXED] New topic / edit message: a priority that is not in the list (manipulated form) failed with an error (number too big) or was saved as unknown priority, it is limited to normal, sticky and announcement now; Admin start page: a huge "days old" for deleting the not approved users failed with an error
* [FIXED] Admin > Board Announcement and Admin > Edit User > Suspend: a huge duration failed with an error (date overflow), and an announcement with 0 or less was saved already expired; the duration is limited to 1 unit - 100 years now
* [FIXED] Move topic: the days of the moved topic link were not checked on the server, 0 or less left a link that was already expired, a huge value failed with an error; they are limited to 1 - 36500 days now
* [FIXED] Profile > Edit Settings and Admin > Edit User > Settings: a language that is not in the list (sent with a manipulated form) was saved and every page of the user failed with an error; only languages of the list are saved now. The page size (also of all lists, it is sent with every form) is limited to 1 - 100
* [FIXED] Profile > Delete Account > Suspend: the 30 days were counted from the local time of the user instead of UTC, the suspension ended hours too early or too late
* [FIXED] Admin > Groups (multi boards): the provider roles without a group of the board could be deleted, also when they are the group of another board (the roles are shared by all boards), such roles are no longer deleted
* [FIXED] Admin start page: "Approve all" approved the not approved accounts of all boards including the disabled (deleted) accounts, and "Delete all" deleted the not approved users of all boards; both only work on the listed users of the board now (IAspNetUsersHelper.ApproveAllAsync and DeleteAllUnapprovedAsync have a boardId parameter). Approving a forum user without login account failed with an error
* [FIXED] Admin > Event Log / Spam Log: a date filter that is not a date showed no entries (to date) or all entries (since date), the default is kept now
* [FIXED] Admin > Spam Log: "Delete all" deleted the whole event log (all entries of all types and boards), it deletes only the spam entries of the board now; Admin > Event Log: "Delete all" and the delete of an entry only delete entries of the board (the id is sent by the client)
* [FIXED] Security: Admin > Edit Medal: removing an award of a user or group and the add/edit award dialogs did not check that the medal belongs to the board (an unknown medal failed with an error)
* [FIXED] Admin > Edit User > Avatar: an avatar of the gallery could not be selected (the check was inverted, saving without a selection removed the avatar), and the upload form was nested in another form so the file was never sent
* [FIXED] Security: Admin > Edit User > Avatar and Attachments: the buttons did not check the user id of the form, an admin of a board could change the avatar and list or delete the attachments of any user (other boards, host admins)
* [FIXED] Move message: the topic list offered deleted topics and the links of moved topics as targets, a message moved there was no longer visible; such topics are no longer listed or accepted
* [FIXED] Polls: the image of the poll question was never shown (the image tag had no source)
* [FIXED] Admin > Edit Medal: a medal awarded to a group could not be edited (the group field is disabled in the dialog and was not sent, the save was refused), awarding a medal to a group again failed with a database error, and sort orders above 255 failed with a server error
* [FIXED] Changed or deleted custom profile definitions were still shown in the posts and profiles of the users (cached data), the cache is cleared now when a definition changes
* [FIXED] Admin > Replace Words / Spam Words dialogs: saving without a word failed with a server error instead of the "invalid expression" message
* [FIXED] Admin > Custom Profile Definitions: a new definition without a default value could not be saved (database error, the dialog just reloaded the page); an empty name is refused with a message and an unknown data type is saved as text
* [FIXED] Wrong button texts in admin dialogs: the add button of the replace words and spam words dialogs showed "Add new BBCode" (misspelled language page); the profile definition dialog showed "Edit Profile Definition" and "Save" when a new definition was added
* [FIXED] Custom profile fields: the required fields and number fields were checked with the settings sent by the client (a manipulated form could leave out required fields), the profile page did not check them at all and number fields accepted any text; they are checked against the field definitions of the board now (new text EDIT_PROFILE.NEED_CUSTOM_NUMBER). The length of a custom field was not limited on the register and admin pages (the attribute was written as text), and a length of 0 (no limit) blocked any input on the profile page
* [FIXED] A page could fail with an error (NullReferenceException in LoadPageLazyUserData) when the groups or access masks were changed in another request at the same time: the access rows of the user were cleared after they were checked and the page had no access data; they are created again now. A failure while loading the page data is no longer hidden behind a follow-up error
* [FIXED] SQLite: parallel requests (e.g. the tabs of Admin > Edit User loaded at the same time) could fail with "database is locked" although the connection waits for the busy timeout; such an operation is tried again (up to 3 times)
* [FIXED] Admin > Edit Group: the access masks of the forums were saved by script requests that ran while the page was already left (the browser could cancel them, with many forums the next page often showed and saved again the old masks); they are saved with the form now, only for forums and access masks of the board
* [FIXED] Moderate > Forums: the warnings (nothing selected, no forum chosen, pointer days) showed the topic list without topics, and the topic links contained "UrlRewriteHelper.CleanStringForUrl(...)" as text; Admin > Forums lost the category list with the "can not delete" warning
* [FIXED] Admin > Edit Medal without image showed an error page instead of the warning, Admin > Edit Board lost the culture list with a warning, and Admin > Edit Language showed no texts after saving
* [FIXED] Warnings lost the data of the page: Admin > Edit Category with the name of an existing category lost the image list and the entered values, Admin > Users lost the list of the users when deleting yourself, a guest or an admin, Admin > Access Masks lost the list when deleting a mask in use, Admin > Mail lost the groups when the test mail failed, and the e-mail page (rate limit, empty subject), report post (too long text) and Admin > Delete Forum (another delete running) lost the name of the user, author or forum
* [FIXED] Admin > Edit Access Mask: saving an existing access mask created a new access mask with the changed values, the edited mask was not changed (the id of the mask was not sent with the form)
* [FIXED] Admin > Edit BBCode always showed 1 as execution order (the value was fixed in the page), saving a bb code changed its order to 1
* [FIXED] Admin > Edit Category / Edit Forum / Edit Access Mask: a category, forum or access mask with the sort order 0 (e.g. the "No Access" mask, or after the "sort by name" tools, they start with 0) could not be saved, the field required at least 1
* [FIXED] Post topic / reply as guest: a guest who cleared the name field got an error page (the name of the guest user is used now), and the entered name was replaced by "Guest" when the page was shown again with a warning
* [FIXED] Posting in a moderated forum showed an error page ("Could not find a part of the path '/css/themes/yaf/bootstrap-forum.min.css'") after the post was saved: the notification of the moderators read a style file that the mail template does not use, from a wrong path; the moderators were not notified
* [FIXED] Edit poll: after a warning (no question, less than two choices) the poll could not be saved anymore ("access denied", the id of the poll was kept only for one request), and the poll of a new topic in a moderated forum sent the user to the topic, which is not shown before it is approved ("invalid"), instead of the approval info
* [FIXED] Admin > Edit Forum: a forum with a parent and sub forums could not be saved anymore ("cannot be child forum"), the check now only refuses a parent that is the forum itself or one of its sub forums (ForumRepository.IsOwnSubForum)
* [FIXED] Admin > Edit Forum: every warning (no category, parent loop, name exists) showed an error page instead of the message (the lists of the page were missing), and changing the category of an existing forum reset the selection (the forum was loaded again)
* [FIXED] Admin > Edit Forum: the save button posted to ".../Model.Re/Save" (the route needs a forum id before the handler), it now posts the forum id; the board check covers the forum id of the route and of the form
* [FIXED] Deleting a forum and moving its topics failed when a user had an own access mask in both forums (the user keeps the one of the new forum)
* [FIXED] Some buttons of the admin pages did nothing or showed an error page, their handlers did not exist or were not public: deleting old private messages (Admin > Private Messages), removing points of a user (Admin > Edit User > Reputation), "New access mask" in the context menu of the access masks, and the four sorting tools of Admin > Forums (a unit test now checks all handler names of the pages)
* [FIXED] Marking a post as answer wrote the flags of the post as they were when the topic was opened, e.g. a post deleted by a moderator in the meantime was undeleted; the current flags are used now
* [FIXED] Some host settings could not be changed, the form fields had the wrong type and were never saved: "Show team page to", "Show help page to", "Show share topic to", "Days before posts are locked" and "Disable nofollow on posts older than" (a unit test now compares all fields with the board settings)
* [FIXED] Changing the access mask of a group in a forum did not refresh the cached moderator list (up to 24 hours), so new moderators got no emails about reported or unapproved posts and removed moderators still got them
* [FIXED] The team page listed all forums of a moderator, also forums the user can't read (the names of hidden forums were shown); it now lists only readable forums, and the per user list no longer changes the cached moderator list
* [FIXED] The "load more" requests of the topic list, My Topics, My Account and Notifications, and the paged lists of the editor (attachments, album images) and of the notification menu accepted any page size from the client (also negative or huge values); the page size is now limited to 1-100
* [FIXED] The limit of images per album did not work for an upload of several images at once (the limit was raised with every saved image)
* [FIXED] The page for a new album compared the number of albums with the allowed images per album (instead of the allowed albums), and the album limit message showed the image limit
* [FIXED] Reporting the same post again sent the moderators another email each time (a user could flood their inboxes); the moderators are notified once per user and post, further reports are only counted
* [FIXED] Reporting a post without text showed an error page
* [CHANGES] Security: The password reset page gives the same answer for every entry ("If an account with this user name or email address exists, an email has been sent ..."), it no longer tells whether a user name or email address is registered or whether an account is verified (new text RECOVER_PASSWORD.SUCCESS_IF_EXISTS, removed SUCCESS and ACCOUNT_NOT_APPROVED_VERIFICATION)
* [FIXED] Security: The password reset page (usable by anybody) sent an email for every request, so the inbox of a user could be flooded; an account gets at most 3 reset or verification emails per hour, further requests show the same message
* [FIXED] Sending an email to a user without subject or text showed an error instead of the missing field
* [FIXED] Security (hardening): The event log and the spam log showed the request url of an entry only with html tags removed (an unclosed tag stays), it is now html encoded
* [FIXED] The event log and the spam log only showed the user agent of an entry when it had an url
* [FIXED] Security: XSS with the context menu of posts: the selected text of a post was inserted as html and into "javascript:" links (only quotes, semicolons and brackets were removed, which also changed quoted text like "don't"); the menu items are now created as elements with click handlers
* [FIXED] Security: XSS with the mention list of the editor (@name): display names were inserted as html
* [FIXED] The mention list of the editor showed the users of the previous keystroke (the list for the typed name only appeared after typing another character)
* [FIXED] The "quote selected text" item of the context menu was shown for every post (also deleted posts, locked topics and users without reply access), the condition was rendered as text
* [FIXED] Security: Stored XSS with topic titles: the search results and the similar titles (shown with javascript) used the topic title, description and tags without html encoding, and an unclosed tag (e.g. "<img src=x onerror=..." without ">") is not removed when the topic is saved; the search results are now html encoded (ISearch results: Topic, Description, TopicTags)
* [FIXED] Security: Editing a topic did not remove html from the new subject and description (only new topics did), and the delete message page showed the topic title without encoding
* [FIXED] The similar topics below a topic showed user names with special characters encoded twice (e.g. "Tom &amp; Jerry")
* [FIXED] A changed display name (profile and admin edit user) was not checked like at the registration, so a user could rename themselves to the guest name, a bad word or a name with a semicolon; the rules are now in UserHelper.IsAllowedNameAsync and used everywhere
* [FIXED] Saving the profile with an empty display name showed the error page, and a too short display name showed the "too long" message
* [FIXED] Users with post access but without reply access in a forum (e.g. an access mask that only allows new topics) could still reply by opening the reply page directly; the reply page now needs the reply access, like the reply buttons and the quick reply
* [FIXED] Suspended users were only sent to the info page by the forum pages, but could still use the api (thank posts, vote in polls, give reputation, send friend requests, upload files, ...) and send chat messages; these requests are now denied until the suspension has ended
* [FIXED] Security: Logout was a GET request, so any other website could log a forum user out with a link or an image; the logout dialog now posts a form with the antiforgery token (JavaScriptBlocks.LogOutJs takes the id of the logout form instead of the link)
* [FIXED] Security: Every client could choose its IP address with an X-Forwarded-For or X-Real-IP header, so IP bans could be bypassed, logs and spam checks got a wrong address and the IP check of guest posts (edit/delete) could be fooled
* [FIXED] Admin prune topics: 0 or a negative number of days pruned (or with "permanent delete" removed) all topics of the board or forum; at least one day is kept now
* [FIXED] Help pages: an unknown page in the address (e.g. Help/abc, also by guests) logged a missing translation twice and reloaded the language file for every request, and every help search logged the missing translation HELP_INDEX.SEARCHTITLE; unknown pages show "invalid" now and the search results use the title of the help index
* [FIXED] Admin PM maintenance deleted (and counted) the private messages of all boards, not only of the current board, and 0 or a negative number of days deleted all messages; the label said "Delete unread messages older than", but read messages are deleted as well (new text ADMIN_PM.DELETE_OLDER "Delete messages older than:")
* [FIXED] Security: The admin language editor used the file name of the request (also from the posted form) as path, so it could read and overwrite files outside the languages folder (e.g. "../../appsettings.json"); only existing json files of the languages folder are used now
* [FIXED] Security: Friend requests could be sent directly (without the hidden button) to users who block friend requests, to the guest account, to users of other boards and when the friends feature is disabled
* [FIXED] Texts with quotes or apostrophes (e.g. "O'Brien", profile city and interests, forum and topic names, poll questions) were shown with the html codes ("O&#39;Brien") in many places; Html.HtmlEncode returns html content now, so Razor does not encode it a second time
* [FIXED] Album titles and image captions with special characters (e.g. "Tom & Jerry") were shown html encoded ("Tom &amp;amp; Jerry"), and every save of the album title on the edit page encoded it once more
* [FIXED] The tooltips of the delete and restore buttons of the delete message page were missing in all languages (DELETEMESSAGE.DELETE_TT, UNDELETE_TT)
* [FIXED] SQLite: parallel requests (e.g. the tabs of the admin edit user page) failed with "database is locked" (error page); the database is switched to the WAL journal mode once at the start (unless the connection string sets "Journal Mode") and connections wait up to 5 seconds for a lock (unless the connection string sets "BusyTimeout") and are pooled (unless the connection string sets "Pooling"), so the WAL index is not rebuilt for every new connection
* [FIXED] Security: Polls could be edited without their topic in the address, then a moderator of one forum could edit the polls of every forum; more choices than allowed could be posted, and an invalid expiry value caused an error
* [FIXED] Signatures: the BBCodes allowed by the rank were ignored when the groups of the user allow none
* [FIXED] When the spam check deleted a user (signature, profile homepage, posts), the user stayed logged in and the signature and profile pages still saved the changes
* [FIXED] The text avatar (letters of the name) was cached forever, after a display name change the old letters were shown until the application was restarted; it is cached for one hour now
* [FIXED] Security: The topic lookup of the move/merge dialogs listed the topics of forums of other boards to admins
* [FIXED] Changing the page size of the active users list showed "access denied" to all users without upload rights (by default all members)
* [FIXED] The mention list of the editor searched the users of all boards and returned every match; it now searches the current board, needs 3 characters and returns at most 20 users
* [FIXED] Security: The endpoint of a push notification subscription was stored as sent by the browser, so a member could make the forum send requests to any (also internal) address with every notification (SSRF); only https endpoints of the browser push services are accepted now, existing other endpoints are removed, and guests can not subscribe
* [FIXED] Push notifications stopped when the browser renewed its subscription (the new endpoint was ignored), and expired subscriptions were never removed (an error was logged for every notification)
* [FIXED] Security: The message history showed the text of deleted posts and of posts waiting for approval to every member who can read the forum, and the report post page showed posts waiting for approval
* [FIXED] Security: The print view of a topic printed the text of deleted posts when "show deleted messages to all" is enabled
* [FIXED] The "resend verification e-mail" and "register instead" buttons of the login page did nothing when the user name or password field was empty (the form validation blocked them)
* [FIXED] Confirmation dialogs (e.g. of delete buttons) were only shown when the icon or the text of the button was clicked; a click on its border, the keyboard or the enter key in the form ran the action without asking; on the topic and search pages every confirmation was also shown twice (the script was loaded by two bundles)
* [FIXED] Security: Changing or resetting the password (also by an admin), changing the e-mail address or turning 2FA on or off did not end the other logins of the user, and used password reset links stayed valid until they expired (the user store did not support the ASP.NET Identity security stamp)
* [FIXED] Security: The login page and the login box showed "account not approved" (and allowed resending the verification mail) for any password, so the state of an account could be found out with the user name only
* [FIXED] Security: Accounts disabled by "lock inactive accounts" could still log in and stayed logged in (only the forum flags were changed, not the login account)
* [FIXED] Security: Authors could restore their own posts that were deleted by a moderator (undelete button and delete message page), only moderators can restore them now
* [FIXED] Security: Admin edit user info: a non host admin could make any user (also himself) a host admin by posting the hidden host admin setting, and could set a rank of another board; only host admins can change the setting now and the rank must belong to the board
* [FIXED] Security: Admin edit user points could change the points of any user id (also of other boards), only the edited user can be changed now
* [FIXED] Security: Admin edit user suspend showed the suspend reason as raw HTML
* [FIXED] Security: Kill user (admin edit user) banned the e-mail, IP and name and deleted all posts before checking that the user is not the admin himself, the guest or a host admin; suspend had no checks at all. The checks now come first, apply to delete and suspend, and also protect admins
* [FIXED] Security: Users could set any path as gallery avatar, removing or replacing the avatar then deleted that file on the server (e.g. appsettings.json); only gallery images can be selected and only uploaded avatar files are deleted
* [FIXED] Security: BBCode [url] links could still run javascript: by putting a tab or control character into the URL scheme (stored XSS)
* [FIXED] Security: Groups created when syncing a new ASP.NET Identity role received moderator-level access to every forum instead of the access of the start group (check groups created by role sync on existing installs)
* [FIXED] Security: Quick reply accepted replies to any topic, also without reply access (read-only and hidden forums) and to locked topics and forums
* [FIXED] Security: Poll votes could be repeated without limit, counted for choices of other polls and cast without vote access in the topic's forum
* [FIXED] Security: Removing a poll, voting, marking an answer and "mark all notifications as read" could be triggered by GET requests (CSRF), the login box and file uploads did not validate the antiforgery token
* [FIXED] Security: The topic lookup of the move/merge dialogs listed the topics of every forum to moderators of any forum, now only forums the user is admin or moderator of
* [FIXED] Security: The lockout after 10 failed logins was never enforced (the password was checked before the lockout, and the login page did not save it), so passwords could be guessed without limit
* [FIXED] Security: Display names were not encoded in the notification list, a user could inject script into other users' notifications by mentioning, quoting or thanking them (stored XSS)
* [FIXED] Security: Removing a user from a group, changing a group or changing the access mask of a group in a forum did not refresh the cached access rights, so revoked access (e.g. a removed moderator) kept working for a while
* [FIXED] Security: The posts feed published the text of deleted posts when "show deleted messages to all" is enabled
* [FIXED] Security: A profile home page url with quotes or angle brackets was accepted and shown unencoded in the user hover card (stored XSS)
* [FIXED] Security: Reputation votes only checked the rules of the post page, direct requests could vote for own posts, vote when reputation is disabled, vote down without enough points or when negative reputation is disabled, and vote repeatedly within 24 hours
* [FIXED] Security: Adding or changing the access mask of a single user in a forum (forum moderators dialog) did not refresh the cached access rights, so a revoked access kept working for a while
* [FIXED] Security: Uploaded avatars were served with the content type sent by the browser (e.g. text/html), now only image types are used
* [FIXED] Security: The edit page let authors edit their posts without edit access in the forum, and authors could still edit and delete posts locked by a moderator
* [FIXED] Security: Moderators could remove the polls of forums they do not moderate (the moderator access of the requested forum was checked instead of the poll's forum)
* [FIXED] Security: Theme names were not checked for path characters, a theme like ".." pointed outside the themes folder
* [FIXED] Security: Any user could delete the albums and album images of other users
* [FIXED] Security: Album images were served without checking the profile view permission
* [FIXED] Security: Topic subjects, forum names and starter names (e.g. the name a guest chooses) were not encoded in the digest e-mail, so html like links could be injected into the digest of other users
* [FIXED] Security: Banned IPs were matched as regular expressions, so a ban also blocked other addresses (e.g. 10.0.0.1 also blocked 110.0.0.15, 1.2.3.* also 1.2.30.4) and an invalid ban (e.g. from an import) broke every request; bans are now compared exactly, * matches one part of an IPv4 address
* [FIXED] Security: IP bans were checked against the address of the reverse proxy (e.g. nginx, IIS ARR, Cloudflare) instead of the client address, so banned visitors were not blocked behind a proxy
* [FIXED] Security: Passwords migrated from the legacy membership as clear text were not case-sensitive, and passwords with an unknown format were compared as clear text (so the stored value itself was accepted); unknown formats now always fail
* [FIXED] Security: The admin profile definition dialog could change (and move into the own board) the profile definitions of other boards
* [FIXED] Security: The topic of a page was taken from a board-wide cache when the request had no topic id, so on the single post page lock, unlock, delete topic, reply, move and quick reply acted on whichever topic another user had opened last (and the move topic dialog moved the wrong topic or failed); the cache is removed, all links and dialogs send the topic id
* [FIXED] Security: With the spam handling "delete and ban user", a spam post of a guest deleted the posts of all guests (the guest account was "deleted"); the guest account is never deleted and banned now, the spam post is still rejected
* [FIXED] Security: Notifications shown after a redirect (e.g. login errors, friend requests, moderation results) were stored per IP address, so other users with the same address (office, school, mobile network, proxy) saw them; they are stored in the user's session now
* [FIXED] Security: Moving a topic or a post (also into a new topic, also several topics in the moderator forum view) did not check the target, moderators could move topics and posts into forums they do not moderate or of other boards by changing the request; moving a post into its own topic was not prevented
* [FIXED] Security: The access checks of the moderator pages (moderation, reported and unapproved posts, forum topics and forum users) and of the move post page were never run, every registered user could approve, delete and move posts and topics and give users (also himself) access to forums; moderators of one forum could moderate every forum, and the ids of posts and topics sent with a moderator action were not checked against the moderated forum
* [FIXED] Security: Posts of forums without read access could be read with the report post page and by adding their ids to the multi quote list; deleted and not approved posts of others could be quoted
* [FIXED] Security: Every registered user could restore old versions of any post (message history), and could change polls of other users and choices of other polls
* [FIXED] Security: Users could rename albums of other users and upload images into them
* [FIXED] Security: Deleting the own post also deleted all posts of other users that quoted it (the moderator option to delete linked posts was always on), deleting the own account even erased them; restoring the own post also restored the replies deleted by moderators
* [FIXED] Security: A normal admin could change host admins (password, suspension, groups, profile ...) by posting to the edit user tabs, the user was taken from a cache that all admins shared and that was filled before the host admin check
* [FIXED] Security: Deleting an unapproved user on the admin dashboard deleted any user id that was sent, also admins, host admins and the guest user
* [FIXED] Security: The country and region in the user hover card were not encoded, a crafted country sent with the profile form ran script in the hover card of that user (stored XSS)
* [FIXED] Security: The forum access mask selection of the edit group page did not check the board of the group and the access mask, admins could change the forum access of other boards
* [FIXED] Security: The e-mail topic form sent the posted subject and text to any address without any checks (also for guests, without a topic and with "allow e-mail topic" turned off), the forum could be used to send spam
* [FIXED] Security: Users who watch a topic or forum got new posts by e-mail and in the activity stream even without read access to the forum (e.g. after being removed from a group), the topic page actions (watch topic ...) did not check the read access
* [FIXED] Security: Signatures with forbidden BBCodes were saved anyway (only a warning was shown), and signatures could still be changed when signatures are turned off
* [FIXED] Security: Topic names, display names and guest names were shown unencoded on the board index (last post), in the forum last post column, the active discussions, the notification and activity lists and the print view, any user could inject script into these pages (stored XSS)
* [FIXED] Security: The print view showed the stored post text as html instead of the formatted post, posts could run script on the print page (stored XSS)
* [FIXED] Security: Report texts were shown unencoded in the reported posts list, any user who can report posts could run script in the browser of moderators (stored XSS)
* [FIXED] Security: User names, e-mail addresses, attachment file names and deleted topics and posts were shown unencoded on admin and moderator pages (stored XSS)
* [FIXED] Security: Moderators could remove the user access of a forum (moderate forum page), only admins can manage it; the user access dialog and the medal dialogs did not check that the user, forum, group, medal and access mask belong to the board
* [FIXED] Security: Notification messages (toasts) are shown as html, but the names of friends (friend requests, removing friends), of suspended users and the e-mail on the forgot password page were not encoded, a crafted display name ran script for the other user (stored XSS)
* [FIXED] Security: The registration showed a warning for a display name that is already used but registered the user anyway (other users could be impersonated), the display name is also checked like the user name now (no bad words, not the guest name)
* [FIXED] Security: The two-factor code after the login could be guessed without limit, wrong codes now count as failed logins (lockout after 10 attempts); an expired or replaced login session caused an error
* [FIXED] Security: The edit settings page wrote the two-factor secret of the user into the page, and disabling two-factor checked the code against the key sent with the form instead of the stored key (2FA could be disabled without a valid code); an enabled 2FA can no longer be replaced by a new key without disabling it first; enabling two-factor needs the current password (accounts of external logins without a password are not asked), after a wrong code or password the same setup key is shown again
* [FIXED] Security: The forgot password page showed the full e-mail address of not yet approved accounts to anybody who entered the user name, the address is now masked
* [FIXED] Security: The own e-mail address was changed at once without the password and without confirming the new address, with a taken over session the account could be taken over (change the e-mail, then reset the password); the e-mail address could also be changed when "allow e-mail change" is turned off
* [FIXED] Security: Host admins could delete their own account by posting the delete account form (the check was only done when showing the page)
* [FIXED] Security: The sender of a private message could send any text as avatar url, the recipient's browser inserted it unencoded into the message (XSS); the avatar is now taken from the sender's profile
* [FIXED] Security: Private messages could be sent to users who block private messages or ignore the sender, to users of other boards, to the guest user and with private messages turned off, the chat hub was also open for guests (admins and users in the friend list of the recipient are excluded from the blocking, as described on the block options page)
* [FIXED] Security: The "block e-mails" option of the users was never checked, and the e-mail form sent mails to any user id posted (also with "allow e-mail sending" turned off, to unapproved users and users of other boards)
* [FIXED] Security: A friend request that was not approved counted as friendship for the blocking exceptions (private messages and e-mails), now only users in the friend list of the other user are excluded
* [FIXED] Security: Anybody could change the cover of any album and set images of other albums as cover (the album page did not check the owner when saving)
* [FIXED] Security: The admin pages did not check the board of the records sent by id, an admin of one board could edit or delete categories, forums, groups, ranks, medals, access masks, bb codes, bans, spam and replace words, tags, profile definitions, attachments and deleted topics/posts of other boards, approve their users, send mails to their groups and add users to their groups; "delete all topics without posts" (restore page) deleted the topics of all boards
* [FIXED] Security: Saving the edit post form only checked the edit access of the forum, users could change the posts of other users (also of admins) and posts in locked topics by posting the form
* [FIXED] Security: Saving a new topic or reply did not check the post and reply access, topics and replies could be posted into read-only forums and locked topics and forums by posting the form; the priority (sticky, announcement) and the topic title styles were saved without priority access or moderator rights
* [FIXED] Security: The country of the profile was written unencoded into the flag icon of the profile page, a crafted country sent with the profile form ran script for every visitor of the profile (stored XSS); only known countries and regions are saved now
* [FIXED] Security: The search api did not check the search permission of the board (the results were still limited to readable forums), and the page size of the search was not limited
* [FIXED] Security: The "delete selected" of the own attachments and the "unsubscribe" of the own subscriptions deleted the attachments and subscriptions of any id sent with the form, also of other users
* [FIXED] Security: Quick replies were saved without the preparation of the other post forms (html removed, content of code blocks encoded), markup inside a code block of a quick reply was shown as html to everybody reading the topic (stored XSS); the admin signature editor is prepared the same way now
* [FIXED] Security: The search returned posts that were not approved yet (e.g. spam waiting for moderation) to everybody with read access, now only moderators of the forum find them
* [FIXED] Security: The private messages page opened a conversation with any user id of the address and showed the name, avatar, last visit and online status of the user, also of the guest account, of deleted or not approved users and of users of other boards; now only members of the board can be selected (the messages were already refused)
* [FIXED] Admin > Edit User > Signature never worked: saving failed with an error page (the bb code and length limits of the user were not loaded, an empty field was not handled), the check was inverted (a valid signature was not saved, one with forbidden bb codes was saved without being prepared); it now works like the own signature page and an empty field removes the signature
* [FIXED] Admin > Edit Rank: the number of albums was a text field, a text was saved as 0 without a message (now a number field like the other limits)
* [FIXED] Admin > Edit Board: saving or creating a board without a description failed with an error page, the page showed the language of the current board instead of the edited one (every save of another board changed its language), and a culture that is not in the list set "en-US" as language file
* [FIXED] 18 translations had broken placeholders (e.g. "{0 comments", "{text", "{0} characters}") in Arabic, Finnish, French, Hebrew, Italian, Lithuanian, Polish, Portuguese, Romanian, Slovak and Turkish, showing these texts failed (e.g. the user name length messages of the registration in Polish, the thanks and post messages of the activity in Arabic and Turkish); a unit test now checks the placeholders of all translations
* [FIXED] Saving the admin edit user info removed the guest flag of the guest user (the disabled checkbox is not posted) and the host admin flag when saved by a non host admin; it also reset flags changed in the meantime (e.g. an approved user was unapproved again)
* [FIXED] The admin mass mail and the spam bot notification were also sent to disabled and not approved accounts (and tried empty addresses)
* [FIXED] The spam bot registration notification only went to the first group with "Admin" in its name, a renamed admin group got nothing; it goes to all admin groups now (by the admin flag)
* [FIXED] The team page listed disabled and not approved admins and moderators; disabled moderators also got the moderator notifications
* [FIXED] The moderator notifications (post needs approval, post reported) looked up the moderators by name, which can belong to a user of another board; a moderator without login account stopped the report notifications for all other moderators
* [FIXED] Saving the admin edit user settings wrote back the flags of the cached user, which reset changes made in the meantime (e.g. approved, host admin, moderated), saving the unchanged e-mail with different case or spaces was rejected as already used and an empty e-mail caused an error
* [FIXED] The "resend verification e-mail" button on the login page did nothing (the handler was not public)
* [FIXED] Admin edit user approve button showed an empty page instead of returning to the user, and approved any user id
* [FIXED] Admin edit user suspend: minutes were added as hours, the end time was calculated in the time zone of the user but stored as UTC (wrong suspension length), zero or negative values ended the suspension at once, and host admins could be suspended
* [FIXED] The topic search of the move/merge dialog removed the current topic from the cached topic list, so that topic was missing from later searches
* [FIXED] Approving a friend request of an unknown user caused an error and the "approved" message was also shown without a request, the friend list actions worked with the friend list turned off
* [FIXED] Saving an empty signature caused an error
* [FIXED] Report texts with a question mark were cut off at the first question mark in the reported posts list
* [FIXED] Texts with quotes broke the page scripts: the "link back to topic" button did nothing in Danish, French, Spanish and Turkish, a board name with quotes or notification messages with double quotes broke the notifications; all texts in the generated scripts are now encoded
* [FIXED] The GeoIP country lookup of parallel requests used the same data stream, under load users could get the wrong country (banned countries, active users) or the page load failed
* [FIXED] The "watch topic" option of the quick reply was ignored for admins and moderators
* [FIXED] The StopForumSpam and BotScout bot checks sent the user name, e-mail and ip without url encoding (e.g. a + in an e-mail address became a space, an & in a name cut off the request), a StopForumSpam response without a user name caused an error
* [FIXED] The forgot password page said that a new verification e-mail was sent to not yet approved accounts, but none was sent; it is sent now (only while the e-mail verification is pending, accounts waiting for the approval of an admin get no e-mail)
* [FIXED] The sub menu of the user menu (My Settings) always opened to the right and was cut off at the right edge of the screen, it now opens on the side with enough space (below the item on small screens)
* [FIXED] A private message to a user who had another conversation open on the messages page was marked as read without being shown, it is now only delivered to the open conversation with the sender (also in several tabs) and otherwise stays unread
* [FIXED] Creating a category or forum failed when a category or forum with the same name existed on another board, renaming a category or forum to a name that already exists (in the board or the category) caused an error instead of the "name exists" message
* [FIXED] Editing a post of a sticky topic or announcement without priority access reset the topic to a normal topic
* [FIXED] A too long guest name was replaced by the part after the first 100 characters instead of being cut to 100 characters
* [FIXED] Deleting attachments (own attachments, admin attachments list and edit user) only deleted the database entry, the files of attachments stored in the file system stayed on the disk
* [FIXED] Exporting the selected bb codes failed when an id was not found
* [FIXED] After deleting own attachments the next attachments in the list were shown as selected, the page is now reloaded without a selection
* [FIXED] After posting a new topic or reply (also quick reply and edit) in a moderated forum the "your post has to be approved" info page could not be opened (the link was created with a wrong parameter)
* [FIXED] The message parameter of the info page was shown as html (links with markup are already rejected by the AntiXssMiddleware, the message is now also encoded)
* [FIXED] The AntiXssMiddleware answered with status 400 but reported the error code 500 in the response
* [FIXED] [size=9] was shown as 9px instead of the largest size (180%), sizes above 9 (percent) were not limited (now at most 400%)
* [FIXED] Uploaded avatars are always converted to webp, but they were stored with the content type of the uploaded file
* [FIXED] The custom profile fields (register, edit profile, admin edit user) used the field id, data type and length sent with the form, values could be saved for fields of other boards and longer than the defined length; the fields of the board are now taken from the database
* [FIXED] Approving or restoring a post did not update the search index, restored posts were only found again after rebuilding the index
* [FIXED] Editing a reply (by a user who did not start the topic) removed all tags of the topic, the tags are only changed when they are shown in the form (topic starter or moderator)
* [FIXED] Editing a post as topic starter removed the topic title styles set by a moderator
* [FIXED] "Lock inactive accounts" (admin users page) also locked host admins, admins and the admin running it, and a value of 0 or less years locked (almost) all users; admins are never locked now and at least one year is used
* [FIXED] Disabled (soft deleted) users were shown without the "disabled" badge in the admin users list
* [FIXED] Spam bot auto-bans saved the bot's name and e-mail as unanchored regular expressions, so later registrations containing that name (e.g. "Joanna" after banning "ann") were treated as bots and banned too (review the banned names and e-mails created by the spam system on existing installs)
* [FIXED] The registration bot check ignored wildcard IP bans (e.g. 192.168.1.*), and an invalid banned name mask cancelled a match on a banned e-mail or IP
* [FIXED] Album image previews and album covers were also served for files with a text content type
* [FIXED] Removing a thanks deleted the thanks notifications of all other users for that post, thanks could be given for own and unreadable posts
* [FIXED] Resized image attachments were stored with the content type of the original file and could not be downloaded
* [FIXED] Renaming an album or an image caption with an unknown id caused an error, the random album cover never showed the first image
* [FIXED] Comparing two revisions of an edited post on the message history page crashed
* [FIXED] "Go to post" links opened the wrong page in topics with more than two pages
* [FIXED] Restoring a deleted post did not give the author the post count back
* [FIXED] Editing an unapproved post in an unmoderated forum (or with "override approval") did not approve it
* [FIXED] The pager on My Topics -> Watched always showed 0 topics
* [FIXED] Deleting a forum cleared the last post information of an unrelated topic in another forum
* [FIXED] Users were never promoted along a rank ladder
* [FIXED] Reputation votes were not recorded, so the "once every 24 hours" voting limit was never enforced
* [FIXED] "Most active users" showed arbitrary users instead of the top posters
* [FIXED] The "quoted" notification counter showed the number of received thanks
* [FIXED] "Delete all" (event log, spam log, active users) did not clear the cached data when more than one row was deleted
* [FIXED] Nested quotes with a user name were rendered in the wrong order with swapped attributions
* [FIXED] Editing or quoting older HTML posts lost list items, kept formatting inside links as raw HTML, lost the type of notes and turned paragraph ends into flag emojis ([br])
* [FIXED] The order of BBCode rules with the same rank was not deterministic
* [FIXED] "Disable nofollow links after x days" had no effect
* [FIXED] RSS feeds of posts containing a spoiler only showed the spoiler text
* [FIXED] Moderator approval notifications were sent fire-and-forget, so mail errors were lost
* [FIXED] Topic watch notifications could be sent in the wrong language when push notifications are enabled
* [FIXED] Generated passwords never used the first and last character of the allowed set (and could hang when spaces were included)
* [FIXED] FlagsBase.EnumToIndex returned wrong bit indexes, StringValueAttribute could not be applied to enum values
* [FIXED] Admin -> Prune did not delete any topics (it only counted them) and ignored "permanently delete"
* [FIXED] Creating a new board changed the language and culture of all boards without their own language setting
* [FIXED] "Approve all" stopped at the first account without a forum user and left the remaining users unapproved
* [FIXED] Missing translations were shown as empty text, translations without a text did not fall back to English
* [FIXED] The board statistics counted deleted posts and topics (and the admin statistics posts in deleted topics)
* [FIXED] The event log was never trimmed to the maximum number of entries, only by age
* [FIXED] The message history page crashed for posts that were never edited and for unknown messages
* [FIXED] The "reported n times" counter of reported posts was one too low
* [FIXED] Active users: page 2 repeated page 1, "Show crawlers in active list" had no effect and the crawler filter used the wrong flag
* [FIXED] Visitors with the same browser as an active crawler were not listed as online, crawlers from a second IP were not recorded
* [FIXED] Adding a user to a role and some identity store operations (remove login/claim, set password hash) did not wait for the database, errors were lost
* [FIXED] User claims were stored with the value type instead of the claim type and could not be removed
* [FIXED] A failed cache load (e.g. a short database outage) stayed in the cache, so the error was repeated until the cache was cleared
* [FIXED] Read tracking in the session (guests, or with database read tracking off) never found read forums and topics, the "last read" time ignored read topics
* [FIXED] Creating the forum user on the first login was not awaited and always reported success
* [FIXED] Admin -> Groups: deleting a role was not awaited, deleting or listing an unknown role caused an error
* [FIXED] The anti-XSS middleware read the whole body of file uploads into memory although it does not check them
* [FIXED] Editing a banned IP, name or e-mail did not refresh the cached ban list, the old mask stayed banned until the application restarted
* [FIXED] Isolated events (RaiseIsolated / RaiseIsolatedAsync) were handled twice, and an exception in a handler was not isolated
* [FIXED] Users could send a friend request to themselves
* [FIXED] A notification of a deleted topic broke the whole notification list
* [FIXED] The latest posts feed added the time zone offset twice to its update time
* [FIXED] Event log entries logged with a Type as source showed "System.RuntimeType"
* [FIXED] The guest user was suggested in @mentions
* [FIXED] The category list in Admin -> Edit Forum was not sorted
* [FIXED] One invalid banned e-mail mask disabled all banned e-mail checks, banned e-mail and name masks are now validated as regular expressions
* [FIXED] Admin -> Spam Words: an invalid regular expression was not reported
* [FIXED] Awarding a medal a user already has caused an error
* [FIXED] Users could add themselves to their ignore list
* [FIXED] An invalid banned user agent pattern broke every request of the forum, banned user agents are now validated as regular expressions
* [FIXED] Editing a banned user agent did not refresh the cached list
* [FIXED] The digest was not sent to any board when the first board was not due, and not to anyone when one user had no provider key
* [FIXED] The "days before posts are locked" period started again with every edit, it now starts when the post was written
* [FIXED] The default robots.txt (without a robots.txt file) was invalid
* [FIXED] Admin -> Statistics failed for languages with month names shorter than three characters (e.g. Chinese)
* [FIXED] Deleting a forum and moving its topics to another forum did not wait for a running forum delete
* [FIXED] Deleting an album stopped at the first image without a file (e.g. images stored in the database) and left the album and its other images, deleting an unknown image caused an error
* [FIXED] A collapsible panel cookie with an invalid value broke every page that shows the panel
* [FIXED] Medal names and messages with quotes broke the medal ribbon html
* [FIXED] Links and breadcrumbs with a missing name (e.g. of a deleted user) caused an error
* [FIXED] The breadcrumb of a forum nested more than one level deep did not show all parent forums
* [FIXED] The digest period was calculated in server time instead of UTC, so topics were missing or repeated on servers outside UTC
* [FIXED] Avatar paths starting with // loaded the avatar from another site
* [FIXED] The legacy setting "enabletopicdescription" was not removed on case sensitive databases
* [FIXED] Reading a notification could leave the unread notification count too high (the cache was cleared before the update)
* [FIXED] The search index update stored its last run in server time but compared it with UTC post times, so posts were missing from the search on servers east of UTC
* [FIXED] The ban imports accepted invalid entries, IP imports now only accept IP addresses and masks, name and user agent imports only valid regular expressions
* [FIXED] Admin -> Database: "Change recovery mode" re-indexed the database instead of changing the recovery mode
* [FIXED] SQLite: the table and column checks used by the database migrations never found existing tables and columns
* [FIXED] One custom BBCode with an invalid search expression broke the display of all posts, and a custom BBCode whose module class is missing broke the posts using it; such BBCodes are now skipped and logged, the BBCode editor and import validate the search expression
* [FIXED] Topic list age filter: "Last Year" was missing from the options and every option showed the topics of the next longer period ("Last Day" showed two days, "Last Six Months" a year); a year now has 365 days
* [FIXED] The languages page threw an error when a language file was missing pages or texts of the english file; missing texts now count as not translated
* [FIXED] Requests without a remote address (e.g. Kestrel on a Unix socket) failed as soon as an IP ban existed
* [FIXED] Admin -> Banned IPs: an invalid address reloaded the page instead of showing a message in the dialog, IPv6 addresses could not be banned (the import already allowed them) and an empty address caused an error
* [FIXED] Users migrated from the ASP.NET membership (aspnet_Membership) with hashed passwords could not log in, only hashes of the old YAF membership provider were checked; both are now accepted
* [FIXED] Login failed with an error for migrated clear text passwords containing a | or an invalid password format
* [FIXED] Admin -> Users -> Import: csv files sent as text/csv and xml files sent as application/xml were rejected as wrong format
* [FIXED] A database access set on the database provider was discarded at once and the configured provider used instead
* [FIXED] Search: editing a post removed its topic tags from the search index, so the topic was no longer found by its tags
* [FIXED] Search: indexing a post without topic tags failed (null value), and searching with the same search service after it wrote to the index failed because the closed index writer was reused
* [FIXED] Search: results were sorted by message id as text ("9" before "10"), so with more hits than "Return Search Max" the newest posts were cut off
* [FIXED] Search: SearchDefaultAsync skipped the first 1000 results (the page index started at 1)
* [FIXED] Unticking the multi-quote button of a post did not remove the post from the multi-quote list
* [FIXED] Logged-in users without any forum access got an error page instead of falling back to the guest permissions
* [FIXED] The first page of a new session was not recorded in the active users list (forum page was empty)
* [FIXED] MemoryCache GetOrSet failed for value types when the key was missing
* [FIXED] Pages with an invalid id in the url (e.g. ?f=abc or a too large number) showed an error page, invalid values are now ignored
* [FIXED] Push notification (un)subscribe requests were accepted when push notifications are not configured, and devices with special characters in the user agent could not be unsubscribed
* [FIXED] SimpleReplaceRule with an empty search text never finished
* [FIXED] Admin -> Users -> Import: csv files with an empty last line, rows with fewer values than columns or rows without name or e-mail failed the whole import, quoted values kept their quotes, a file without Name/Email column showed a technical error instead of the format message, and import errors showed the message of the banned names import
* [FIXED] Login and login box failed with an error for a not approved account without a forum user
* [FIXED] Redirects outside a page or controller (e.g. from a middleware) lost the page parameters (e.g. the info message)
* [FIXED] Background tasks waited their start delay as seconds between the runs instead of their run period, so expired suspensions were lifted, expired topic links removed and digests sent only about every 8 hours (instead of hourly / every 5 minutes); a failing run no longer stops the task for good, and replaced or disposed tasks stop running
* [FIXED] Admin -> Users -> Import: the time zone of the exported users was lost (the import expected a number instead of the time zone name)
* [FIXED] Deleting a user (admin or spam check) did not delete the albums and album files of the user (album ids were used as image ids)
* [FIXED] Album images were always sent as image/png, now with their own image type (other types, e.g. svg, still as png)
* [FIXED] Account pages (login, register, reset password, ...) did not stop after running their handler: the page checks continued and ran the handler a second time (or redirected a login with "Require Login" back to the login page)
* [FIXED] Emojis with a skin tone (e.g. [raised_hand_tone1], [basketball_player_tone1]) only showed the skin tone color, the emoji itself was missing
* [FIXED] IAspNetUsersHelper.ImportAllMembershipUsers did not wait for the import (fire and forget with request services), it is ImportAllMembershipUsersAsync now
* [FIXED] Times shown to guests ended with [TIMEZONES.NAME_UTC] (the text was missing, every page logged a missing translation); guests now see the offset of the time zone, e.g. " (UTC+02:00)"
* [FIXED] The missing texts EDIT_AVATAR.AVATARMODEL (avatar page) and COMMON.ALBUMIMG_CODE (editor album image button) were added
* [FIXED] Moderate -> Forum: moving the selected topics with "Leave Pointer" was always rejected as invalid number of days
* [FIXED] Missing texts were added: members list letter filter, the info tooltips of Admin -> Edit User -> User Info, the subject of the mail when an admin changes a password, and the message for moving topics to a category
* [FIXED] Edit Profile, Edit Settings and Admin -> Edit User failed with an error for users whose language file does not exist (anymore), the default culture is used then
* [FIXED] Admin -> Banned Countries: changing an entry to a country that is already banned created a duplicate
* [FIXED] Code blocks with highlighted lines (e.g. [code=cs;2-3]) did not use the language name mapping (cs -> csharp, xml -> markup), the language and the lines of a code block only keep allowed characters in the html
* [FIXED] Text avatars were broken for names with "&" (invalid svg), names with several spaces or of emoji only, and users without provider key (no avatar)
* [FIXED] Errors of the banned IP, name and user agent imports were logged as banned e-mail import
* [FIXED] A language file of a user or of the board that does not exist (anymore) broke every page (Invalid language file), the board language or english is used instead
* [FIXED] Deleting a forum reported success but did nothing when the previous forum delete task was finished but not yet cleaned up
* [FIXED] Message history: with the history of two messages open in two tabs, "Compare versions" in the first tab showed the editors, times, edit reasons and ips of the versions of the other message (they were taken from the session, which only holds the list of the last opened history), with fewer versions in the other message the page failed with an error; the versions are loaded again for the compare and the texts are not sent with the form anymore
* [FIXED] Delete post: a member could open the delete page of the own post of a locked topic (or after the lock period), deleting then just showed the page again without the post; the page and its handlers are denied now with the same rules as the delete and restore buttons of the post
* [FIXED] Admin -> Groups: the guest group could be deleted with a manipulated form (the list has no delete button for it)
* [FIXED] Admin -> Digest: after "Force Digest Send" the "Last Digest Send" field was empty until the page was opened again
* [FIXED] Registration and e-mail change failed with an error on SQL Server, MySQL and PostgreSQL (not on Sqlite): the key of the verification link (an identity token, longer since it contains the security stamp of the user) was stored in a column of 255 characters. Only a hash of the key is stored now (links sent before the update still work); "resend the verification mail" (login page and admin dashboard) sends a new link, on the admin dashboard it could send the mail of another user whose name contains the name of the not approved user
* [FIXED] Album titles, image captions and the reasons of edited and deleted posts are stored html encoded, the encoded text (e.g. "&" -> "&amp;", "'" -> "&#39;", "ä" -> "&#228;") could be longer than the column: saving failed with an error on SQL Server, MySQL and PostgreSQL (e.g. a delete reason with umlauts, an image caption with "&"); the text is shortened to fit now. A new album stores its title html encoded like a changed title
* [FIXED] The reasons of edited and deleted posts were shown html encoded (e.g. "Tom&amp;#39;s" instead of "Tom's") in the post and in the message history: they are stored encoded and were encoded again for the output
* [FIXED] Saving a name or text longer than its column failed with an error on SQL Server, MySQL and PostgreSQL (not on Sqlite), e.g. the name of an access mask (50 characters): the inputs of the admin pages (access mask, rank, group, forum, board, bb code, register user, banned e-mail and name, replace and spam words), of the poll and of "move message" are limited to the length of the column now
* [FIXED] PostgreSQL: the conversations of the private messages were not loaded and could not be deleted, deleting topics in the moderation of a forum failed: the column names of a few sql statements were not quoted
* [FIXED] Rarely a page failed with "Object reference not set to an instance of an object" (ForumPage): a background task started by a request (search index, digest, clean up) ran with the context of that request and could replace the board context of the page while it was loaded; the tasks run without the context of the request now
* [FIXED] Rarely the first page of a new session failed with "Failure Initializing User/Page" (unique key of the active session): a parallel request of the same session saved the session after it was checked, the session is updated then now
* [FIXED] MySQL: editing a post a second time in the same second failed with "Duplicate entry" (MySQL saves the time of a version in the message history in whole seconds, the time is part of its key): the new version gets the next second
* [FIXED] PostgreSQL, SQL Server, MySQL: a visitor coming from a page with a long address (referer longer than 500 characters) got the error page "Failure Initializing User/Page" on every forum page instead of the forum: the referer, path, browser and platform saved in the active users list are cut to the length of their columns
* [FIXED] MySQL, SQL Server: browsers with a long user agent (e.g. the in-app browsers of Facebook or Instagram) could not subscribe to push notifications (MySQL creates the device and user agent columns with 255 characters, the device is part of the key): the encoded user agent is cut to 255 characters
* [FIXED] MySQL: a custom profile field with a name or default value longer than 255 characters was not saved (Admin > Profile Definitions), the inputs are limited to the length of their columns
* [FIXED] MySQL: push notifications could not be subscribed with browsers whose push service sends an endpoint longer than 255 characters (e.g. Firefox), the endpoint column is unlimited text now (database version 1005, the upgrade changes the column on MySQL and SQL Server)
* [FIXED] MySQL: a topic tag longer than 255 characters showed the error page "Data too long for column 'TagName'" although the topic was already created (sending it again created the topic twice): the tag name column is unlimited text now (database version 1005)
* [FIXED] MySQL: the database upgrade could not read the length or the type of a column (the lookup searched the schema "dbo", the schema of a MySQL table is its database), a column change depending on it was always or never made
* [FIXED] Admin > BB Codes: a code selected on page 2 (or a later page) exported the code at the same place on page 1, and the selection of a page was shown on the next page; the same selection was taken to the next page of the topics of Moderate > Forums (delete or move of topics that were not selected): the pages are changed by a post of the form, the list showed the posted ids and selection instead of the loaded page
* [FIXED] Admin > Users > Import: a user refused by the login system (e.g. a name with characters that are not allowed, an invalid e-mail) was created as forum user without login and got the registration mail with a password that did not work; such users are skipped now (the reason is logged)
* [FIXED] PostgreSQL: a difference in minutes was only the minutes part of the time (2:05 hours were 5 minutes): users who left the forum were shown in the active users list until the minutes part was larger than the active time, and the online time of the active users list was wrong
* [FIXED] Installation: the search index update (started by the first page) could run before the board was created and failed ("Error In UpdateSearchIndexTask", the settings were saved for the board 0); it waits for the board now
* [FIXED] MySQL: the current time of the database queries was the date without the time (UTC_DATE(), midnight): users who left the forum were shown in the active users list until the end of the day (UTC), the days of the prune of topics, private messages and the message history were counted up to midnight
* [FIXED] My Account > Attachments: the pages of the own attachments could not be changed (the pager was outside of the form) and the page size was not kept
* [FIXED] My Account > Attachments and Subscriptions: the selection of a page was taken to the next page and the selected attachment or subscription of page 2 deleted the one at the same place of page 1 (like the bb code export and Moderate > Forums)
* [FIXED] Active Users: the pages of the list could not be changed (the pager was outside of the form) and the page size was not kept
* [FIXED] Albums: an image with the same file name as another image of the album (e.g. phones name every photo "image.jpg") overwrote the file of the other image, both showed the new image and deleting one of them removed the file of the other; the name gets a number now ("image (2).jpg")
* [FIXED] After a button of a page that shows the page again (e.g. "show posts" of an ignored user, a refused 2FA activation, "send the verification mail again", an album upload), the page stayed at the address of that action and the main button of the page posted to it again: the block options and the settings were not saved, the login sent the verification mail again instead of logging in, "Delete Album" did not delete a new album
* [FIXED] The push notifications of watched topics and forums had the subject in the language of the user, but the text ("... replied to the topic ...") and the buttons in the language of the poster
* [FIXED] Mails sent together (digest, notifications of watched topics and forums): a mail the mail server refused (e.g. an unknown recipient address) stopped all mails after it
* [FIXED] Digest with several boards in one database: the digest task of every application sent the digests of all boards, but with the topics, name and links of its own board (an application serves the board of its configuration), so the users of the other boards got no digest when another application was first; every application sends the digest of its own board now
* [FIXED] Upgrade (Migration1000): the old columns of the private message limits (ranks and groups) were never removed (the default constraint was looked up on the users table), and on MySQL, PostgreSQL and Sqlite also not the old notification setting of the users (a column was only removed with a default constraint, which only SQL Server has); existing databases keep the unused columns
* [FIXED] The mails about added or removed groups and about the suspension of an account (sent when an admin changes the user) were in the language of the admin, they are in the language of the user now (like the medal and private message mails)
* [FIXED] Security: The host pages (host settings, boards, page access, run sql, reindex, languages, restart, test data) can not be granted to the admins of a board, but an access stored before (e.g. by an older version) still opened them (Host Settings only checked the host admin when it was opened, not when it was saved); they are refused for everybody except the host admin now
* [FIXED] Security: Install: when the installation was not completed (the finish button of the last step was not clicked) every page was sent to the install steps and anyone could run them again on the installed forum, also the step that creates an admin; on an installed forum only the last step can be used now, a not completed installation is ended
* [FIXED] Security: The selects of the group medal dialog and the forum user access dialog showed the names of the groups and access masks as html, a name with html ran script in these dialogs; the names are text now
* [FIXED] Security: Search: the search index kept the forum of a moved topic or post (the read access is checked with it), a topic moved to a forum the users can't read (e.g. a staff forum) was still found with its text; the index is updated when a topic or post is moved
* [FIXED] Security: Attachments: any attachment could be downloaded by counting up its id, and the id of any attachment could be shown in an own post; the download links are signed now (only links shown by the forum work, the download permission of the groups still applies) and a post only shows the attachments of its author
* [FIXED] Notification mails to users without an own language (medals, private messages, reported and unapproved posts for moderators, groups, suspension) were in the language of the sender (e.g. the admin), they are in the language of the board now
* [FIXED] Topic tags: a tag entered twice (the tag field allows the same tag again) or with spaces around it was saved as several tags, an existing tag entered twice failed the save of the post (primary key of the topic tags); every tag is trimmed and added once now
* [FIXED] Edit profile and Admin > Edit User > Profile: a real name, location, city, homepage or blog longer than 255 characters (the homepage with the added "https://") failed the save with an error on SQL Server, MySQL and PostgreSQL; the fields have a maximum length and too long values are refused with a warning
* [FIXED] User import (csv): profile values longer than their columns or a country name instead of the country code (the column has 2 characters) failed the import with an error on SQL Server, MySQL and PostgreSQL; the texts are shortened to the columns and only known country and region codes are taken
* [FIXED] Reporting a post: every report of the same user and post is added to the report text, after some reports (or with a higher maximum report length) it was longer than its column (4000 characters) and the report failed with an error on SQL Server, MySQL and PostgreSQL; the report text is unlimited now (Migration1005)
* [FIXED] Album images: when several files were uploaded at once only the files up to the first image were checked, the files after it were saved whatever their type
* [FIXED] User name styles were only set, never removed: a user taken out of a styled group, the members of a deleted group and the users of a group or rank whose style was removed kept the old style; a user who got another rank (promoted or changed by the admin) did not get the style of the new rank
* [FIXED] Admin Ranks: deleting a rank that users have failed with an error on SQL Server, MySQL and PostgreSQL (on SQLite the users kept a deleted rank); a rank in use can't be deleted, like an access mask in use
* [FIXED] Admin Edit Rank: the signature BBCodes field was a number field, BBCodes (e.g. "B,I") could not be entered and saving a rank removed its BBCodes
* [FIXED] Admin Edit Forum: a forum moved to another category left its sub forums in the old category (on their page the old category was shown above the moved parent forum, and the admin forum list showed them in the old category); the sub forums are moved with the forum
* [FIXED] Admin Forums: copying a forum did not create a new forum, the save changed the copied forum to the values of the copy
* [FIXED] Admin Edit Group: a new or renamed group with the name of an existing group failed with an error (the name is unique in the board); it is refused with a warning
* [FIXED] Admin Edit Rank: a new or renamed rank with the name of an existing rank failed with an error (the name is unique in the board); it is refused with a warning
* [FIXED] Topic "Watch this topic": watching an already watched topic again (e.g. from a second tab) failed with an error (the subscription is unique), and guests could watch topics with a sent form; a topic is watched once and guests are refused
* [FIXED] New topic: when topics with the same subject are not allowed, a subject was refused when any topic contained it ("Help" was refused because of "Need help with X") and deleted topics counted; only the same subject (ignoring the case) of a not deleted topic is refused now (new text POSTMESSAGE.SUBJECT_EXISTS instead of SUBJECT_DUPLICATE)
* [FIXED] Board index "Watch all forums" watched nothing (the forums were filtered by an empty category) and only looked at the forums loaded so far; it now watches all forums the user can read (of the shown category), and guests are refused
* [FIXED] Edit Message: the topic subject could be changed to the subject of another topic (the duplicate subject check never ran on edit); a changed subject is checked like for a new topic, the topic itself does not count
* [FIXED] Custom BBCodes: a new or changed custom BBCode was not used in the posts until the application restarted (the cached rule engines, which contain the custom BBCodes, were not cleared); only these and the BBCode lists are cleared now, not the whole cache (that broke the installation)
* [FIXED] Profile Edit Settings: the theme and time zone were saved as sent (a manipulated theme longer than the column failed the save on PostgreSQL/SQL Server/MySQL, a theme was saved even when users can not choose one); only themes and time zones of the lists are saved
* [FIXED] Board index "Mark all forums read" marked only the forums loaded so far (the first 20, the others are loaded with "show more"); it now marks all forums the user can read (of the shown category)
* [FIXED] Admin Edit Medal: a medal without a message (the field is optional) could not be saved (error page, the column is not nullable); a medal without a message is shown with its name only
* [FIXED] Admin Medals: a medal could not be deleted (every post of the page failed with an error, the shown medal list was bound and can not be created)
* [FIXED] Medals: a medal awarded to a group, a changed medal and a deleted medal were shown in the old way for up to 10 minutes (the cached medals of the users were not cleared)
* [FIXED] Admin Forums: a deleted category was still shown in the list (the list of the page is kept in the session and was not reloaded)
* [FIXED] Message history: the button back to the reported posts was never shown (the forum id is in the query string, not in the route)
* [FIXED] Host settings: after enabling private messages, friends or albums the counts of the users (unread messages, friend requests, "My albums") were missing until the cached user data expired
* [FIXED] Admin database maintenance: "Re-index" failed with an error page on MySQL (and on errors of the database), now a message is shown
* [FIXED] Admin database maintenance: "Shrink" on MySQL showed a database error instead of "not supported"
* [FIXED] Guests (all are the same user) could edit and delete every guest post and add or edit the polls of every guest topic by the address of the page, now only the guest posts of the own address (like the buttons of the post)
* [FIXED] Guests (all are the same user) saw the uploads of all other guests in the attachment list of the editor, the list is no longer shown to guests
* [FIXED] Admin database maintenance: "Re-index" and "Shrink" on MySQL run OPTIMIZE TABLE for the forum tables (they were not supported)
* [FIXED] Guests (all are the same user) shared one flood delay: the post of one guest blocked all other guests, the delay of guests is now checked per address
* [FIXED] Members: the filter by number of posts ignored the selected comparison (equal, less or equal), it always used "more or equal"
* [FIXED] Mail: a refused single mail (test mail of the admin and install pages, mail to a user, test digest) was reported as sent, the error is shown again when no mail was sent
* [FIXED] Admin mail to a group: a mail that could not be sent showed an error page and stopped the mails to the other members, all mails are sent in one connection now and an error is shown as message
* [FIXED] Notification mails (watched topics, approval, medals, roles, suspension, admin notices) failed the action with an error page when the mail could not be sent (e.g. the mail server is down): the post was saved, but the mentions and the activity stream were skipped. The error is logged now
* [FIXED] Unapproved posts: approving an already approved post (another moderator, the button sent twice) counted the post again for the user and sent the notifications again
* [FIXED] Register: when the verification mail can not be sent the account is created anyway, the page now tells it and points to "Resend Email Verification" on the login instead of showing an error page
* [FIXED] Admin Register User: when the verification mail could not be sent the user was created, but the default notification settings were not saved and an error page was shown, the settings are saved first now and the mail error is shown as message
* [FIXED] Delete user: the medals and the push subscriptions of the user were not deleted, on PostgreSQL, SQL Server and MySQL the delete of a user with a medal or a push subscription failed (after the login of the user was already deleted). Ignore entries of other users for the deleted user are removed too
* [FIXED] Delete board: the tags, profile definitions, banned countries, banned user agents and push subscriptions of the board were not deleted, on PostgreSQL, SQL Server and MySQL the delete of such a board failed half way
* [FIXED] Admin Boards: the board the forum runs on could be deleted (the context menu always had the delete), the forum was broken afterwards. The delete is not shown for the current board and refused
* [FIXED] Group medals: after a user joined or left a group (or the group was deleted) the medals of the group were still shown or missing for up to 10 minutes
* [FIXED] Search: the number of results counted the hits the user can not see (forums without read access, not approved or deleted posts), the pager showed empty pages and a search in a hidden forum told the number of hits. Only the shown page is formatted now
* [FIXED] Localization: the language file (and the english file for the fallback) was read and parsed again for every request, the cache was overwritten right away. The parsed file is cached now until the file is changed (e.g. by the language editor)
* [FIXED] Logout: the push notification subscription of the browser is removed for the user, the next user of the browser got the notifications of both users
* [FIXED] Admin Edit Medal: after an award was removed from a group or user the other awards of the medal were not listed anymore
* [FIXED] Block options: the options of turned off features (private messages, buddy list, e-mails) are not shown, saving the page reset them (e.g. the blocked e-mails were sent again after the admin turned the e-mails on again); they keep their value now
* [FIXED] Edit settings: when the users can't choose a theme or a language (or hide themselves) the options are not shown, saving the settings reset the theme and the language of the user to the board defaults (and showed the hidden user again); they keep their values now
* [FIXED] Subscriptions: the daily digest option was always shown unchecked, saving the notification settings turned the digest off; and while the digest is turned off (the option is not shown) saving reset it. The option shows the saved value and keeps it now
* [FIXED] Admin Edit User settings: when the users can't change their e-mail address the field is not shown, the empty address was refused and the settings could not be saved; when the users can't choose a theme or a language saving reset them. The hidden values are kept now
* [FIXED] Admin Edit User: the "moderated" setting of a user was only shown to the host admin, when a board admin saved the user info (e.g. the rank) the user was not moderated anymore; all admins see and change the setting now
* [FIXED] Edit message: the persistent option is only shown to admins and moderators, when the author edited a persistent message it was not persistent anymore; it is kept now
* [FIXED] Replace words: the good word was added as html to the messages, topic subjects and descriptions (it is text entered by the admin), html in it ran on the pages; it is encoded now and html is removed when a replace word is saved or imported. The topic subject on the topic page was replaced twice
* [FIXED] Admin Edit Medal: the image of a medal was saved as sent by the form and shown as html on the medals page; only the images of the medals folder are accepted now and the image is encoded
* [FIXED] Avatar: the uploaded avatar of a user without uploaded avatar failed with an error, every request (by anyone) wrote it to the event log; it is not found now without an error
* [FIXED] Answer of a topic: when the answer was erased or moved to another topic the topic kept it, the link to the answer showed an error and no new answer could be marked (the moved post was shown as answer in the other topic)
* [FIXED] Topic page: a link to a post (e.g. a notification, the last post or a search result) opened the wrong page when deleted or not approved posts came before it (the position of the post counted them), the post was not shown
* [FIXED] Admin Host Settings: an empty number field was saved as 0, and a page size could be 0 (e.g. 0 posts per page failed every topic page); an empty or invalid number keeps the setting now and the page sizes are at least 1
* [FIXED] Suspension: the mail that the suspension ended was only sent when the user visited the forum before the hourly clean up task lifted the suspension; the task sends it too now
* [FIXED] Delete forum with moving the topics: the links of moved topics were moved too, a link to a topic of the new forum was shown next to the topic itself; these links are removed now
* [FIXED] Topic page: posts of the same second (MySQL saves whole seconds) were listed in any order and a link to such a post could open the page before it; they are listed in the order they were posted now
* [FIXED] Delete topic: the posts of a deleted topic were still counted for their authors (deleted posts are not counted), e.g. a deleted spam topic still counted for the rank; the post counts are updated now
* [FIXED] Forum statistics: the topic and post counts of a forum include its sub forums, but a new post in a sub forum only updated the counts of the sub forum; the parent forum is updated too now
* [FIXED] Guests can't post with the name (user name or display name) of a member anymore (also in other case), the post looked like a post of the member
* [FIXED] Admin Groups: the administrators group could be deleted, then the board had no admins anymore (only the host admin); it is protected like the guest group now
* [FIXED] Install: the installation waits until the default BBCodes are imported (errors of the import were lost and the forum could be used before the import was finished)
* [FIXED] Push notifications: sending a notification ran in an endless loop until the server was out of memory (keys without base64 padding, like the VAPID keys)
* [FIXED] Push notifications were never sent: creating the VAPID signature failed with the current BouncyCastle version
* [FIXED] Text avatars: all users with a numeric provider key (old membership) got a black avatar
* [FIXED] Upgrade: the upgrade waits until the default BBCodes are imported (errors of the import were lost and the forum could be used before the import was finished)
* [FIXED] Team page: the names of the moderated forums were shown double encoded in the forum select ("Tom &amp; Jerry")
* [FIXED] Admin > Edit Forum: the option "Hide if no access" had no effect (forums without read access were never listed); a forum without read access is listed with "(No Access)" now unless the option is set, new forums have it checked and the upgrade sets it for the existing forums (they stay hidden)
* [FIXED] Moderators: the users added to a forum with a moderator access mask (Moderate > Forum > Add user) were not listed as moderators (forum list, team page) and got no moderator notifications (reported posts, posts waiting for approval), only the moderators of groups
* [FIXED] Admin > Edit User > Kill: banning the addresses of the user also banned the own address of the admin (e.g. a spammer in the same network), the admin locked himself out
* [FIXED] Event log: suspensions (by an admin or of the own account) were always logged, the setting "Allow log when users suspended or un-suspended" was only used for the removal of a suspension
* [FIXED] Admin > Ranks: the start rank of the new users could be deleted when no user had it, then nobody could register (new text ADMIN_RANKS.MSG_START_RANK)
* [FIXED] Admin > Event log, Spam log: with the persian calendar the since date was 1/01/02 (read as 2022) and a value that is no date showed an error page
* [FIXED] Polls: the option to show the results only after the poll closes didn't work, the results of the running poll were shown (and the note was never shown)
* [FIXED] Admin > Edit User > Kill: the reason of the banned addresses was the text "Edits a user" (wrong text call) instead of the user, now a text with the name that fits into the column
* [FIXED] Registration: the mail to the admins about a registered spam bot had the subject [REGISTER.COMMON] (wrong text call)
* [FIXED] Delete account: the title of the page in the browser was a missing text (wrong text call)
* [FIXED] Attachments: the upload dialog stayed open when the upload ended while the dialog was still opening (fast uploads)
* [FIXED] Active users: the location of pages like the profile settings, the login or a new topic was shown as [ACTIVELOCATION.PAGE] (and logged as a missing translation)
* [FIXED] Emoji short codes and ascii smileys inside code blocks of several lines were turned into emoji
* [FIXED] The search results showed the forum name as html (e.g. a forum "Q&A <beta>" lost "<beta>"); the forum name of the search results is html encoded like the topic
* [FIXED] Watch mails: one watcher with a stored address that is no mail address (e.g. an imported user) stopped the mails to all watchers and showed an error after the post was saved; that watcher is skipped now
* [FIXED] Admin -> Banned IPs, e-mails and names: the ban date was stored in the time of the server but shown converted from UTC, it was off by the time zone of the server
* [FIXED] The guest and admin users of a new board got the join and last visit date in the time of the server (all dates are stored in UTC), and the "popular topic" icon compared the time of the last post (UTC) with the time of the server
* [FIXED] The [hide-thanks=x] BBCode counted the thanks the reader gave instead of the thanks received (as the BBCode and its message describe), the hidden content was shown to users who just thanked often enough
* [FIXED] [hide-posts=] and [hide-thanks=] with an empty or too big number failed with an error and broke the topic page for every reader; an empty number is 0, a too big one hides the content from all users but the author and the admins
* [FIXED] [attach] and [albumimg] with an id that is a number but no whole number (e.g. 1.5, 1e3, (5) or a too big number) failed with an error and broke the topic page for every reader
* [FIXED] The [group-hide=role] BBCode showed the hidden content to the users with any other role and hid it from the members of the given roles, and [group-hide] without roles hid the content from all members (not only from guests); the content is shown to the members of one of the roles now (without roles to all members), the description says so
* [FIXED] The team page (and the admin page access list) listed disabled and not approved admins
* [FIXED] The [userlink] example of the BBCode help showed the address of YAF 1.x (yaf_profile1234.aspx, without a slash after the forum address)
* [FIXED] Posting (new topic, reply, quick reply): the message of the flood delay showed only the seconds part of the remaining time (e.g. 30 instead of 90 seconds with a delay over a minute)
* [FIXED] Admin > Edit User > Kill: the suspend option only worked after the cache of the user expired
* [FIXED] Notification "topics I post to" (auto watch): a reply of the reply page did not watch the topic, the quick reply watched it even when the member unchecked the watch option, and the watch option of the quick reply was always unchecked (a quick reply removed the watch of a watched topic); the option is checked for a watched topic and with auto watch, the option decides
* [FIXED] Admin > Delete Forum: "Move all topics" without a selected forum (0) moved the topics to the forum 0 (they were lost); a forum of the board is needed now
* [FIXED] Security (hardening): a stored home page that is no web address (e.g. javascript: of an imported user or of a database of an older version) was shown as link on the profile page and the user card; only web addresses are links now
* [FIXED] Erasing a post and deleting a user only deleted the database entries of their attachments, the files of attachments stored in the file system stayed on the disk
* [FIXED] The banned e-mail import accepted masks that are no valid regular expressions (they never matched); like the name and user agent imports only valid expressions are imported
* [FIXED] New boards created a "Registered" role instead of "Registered Users" (the member group), the upgrade renames an existing "Registered" role (or moves its members to "Registered Users") for all old versions
* [FIXED] Search: the tag search didn't find new topics (the tags were saved after the post was added to the search index, changed tags were not updated), posts waiting for approval were indexed without the tags and the description of the topic
* [FIXED] Search: the user and the tag filter without a search text only searched the tag, a name or tag with a space also found other users and tags
* [FIXED] Search: a failed search kept the loading dialog open and hid the results (also of the next searches)
* [FIXED] BBCode editor: "Remove format" changed the first occurrence of the selected text in the message (not the selection), "Outdent" removed other characters when the selection didn't start and end with the indent tags
* [FIXED] BBCode editor: a cancelled media dialog inserted [media]null[/media]
* [FIXED] BBCode editor: the paste button added the text at the end of the message instead of at the cursor
* [FIXED] BBCode editor: tags with a - (e.g. [hide-thanks=1]) were closed with the wrong tag ([/hide])
* [FIXED] BBCode editor mentions: selecting a user removed the typed letters from the first word that contained them (not after the @)
* [FIXED] Upload dialog: the attachment list didn't show the uploaded files until the page was loaded again, a refused upload (e.g. too large for the server) showed no error
* [FIXED] Context menu of posts: the menu was opened away from the click when a part of the post (e.g. bold text) was clicked or on a long press on phones
* [FIXED] Register: the password strength bar of a weak password kept the color and width of a stronger password typed before
* [FIXED] Wysiwyg editor: a refused or failed drag and drop upload left the upload placeholder in the editor
* [FIXED] Register: a registration with custom profile fields on the register page always failed without a message (the attributes of the database model of the fields were validated), the fields were shown when they were required instead of when "show on register page" was set (a required field could not be hidden from the register page, a field with only "show on register page" was never shown), and the names of the fields were missing after a refused registration

# YetAnotherForum.NET v4.0.9
* [NEW] added context menu to category and forum on the main
* [FIXED #1769] paging for attachments on admin edit user page
* [FIXED] geoipservice can now correctly handle IPV6 Addresses 
* [CHANGES] tweaked the ui to make it more consistend 
* Replaced ImageSharp with SkiaSharp

# YetAnotherForum.NET v4.0.8
* [GHSA-phc5-m6cm-5c9f] security fix

# YetAnotherForum.NET v4.0.7
* [NEW] Setting to enable/disable show similiar topics when creating a new topic
* [NEW] full editor button in quick reply (resolves #1728)
* [FIXED #1724] Language Editor
* [FIXED] install/update bbcode extensions on linux
* [FIXED] Login accepted any password for accounts still using legacy Clear/Encrypted password formats
* [FIXED] Any logged-in user could move or split another user's post via the Move Message page
* [FIXED] Any logged-in user could restore/undelete an arbitrary deleted post
* [FIXED] BBCode [url=...] allowed javascript:/data: links to bypass the URL scheme filter
* [FIXED] X-Forwarded-For parsing could not resolve a client IP behind multiple proxy hops, allowing IP bans to be bypassed
* [FIXED] Reputation/Friends/Ignored User actions were vulnerable to CSRF via simple GET links
* [FIXED] Poll controller allowed unauthenticated access and could throw on invalid poll/topic/forum ids
* [FIXED] Forum delete/cleanup background tasks could report as finished while still running, allowing overlapping runs
* [FIXED] Chat hub connection tracking was not thread-safe, causing intermittent errors under concurrent use
* [FIXED] "Hide my online status" user flag had no effect on SQLite installs
* [FIXED] Active/message/private message cleanup queries never deleted anything on MySQL/PostgreSQL
* [FIXED] Half/quarter-hour timezone offsets (e.g. India, Iran, Nepal) were truncated to whole hours
* [FIXED] Reporting a message for the first time could throw an error under concurrent reports
* [FIXED] A transient database error during posting could silently disable the anti-flood delay
* [FIXED] Navigating away from the install wizard mid-setup returned a blank page instead of redirecting
* bug fixes

# YetAnotherForum.NET v4.0.6
* bug fixes

# YetAnotherForum.NET v4.0.5
* [FIXED #1637] Fix attachment list not loading on EditMessage page - Thanks @mt0321
* [FIXED #1636] Fix sitemap XML: UTF-8 encoding, correct namespace, and element order - Thanks @mt0321
* [FIXED #1635] Fixed new install with postgreSQL
* [FIXED #1628] Fix [list] and [*] BBCode for old posts - Thanks @mt0321
* [FIXED #1620] Update ampersand URL handling to ensure "A & B" in forum/topic names becomes "A-and-B" - Thanks @mt0321
* [FIXED #1619] Return 404 for unrecognized handler names that fall through to Index - Thanks @mt0321
* [FIXED #1599] double slash in sitemap URLs - Thanks @mt0321
* [FIXED #1597] Encode topic name in GeneratePageTitle - Thanks @mt0321
* [FIXED #1595] Encode dynamic fields in admin EventLog and SpamLog - Thanks @mt0321
* [FIXED #1573] forum Image now showing correctly
* [FIXED #1572] load saved Forum image
* [NEW #1622] Add category URL segments (/Category/{id}/{name}) - Thanks @mt0321
* [NEW] include albums on the user profile page
* bug fixes

# YetAnotherForum.NET v4.0.4
* Upgraded to .NET 10.0
* [NEW] Ban Ip Addresses by Country
* [NEW] Allowed UserName Characters can be set via the host settings
* [NEW] Application now is PWA ready
* [NEW] Ability to send Device push notifications (Vapid Keys can be generated here: https://yetanotherforum.net/Vapid-Keys)
* [NEW] Support for WebP image format
* bug fixes

# YetAnotherForum.NET v4.0.2
* [NEW] added task to automatically import black listed ip addresses
* [NEW] syntax highlighting for stack traces in bb code tags
* [FIXED] active location
* [FIXED] paging on the members page
* redesigned the user profile page
* bug fixes

# YetAnotherForum.NET v4.0.1
* [NEW] added support for note bbcode
* [NEW] added host setting to set the enter mode for editor (line break)
* [NEW] show user medals in hover cards
* [NEW] Set meta description for the board via Settings
* [NEW] show country in active users list based on ip address (if geoip database is used)
* [NEW] show stats for Country, Browser, Platform and new registrations on the admin dashboard
* [FIXED] paste text in the editor
* [FIXED] sitemap url
* Migrate old PMs to new YAF v4 format
* redesigned attachment upload/selection dialog
* bug fixes

# YetAnotherForum.NET v4.0.0
* Converted Project to .NET 9 (ASP.NET Core)
* Real-time Notifications for Watched Topics/Forums
* Real-time Notifications for Replies
* Real-time Notifications for Quoting
* Real-time Notifications for Mentioning
* Real-time Notifications for Received Thanks
* Replaced Private Messages with real-time user chat
* Two Factor Authentication

# YetAnotherForum.NET v3.2.18
* [FIXED] Search index update task: the nightly update indexed every post of each forum with new posts again (and loaded them all into memory at once), which caused a high cpu load for a long time on bigger boards; only the posts posted or edited since the last update are indexed now
* [FIXED] Search: the search keyword was not highlighted in the text of the results, the mark tags were html encoded and shown as text (the title was highlighted correctly)
* [FIXED] Search: the similar topics parsed the topic title as query syntax, so a title with special characters (e.g. the colon of a time) threw a ParseException on every topic view; the query is now built from the analyzed title without the QueryParser (no internal "read past eof" IOException either)
* Bug fixes

# YetAnotherForum.NET v3.2.17
* [NEW] Extended unit test suite (YAF.Tests, renamed from YAF.Tests.CoreTests) including repository tests against an in-memory SQLite database
* [NEW] UI tests (YAF.Tests.UITests, Playwright): the forum is installed with the install wizard into a LocalDB database and run with IIS Express (no Docker); login, registration, topics, posts, private messages, profile, every page for guests, members and admins, and access checks
* [CHANGES] The client address is taken from X-Forwarded-For / X-Real-IP only for requests of trusted proxies. Proxies in loopback and private networks are trusted by default; a proxy or CDN with public addresses has to be added to the new web.config setting YAF.TrustedProxies (addresses or CIDR networks, separated by comma), otherwise its address is used as the client address
* [FIXED] IP bans could be bypassed: any client could send an X-Forwarded-For header with another address, and the header of several proxies was always read at its first address
* [FIXED] IP bans: a ban matched every address that contained it (e.g. the ban 10.0.0.1 also banned 110.0.0.15 and 10.0.0.12), an invalid mask caused an error; masks are compared exactly, a * matches one part of an ipv4 address
* [FIXED] Login of migrated legacy membership passwords: clear text passwords were compared ignoring the case, base64 hashes were compared ignoring the case, hashes of the ASP.NET membership (salt + password) did not match, a clear text password with a "|" could not be used, unknown formats were compared as clear text
* [FIXED] Deleting an avatar could delete any file of the forum (e.g. /Content/... or a path with ..); only files in the uploads folder are deleted
* [FIXED] Ladder ranks: users were never promoted to the next rank by their number of posts
* [FIXED] User styles: an old style (e.g. of a group the user was removed from or a removed group or rank style) was never removed, the style was not updated when the rank changed, and deleting a group with a style didn't update the styles of its members
* [FIXED] Topic list: the "show topics of the last ..." filter used the wrong period (e.g. "Last Day" showed two days, "Last Six Months" a year) and "Last Year" was missing
* [FIXED] Active users: the crawlers were taken from the wrong flag (members excluded from captchas were shown as crawlers, real crawlers were missing), with guests but without crawlers the crawlers were shown anyway
* [FIXED] Prune topics: 0 or a negative number of days removed all topics, already deleted topics were deleted and counted again, pruning all forums failed with an error when the topics were deleted for good
* [FIXED] Deleting a topic didn't count the posts of its authors again
* [FIXED] Moving posts: the post counts of the topics were wrong when deleted posts were moved, a moved answer stayed the answer of the old topic, and the search index kept the old topic and forum (a post moved to a forum the user can't read was still found)
* [FIXED] Moving a topic: the search index kept the old forum, an invalid number of days for the link of the moved topic caused an error
* [FIXED] Editing a post removed the tags of the topic from the search index
* [FIXED] Tags: a tag entered twice (also with spaces around it) was added twice and the post could not be saved; a tag longer than its column (MySQL) failed
* [FIXED] Admin edit forum: a forum with sub forums could not get a parent; the parent can't be the forum itself or one of its sub forums
* [FIXED] Message history: the comparison of two versions failed with an error for most texts
* [FIXED] Album titles, image captions and the reasons of edited and deleted posts are stored html encoded, saving failed when the encoded text was longer than its column; a changed album title was encoded twice
* [FIXED] Text avatars: a name with "&" created an invalid image, names with several spaces, empty names or names of emoji only failed, a provider key that is no color created an invalid color
* [FIXED] Ignored users: ignoring or removing a user was not shown on the same page, a user could ignore themselves
* [FIXED] Host settings: "Allow private message attachments" could not be saved (the setting was stored under another name)
* [FIXED] Language list: a language file with missing pages or texts caused an error
* [FIXED] Generated passwords could contain three identical characters in a row
* [FIXED] Topic names with " & " became "AandB" in the url instead of "A-and-B"
* [FIXED] Paging: a huge page number in the url caused an error (negative offset)
* [FIXED] Admin -> Database: "Change recovery mode" re-indexed the database instead of changing the recovery mode
* [FIXED] SQLite: the table and column checks used by the database migrations never found existing tables and columns
* [FIXED] MySQL: the current time of the queries was the date only (midnight), e.g. the active users of the day were never removed
* [FIXED] PostgreSQL: the difference of two times in minutes was only the minutes part (2:05 hours were 5 minutes)
* [FIXED] Deleting all rows of a table reported no success when exactly one row was deleted
* [FIXED] Editing a post never approved it (also in forums that are not moderated, or by a moderator), the flags were changed on a copy; the search index kept the old flags
* [FIXED] Editing a post twice in the same second failed on MySQL (the versions of the history have a key of the post and the time)
* [FIXED] Erasing the answer of a topic left the link to the answer (an error), marking a new answer after that failed
* [FIXED] Topic page: the link to a post opened the wrong page when deleted or not approved posts were before it; posts of the same second (MySQL) were listed in a random order
* [FIXED] Deleting a user failed when the user had medals or was ignored by other users (SQL Server, MySQL, PostgreSQL)
* [FIXED] Group e-mails were also sent to disabled and not approved users and users without e-mail address
* [FIXED] Disabled and not approved moderators were listed on the team page and got moderator notifications
* [FIXED] Most active users: the users were not taken by their number of posts
* [FIXED] Signature: the BB codes of the rank were not allowed when the groups allowed none
* [FIXED] Notifications: the number of quotes was the number of received thanks
* [FIXED] Edit settings: the page size (sent by the client) was not checked, it is 1 - 100 now
* [FIXED] Active users of a forum or topic: users that hide their online status were shown, guests were shown as members, members excluded from the captcha as crawlers
* [FIXED] My Topics (watched topics): topics of forums the user can't read anymore were listed, the number of topics for the pager was the number of all topics
* [FIXED] Admin edit forum: the sub forums were not moved with the forum to another category
* [FIXED] Forum statistics: the counts of the parent forum were not updated with a change in a sub forum
* [FIXED] Deleting a forum and moving its topics: the links of moved topics to topics of the new forum stayed, a user with an own access mask in both forums made the delete fail
* [FIXED] Admin medals: saving a medal of another board, saving a medal without a message failed
* [FIXED] Forum jump: the names of the categories were not encoded (html of a category name was shown as html)
* [FIXED] Team page: the names of the moderated forums were shown double encoded in the forum select ("Tom &amp; Jerry")
* [FIXED] Categories were not listed in their sort order
* [FIXED] Admin -> Event log / Spam log: "Delete all" deleted the entries of all boards (the spam log also all other entries), a single entry of another board could be deleted
* [FIXED] Reported posts: the first report of a user was counted as 0 reports
* [FIXED] Message history: the history of a post that was never edited, or of a post that doesn't exist, showed an error
* [FIXED] Event log: the log was never trimmed to the maximum number of entries (only 100 entries were checked)
* [FIXED] Admin -> Private messages: pruning deleted the messages of all boards, 0 days deleted all messages
* [FIXED] A new group created for a role (e.g. of an imported or external user) got the guest access to all forums (also staff forums) instead of the access of the start groups
* [FIXED] Friends: "Approve all" and "Deny all" did nothing (the received requests were never found)
* [FIXED] Thanks: posts of forums the user can't read (and the own posts) could be thanked and their thanks listed, the name of the author was not encoded in the box after removing a thanks, removing a thanks didn't remove its notifications
* [FIXED] Notifications: replies in watched topics and forums didn't update the notification counter of the user until its cache expired
* [FIXED] Multiple boards: an admin could change (and move to the own board) the spam and replace words, access masks, BB codes, categories, ranks and groups of another board with their id
* [FIXED] Admin -> Boards: creating a board changed the culture and language of all boards
* [FIXED] Board statistics: deleted posts, the posts of deleted topics and deleted topics were counted
* [FIXED] Admin -> Boards: deleting a board failed when it had tags, banned user agents or custom profile fields (SQL Server, MySQL, PostgreSQL)
* [FIXED] Registration and e-mail verification: the verification key (an identity token) could be longer than its column (255 characters) and the registration failed on SQL Server, MySQL and PostgreSQL; only a hash of the key is stored now (links sent before the update still work), "resend the verification mail" (login and admin dashboard) sends a new link, on the admin dashboard it could send the mail of another user whose name contains the name of the not approved user
* [FIXED] Watch mails: watchers who can't read the forum (anymore) got the mail with the post, the hidden content of a post ([hide], [hide-reply], [hide-thanks], ...) was in the mail, a mail error failed the post, and the parallel sending removed the request context of the post (errors after the notification)
* [FIXED] Moderator mails (approval and reported posts): a mail error failed the post that needs the approval, an error stopped the mails to the other moderators, and the parallel sending removed the request context of the post
* [FIXED] Mails: the role and suspension mails (sent by an admin) were in the language of the admin, mails to users without an own language were in the language of the current user instead of the board language
* [FIXED] Html mails: topic names, names of users, posts and report reasons were inserted as html into the html mails (html and script of users in the mail), and their brackets were formatted as bb codes (disguised links)
* [FIXED] Mails: every mail error was ignored (e.g. the registration said the verification mail was sent, the SMTP test of the admin always succeeded); when no mail could be sent the error is shown now (registration, admin register user, forgot password, resend verification, admin mail and its test), the notification mails (roles, medals, suspension, welcome, registration and spam bot notifications) log the error without failing the action, the users import continues
* [FIXED] Admin -> Mail: the group mail was sent in parallel without the context of the request (errors of the services), the spam bot notification went to the first group whose name contains "Admin" instead of the admin groups
* [FIXED] The post flood delay was only checked against the last post of the session, a new session (or another browser) could post right away; the delay now uses the last post of the user, for guests the last post from the same address
* [FIXED] "Allow topics with the same name": a new topic was rejected when any topic subject only contained the subject (also deleted topics), editing the subject of a topic was never checked
* [FIXED] Security: Restoring the own post also restored all replies, also the ones deleted by a moderator; only moderators restore the replies too, the restore button of the delete message page checks the access
* [FIXED] The post count of a topic got wrong when a deleted post was deleted again (e.g. the form sent twice) or erased later (Admin > Restore) and when a post or a deleted topic was restored with its replies (counted twice), a topic with a count of 0 was not listed anymore
* [FIXED] Approving or restoring a post did not update the search index, approved posts kept their not approved flags and restored posts were only found again after rebuilding the index
* [FIXED] A too long guest name was replaced with the characters after the first 100 instead of being shortened to 100 characters (post topic, post and edit message)
* [FIXED] Security: The registration showed a warning for a display name that is already used but registered the user anyway (other users could be impersonated), and a display name (registration, profile and admin edit user) was not checked like the user name, so a user could use the guest name, a bad word or a name with a semicolon; the rules are now in UserHelper.IsAllowedName and used everywhere
* [FIXED] Post topic / reply / edit as guest: a guest could post with the user name or display name of a member (the post looked like a post of the member), and a guest who cleared the name field posted with an empty name (the name of the guest user is used now)
* [FIXED] Security: The message history showed the text of deleted posts and of posts waiting for approval to every member who can read the forum, the report post page showed them too; deleted and not approved posts of others could be quoted, and posts of other topics and forums (also without read access) by adding their ids to the multi quote list
* [FIXED] Security: The "block e-mails" option and the ignore list of the users were never checked by the e-mail form, and the user id was only checked when the page was shown (not when sending), so mails could be sent to unapproved and deleted users and users of other boards; a user can send at most 5 such e-mails per hour, and a missing subject or text shows a warning instead of an error
* [FIXED] Security: The e-mail topic form sent the posted subject and text to any address (also for guests), the forum could be used to send spam; only the recipient can be chosen now (the subject is the topic name, the text the link to the topic), guests can't use it and a user can send at most 5 such e-mails per hour
* [FIXED] Security: The password reset page (usable by anybody) sent an email for every request, so the inbox of a user could be flooded; an account gets at most 3 reset emails per hour, further requests show the same message
* [FIXED] New topic / reply: mentioning or quoting a name without user (a guest post, a deleted user, a changed display name) failed with an error after the post was saved; mentioned and quoted users are only notified when they can read the forum, and also for quick replies and posts approved by a moderator
* [FIXED] Custom profile fields: the profile page (and admin edit user) did not check the required fields at all, number fields accepted any text, the value was not limited to the length of the field and a manipulated field id caused an error; the register page showed a missing text (REGISTER.NEED_CUSTOM) without the name of the field and required fields that are not shown on the register page blocked the registration. They are checked against the field definitions of the board now (new text EDIT_PROFILE.NEED_CUSTOM_NUMBER)
* [FIXED] Security: The texts of the script blocks (translations, names, dialog titles and messages, placeholders) were written into the JavaScript strings without encoding, a quote broke the script (e.g. a translation like "l'URL") and a text with </script> could end the script element; the name of the board was shown as html in the title of the notifications. The texts are encoded now
* [FIXED] SQLite: parallel requests failed with "database is locked" (error page); the database is switched to the WAL journal mode once at the start (unless the connection string sets "Journal Mode"), connections wait up to 5 seconds for a lock (unless the connection string sets "BusyTimeout") and are pooled (unless the connection string sets "Pooling"), and an operation that still fails with "database is locked" is tried again (up to 3 times)
* [FIXED] Security: Admin > Edit Board, Languages / Edit Language, Run SQL, ReIndex, Restart App and Test Data had no host admin check and could be granted to the admins of a board (page access), they could create and rename boards, change the language files of all boards (html texts), run any sql and restart the application; these pages are host admin only now, also when an access was stored before
* [FIXED] Security: The name of the board was shown as html in the header of every page, in the login notice for guests and in the cookie notice, the admin of a board could run script for all users (also the host admin); the topic name was written as html into the page title
* [FIXED] Security: The select menus showed the texts of the options as html: the simple selects (e.g. the rank and group filter of the members page), the lists with icons (parent forum of Admin > Edit Forum, the image, avatar and country lists, the forums of the moderators on the team page with their category names) and the tags of the post forms (tag search), a name with html ran script on these pages; a quote in a name broke the list. The texts are encoded now
* [FIXED] Security: The admin and moderator pages showed the names and descriptions of groups, ranks, access masks, medals (also the category and the messages of the awards), profile fields, bb codes and tags, the styles of groups and ranks, the reasons of banned ips, e-mails and names, banned user agents, user names, e-mail addresses and user agents, the deleted topics and posts (Admin > Restore), the forum, category and topic names of the moderation pages and the report texts and reporter names of the reported posts as html; any user who can report posts could run script in the browser of the moderators (stored XSS). They are encoded now
* [FIXED] Security: Display names and user names of the last poster were shown as html in the topic lists, the active discussions and the forum last post column ("by ..."), topic names in the notification and activity lists, forum names in the active discussions, the user name in the print view and the header of the e-mail page; the rank name, the custom profile fields (also their values entered by the users), poll choices, topic tags, attachment file names, group names and the forum names of the similar topics were shown as html too, any member could run script for everybody viewing these pages (stored XSS). They are encoded now
* [FIXED] Security: The print view of a topic and the posts feed published the text of deleted posts when "show deleted messages to all" is enabled (the topic only shows a placeholder for them)
* [FIXED] Security: The search index contained the hidden content of posts (hide, hide-reply, hide-thanks, group-hide, hide-posts): every user could find posts by words of hidden content and see them in the highlighted part of the result. Hidden content is not indexed anymore; run Admin > ReIndex to remove it from an existing index. An updated post (edit, approve, restore) lost the tags of its topic in the index
* [FIXED] Security: The page load took the forum (and so the access rights) from the forum and category ids of the address when both were set, a topic or message id of another forum was not checked against them; e.g. the print page showed a topic of a hidden forum with the ids of a readable forum in the address (PrintTopic?t={hidden topic}&f={readable forum}&c={category}). The forum is now always the forum of the topic/message
* [FIXED] Active users: a visitor with the same browser as an active crawler was never recorded (and not shown as active), crawlers with other addresses were merged into one, a crawler could take over the session of a person with the same address and browser, a parallel request of a new session failed with the unique key of the session and a page load failed when the access rows were cleared at the same time (group change)
* [FIXED] Security: Notifications (page and popup): the notifications showed the topic names of topics the user can't read anymore (moved to a hidden forum, access removed) and of deleted topics, the popup showed the topic names and display names as html (a deleted topic caused an error)
* [FIXED] Security: Polls: a poll id of another forum could be edited with the topic of a forum the user moderates, the choices were updated and deleted by the ids sent with the form (also choices of other polls), the images of the question and the choices, multiple choices and hidden results were saved from a manipulated form although the settings only allow them for admins (and moderators), a poll could be added to any topic (also of other users and topics with a poll) and an invalid expiry value caused an error; poll votes were counted for the choice also when the user had voted already (parallel requests) and for choices of other polls, and every user with vote access could remove the poll
* [FIXED] Security: Topic subjects, forum names and starter names (e.g. the name a guest chooses) were not encoded in the digest e-mail, so html like links could be injected into the digest of other users; the digest contained the hidden content of posts (hide-reply, hide-thanks, ...) as plain text, also for users who do not meet the condition
* [FIXED] Digest: the period of the topics was compared with the local time of the server (the posts are utc), on a server in another time zone than UTC new topics were missing or old topics were sent again
* [FIXED] Security: The admin pages did not check the board of the records in the address, an admin of one board could edit or delete the categories, forums, groups, ranks, medals, access masks and bb codes of other boards; "approve all" and "delete all" of the unapproved users (admin dashboard) approved and deleted the login accounts of all boards, and "delete all topics without posts" (Admin > Restore) deleted the deleted topics of all boards
* [FIXED] Security (hardening): The event log showed the request url of an entry only with html tags removed (an unclosed tag stays), it is now html encoded
* [FIXED] Security: The spam log showed the request url of an entry as html, a visitor could put script into the address of a request that was logged as spam and run it in the browser of the admin (stored XSS)
* [FIXED] Security: Editing a topic did not remove html from the new subject, description and styles (only new topics did), and the delete message page showed the topic title without encoding
* [FIXED] Security: Stored XSS with topic titles: the search results and the similar titles (shown with javascript) used the topic title, description, tags and forum name without html encoding; the search results are now html encoded (ISearch results: Topic, Description, TopicTags, ForumName)
* [FIXED] Security: XSS with the context menu of posts: the selected text of a post was inserted as html and into "javascript:" links (only quotes, semicolons and brackets were removed, which also changed quoted text like "don't"); the menu items are now created as elements with click handlers
* [FIXED] Security: XSS with the mention list of the editors (@name): display names were inserted as html; the guest user was listed
* [FIXED] Security: The admin language editor used the file name of the address as path, so it could read and overwrite files outside the languages folder (e.g. "../web.config"); only existing language files of the folder can be edited now
* [FIXED] Security: Friend requests were not checked on the server (only the button was hidden): requests to users who block friend requests, to the guest account, to unapproved users, users of other boards and with the friends feature disabled are refused now; the names of friends in the notifications (friend request approved, friend removed) were shown as html
* [FIXED] Removing a friend from the menu of a post removed the friend twice and its notification was never shown (the page was redirected before), the notification of a friend request from a post was lost the same way
* [FIXED] Security: The topic lookup of the move/merge dialogs listed the topics of every forum to moderators of any forum (also hidden forums) and the topics of forums of other boards to admins, now only forums of the board the user is admin or moderator of
* [FIXED] Security: Kill user (admin edit user) banned the e-mail, IP and name and deleted all posts before checking that the user is not the admin himself, the guest or a host admin; suspend had no checks at all. The checks now come first, apply to delete and suspend, and also protect admins
* [FIXED] Security: Admin edit user suspend showed the suspend reason as raw HTML and the names of the users in the notification as html
* [FIXED] Admin edit user suspend: the end of the suspension was computed from the local time of the suspended user but saved and shown as UTC (the user was suspended hours too long or too short), a suspension in minutes was added as hours and a count that is not a number caused an error
* [FIXED] Print view and feeds: a post with a spoiler was replaced by the content of the first spoiler (the rest of the post was lost), the posts of the feeds were formatted twice (the html of the first pass was shown as text)
* [FIXED] Security: The good words of the bad word list were inserted as html into posts, topic names and descriptions (the text is html at that point), a replacement with html changed every post; the good words are texts now (IBadWordReplace.ReplaceHtml)
* [FIXED] Links of posts older than "disable nofollow links after days" still got rel=nofollow, the age of the post was computed negative
* [FIXED] Security (hardening): BBCode [url] links allowed control characters in the url (browsers remove them, e.g. in front of "javascript:"), they end the link now
* [FIXED] Code blocks: the language and the highlighted lines of [code=...] were written into html attributes with all characters (e.g. quotes and brackets of a manipulated post broke the markup), and a highlighted block of a mapped language (e.g. [code=cs;2-3]) was not highlighted (the language was mapped before the lines were taken off)
* [FIXED] A plain url (without [url]) in a post or an e-mail removed the text before it on the same line (e.g. "Please see https://..." became only the link), the youtube check consumed the line
* [FIXED] [size=...] had no upper limit (e.g. [size=99999] covered the whole page), larger values are limited to 400% now; [size=9] was 9 pixels (smaller than size 1) instead of the largest size of the list (180%)
* [FIXED] Emoji short codes and ascii smileys inside code blocks were turned into emoji (e.g. a table row "[td]" in code became a flag)
* [FIXED] Security: Quick reply accepted replies to any topic, also without reply access (read-only forums) and to locked topics and forums; quick replies were saved without the preparation of the other post forms (html removed, content of code blocks encoded), markup inside a code block of a quick reply was shown as html to everybody reading the topic (stored XSS)
* [FIXED] Security: The edit page let authors edit their posts without edit access in the forum, and authors could still edit and delete posts locked by a moderator and restore their posts that were deleted by a moderator; every guest could edit and delete the posts of all guests with the edit and delete pages (the address was only checked for the buttons), and a reply with only a message id in the address (quote) did not check the reply access
* [FIXED] Security: The login page and the login box showed "account not approved" (and allowed resending the verification mail) for any password, so the state of an account could be found out with the user name only; accounts disabled by "lock inactive accounts" could still log in (only the forum flags were changed, not the login account)
* [FIXED] Security: Uploaded avatars (stored in the database) were saved and served with the content type sent by the browser (e.g. text/html), now the type of the image is saved and only image types are served
* [FIXED] Security (hardening): Theme names were not checked for path characters, a theme like ".." pointed outside the themes folder
* [FIXED] Security: The album edit page used the album id of the address without checking the owner, any user could rename the albums of other users, upload images into them and delete them with their images; the cover of an album could be set to images of other albums, and the albums and album images were shown without checking the profile view permission
* [FIXED] Security: The user hover card showed the country, region and rank as html and used any home page url (also with quotes and "javascript:") as link, the country of the profile was written unencoded into the flag icon of the profile page; a crafted country sent with the profile form ran script for every visitor (stored XSS). Only web addresses are used as home page link, the values are encoded
* [FIXED] Security: Removing a user from a group, changing a group, changing the access mask of a group in a forum and adding or changing the access mask of a single user in a forum (forum moderators dialog) did not refresh the cached access rights, so revoked access (e.g. a removed moderator) kept working for a while
* [FIXED] Security: With the spam handling "delete and ban user", a spam post of a guest deleted the posts of all guests and the guest account (or failed with an error); the guest account is never deleted and banned now, the spam post is still rejected
* [FIXED] Security: The moderator pages (reported and unapproved posts, forum topics) only checked that the user is a moderator of any forum, moderators of one forum could moderate every forum; moving a topic or a post (also into a new topic, also several topics in the moderator forum view) did not check the target, moderators could move topics and posts into forums they do not moderate or of other boards, and the move topic dialog did not check the moderator access at all
* [FIXED] Security: The moderators of any forum could restore old versions of the posts of every forum (message history), the restore was not checked on the server
* [FIXED] Security: The forgot password page showed the full e-mail address of not yet approved accounts to anybody who entered the user name (as html in the notification), the address is now masked
* [FIXED] Security: Private messages could be sent to users who block private messages or ignore the sender and to unapproved, deleted users and users of other boards; only approved friendships are an exception of the block (new text PMESSAGE.RECIPIENT_NOT_ALLOWED)
* [FIXED] Security: The search api did not check the search permission of the board (the results were still limited to readable forums), and the page size of the search was not limited; the search returned posts that were not approved yet (e.g. spam waiting for moderation) to everybody with read access, now only moderators of the forum find them
* [FIXED] Security: The "delete selected" of the own attachments deleted the attachments of any id sent with the form (the id is a hidden field), also of other users
* [FIXED] Security: The "delete selected" of the private messages deleted the messages of any id sent with the form (the id is a hidden field), also the messages of other users
* [FIXED] Security: The forum access of the edit forum and edit group pages used the group and forum ids of hidden fields without checking the board, admins could change the forum access of groups and forums of other boards
* [FIXED] Security: Logout was a plain link, so any other website could log a forum user out with a link or an image; the logout link has a token of the session now, a request without it does not log out
* [FIXED] Security: A group added for a role (Admin > Groups, roles without group) got the access mask with the id 1 in every forum (a mask of the first board, e.g. the admin access) instead of the access of the start group; check the groups created this way on existing installs
* [FIXED] Security: The attachments of deleted posts and of posts waiting for approval could be downloaded by everybody who can read the forum (e.g. by counting up the id), now only by moderators of the forum (and the author of a not approved post)
* [FIXED] New topic: the tags were only saved for approved topics of users with the activity stream enabled (not for guests, moderated forums and users who turned the activity stream off)
* [FIXED] Move message: the topic list offered deleted topics and the links of moved topics as targets, a message moved there was no longer visible; such topics are no longer listed or accepted
* [FIXED] Attachments: the allowed file extensions setting is read with spaces and dots ("jpg, .png"), before such an entry never matched and the files were rejected as "Invalid File"
* [FIXED] Requests for unknown album images wrote an event log entry each time (the event log could be flooded), they now only return "not found"
* [FIXED] Register: the user name, e-mail and display name were checked trimmed but saved as typed (a space after the user name gave an "invalid user name" error at the login), the password was saved trimmed while the login uses it as typed (a password with a space at the start or end never worked), the same for the passwords of Admin > Register User and Admin > Edit User > Change Password
* [FIXED] RSS/Atom feeds: the times of the posts were wrong by the time zone of the user (the time of the user was marked with the time zone of the server, the update time of the topics feed even got the offset twice); the feeds contain utc times now, the feed reader shows them in its time zone
* [FIXED] Profile > Delete Account > Suspend: the 30 days were counted from the local time of the user instead of UTC, the suspension ended hours too early or too late
* [FIXED] Profile: the birthday was converted like a point in time (from the time zone of the user into the time zone of the viewer), viewers west of the user saw the day before; it is shown as a date now
* [FIXED] Active discussions: guests got the cached list of the page that filled the cache first, the index of a category showed the topics of all categories (or the other way round); the guest cache is kept per category now
* [FIXED] Changed custom profile fields of a user and changed or deleted custom profile definitions were still shown in the posts and the profile (cached data), the cache is cleared now when the profile or a definition changes
* [FIXED] Marking a post as answer wrote the flags of the post as they were when the topic was shown, e.g. a post deleted by a moderator in the meantime was undeleted; the current flags are changed now
* [FIXED] The team page listed all forums of a moderator, also forums the viewer can't read (the names of hidden forums were shown); it now lists only readable forums
* [FIXED] Albums: the page for a new album compared the number of albums with the allowed images per album (instead of the allowed albums), and the limits of albums and images were only checked when the page was shown (not for the upload)
* [FIXED] Reporting the same post again sent the moderators another email each time (a user could flood their inboxes); the moderators are notified once per user and post, further reports are only counted; a report without text (only spaces) was saved
* [FIXED] Profile and admin edit user: a too short (or empty) display name showed the "too long" message
* [FIXED] When the spam check deleted a user (signature, profile homepage), the user stayed logged in and the signature and profile pages still saved the changes
* [FIXED] The topic search of the move/merge dialog removed the current topic from the cached topic list, so that topic was missing from later searches
* [FIXED] Report texts with a question mark were cut off at the first question mark in the reported posts list
* [FIXED] Editing a post of a sticky topic or announcement without priority access reset the topic to a normal topic, editing a post as topic starter removed the topic title styles set by a moderator, and editing a reply (by a user who did not start the topic) removed all tags of the topic; they are only changed when they are shown in the form
* [FIXED] Deleting attachments (own attachments, admin attachments list and edit user, erased posts and deleted users) only deleted the database entry, the files of attachments stored in the file system stayed on the server
* [FIXED] "Lock inactive accounts" (admin users page) also locked host admins, admins and the admin running it, and a value of 0 or less years locked (almost) all users, a value that is not a number failed with an error
* [FIXED] Spam bot auto-bans (and the bans of kill user) saved the bot's name and e-mail as unanchored regular expressions, so later registrations containing that name (e.g. "Joanna" after banning "ann") were treated as bots and banned too (review the banned names and e-mails created by the spam system on existing installs)
* [FIXED] The registration bot check ignored wildcard IP bans (e.g. 192.168.1.*), and an invalid banned name mask cancelled a match on a banned e-mail or IP
* [FIXED] The "watch topic" option of the quick reply was ignored for admins and moderators
* [FIXED] The StopForumSpam and BotScout bot checks sent the user name, e-mail and ip without url encoding (e.g. a + in an e-mail address became a space, an & in a name cut off the request), a StopForumSpam response without a user name caused an error
* [FIXED] The forgot password page said that a new verification e-mail was sent to not yet approved accounts, but none was sent; it is sent now (only while the e-mail verification is pending, accounts waiting for the approval of an admin get no e-mail)
* [FIXED] Creating a category or forum failed when a category or forum with the same name existed on another board, renaming a category or forum to a name that already exists (in the board or the category) caused an error instead of the "name exists" message
* [FIXED] Exporting the selected bb codes failed when an id was not found
* [FIXED] The continue link of the info page used the url parameter without a check (javascript: links and links to other sites), the user name and suspension reason were shown as html
* [FIXED] Disabled (soft deleted) users were shown without the "disabled" badge in the admin users list
* [FIXED] Attachments stored in the database were saved without (or with incomplete) data after the image check had read the upload, resized images were decoded again from the end of the stream and the upload failed
* [FIXED] Missing translations were shown as empty text, translations without a text did not fall back to English
* [FIXED] A new installation on SQL Server, SQLite or PostgreSQL did not create the identity tables (AspNetUsers etc.), they were only created for MySQL
* [FIXED] User claims were stored with the value type instead of the claim type and could not be removed
* [FIXED] The lock objects of the cache were created without synchronization (parallel requests could load the same cache entry at the same time), a key with the hash int.MinValue caused an error
* [FIXED] The "last read" time of the database read tracking ignored the read topics (the forums were read twice)
* [FIXED] Editing a banned IP did not refresh the cached ban list, the old mask stayed banned until the application restarted
* [FIXED] Isolated events (RaiseIssolated, e.g. the application start) were handled twice, and an exception in a handler was not isolated
* [FIXED] Event log entries logged with a Type as source showed "System.RuntimeType"
* [FIXED] One invalid banned e-mail mask disabled all banned e-mail checks (one invalid user agent pattern all user agent bans), banned e-mail, name and user agent masks are now validated as regular expressions
* [FIXED] The ban imports accepted invalid entries, IP imports now accept IP addresses and masks (masks were rejected, incomplete addresses like 1.2.3 accepted), name, e-mail and user agent imports only valid regular expressions
* [FIXED] Admin -> Banned IPs: an invalid address closed the dialog (the message was shown on the page), IPv6 addresses could not be banned and incomplete addresses with empty parts were checked part by part with several messages; the address is checked like the import now
* [FIXED] Awarding a medal a user already has caused an error, the medals of a user who got a new medal stayed cached (the cache of no user was cleared), a user of another board could be selected
* [FIXED] The "days before posts are locked" period started again with every edit, it now starts when the post was written
* [FIXED] Medal names and messages with quotes broke the medal ribbon html of the profile (they were written into the attributes without encoding)
* [FIXED] The breadcrumb of a forum nested more than one level deep did not show all parent forums, links and breadcrumbs with a missing name (e.g. of a deleted user) caused an error
* [FIXED] Avatar paths starting with // loaded the avatar from another site
* [FIXED] Reading a notification could leave the unread notification count too high (the cache was cleared before the update)
* [FIXED] The legacy settings (e.g. "enabletopicdescription") were not removed on case sensitive databases when they were saved in mixed case
* [FIXED] The search index update stored its last run in server time but compared it with UTC post times, so posts were missing from the search on servers east of UTC
* [FIXED] One custom BBCode with an invalid search expression broke the display of all posts, and a custom BBCode whose module class is missing broke the posts using it; such BBCodes are now skipped and logged, the BBCode editor and import validate the search expression
* [FIXED] Admin -> Users -> Import: csv files sent as text/csv and xml files sent as application/xml were rejected as wrong format
* [FIXED] Admin -> Groups: deleting an unknown role (e.g. deleted in the meantime) caused an error
* [FIXED] Search: results were sorted by message id as text ("9" before "10"), so with more hits than "Return Search Max" the newest posts were cut off; the default search (e.g. similar topics) skipped the first 1000 results (the page index started at 1)
* [FIXED] Unticking the multi-quote button of a post did not remove the post from the multi-quote list
* [FIXED] Logged-in users without any forum access got an error page ("Unable to find the Guest User") instead of falling back to the guest permissions
* [FIXED] SimpleReplaceRule with an empty search text never finished
* [FIXED] Admin -> Users -> Import: csv files with an empty last line, rows with fewer or more values than columns or rows without name or e-mail failed the whole import, quoted values kept their quotes, a file without Name/Email column showed a technical error, one failing user stopped the import
* [FIXED] Admin -> Users -> Import: the time zone of the exported users was lost (the import expected a number instead of the time zone name)
* [FIXED] An exception in a run of a background task was not caught in the timer callback (an unhandled exception stops the application), it is logged now and the task runs again
* [FIXED] Emojis with a skin tone (e.g. [raised_hand_tone1], [basketball_player_tone1]) only showed the skin tone color, the emoji itself was missing
* [FIXED] Times shown to guests had no time zone (the text TIMEZONES.NAME_UTC was missing in all languages, every page logged a missing translation); guests now see the offset of the time zone, e.g. " (UTC+02:00)"
* [FIXED] Missing texts were added: members list letter filter, the login buttons of the external providers, the album image button of the editor, the tooltips of the delete post page and the message for moving topics to a category
* [FIXED] Moving topics (move dialog and Moderate -> Forum) with "Leave Pointer" and a number of days below -2 failed with an error instead of the "invalid number of days" message
* [FIXED] A language file of a user or of the board that does not exist (anymore) broke every page (Invalid language file), the board language or english is used instead; a culture of a user shorter than two characters failed the page
* [FIXED] Deleting a forum reported success but did nothing when the previous forum delete task was finished but not yet cleaned up (or still running); a replaced task in the task manager kept the old (disposed) task
* [FIXED] Admin -> Prune: a second prune after a finished one (not yet cleaned up) did nothing but showed "Prune Task Scheduled", a prune while another one is running now shows the running message
* [FIXED] Delete post: a member could open the delete page of the own post of a locked topic (or after the lock period), deleting then just showed the page again; the page and its handlers are denied now with the same rules as the delete and restore buttons of the post
* [FIXED] Saving a name or text longer than its column failed with an error on SQL Server, MySQL and PostgreSQL (not on Sqlite), e.g. the name of an access mask (50 characters): the inputs of the admin pages (access mask, rank, group, forum, board, bb code, banned e-mail, name and ip, replace and spam words), of the poll choices and of "move message" are limited to the length of the column now
* [FIXED] PostgreSQL: deleting a topic (without erasing) failed, the column names of the sql statement that flags its posts as deleted were not quoted
* [FIXED] SQL Server, MySQL, PostgreSQL: a request with a long location parameter, browser, platform or user agent (longer than the columns of the active session) got the error page "Failure Initializing User/Page" instead of the forum; the values are shortened to their columns now
* [FIXED] Albums: an image with the same file name as another image of the album (e.g. phones name every photo "image.jpg") overwrote the file of the other image, both showed the new image and deleting one of them removed the file of the other; the name gets a number now ("image (2).jpg"), the album limit message showed the image limit
* [FIXED] Digest with several boards in one database: the digest task of every application sent the digests of all boards, but with the topics, name and links of its own board, so the users of the other boards got the wrong digest; every application sends the digest of its own board now
* [FIXED] Attachments: since 3.2.14 the attachments of posts (added with [attach]) could only be downloaded by their uploader and the admins, the other members got "insufficient rights" (the larger image and the download); the links shown by the forum are signed now and can be used by everybody with the download permission, any other attachment id is refused
* [FIXED] Security: the id of any attachment (e.g. of another user) could be shown with its download link in an own post, signature or private message; only the attachments of the author are shown now
* [FIXED] Admin -> Ranks: deleting a rank that users have failed with an error on SQL Server, MySQL and PostgreSQL (on SQLite the users kept a deleted rank); a rank in use can't be deleted, like an access mask in use
* [FIXED] Reporting a post: every report of the same user and post is added to the report text, after some reports it was longer than its column (4000 characters) and the report failed with an error on SQL Server, MySQL and PostgreSQL; the oldest reports of the text are removed now
* [FIXED] Edit profile and Admin -> Edit User -> Profile: a real name, location, city, homepage, blog or xmpp longer than 255 characters (the homepage with the added "https://") failed the save with an error on SQL Server, MySQL and PostgreSQL; the fields are checked now
* [FIXED] User import: profile values longer than their columns or a country name instead of the country code (the column has 2 characters) failed the import of the user with an error on SQL Server, MySQL and PostgreSQL; the texts are shortened to the columns and only known countries are taken (also by name)
* [FIXED] Admin -> Users -> Import: a user refused by the login system (e.g. a name with characters that are not allowed, an invalid e-mail) was created as forum user without login and got the registration mail with a password that did not work; such users are skipped and logged now
* [FIXED] MySQL: a custom profile field with a name or default value longer than 255 characters was not saved (Admin -> Profile Definitions), the inputs are limited to the length of their columns
* [FIXED] Admin -> Edit Group and Edit Rank: a new or renamed group or rank with the name of an existing one failed with an error (the name is unique in the board); it is refused with a warning now
* [FIXED] Board index: "Watch all forums" watched nothing (the forums were filtered by an empty category) and "Mark all forums read" only marked the forums loaded so far (the first 20, the others are loaded with "show more"); both use all forums the user can read (of the shown category) now, guests are refused
* [FIXED] Watching an already watched topic or forum again (e.g. from a second tab) failed with an error (the subscription is unique), and guests could watch topics with a sent form; a topic or forum is watched once and guests are refused
* [FIXED] Custom BBCodes with a module: a new, changed or deleted BBCode was only used after the application restarted (its cached list was not cleared)
* [FIXED] Edit settings (also Admin -> Edit User): when the users can't choose a theme or a language the options are not shown, saving the settings reset the theme and the language of the user to the board defaults; they keep their value now, and "hide me" is only changed by users who may hide themselves
* [FIXED] Medals: a medal awarded to a group, a changed medal, a deleted medal and the medals of a group a user joined or left (or a deleted group) were shown in the old way until the cached medals of the users expired
* [FIXED] Host settings: after enabling private messages, friends or albums the counts of the users (unread messages, friend requests, "My albums") were missing until the cached user data expired
* [FIXED] Admin -> Database: "Re-index" failed with an error page on MySQL (and on errors of the database) and "Shrink" showed a database error; on MySQL both run OPTIMIZE TABLE for the forum tables now, other errors are shown as message
* [FIXED] Guests (all are the same user) could add, edit and remove the polls of every guest topic, now only of the guest topics started from the own address (like the buttons of the posts)
* [FIXED] Guests (all are the same user) saw the uploads of all other guests in the attachment list of the editor, the list is empty for guests now
* [FIXED] Unapproved posts: approving an already approved post (another moderator, the button sent twice) counted the post again for the user and sent the notifications again
* [FIXED] Admin -> Boards: the board the forum runs on could be deleted (the context menu always had the delete), the forum was broken afterwards; the delete is not shown for the current board and refused
* [FIXED] Search: the number of results counted the hits the user can not see (forums without read access, not approved or deleted posts), the pager showed empty pages and a search in a hidden forum told the number of hits; all hits were formatted, now only the shown page
* [FIXED] Avatar: the uploaded avatar of a user without uploaded avatar failed with an error, every request (by anyone) wrote it to the event log; it is not found now without an error
* [FIXED] Admin -> Host Settings: an empty number field was saved as 0, and a page size could be 0 (e.g. 0 posts per page failed every topic page); an empty or invalid number keeps the setting now and the page sizes are at least 1
* [FIXED] Admin -> Groups: the administrators group could be deleted, then the board had no admins anymore (only the host admin); it is protected like the guest group now (also on the server)
* [FIXED] Suspension: the mail that the suspension ended was only sent when the user visited the forum before the hourly clean up task lifted the suspension; the task sends it too now, a mail error does not fail the page
* [FIXED] Security: The own e-mail address was changed at once without the password and without confirming the new address, with a taken over session the account could be taken over (change the e-mail, then reset the password); the password is needed now and the address is changed after the confirmation link sent to the new address was opened (an admin still changes it at once)
* [FIXED] Security: Changing the e-mail address (own or by an admin) did not end the other logins of the user and kept the open password reset links valid (the security stamp was not renewed)
* [FIXED] 21 of the 24 genders of the profile (e.g. "Agender", "Non-binary") had no text (they were shown as [GENDER.AGENDER] etc.)
* [FIXED] Register: after the account was created the password check script of the page failed with a JavaScript error (the fields are not shown anymore)
* [FIXED] The context menu script failed with a JavaScript error on pages with list rows without a context menu (e.g. Admin -> Languages and Task Manager)
* [FIXED] Build: the web projects (SQL Server, SQLite, PostgreSQL) still referenced Microsoft.Bcl.AsyncInterfaces 9.0.9, depending on the build order the bin folder got this version and the forum did not start (the binding redirect and YAF.Core use 10.0.13)
* [FIXED] The poll edit page failed with a parser error (the choice inputs got a second MaxLength attribute with the input limits of this version)
* [FIXED] The albums page of a user failed with a parser error (the edit button of the album list had the runat attribute twice)
* [FIXED] Nested quotes with a user name were rendered in the wrong order with swapped attributions
* [FIXED] A quote of a post that does not exist (anymore) showed "Posted by" with a link to the missing post, it shows "wrote" like a quote without post now
* [FIXED] Editing or quoting older HTML posts lost list items, kept formatting inside links as raw HTML, lost the type of notes and turned paragraph ends into flag emojis ([br])
* [FIXED] Listing the users of a role that does not exist caused an error, e.g. the moderator notification of a new post in a forum with a moderator group without role failed
* [FIXED] 18 translations had broken placeholders (e.g. "{0 comments", "{text", "{0} characters}") in Arabic, Finnish, French, Italian, Lithuanian, Polish, Portuguese, Romanian, Slovak and Turkish, showing these texts failed (e.g. the user name length messages of the registration in Polish, the activity texts in Arabic and Turkish); a unit test now checks the placeholders of all translations
* [FIXED] MemoryCache.GetOrSet failed with an error for value types (e.g. a number) that were not cached yet
* [FIXED] New banned user agents (added in the admin page or imported) were not blocked and imported spam words were not checked until the application restarted: inserting rows and deleting rows by a condition did not raise the repository events that clear the cached data
* [FIXED] Admin -> Banned IPs, e-mails and names: the ban date was stored in the time of the server but shown converted from UTC, it was off by the time zone of the server
* [FIXED] The text avatar (letters of the name) was cached by the browser for 30 days, after a display name change the old letters were shown; it is cached for one hour now
* [FIXED] Banned IPs: behind a reverse proxy the address of the proxy was checked instead of the client address (the address saved with the posts), the bans did not work; the client address of the forwarded header is only taken from trusted proxies
* [FIXED] Admin start page: "Approve all" approved and "Delete all" deleted also the disabled accounts (e.g. locked as inactive), which are not listed as not approved users; both only work on the listed users now
* [FIXED] Security: The search index task (it indexes the posts in bulk) still indexed the hidden content of the posts (hide, hide-reply, hide-thanks, ...), every user could find posts by it and see it in the highlighted part of the result; it uses the same index document as a single post now
* [FIXED] Search: a search with the search service that had just written to the index failed (the closed index writer was used), the index readers of earlier searches stayed open, and documents of older versions without flags were never found
* [FIXED] Security: The api of the forum (thanks, album titles and captions, multi quote, notifications, ...) had no protection against cross site requests, a form of another web site could call it with the login cookie of the user (e.g. in Firefox, which sends the cookie with such forms); only the json requests and the requests with an own header of the forum scripts are accepted now
* [FIXED] Private messages: opening a message marked it as read for all recipients, also when the sender opened the sent message and before the access check (any user could mark the messages of others as read); it also overwrote the state of the recipients with the flags of the message (a message deleted from the inbox or outbox came back, the message was archived). Only the message of the recipient is marked as read now
* [FIXED] Private messages: the first message of a conversation did not show the replies to it once the ids of the messages and the user messages differed (e.g. after a message to all users)
* [FIXED] Security: The attachment upload accepted the uploads of forms of other web sites with the login cookie of the user (cross site request), it only accepts the uploads of the upload script of the forum now
* [FIXED] The user card (hover card) and the BBCode list of the editor were cached by the browser 1000 times longer than the online status cache timeout (milliseconds were used as seconds, about 17 hours by default), the user card also in shared caches although it depends on the permissions of the viewer
* [FIXED] Security: The user list of the mentions (@name in the editor) was also served to guests and listed all users for an empty search; it is only for members now, starts with 3 characters, only searches the users of the board and returns 20 users at most
* [FIXED] Security: Every attachment could be opened with the image address of the resource handler and was then shown in the browser with its content type, an uploaded xml file (allowed by default) with scripts ran them in the forum (stored XSS); only images are shown in the page now (no svg), other files are downloaded, the browser must not guess the type (nosniff). A refused download is not counted anymore
* [FIXED] Security: Album images were sent with the content type of the upload (sent by the browser of the uploader, only text types were refused), an image file with the type xhtml or svg ran its scripts in the forum (stored XSS); other types than images are sent as png now
* [FIXED] The guest and admin users of a new board got the join and last visit date in the time of the server (all dates are stored in UTC), and the "popular topic" icon compared the time of the last post (UTC) with the time of the server
* [FIXED] The paged lists of the editor (attachments, album images) and of the notification menu accepted any page size and page number from the client: a negative value failed with an error, a huge page size loaded all rows; the page size is limited to 1 - 100 now
* [FIXED] The [hide-thanks=x] BBCode counted the thanks the reader gave instead of the thanks received (as the BBCode and its message describe), the hidden content was shown to users who just thanked often enough
* [FIXED] [hide-posts=] and [hide-thanks=] with an empty or too big number failed with an error and broke the topic page for every reader; an empty number is 0, a too big one hides the content from all users but the author and the admins
* [FIXED] [attach] and [albumimg] with an id that is a number but no whole number (e.g. 1.5, 1e3, (5) or a too big number) failed with an error and broke the topic page for every reader
* [FIXED] The team page (and the admin page access list) listed disabled and not approved admins
* [FIXED] Security: The return address of the login page (ReturnUrl) was followed after the login whatever it was, a link to the login of the forum could send the user to another site (open redirect, e.g. a fake login page); only addresses of the forum are followed now, the address is no longer html encoded (an address with several parameters was broken)
* [FIXED] Team page: the e-mail button of an admin who blocks e-mails was only shown to admins who are friends (not to all admins and all friends like for the moderators and the private messages)
* [FIXED] Active users (page and admin start page): the list failed with an error when a visitor was at the profile, albums or album of a user that does not exist (anymore, e.g. deleted while visited), the album location took an album id from the user id (any or no album, the page failed) and the own album was shown as the album of another user
* [FIXED] The [group-hide=role] BBCode showed the hidden content to the users with any other role and hid it from the members of the given roles, and [group-hide] without roles hid the content from all members (not only from guests); the content is shown to the members of one of the roles now (without roles to all members)
* [FIXED] Active users: Android phones were shown as Linux and iPods as iPhones (their user agents contain "Linux" and "iPhone OS")
* [FIXED] a number in the address that is too big for an int (e.g. ActiveUsers?v=2147483648) showed an error page
* [FIXED] pages with an unknown forum or topic in the address (e.g. Moderate/Forums, PostTopic, MoveMessage) showed an error page
* [FIXED] the reply page of an unknown topic showed an error page
* [FIXED] the delete page of an unknown message showed an error page
* [FIXED] the album page of an unknown album (or of an album of another user) showed an error page
* [FIXED] the [userlink] example of the BBCode help showed the address of YAF 1.x
* [FIXED] the gender list of the profile showed missing texts (the genders without a text are removed, a profile with one of them shows "other")
* [FIXED] missing help texts of the host settings (SPAM service, SSL) and of the user info of the admin edit user page
* [FIXED] Private messages: a message the recipient deleted disappeared from the outbox of the sender and a message the sender deleted from the outbox disappeared from the inbox of the recipient, the sender could not delete a sent message on the message page, and a message to all users was removed for all recipients when one recipient and the sender deleted it
* [FIXED] Private messages: export all exported only the messages of the current page and export selected could export other messages than the selected ones
* [FIXED] a click on the border of a delete button (not on its icon or text) deleted without the confirmation dialog
* [FIXED] the answer to a post report (private message to the reporter) showed the report text of any post to the moderators of any forum, now only to the moderators of the forum of the post
* [FIXED] Private messages: the mailbox of the recipient was full one message before the limit
* [FIXED] Profile: the region was not saved when the country was selected (or changed) at the same time
* [FIXED] Profile: countries without regions showed an empty region list
* [FIXED] Friends: a removed friend was still shown in the friend list (the approved request of the friend was listed as friendship)
* [FIXED] Members: the filter by number of posts ignored the selected comparison (equal, less or equal), it always used "more or equal"
* [FIXED] Members: a number of posts that is too big for a number showed an error page
* [FIXED] Security: the buttons of the forum (ThemeButton) did not use the event validation, a made up post could click a button that was not shown to the user (e.g. hidden for the user's rights or a turned off feature like the avatar upload)
* [FIXED] Avatar upload: an image file larger than the "Avatar size" setting was saved anyway (the warning was shown afterwards), and the profile upload did not check that the avatar upload is turned on; a too big file is not saved now
* [FIXED] Admin > Edit Medal: an empty, negative or too big sort order (0 - 255) of a user or role medal showed an error page
* [FIXED] Admin > Edit Medal: after opening the role dialog the page had a script error (the scripts of the hidden user dialog were added)
* [FIXED] Admin > Edit Board: a new board whose new admin could not be created (e.g. the name is taken) went back to the board list without a message (and without the board)
* [FIXED] Admin > Boards: the delete button was hidden for the second board of the list (with two boards a board could not be deleted)
* [FIXED] Posting (new topic, reply, quick reply): the message of the flood delay showed only the seconds part of the remaining time (e.g. 30 instead of 90 seconds with a delay over a minute)
* [FIXED] Admin > Edit User > Kill: banning the addresses of the user also banned the own address of the admin (e.g. a user of the same network), the admin was locked out of the forum
* [FIXED] Admin > Event Log / Spam Log: a date filter that is not a date was used as the smallest date (error page with SQL Server)
* [FIXED] Admin > Board Announcement and Admin > Edit User > Suspend: a huge duration showed an error page (date overflow) and a board announcement with 0 or less was saved already expired; the duration is limited to 1 unit - 100 years
* [FIXED] Identity: the user store returned no task for an external login without a user (the first login with a not yet linked login provider failed with an error)
* [FIXED] Identity: HasPasswordAsync of the user store returned the opposite (true for users without a password)
* [FIXED] Admin > Edit Medal: awarding a medal to a role that already has it failed with a database error, the settings are updated now
* [FIXED] Security: suspended users were only sent to the info page by the forum pages, but could still use the api (thank posts, vote, upload files, ...); the api and the file upload refuse their requests now
* [FIXED] Admin > Delete Forum: after the forum was deleted the page showed the "invalid" info page instead of going back to the forum list
* [FIXED] Admin > Delete Forum: after the forum was deleted the page showed the "invalid" info page instead of going back to the forum list
* [FIXED] Admin > Banned Emails/IPs/Names/User Agents and Spam Words: the pager of a search counted all entries instead of the found ones
* [FIXED] Admin > BBCodes, Replace Words and Spam Words: after a failed import the import dialog was not opened again (script error)
* [FIXED] Admin > BBCodes and Replace Words: the import button showed the text "Import List" of another page
* [FIXED] Admin > Page Access: an admin (not host admin) could not open any admin page, also not the granted ones (the access was checked with the generated class name of the page)
* [FIXED] Admin > Edit Medal: the user select of the dialog to give the medal to a user did not work (script error), no user could be selected
* [FIXED] Moderate > Forum: the dialog to add a moderator to a forum was available to moderators (hidden), the posted user and access mask were not checked
* [FIXED] Email Topic, Moderate > Reported Posts and Unapproved Posts: an unknown or missing topic/forum id caused a server error instead of the info page
* [FIXED] Admin > Test Data: the priority (sticky, announcement) of the generated topics was ignored
* [FIXED] Admin > Test Data: the topics of the messages tab were only loaded after another forum was chosen, no forum or topic caused an error
* [FIXED] Albums: the cover of an album without images (or an unknown cover) wrote an event log entry on every view instead of returning not found
* [FIXED] Attachments: an upload without the upload access was a server error instead of forbidden
* [FIXED] Attachments: the upload status showed the size 0 for an attachment saved in the database
* [FIXED] Admin > Forums: sorting the categories or forums by name only sorted the entries of the current page
* [FIXED] Admin > Edit Forum/Edit Category: a sort order above 32767 (or an invalid moderated post count) was a server error
* [FIXED] Admin: a too big number in the number fields (role/rank priority, minimum posts, prune days, board settings, bb code order, profile field length, user points) was a server error
* [FIXED] The form validation script failed (script error) when its button was not shown, e.g. on the page to restore a deleted post
* [FIXED] Private Messages: choosing a sort order of the field that was sorted already turned the order around (e.g. date descending sorted ascending)
* [FIXED] Login dialog: an account locked after 10 wrong passwords was locked for 60 minutes (the login page locks it for 15 minutes)
* [FIXED] Admin > Edit User > Kill: the suspend option only worked after the cache of the user expired
* [FIXED] New topic and reply of guests: the field for the name of the guest was never shown (all guests posted as Guest)
* [FIXED] move post: the own topic was compared with the message id (a post could be moved into its own topic)
* [FIXED] forum list: the names of the sub forums (and of forums without access) were not encoded
* [FIXED] XMPP page: error if the current user or the member had no XMPP address, members of other boards and guests were shown
* [FIXED] Edit settings: an e-mail address that is already in use showed "illegal e-mail address" instead of "already in use"
* [FIXED] Albums: changing an album title or image caption inline failed with an error when the text contained "<" followed by a letter (request validation of the api)
* [FIXED] Album page: the album title in the header was html encoded twice ("&" showed as "&amp;")
* [FIXED] Notification "topics I post to" (auto watch): a reply of the reply page did not watch the topic, and the quick reply watched it even when the member unchecked the watch option
* [FIXED] Moderate > Unapproved posts: approving the last waiting post of a forum went back to the moderation page before the watching users were notified (they got no notification), the approved / deleted message was not shown then
* [FIXED] Private message page: "Message was deleted" was never shown after deleting the message (the page redirects to the inbox)
* [FIXED] Admin > Forums > Copy: the copied forum got no access of the roles (the access was updated instead of created), it was not shown to anybody
* [FIXED] Admin > Edit Forum: the option "Hide if no access" had no effect (forums without read access were never listed); a forum without read access is listed with "(No Access)" now unless the option is set, new forums have it checked and the upgrade sets it for the existing forums (they stay hidden)
* [FIXED] Moderators: the users added to a forum with a moderator access mask (Moderate > Forum > Add user) were not listed as moderators (forum list, team page) and got no moderator notifications (reported posts, posts waiting for approval), only the moderators of groups
* [CHANGES] Suspending or deleting the own account needs the current password (accounts of external logins without a password are not asked)
* [FIXED] Event log: suspensions (by an admin or of the own account) were always logged, the setting "Allow log when users suspended or un-suspended" was only used for the removal of a suspension
* [FIXED] Admin > Groups: the roles of the provider without a group (e.g. of a deleted group) were never shown (the list was hidden before it was bound), they could not be added as a group or deleted
* [FIXED] Admin > Ranks: the start rank of the new users could be deleted when no user had it, then nobody could register (new text ADMIN_RANKS.MSG_START_RANK)
* [FIXED] Album page: after setting or removing the cover the buttons still showed the old cover ("Set as Cover") until the page was loaded again
* [FIXED] Admin > Delete Forum: "Move all topics" without a selected forum moved the topics to the forum -1 (they were lost), the new forum (sent by the client) could also be a forum of another board; a forum of the board is needed now
* [FIXED] Admin > Delete Forum: the name of the forum was shown as html in the header
* [FIXED] Admin > Edit Forum and Edit Category: the name of the forum or category was shown as html in the header
* [FIXED] Custom profile fields: the names of the fields (set by the admin) were shown as html in the labels of the register and edit profile pages and on the profile page
* [FIXED] Admin > Banned Names and Banned E-mails: the entries were shown as html; profile page: the names of the roles were shown as html
* [FIXED] Forum list: the description of the forums was shown as html (also in the title of the link, a quote broke the link)
* [FIXED] Report post: a report without a reason or with a too long reason failed with an error page (the post was missing after the post back), the access to the post (deleted, not approved posts) was only checked when the page was shown
* [FIXED] Links: the name of a forum or topic in the address was not cleaned, a forum name with characters like < & : showed an error page
* [FIXED] Edit profile: with the persian calendar the empty date of birth showed 1/01/02, saving the profile set the date of birth to 2022
* [FIXED] Event log, spam log: with the persian calendar the since date was 1/01/02 (read as 2022) and a value that is no date showed an error page
* [FIXED] Polls: the option to show the results only after the poll closes didn't work, the results of the running poll were shown (and the note was never shown)
* [FIXED] Admin > Edit User > Kill: the reason of the banned addresses was the text "Edits a user" (wrong text call) instead of the user, now a text with the name that fits into the column
* [FIXED] Registration: the mail to the admins about a registered spam bot had the subject [REGISTER.COMMON] (wrong text call)
* [FIXED] Active users: the location of the albums without a user used the tag ACTIVELOCATION as text (wrong text call)
* [FIXED] Register: the default value of a check field of the custom profile was ignored (the profile page used it)
* [FIXED] Active users: requests of a page that are no forum page (user card, resources, api) set the location of the user to the main page
* [FIXED] Attachments: the upload dialog stayed open when the upload ended while the dialog was still opening (fast uploads)
* [FIXED] Sitemap: the namespace and the order of the elements are the ones of the sitemap schema (port of #1636)
* [FIXED] Sitemap: the forums link to the topics of the forum (it was the topic with the id of the forum), the dates have the utc time zone
* [FIXED] Active users: the location of pages like the profile settings, the login or a new topic was shown as [ACTIVELOCATION.PAGE] (and logged as a missing translation)
* [FIXED] Profile: a javascript: address was accepted as Facebook profile and shown as link (stored XSS), stored home page or Facebook addresses that are no web addresses are not shown as links
* [FIXED] Install: every request of the install page (also on the installed forum, by anyone) wrapped the shared connection string provider of the forum again and kept the page in memory
* [FIXED] New boards created a "Registered" role instead of "Registered Users" (the member group), the upgrade renames an existing "Registered" role (or moves its members to "Registered Users") for all old versions
* [FIXED] Search: the tag search didn't find new topics (the posts were added to the search index without the tags, changed tags were not updated), posts waiting for approval were indexed without the tags and the description of the topic
* [FIXED] Search: the user and the tag filter without a search text only searched the tag, a name or tag with a space also found other users and tags
* [FIXED] Search: a failed search kept the loading dialog open and hid the results (also of the next searches)
* [FIXED] BBCode editor: "Remove format" changed the first occurrence of the selected text in the message (not the selection), "Outdent" removed other characters when the selection didn't start and end with the indent tags
* [FIXED] BBCode editor: a cancelled media dialog inserted [media]null[/media]
* [FIXED] BBCode editor: the paste button added the text at the end of the message instead of at the cursor
* [FIXED] BBCode editor: tags with a - (e.g. [hide-thanks=1]) were closed with the wrong tag ([/hide])
* [FIXED] BBCode editor mentions: selecting a user removed the typed letters from the first word that contained them (not after the @), a click on the avatar inserted "undefined", names with & # + were not found
* [FIXED] Upload dialog: the attachment list was loaded before the upload ended (the new attachment was missing), a refused upload (e.g. too large for the server) showed no error, the sizes of the selected files were wrong
* [FIXED] Context menu of posts: the menu was opened away from the click when a part of the post (e.g. bold text) was clicked, the long press on phones didn't move it to the pressed position
* [FIXED] Register: the password strength bar of a weak password kept the color and width of a stronger password typed before
* [FIXED] Wysiwyg editor: a refused or failed drag and drop upload left the upload placeholder in the editor

# YetAnotherForum.NET v3.2.16
* bug fixes

# YetAnotherForum.NET v3.2.15
* [GHSA-phc5-m6cm-5c9f] security fix

# YetAnotherForum.NET v3.2.14
* [FIXED] Legacy "Clear" password format lets you log in as anyone with any password
* [FIXED] Account lockout is recorded but never enforced
* [FIXED] Stored XSS via attachment filename
* [FIXED] Stored XSS via [url=...] javascript: scheme bypass using an embedded tab
* [FIXED] Private-message replies leak across users in broadcast threads
* [FIXED] IDOR on attachments
* [FIXED] Private message leak
* [FIXED] PM delete IDOR � no ownership check before deleting a UserPMessage by ID.
* [FIXED] Stored XSS via scheme bypass in bbcode url
* bug fixes

# YetAnotherForum.NET v3.2.13
* bug fixes

# YetAnotherForum.NET v3.2.12
* bug fixes

# YetAnotherForum.NET v3.2.11
* bug fixes

# YetAnotherForum.NET v3.2.10
* bug fixes

# YetAnotherForum.NET v3.2.9
* [NEW] added support for note bbcode
* [NEW] added host setting to set the enter mode for editor (line break)
* redesigned attachment upload/selection dialog
* bug fixes

# YetAnotherForum.NET v3.2.8
* [NEW] Board Setting to set the default page size
* [FIXED #1371] paste from clipboard and drag & drop in the SCEditor
* [CHANGES #1372] increase Interests field to 4000 characters 
* bug fixe

# YetAnotherForum.NET v3.2.7
* [FIXED] New Install
* bug fixes

# YetAnotherForum.NET v3.2.6
* [NEW] log user agent strings for Active users
* [NEW] added support for twitch bbcode embed
* [NEW #1187] reply via ctrl+enter
* [FIXED #1179] switching darkmode
* [FIXED] thanks info for guest
* [FIXED] search in dropdowns
* bug fixes

# YetAnotherForum.NET v3.2.5
* [CHANGES] changed quick reply button
* bug fixes

# YetAnotherForum.NET v3.2.4
* [NEW] Set theme mode via browser or via dropdown
* [FIXED] Load hovercard data only on show
* bug fixes

# YetAnotherForum.NET v3.2.3
* [NEW] New WYSIWYG SCEdtitor
* [CHANGES] updated help menu
* [CHANGES] improved saving of registry
* [CHANGES] removed legacy nntp support
* [FIXED] topics post stats
* [FIXED] send notifications only to approved and not deleted users
* [FIXED] Migrations from older versions
* bug fixes

# YetAnotherForum.NET v3.2.2
* [FIXED] Install wizard
* [FIXED] crawler detection
* [FIXED #1032] admin access to moderate page
* [FIXED] eventlog toggle button
* bug fixes

# YetAnotherForum.NET v3.2.1
* [FIXED] create poll button access
* [FIXED] disable register page
* [FIXED] Issue with AntiXsrfToken
* [FIXED] Install wizard
* bug fixes

# YetAnotherForum.NET v3.2.0
* [NEW] updated quote styling
* [CHANGES] upgraded to .NET Framework v4.8.1
* [CHANGES] hover cards now using bs popovers
* [CHANGES] Digest Email now uses email template
* [CHANGES] updated edit album title & album image caption UI
* [FIXED] Show PM Replies
* [FIXED] Sitemap urls
* removed jquery
* replaced all jquery plugins with vanilla JS
* bug fixes

# YetAnotherForum.NET v3.1.15
* [FIXED #941] Replacing the CKEditor with the (old) improved BBCode Editor
* [FIXED] Upgrade process
* [FIXED #785] Admin can now change user passwords
* [NEW] UserAgents can be banned
* Upgraded to jQuery 3.7.1
* bug fixes

# YetAnotherForum.NET v3.1.14
* [NEW] Added user setting for switching theme to light/dark mode
* [FIXED] Wildcards in Banned IP
* Upgraded to jQuery 3.7.0
* Upgraded to CKEditor 4.22.1
* bug fixes

# YetAnotherForum.NET v3.1.13
* bump to FontAwesome 6.3.0
* Upgraded to jQuery 3.6.4
* Upgraded to CKEditor 4.20.2
* [FIXED] Changing user email
* [FIXED] Cover Image for Albums
* bug fixes

# YetAnotherForum.NET v3.1.12
* [FIXED] Stored XSS in Signature

# YetAnotherForum.NET v3.1.11
* [FIXED] Stored XSS in Inbox (Send a private message)
* Updated Event log ui
* bug fixes

# YetAnotherForum.NET v3.1.10
* [FIXED] Image Gallery close button 
* [FIXED] Code block when quoting a post
* [FIXED] Add New Button on Replace Words and Profile Definitions Page
* [FIXED] Notifications on Admin Pages
* Upgraded to jQuery 3.6.3

# YetAnotherForum.NET v3.1.9
* [FIXED #813] custom profile checkboxes
* [FIXED #810] Save Board Email Address
* [FIXED #807] Enabled Browser based spell checking in the Editor
* [FIXED #806] wrong member count in Active User List
* [FIXED #805] Mark all Forums as Read
* [FIXED #803] empty p tags in bbcode list elements
* [FIXED] showing sticky topics at the top
* [NEW] Support for tables via table bbcodes
* bug fixes

# YetAnotherForum.NET v3.1.8
* [FIXED #761] Delete Board Announcement
* [FIXED #762] deleting posts with Reply
* Upgraded to Bootstrap 5.2.2
* Upgraded to CKEditor 4.20.0
* Bug fixes

# YetAnotherForum.NET v3.1.7
* Upgraded to Bootstrap 5.2.0
* Bug fixes

# YetAnotherForum.NET v3.1.6
* [NEW] Converted language files from xml to json
* [NEW] Auto translated language files via DeepL api and Google translate api
* Upgraded to CKEditor 4.19.0
* [FIXED] Migrating attachments from old dbs
* [FIXED #729] show duplicate topics
* [FIXED #740] delete all messages/topics
* [FIXED] soft message delete
* [FIXED] sending welcome message
* [FIXED #747] moving message
* [FIXED] mobile context menu
* [FIXED] report pm
* [FIXED] saving banned name
* [FIXED] user delete user account
* bug fixes

# YetAnotherForum.NET v3.1.5
* [NEW] Added a Setting to enable/disable Custom Context Menu in Posts
* bug fixes

# YetAnotherForum.NET v3.1.5
* bug fixes

# YetAnotherForum.NET v3.1.4
* [NEW] Active Flag for Categories to enable/disable a Category
* [NEW] Infinite Scrolling on Board Index if there are more then 20 Forums
* [NEW] Infinite Scrolling for all Forum Dropdowns
* [FIXED] New Installations
* [PERFORMANCE] removed various javascript libaries to server side rendering

# YetAnotherForum.NET v3.1.3
* Added new Audio BBCode (thanks to User daprose-dotcom)
* Upgraded to FontAwesome 6.1.1
* Upgraded to CKEditor 4.18.0
* [FIXED] Show user attachments page only if user has attachments and upload access
* [FIXED] wrong forums count in stats (When the board has no posts)
* Category names now have links to the Category
* [NEW] Default PanelState for the Category Collapse Button can be defined in the Board Settings
* [NEW] Added Forums & Categories to Board Stats on the admin index page
* [NEW] Added options to re-order Categories and/or Forums by Name ASC or DESC
* [FIXED] Wrong Background Color and missing border for select2 dropdowns
* [FIXED] Moderator Avatar on the team page
* [FIXED] Duplicates in Moderator List on the team page
* [FIXED] On the team page moderator forums are grouped by category
* Moved "Autosave" Notification in the Editor to the status bar
* bug fixes

# YetAnotherForum.NET v3.1.2
* bug fixes

# YetAnotherForum.NET v3.1.1
* [FIXED] Wrong Role Name after new Install
* [FIXED] saving topic tags

# YetAnotherForum.NET v3.1.0
* [NEW] Auto Upgrader
* [NEW] New Topics or Replies of Wach Forum/Topic appear in Notifications
* Upgraded to FontAwesome 6.0.0
* Attachments are now displayed in Search Results
* [FIXED] Border on Topic Tags Input
* [FIXED] Upgrading from old Versions (older then DB Version 30)
* [BREAKING] switched upload/download access from forum access masks to group access

# YetAnotherForum.NET v3.0.2
* [FIXED #658] Re-Added CTRL+Enter to submit post
* [FIXED #656] The UTC time represented when the offset is applied must be between year 0 and 10,000
* [FIXED] Not Approved users should not be able to log-in
* [NEW] Not Approved Users can re-send the Confirm Email 
* [FIXED] Not Approved users can be edited in the Admin Interface 
* Upgraded to CKEditor 4.17.1
* bug fixes

# YetAnotherForum.NET v3.0.1
* [FIXED #645] Send PM for regular users
* bug fixes
 
# YetAnotherForum.NET v3.0.0
* Minimum .NET Version v4.8
* Upgraded to Bootstrap 5.1.3
* [NEW] Added Support for MySQL
* [NEW] Added Support for SQLite
* [NEW] Added Support for PostgreSQL
* [NEW] Custom Profile Properties
* [NEW] CKEditor is now standard editor
* [NEW] Html Email Template
* [NEW] Standard Text Avatars
* Replaced obsolete Membership/Role/Profile Provider with ASP.NET Identity
* Automatic migration of all old attachments on upgrade
* Completed DAL changes

# YetAnotherForum.NET v2.3.1.15
* [NEW] Added Page Title template option
* [NEW] Added New Admin Page for managing Attachments
* [NEW] Added New Admin Page for managing Topic Tags
 
# YetAnotherForum.NET v2.3.1.14
* added board name to page title
* [FIXED] Add topic tag to new topic
* [FIXED] XSS attack attack on fileupload (thanks to User @sushiwushi)
* [FIXED] XSS on returnurl (thanks to User @sushiwushi)
* [FIXED] XSS in Hovercard (thanks to User @sushiwushi)

* # YetAnotherForum.NET v2.3.1.13
* [NEW] Added Board Setting for Default Access Mask when creating a new forum
* [FIXED] Deleting a Message with an Attachment
* [FIXED #603] subforums are not saved
* [FIXED] lock/unlock topic
* [FIXED] Back Button on Forget Password Page
* [FIXED] Dont Render Crawlers as Regular Users
* [FIXED] IP Address Check for IPv6
* Exclude Favicon inside a Portal (DNN)

# YetAnotherForum.NET v2.3.1.12
* Upgraded to Bootstrap 4.6.0
* [NEW] Success Message after Message Report
* Increased auto save Delay in CKEditor to 60 Seconds
* [FIXED] DNN Search

# YetAnotherForum.NET v2.3.1.11
* [FIXED] Admin User page
* [Fixed] publish solution

# YetAnotherForum.NET v2.3.1.10
* [FIXED] wrong lanuage code for hebrew
* [FIXED] version info
* [FIXED] youtube autoembed
* Install Membership Provider Scripts on Upgrade for Azure if needed
* Upgraded to Bootstrap 4.5.3

# YetAnotherForum.NET v2.3.1.09
* [NEW] added login failure logging
* [SECURITY FIX] for Private Messages
* [FIXED] duplicate topic title check
* [FIXED] Attachments inside PMs
* [FIXED #589] visiblity of profile
* [FIXED] Remove line break after code block
* [FIXED #588] creating of new medals
* FIXED] show info message after shrink db
* Removed Postback before logout dialog appears

# YetAnotherForum.NET v2.3.1.08
* Upgraded to Bootstrap 4.5.2
* [FIXED] Cookie Alert 
* [FIXED] Dropdowns for small devices
* [FIXED] Attachments

# YetAnotherForum.NET v2.3.1.07
* Upgraded to jQuery 3.5.1
* Upgraded to Bootstrap 4.5.0
* [NEW] user attachments can be managed
* [FIXED] font size in quotes
* [FIXED] Pruning of private messages
* [FIXED #569] Instagram BB Code
* [FIXED] Links to Moved topics
* [FIXED #580] wrong DateTime format for Sitemap Urls
* [FIXED #579] Clear cache on user delete

# YetAnotherForum.NET v2.3.1.06
* [FIXED] Emoji Button in CKEditor
* Upgraded to CKEditor 4.14.0
* Bug fixes
 

# YetAnotherForum.NET v2.3.1.05
* [FIXED] sending watch emails + added erro handling
* [FIXED] MultiQuote Button
* Bug fixes


# YetAnotherForum.NET v2.3.1.04
* Avatars are now visible for posts on mobile devices 
* Removed spacing from Quotes
* [FIXED] Display Date Times in Posts
* [FIXED] dont send email notifications after edit post
* Better handling of mass emails


# YetAnotherForum.NET v2.3.1.03
* [NEW #549] Admin option to restore or permanently delete old topics that are deleted
* Language for guests is now based on current browser Language
* Bug fixes


# YetAnotherForum.NET v2.3.1.02
* [FIXED #541] Create Poll
* [FIXED #539] Admin Groups & Ranks Page
* [FIXED] Topics & Post count in Forum List 


# YetAnotherForum.NET v2.3.1.01
* [FIXED] YAF Upgrade Message
* [FIXED] Hide RSS Feed dropdown if rss & atom feeds are disabled


* # YetAnotherForum.NET v2.3.1.00
* [NEW] Sitemap.xml file with all Forums
* [NEW #240] Topic Tags
* [NEW #53] Option to lock In-Active Users
* [NEW #216] Report Private Messages
* [NEW #283] Global Board Announcement
* [NEW #495] send all emails in html format witch forum layout
* [NEW] layout for quote messages 
* [NEW #477] Member based Post Moderating
* [NEW] Context menus for admin pages (open with right click)
* [CHANGES] Moved Forum Icon Legend in to a popover
* [CHANGES] Upgraded to Bootstrap 4.4.1
* [FIXED #249] Watch Topics/Forum Emails are not send in user language 

# YetAnotherForum.NET v2.3.0.07
* [FIXED #528] Topics view
* [FIXED] csv user import commas inside quotes


# YetAnotherForum.NET v2.3.0.06
* Bug fixes

# YetAnotherForum.NET v2.3.0.05
* Bug fixes

# YetAnotherForum.NET v2.3.0.04
* [FIXED] selecting forum image
* [FIXED #501] error after edit moderated post
* [FIXED] sending multiple digest mails
* [FIXED] deleting role
* [FIXED] Similar Topics


# YetAnotherForum.NET v2.3.0.03
* [FIXED #492] relative time tooltips
* [FIXED] deleting of private messages
* [FIXED #494] Add as friend button on profile page
* [FIXED #497] saving forum & category
* [FIXED #499] saving group
* [FIXED #498] removed page refresh on the postmessage page
* [FIXED #500] error on moving topic
* [FIXED] topic urls


# YetAnotherForum.NET v2.3.0.02
* [FIXED] Send Email to Admins on new User Register
* [FIXED] Search Function when Board has no Messages
* [FIXED] Board Delete function
* [FIXED #490] Duplicate Editor Module Id
* [FIXED] Saving Board logo
* [FIXED] forum statistics when active discussion is disabled
* [FIXED #488] Multi Quote Function
* [CHANGES] Spam & Event Log Options has been moved to a filter drop down 
* [CHANGES] Empty Tabs on My Friends page show info message

 
* # YetAnotherForum.NET v2.3.0.01
## Fixed Issues:
* [FIXED] Send Email to Admins on new User Register
* [FIXED] Search Function when Board has no Messages


# YetAnotherForum.NET v2.3.0.0

## New Features:
* [NEW] UI Based on Bootstrap 4
* [NEW] 22 Bootstrap Themes
* [NEW] Added Dropdown on the moderate page to move multiple topics
* [NEW #375] indication in the menu if post needs moderation
* [NEW #365] now you can archive pm's from the outbox
* [NEW #367] Added Badge Topic Starter Badge
* [NEW #379] Mark Message as Answer
* [NEW] Old GIF Emoticons have been replaced by Unicode Emoji
* [NEW #285] Rewritten Search Engine based on Lucene.NET
* [NEW #92] Show similar topic titles
* [NEW #89] Added Buton "Get Location from IP Address" to Retrieve the Country & City from the IP Address
* [NEW #107] Added Button "Watch all Forums"
* [NEW #258] Anti Spam statistics
* [NEW #256] automatically save message draft and also added save button
* [NEW #286] Mentions of users via @Username
* [NEW #287] Onsite Notification for Quoted Posts, Mentions and received Thanks
* [NEW #457] Board Logo can be set in the Board Settings
* Attachments can be uploaded by Drag & Drop in the Editor

## Fixed Issues:
* Fixed Unicode Urls


# YetAnotherForum.NET v2.2.4.20
## Fixed Issues:
* [FIXED] Exclude topics and forum page from noindex


# YetAnotherForum.NET v2.2.4.19
## Fixed Issues:
* [FIXED] Attachments Upload on Private Message

# YetAnotherForum.NET v2.2.4.18
## New Features:
* Upgraded to CKEditor 4.12.1

## Fixed Issues:
* Fixed issue with display of current YAF Version


# YetAnotherForum.NET v2.2.4.17
## New Features:
* You can now use relative urls for remote forum urls

## Fixed Issues:
* Image attachment thumbnails are now always max 200 x 200

# YetAnotherForum.NET v2.2.4.16
## New Features:
* Added Setting to enable/disable cookie consent popup

## Fixed Issues:
* updated twitter bbcode extension
* fixed issue with code blocks on mobile devices
* improved "message_move" and "forum_updatelastpost" performance
* [FIXED] XSS Issue

# YetAnotherForum.NET v2.2.4.15
## New Features:
* Added Instagram BBCode

## Fixed Issues:
* [FIXED] Issue when search box is empty
* updated vimeo bb code extension
* [FIXED] pager on album images selector
* [FIXED] emaildigest
* [FIXED #413] shows username instead of diplay name of deleted user
* Posts Pages with querystring "m" now contains noindex tag
* [FIXED] unread topics

# YetAnotherForum.NET v2.2.4.14
## Fixed Issues:
* [FIXED] Attachments Upload on Private Message
* [FIXED] horizontal scrollbar
* Remove non-breaking spaces from Thanks List
* [FIXED #400] using default prism.js theme
* [FIXED] ceebox script for jquery 3.x


# YetAnotherForum.NET v2.2.4.13
## New Features:

* [NEW] Send Email to user on role (un)assignment
* [NEW] Added GDPR Cookie Consent Check and Page
* Updated the Rule and Privacy Policy with GDPR Info

## Fixed Issues:
* [FIXED] not working attachments upload
* [FIXED] yafeditor script was not automatically minified
* [FIXED] Send Email to User
* [FIXED #402] correctly display local datetime
* Updated recommended web.configs


# YetAnotherForum.NET v2.2.4.12

## Fixed Issues:
* Editor Dropdown with album images now uses sql paging

# YetAnotherForum.NET v2.2.4.11

## Fixed Issues:
* [NEW #392] Security Question & Answer can be changed now


# YetAnotherForum.NET v2.2.4.10

## Fixed Issues:
* [FIXED #394]  Timezone was not correctly loaded on the Edit Profile Page


# YetAnotherForum.NET v2.2.4.9

## Fixed Issues:
* [FIXED] Admin Edit User
* [FIXED] Admin Create New User Page


# YetAnotherForum.NET v2.2.4.8

## Fixed Issues:
* [FIXED] Issue Registering New User
* [FIXED] Database Ugrade Issue when Fulltext is enabled


# YetAnotherForum.NET v2.2.4.7

## Fixed Issues:
* [FIXED #387] Stored XSS via file upload
* [FIXED #386] Hover Card Layout Issue


# YetAnotherForum.NET v2.2.4.6

## Fixed Issues:
* [FIXED] always use forum email as sender address


# YetAnotherForum.NET v2.2.4.5

## Fixed Issues:
* [FIXED #380] DB User Read Tracking without Session tracking
* [FIXED #377] deleting of a banned ip address
* [FIXED] handling of urls with parenthesis
* [FIXED] attachments control was visible when uploads are disabled
* [FIXED] handling of old attachments
* [FIXED] ignore ThreadAbortExceptions when adding a album image
* Extended Logging


# YetAnotherForum.NET v2.2.4.4

## Fixed Issues:
* [FIXED] Remote Avatars
* Removed Editor overriding when using a Mobile device
* Improved BBCode <-> HTML Code Converter


# YetAnotherForum.NET v2.2.4

## New Features:

* [NEW] Impoved spam detection now you can define how many urls are allowed inside a message before flagged a spam
* [NEW] Sitemap Provider for DNN Platform
* [NEW] Redirect Forum Remote URL to new Window
* [NEW #353] Added Spam Check when sending PM's
* [NEW #341] IP lookup also in the banned IP section


## Fixed Issues:

* [FIXED #329] check box to enable topic watching and receive notification in quick reply form
* [FIXED] Unable to Cast to object error during install.
* [FIXED] when converting from html to bbcode preserve paragraphs
* [FIXED] unable to cast object issue
* [FIXED #334] Error on Ban User Page when there is no IP Address
* [FIXED] user style cache was not cleared after changing Rank/Group
* [FIXED] added a check if email address is provided when connect via Facebook
* [FIXED #338] user was not deleted when have attachments
* [FIXED #337] similar topics shows topics with no posts
* [FIXED #342] url encode values when rewriting querystring
* [FIXED] admins are not listed as mods and don't receive mod emails
* [FIXED] board_poststats SP which do not delete readtracking before trying to delete removed topics
* Added Canonical Meta Tag Module
* [FIXED] issue with url search when use the word install or error
* [FIXED] little issue with the finish language
* [FIXED] updated SSO Facebook API to version 2.9
* [FIXED] Issue with IP v6 Addresses
* [FIXED #357] Quoting when user name contains html code


### Full Change log here:
https://github.com/YAFNET/YAFNET/commits/master



# YetAnotherForum.NET v2.2.3

## New Features:

* 

## Fixed Issues:

* [FIXED #300](https://github.com/YAFNET/YAFNET/issues/300) Warning message for duplicate Smiley Codes
* [FIXED] Issue with password check on the Register page
* [FIXED] Back Button on the Profile Modify Avatar page
* [FIXED] Host Setting for the Visibility of the Retweet Button was ignored
* [FIXED] Notification for all posts on all topics
* [FIXED] Register Page
* [FIXED #310] Attachment Render Error
* Moderating of users is now limited to Admin/Host/ and Mini admin. Toavoid security issues.
* tiny fix for the swedish language file
* [FIXED] Shoutbox was not corretly disabled when using the mobile theme
* Upgrades JS Libaries
* Use Mobile Theme option is now always available
* [FIXED] an Issue with the Preview function when using CKEditor
* [FIXED #316] XSS Prevention for the login page
* [FIXED #269] Thanks Button is disabled now when post is deleted
* [FIXED] Moderate Pages where visible for all Users
* [FIXED] Team Page now only lists moderators from the current Board
* All boards are now upgraded on a Upgrade
* [FIXED] Attachments in Multi Board installations
* [FIXED] issue with Attachments with the same name override old attachments
* [FIXED] When creating a new Board the BBCode Extensions and other are correctly installed


### Full Change log here:
https://github.com/YAFNET/YAFNET/commits/master


# YetAnotherForum.NET v2.2.2

## New Features:

* [NEW #204](https://github.com/YAFNET/YAFNET/issues/204): enhancements to the suspension feature
* [NEW] Image Attachments & Album images are now opening in modal window in editor preview pane
* [NEW] Added Search Function to Admin Banned Email/IP/Name Pages
* [NEW] Added new Password strength check to the Register Page
* [NEW] Image Attachments & Album images are now opening in modal window in editor preview pane
* [NEW] after new attachment upload list with "current attachments" is autom. updated
* [NEW] CKEditor now has the same keystrokes as the standard YAF Editor
* Banned IP/Email/Names Admin Pages now are sorted by newest first

## Fixed Issues:

* [FIXED #282](https://github.com/YAFNET/YAFNET/issues/290) Code Highlighting on the post message page inside the last posts
* [FIXED #282](https://github.com/YAFNET/YAFNET/issues/282) Attachment images dimensions where not correctly set
* [FIXED #276](https://github.com/YAFNET/YAFNET/issues/276) Banned IP/Email/Names now are sorted by newest first
* [FIXED #275](https://github.com/YAFNET/YAFNET/issues/275) wrong label text
* [FIXED #277](https://github.com/YAFNET/YAFNET/issues/277) Search form exception
* [FIXED #272](https://github.com/YAFNET/YAFNET/issues/272) Notification sending and board name was not used in all forum emails
* [FIXED] Topic Name where not correctly encoded on the Similar topics control
* [FIXED] Issue with install scripts in case sensitive data bases
* [FIXED] Fixed Caching issues
* [FIXED] Wrong label text on the Add/Edit Album Page
* [FIXED] Issue where New User Email Notification was send after the user was automatically deleted by the spam check system
* [FIXED] Issue with saving timezone
* [FIXED] Provider Scripts where not updated on a Upgrade
* [FIXED] Re-Added VB language for the code Highlighter
* IMG bbcode tags can now handle images from google shared photos


### Full Change log here:
https://github.com/YAFNET/YAFNET/commits/master

# YetAnotherForum.NET v2.2.1

## New Features:

* [NEW #217](https://github.com/YAFNET/YAFNET/issues/239): Selected Quote of Messages
* User online status icon on the profile page now indicates when user is suspended
* [NEW #239](https://github.com/YAFNET/YAFNET/issues/239): Multiple image attachments are now grouped as ceebox gallery
* SQL scripts are not splitted in install/upgrade for faster install/upgrade
* Admin Users page now shows if user is suspended and until which date
* On the Admin Users page you can now filter by suspended users to show only suspended users
* Admin Users Page now shows an Twitter/Facebook/Google icon if the users is logged in via that SSO Service
* It is now possible to select multiple attachments for deleting
* New Bootstraped Error Page

## Fixed Issues:
* [FIXED #269](https://github.com/YAFNET/YAFNET/issues/269) Some buttons where visible when post is soft deleted
* [FIXED #268](https://github.com/YAFNET/YAFNET/issues/268) If current culture is RTL page automatically switches to RTL mode
* [FIXED #265](https://github.com/YAFNET/YAFNET/issues/265) Event/Spam Log Date Time is now displayed in user time
* [FIXED #262](https://github.com/YAFNET/YAFNET/issues/262) Pagination on search after navigating back to the search results 
* [FIXED #261](https://github.com/YAFNET/YAFNET/issues/261) Change Password page Enter key and Submit event 
* [FIXED #248](https://github.com/YAFNET/YAFNET/issues/248) issue with access rights checking
* [FIXED #250](https://github.com/YAFNET/YAFNET/issues/250) File Attach Button in the Standard Editor was not rendered after postback
* [FIXED #247](https://github.com/YAFNET/YAFNET/issues/247): Notification on all posts and topics without read access check
* [FIXED #244](https://github.com/YAFNET/YAFNET/issues/244): Fixed not Working Upload Dialog in editors other then the Standard BB Code Editor
* [FIXED #243](https://github.com/YAFNET/YAFNET/issues/243): a few tweaks to the attachments upload dialog
* [FIXED] tinyMCE is now longer included by default because of license incompatibility
* [FIXED] dateTime Issue with the Most Recent users feature
* [FIXED] Exception caused by bots on the posts page
* [FIXED] duplicate loading of the jQuery-UI theme CSS
* [FIXED] Issue with reCaptcha on the register page
* [FIXED] timeAgo loading Script
* [FIXED] Wrong Encoding in some places
* [FIXED] Issue with Unicode Chars from the Quick Search
* [FIXED] emails inside BBCode Code tags
* [FIXED] not working confirm dialogs on some Delete Buttons
* [FIXED] User messages where not deleted on user delete and ban
* Removed not working report message to Akismet
* Attachments can now dropped anywhere inside the upload dialog
* Better error descriptions for SSO (Facebook,Google,Twitter)
* Attachment lists are now loaded paged via AJAX to avoid long loading times

### Full Change log here:
https://github.com/YAFNET/YAFNET/commits/master

# YetAnotherForum.NET v2.2.0

## New Features:

* [#18](https://github.com/YAFNET/YAFNET/issues/18): Added Sorting/Paging for Active Users Page 
* [#18](https://github.com/YAFNET/YAFNET/issues/18): Added Sorting/Paging for Active Users and Unverified Users on the Admin Page
* [#229](https://github.com/YAFNET/YAFNET/issues/229): Topics List on the MoveMessage Page are now loaded paged via ajax
* [#191](https://github.com/YAFNET/YAFNET/issues/191): YAF.NET is now compatible with Azure
* [#112](https://github.com/YAFNET/YAFNET/issues/112): Intuitive Posting of Photos
* [#230](https://github.com/YAFNET/YAFNET/issues/230): Thousand Separator in Active Users
* [#198](https://github.com/YAFNET/YAFNET/issues/198): Display of user's medal in his profile
* [#196](https://github.com/YAFNET/YAFNET/issues/196): Spam email address import needs additional check
* [#181](https://github.com/YAFNET/YAFNET/issues/181): Restore Previous Message Button on the Message History Page
* [#168](https://github.com/YAFNET/YAFNET/issues/168): added Ability to send replies with Ctrl-Enter
* [#163](https://github.com/YAFNET/YAFNET/issues/163): Add a "resend confirmation email" functionality
* [#158](https://github.com/YAFNET/YAFNET/issues/158): Optional Connect Message is now shown after the first message
* [#154](https://github.com/YAFNET/YAFNET/issues/154): added new spam event log page to the spam protection section of the admin area
* [#146](https://github.com/YAFNET/YAFNET/issues/146): SEO improvements for meta title,description,keywords
* [#133](https://github.com/YAFNET/YAFNET/issues/133): forum description is now optional
* [#129](https://github.com/YAFNET/YAFNET/issues/154): number of shown sub forum can be defined in the host settings
* [#123](https://github.com/YAFNET/YAFNET/issues/123): Save Avatars in Physical folder
* [#105](https://github.com/YAFNET/YAFNET/issues/105): Automatic YouTube link recognition
* [#103](https://github.com/YAFNET/YAFNET/issues/103): Welcome mail to new members upon successfully verified registration
* [#102](https://github.com/YAFNET/YAFNET/issues/102): Display similar threads and topics
* [#100](https://github.com/YAFNET/YAFNET/issues/100): View topic started by xxxx" instead of just "View topic" in Active Discussions list
* added new event log filter for "detected a banned ip"
* added ability to search for post titles only
* existing BBCode extensions can now be upgraded during an upgrade
* moved to no Captcha reCAPTCHA
* Re-designed install wizard
* CSS Files are now combined
* JS Files are now combined
* Switched from syntax highlighter to Prism.js

##Fixed Issues:
* [#215](https://github.com/YAFNET/YAFNET/issues/215): added missing Board Name to mass emails
* [#214](https://github.com/YAFNET/YAFNET/issues/214): added missing {databaseOwner}
* [#209](https://github.com/YAFNET/YAFNET/issues/209): Fixed group name parameter length to match the length of database field
* [#202](https://github.com/YAFNET/YAFNET/issues/202): Spam check now also checks for google/facebook accounts
* [#196](https://github.com/YAFNET/YAFNET/issues/196): added check if import email address is an email
* [#195](https://github.com/YAFNET/YAFNET/issues/195): Unapproved Posts go to RSS
* [#182](https://github.com/YAFNET/YAFNET/issues/182): twitter hover card not working
* [#180](https://github.com/YAFNET/YAFNET/issues/180): rss fixes
* [#179](https://github.com/YAFNET/YAFNET/issues/179): Multiple email notifications on the same event
* [#173](https://github.com/YAFNET/YAFNET/issues/173): "kill user" fails for users with no IP
* [#172](https://github.com/YAFNET/YAFNET/issues/172): Country list not sorted by country name
* [#170](https://github.com/YAFNET/YAFNET/issues/170): updated time zone names for Russian cities
* [#169](https://github.com/YAFNET/YAFNET/issues/169): Focus on text controls for search
* [#165](https://github.com/YAFNET/YAFNET/issues/165): deleting a topic
* [#161](https://github.com/YAFNET/YAFNET/issues/161): Country list null object in Event Log
* [#157](https://github.com/YAFNET/YAFNET/issues/157): Img tag links get extra // in IE
* [#155](https://github.com/YAFNET/YAFNET/issues/155): fix for banned ip when banned ip is "::1"
* [#152](https://github.com/YAFNET/YAFNET/issues/152): Cannot log out of Moderator from IE11
* [#148](https://github.com/YAFNET/YAFNET/issues/148): Tweaked the Meta Content
* [#78](https://github.com/YAFNET/YAFNET/issues/78): Editing Medal's throws error and logs me out
* fixed nvarchar length in role name parameters
* fixed page title set on the popup page
* removed not working spell button
* fixed issue with the postid anchor
* timeago loading issue fixed
* Security fix rss topic feeds showed wrong forum topics
* Register link on the login page now goes to the roles page if enabled
* new index to increase sql performance
* Fixed message converting when user quotes a html message with an bbcode editor
* Security XSS Preventing Fixes
* fixed an issue where the user was automatically logged out when the logout url was used inside an img bbcode
* fixed some exceptions caused by spam bots
* Posts in Forum RSS Feed are now correctly sorted
* Wrong email template for Message Approval Mail

###Full Change log here:
https://github.com/YAFNET/YAFNET/commits/master
