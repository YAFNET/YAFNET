YetAnotherForum.NET Changelog
====================

# YetAnotherForum.NET v3.2.24
* [CHANGES] For developers: the js and css files are built with a node script (build.js) instead of Grunt, like in YAF.NET 4.x; "npm run build" stays the same, the other Grunt tasks are npm scripts with the same name now (e.g. "npm run updateBootstrap"). Run "npm install" once
* [CHANGES] The README shows screenshots of YAF.NET 3.x instead of 4.x; they are created with "npm run updateScreenshots"

# YetAnotherForum.NET v3.2.23
* [CHANGES] The seven old files in the folder App_Browsers were replaced by one small file (yaf.browser), the old ones can be deleted on an upgrade. The names of the search engines and bots in the active users list come from the user agent now (e.g. "bingbot 2.0" or "GPTBot 1.3" instead of "Chrome 143.0" or "Mozilla 0.0")
* [FIXED] Active users: Edge and Opera were shown as Chrome, and a visitor could be shown with the browser version of another visitor. For the version add `<browserCaps userAgentCacheKeyLength="512" />` to the `<system.web>` section of an existing web.config (see recommended.web.config)
* [CHANGES] The example of a BB code module (ExampleBBCodeModule) was removed, the wiki page "BBCode Extensions" explains how to write a BB code extension with and without a module
* [CHANGES] For developers: types and members nothing in the forum used were removed: SimpleEvent, SettingsPropertyColumn, ViewStateExtensions, INavigatablePage, IAuthBase, IObjectStore.CountOf, StreamExtensions.AsString, and IDbAccess.BeginTransaction and CreateConnection (CreateConnectionOpen stays)
* [CHANGES] Event log: a warning is logged if the number or the positions of the posts of a topic could not be updated after a post was deleted or restored (these errors were hidden)
* [CHANGES] Exceptions are no longer used for expected cases (e.g. an unknown page size, a quote of a deleted post, a wrong value in a cookie or the first category), they are checked instead
* [FIXED] Upgrade from YAF.NET 2.x, 3.0.0 and 3.0.1: the users with the old option "daylight saving time" (on by default in the registration of 2.x) were shown as disabled after the upgrade and were missing in the members list; the upgrade removes the old flag now. In a forum that was already upgraded these users are enabled again, the users that are really disabled stay disabled
* [FIXED] Upgrade from YAF.NET 3.0.0 - 3.1.2 (SQLite): the upgrade stopped with "index idx_topictag_topicid already exists" (migration 84) or "SQLite can't change a column of an existing table" (migration 86); the table of the topic tags is created again with its rows, a tag that is there twice for a topic is kept once, and the text columns stay as they are (SQLite does not limit their length)
* [FIXED] Upgrade from older 3.x versions: the old column DarkMode of the users was only removed on SQL Server, now on all databases
* [FIXED] Upgrade from YAF.NET 3.0.0 - 3.1.1: the upgrade stopped with "Object reference not set to an instance of an object" if the forum had a login without a forum user (or a user of another board); such a user of another board without roles gets the roles of its own board now
* [FIXED] Upgrade from YAF.NET 0.9.9 - 1.9.1 (SQL Server): the upgrade stopped with "Cannot find the object yaf_prov_Profile" (these versions have no membership provider), "Unrecognized Guid format" or "Invalid column name 'Points'"; an upgrade that had stopped can be continued. From 0.9.9 also the approved users and host admins, the administrator group and the locked topics are kept (they were columns of their own), the posts are no longer marked as deleted and reported, and a setting can be longer than 400 characters. The users get a new password with "Forgot password"
* [FIXED] Admin > Database Maintenance: "Shrink" showed the id of the database in front of the message (SQL Server, e.g. "5 Shrink operation was Successful"), and an error if the size of the database could not be read afterwards
* [FIXED] Admin > Database Maintenance: the index statistics showed "Not Supported" if the database returned an error, e.g. when the database user is not allowed to read them; the error message is shown now (without the stack trace)
* [FIXED] Install: a missing or empty connection string failed with an error 500 instead of showing the install wizard, and a wrong connection string (e.g. an unknown option) failed on every page; the error page shows the reason now
* [FIXED] Error page: if the database could not be opened, "Try Again" failed with an error 500; the connection is checked again now
* [FIXED] Search: BB codes were shown as text in the results if a found word was also the name or a value of the BB code (e.g. a search for "quote", "list" or "red"), and in long posts that were cut inside of a BB code; the code blocks in the results have the colors and line numbers now
* [FIXED] Search: while another request or the search index task wrote the index, a post was not added to the search, and editing or deleting it failed with the error "write.lock is being used by another process"; the change waits (at most 10 seconds) until the other one is done now
* [FIXED] Search: if the search index could not be written (e.g. the folder is not writable), editing and deleting a post and deleting a topic showed an error although it was saved, and the last post of the topic and the forum was not updated; the error is in the event log now
* [FIXED] Search: an update of the search index that failed (e.g. the disk was full, the folder was not writable or the database was not available) was saved as done, the posts were missing in the search; it is done again after 10 minutes now, and a full disk is an error in the event log
* [FIXED] Search: a missing or damaged search index (e.g. after a crash of the server or a full disk) stayed that way, the search found nothing and the forced update in Admin > Host Settings could not repair a damaged index; the index is created again from all posts now
* [FIXED] Security: the message for the next page (e.g. "Your password was changed" or "User ... Killed!") was kept in one list for the whole board, it was shown to whoever opened a page first (also a guest) and not to the user it was for; it is kept in the session of the user now
* [FIXED] If there was more than one message for a page (e.g. an error and the result of an action), only the first one was shown, now all of them are shown
* [FIXED] Admin > Edit User > Kill User: if a post of the user had no IP address (e.g. an imported post), an empty address was reported to StopForumSpam.com instead of the address of the other posts, and the list of the addresses had an empty link; the addresses were listed twice after the user was suspended
* [FIXED] Admin > Edit User > Kill User: if StopForumSpam.com refused the report (e.g. a wrong API key), or could not be reached while the user was deleted, the admin was not told that the report failed
* [FIXED] Help: the search also found the topics that only have the word in an html tag (e.g. "strong" or "href"), only the text is searched now
* [FIXED] Security: attachments, their previews and the feeds were sent with "Cache-Control: public" although the access of the user is checked; a proxy or CDN between the forum and the users could store them and send them to users without access. They are "private" now
* [FIXED] A form failed with "Validation of Anti -XSRF token failed" and the text was lost, if any user saved the profile (or an admin a user, or reset the cache) after the form was opened, also after a restart of the application; the token was kept in the cache of the board, it is part of the form now
* [FIXED] Dates and numbers: the culture of a user (e.g. English (United Kingdom)) was ignored, or the culture of the first visitor after a restart was used for all users with the same language; every user gets the own culture now, or the culture of the board
* [FIXED] Posts: the images of all posts were one gallery in the lightbox (the id of the first shown post was kept for all posts), and no image opened in the lightbox if a text without a post (e.g. a preview or a signature) was shown first after a restart
* [FIXED] Admin > Host Settings: the maximum height of the images in posts, "Open links in a new window" and the enter mode of the editor were only used after a restart of the application
* [FIXED] BBCode Extensions: "inner" or a duplicate name in the variables of a module was an error on every page with the code; a module class that does not exist (e.g. of a removed extension) or an invalid search expression was still an error in the posts and signatures, the code is skipped now
* [FIXED] Admin > Forums: if a forum was added to an empty category while the list was open, "Delete" deleted the category and the forum was lost in the lists (SQLite) or showed an error (the other databases), now the message that the category still has a forum
* [FIXED] Albums: the placeholder of an empty title or caption (e.g. "Titel hinzufügen") was saved as the title if it was typed in again or only a space was added, in the languages where the text has an umlaut or an accent (e.g. German, French, Spanish)
* [FIXED] Edit Profile and Admin > Edit User > Profile: "Get location" failed with an error 500 if the IP locator service could not be reached or does not know the address, the page is shown without a change now
* [FIXED] URL rewriting: additional parameters in the address of a forum, topic, post, category or profile (e.g. "/posts/t5-name?x=1") were lost, on the other pages of a forum the first one had the wrong name ("?x"); a changed UrlRewriter.config needs the new rules
* [FIXED] URL rewriting: own rules in the UrlRewriter.config with a range of IP addresses (address="10.0.0.*" or "10.0.0.0-10.0.0.255") never matched
* [FIXED] URL rewriting: the functions base64 and base64decode of own rules in the UrlRewriter.config were swapped
* [FIXED] URL rewriting: a function in an own rule (e.g. "${lower($1)}") was an error on the page if its value is empty
* [FIXED] Moderating: the reported posts page was an error if the user who resolved an older report of the post was deleted
* [FIXED] Edit signature: the preview was an error if the signature has an album image or an attached image
* [FIXED] Page numbers: an address with the page 0 or a negative page was used as it is, now the first page is shown
* [FIXED] Mentioned users: the own name was not highlighted in the posts
* [FIXED] Suspended users: the end of the suspension in the tooltip of the user icon was not in the time zone and date format of the reader
* [FIXED] The footer showed "Under DNN" in mojoPortal
* [FIXED] BBCode editor: the toolbar buttons of the custom BB codes had the name of the code as invalid html attribute
* [FIXED] Buttons with an icon only had a closing tag too much
* [FIXED] User names with html characters were shown as html in the popovers (last post, moderators, thanks)
* [FIXED] Attachments and images in posts were always sent again by the server, the copy in the cache of the browser was never used
* [FIXED] Photos of phones lay on their side after the upload if they were made smaller, very flat images could not be made smaller
* [FIXED] Admin start page under DNN and mojoPortal: "Delete all" for the not approved users also deleted the locked accounts
* [FIXED] Editor: the images of albums were not shown in the editor if the forum is not in the root folder of the website (e.g. a virtual directory or DNN)
* [FIXED] Previews and covers of albums could be kept by a proxy or a CDN and be sent to users who are not allowed to see them
* [FIXED] Text avatars, feeds and topic links (URL mode "Translit"): the last character of 41 Unicode blocks (e.g. U+02FF) was an error; a user with such a character in the name had no text avatar, the feed was not created, and the title in the link was not transliterated
* [FIXED] Avatar: an uploaded file that is no image was logged as an error in the event log, the user gets the message as before
* [FIXED] Admin > Roles: a new role had no access entries if the board has no start role, no forum was listed on the page of the role to set the access; it gets the access mask without rights ("No Access") in every forum now
* [FIXED] Posts: a code block inside of [noparse] was shown as an internal placeholder (e.g. "÷ñÒ496584534êÖ0õæ÷") instead of its text, now the [code] tags and the code are shown as text; [noparse] inside of a code block is still part of the code

# YetAnotherForum.NET v3.2.22
* [CHANGES] Licenses: a NOTICE file with the copyright holders and the licenses of the third-party components that are part of YAF.NET; it is included in the install and upgrade packages
* [CHANGES] Database: the forum uses our own library YAFNET.Orm (Apache License) for all queries, migrations and tables instead of the fork of ServiceStack.OrmLite; the tables, columns, indexes and stored values stay the same. For plugins, extensions and modules: IDbAccess.Execute passes the connection instead of a command, the attributes of the models are in YAF.Orm.Attributes, and OrmLiteConfig.DialectProvider is replaced by IDbAccess.Dialect
* [CHANGES] MySQL: the driver is MySqlConnector 3.0 (before MySql.Data); the provider name "MySql.Data.MySqlClient" in the web.config stays the same, but a few options of the connection string are different, e.g. "SslMode" instead of "ssl-mode", an unknown option is an error (see https://mysqlconnector.net/connection-options/). The tables of a new install have the character set utf8mb4 (names and texts with emojis can be saved)
* [CHANGES] SQLite: System.Data.SQLite was updated to version 2.0.5 (with SQLite 3.55), its native library is in Bin\runtimes; when you upgrade, delete the old Bin\SQLite.Interop.dll
* [CHANGES] Admin > Database: the statements for the size, the fragmentation and the re-indexing of the database are new; SQL Server rebuilds the indexes with ALTER INDEX instead of the outdated DBCC DBREINDEX
* [FIXED] Admin > Event Log: an error only showed the message and the stack trace of the outer exception, the inner exceptions (often the real cause, e.g. the error of the database) were missing; the whole exception with its inner exceptions is saved now
* [FIXED] Admin > Event Log and Spam Log: the details of an entry without an exception (e.g. an information, a warning or a spam entry) were shown as raw json text instead of the message with the IP address, the url and the user agent; they are shown like the details of the errors now
* [FIXED] Upgrade from YAF.NET 1.x and 2.x: a missing file of an old attachment stopped the upgrade with "Invalid column name BoardID" (the event log of the old database can not be written yet); the errors are written into the event log when the database is upgraded now
* [FIXED] Upgrade from YAF.NET 1.x and 2.x: an upgrade that had stopped with an error could not be continued ("There is already an object named AspNetUsers in the database"); the next start of the forum imports only the users and roles that are missing and goes on with the upgrade now
* [FIXED] Search: the update of the search index in the background (every night, after an upgrade, and when it is forced in Admin > Host Settings) stopped with an error before it indexed a post ("An exception was thrown while activating FormatMessage" in the event log): the removal of the hidden content needed the web request, which a background task does not have
* [FIXED] SQL Server: a new install and an upgrade failed when the login of the forum has another default schema than the tables (e.g. on a hosting server); the names of the tables have the schema of the configuration (DatabaseOwner) now
* [FIXED] MySQL: the install and upgrade packages missed all svg images (the logo of the forum and the flags of the countries)
* [FIXED] Security: a member could read the topics of a forum without access with the Atom feed of the posts, if the address also had the id of a post the member can read (with the feed open for everyone also guests; only with "Show Atom link" turned on, GHSA-3xm6-vr7h-vch9), and the topics of a disabled category with the feed and the print view; the topic must be the topic the access was checked for now

# YetAnotherForum.NET v3.2.21
* [FIXED] Upgrade: when the forum was opened by several visitors (or the page was reloaded) while the database was upgraded, every request started the upgrade again and it stopped with errors, e.g. "ALTER TABLE DROP COLUMN failed because column ... does not exist" or "Transaction was deadlocked"; only one request upgrades the database now, the others wait for it
* [FIXED] Upgrade from YAF.NET 1.x and 2.x: the posts of guests could get the name of another guest (or lose their name) if the forum had posts without a display name; they keep the name the guest entered now, only missing display names are filled, which is also much faster in a forum with many posts
* [FIXED] Upgrade from YAF.NET 2.x and older 3.x versions: the old version of the database could be saved again after the upgrade (the settings that were cached during the upgrade contain it, e.g. the search index task or Admin > Host Settings saved them), the next start of the forum upgraded the database again and could fail with a server error; saving the settings never changes the version of the database now, and the settings are loaded again after the upgrade
* [FIXED] Upgrade: the search index of a board without one was not created after the upgrade but only in the next night (the search found only new posts until then): the upgrade saved the setting that starts it for the whole installation, but it is a setting of the board; every board without a search index gets it now
* [FIXED] Security: html inside of a [code] block was put into the page as html and not shown as text (stored cross-site scripting)
* [FIXED] Security: the html of a BB code that was used inside of another BB code could end the html attribute it was written into and add own attributes to the post (stored cross-site scripting, GHSA-j4fq-mf6w-6fpg); all values are encoded in html attributes now, also in the BB code extensions of the admins, and the extensions AUDIO, FACEBOOK and DAILYMOTION only accept an address
* [FIXED] Security: html in the caption parameter of an image address was added to the page when the image was opened in the lightbox (stored cross-site scripting), the caption is shown as text now (bs5-lightbox 1.8.8)

# YetAnotherForum.NET v3.2.20
* [FIXED] PostgreSQL: a new install did not start (server error "Could not load file or assembly System.Text.Json"): the package missed System.Text.Json and System.Text.Encodings.Web, which Npgsql needs, and the pages did not compile without the reference to netstandard; when you upgrade, take the binding redirect of System.Text.Json and the netstandard assembly of the compilation from recommended.web.config into your web.config
* [FIXED] Board index: "show more" could leave out forums and show others twice when forums (or categories) have the same sort order (e.g. all 0), each page was ordered by the sort orders only and the database could return the tied forums in another order for each page; the IDs break the ties now
* [FIXED] My Topics > Watched topics: every topic showed the watching user as its starter (the user was joined on the user of the watch, not on the starter of the topic)
* [FIXED] Topics: a topic whose only posts wait for the approval of a moderator logged the error "No posts were found for topic" when it was opened (e.g. by its starter after posting in a moderated forum, or by a link); the poster is told that the post waits for the approval, the others get the invalid request page as before, nothing is logged
* [FIXED] Startup: a database of a newer version (e.g. one that was upgraded to YAF.NET 4.x) was used as the current version, every page failed with a server error of a missing column (e.g. "Invalid column name PMNotification"); the error page now says that the database belongs to a newer version and how to go on
* [FIXED] Install packages: Microsoft.Extensions.Primitives.dll was missing (the build left it in Bin\net481, Lucene.Net references another version), the search and the approval of posts failed; the packages also deleted or replaced the System.Text.Json 11 that OEmbed.Core needs for the media BB code
* [FIXED] Images in posts: screen readers read every image as "UserPostedImage", the description of an image ([img=url]description[/img]) was put on the link around the image instead of the image; the description is the alternative text of the image now, an image without a description is read as "Posted image" in the language of the reader (new text COMMON POSTED_IMAGE in all languages), also the images that the WYSIWYG editor saved with their address as the description
* [FIXED] Album images: the upload of a text file (e.g. notes.txt) or of an empty image file showed the page again without any message, now the file is refused with a message ('txt' is not an allowed file type / not a proper image file)
* [FIXED] Upgrade from 2.x: the passwords of a forum whose YAF membership provider had useSalt="false" only worked with the matching settings (YAF.LegacyMembershipHashAlgorithmType, e.g. SHA1 of the recommended web.config, and YAF.LegacyMembershipHashHex), and never for users who had an old salt that was not used; a hash without salt is now verified with the algorithm of its length (MD5, SHA1, SHA256, SHA384, SHA512), as hex or base64, also with an old salt; a missing salt (NULL) no longer empties the migrated password

# YetAnotherForum.NET v3.2.19
* [NEW] BB code [img]: svg images are shown (the url must end with .svg), they were shown as bb code text
* [CHANGES] Quotes redesigned: who wrote a quote is shown above the text instead of at the end (with a link to the quoted post), a bar on the side and alternating backgrounds instead of boxes in boxes with margins, so quotes in quotes stay readable on a phone; a quote in a quote in a quote is collapsed (click its title to show it); the quotes are blockquote elements (also better in feeds and e-mails)
* [CHANGES] WYSIWYG editor: updated SCEditor to 3.2.23: the editor shows quotes like the posts (the name above the text); fixed the quote of a post ([quote=name;post id], e.g. "Reply with Quote") showed the post id with the name (admin;12)
* [FIXED] BB code [img]: webp images were not shown, none of the image bb codes accepted the webp extension
* [FIXED] Registration: with the bot handling "Do nothing" a user found by the spam check got no verification email and could never log in (the email could not be sent again either), and with "Log User & Send Admin an Email" (it said "Approve User") the page said that a verification email was sent although the account waits for the approval of an admin; "Do nothing" registers the user as usual, the other option says that an admin has to approve the account; all languages
* [FIXED] Admin > Event Log: the filter was applied on the shown page, a filter with fewer entries showed nothing (the same after a change of the page size); both start on the first page now
* [FIXED] Admin > Test Data: all created topics had the same name
* [FIXED] Admin > Edit Board: the link Boards of the page links went to a new board instead of the list of the boards
* [FIXED] My Topics: the German (du) title of the page was "Keine Themen" (no topics) instead of "Meine Themen" (my topics)
* [FIXED] Admin > Re-Index on SQLite: re-index and shrink only changed the vacuum mode, they now rebuild the indexes (REINDEX) and remove the unused space (VACUUM)
* [FIXED] Admin > Re-Index: a failed change of the recovery mode (e.g. missing rights) and "Not Supported by ... Server" (e.g. the recovery mode on SQLite, MySQL and PostgreSQL, shrink on PostgreSQL) were shown as a green success message; not supported is a warning now, an error of the database an error message
* [FIXED] Admin > Spam Words: the spaces around a spam word were saved (it was checked without them)
* [FIXED] Admin > Replace Words: the spaces around a bad word were saved (it was checked without them)
* [FIXED] Spam protection: the banned emails and names were case sensitive
* [FIXED] Admin menu: an admin whose only page of the Maintenance section is "Private Messages" did not see the section (and the section was not marked as active on that page)
* [FIXED] Host Settings: the heading of the features card was "Server Info" (the text and its page were swapped)
* [FIXED] Admin > Spam Words: the label of the search field was missing ([ADMIN_SPAMWORDS.MASK], a text that does not exist), and the text of the save button of the dialog had its page and tag swapped
* [FIXED] New topic: a missing subject showed "You must enter an email subject.", the preview had the title "Message:" (the texts were taken from other pages)
* [FIXED] Active users: the list of the hidden users always listed the admin who viewed it
* [FIXED] Members, active users: a change of the page size on a later page showed an empty page without pager; both start on the first page now
* [FIXED] Admin > Banned Emails, IPs, Names, User Agents, Spam Words, Spam Log: a search (or a change of the page size) on a later page showed no entries; they start on the first page now
* [FIXED] Admin > Restore (recycle bin): the filter of the deleted topics on a later page showed no topics; it starts on the first page now
* [FIXED] Validate Email Address: the page without a key said that the verification failed before a key was entered
* [FIXED] Host Settings > Spam: a forum with the former BlogSpam.NET or Akismet service showed "Disabled" (the options are gone), the next save of the host settings turned the spam check off; both are the internal check now (as the forum already used it)
* [FIXED] BBCode Extensions: the "Exec Order" of the extensions was not used, they were run in the order of the database; they run from the lowest to the highest number now
* [FIXED] Admin > Import of BBCode extensions, replace words and spam words: an xml file sent by the browser as "application/xml" was refused
* [FIXED] Admin > Edit User: the homepage saved by the admin in the profile of a user went through the spam bot check of the own profile, with a spam word the event log reported the user as a spam bot ("user was deleted and the name, email and IP Address are banned")
* [FIXED] Admin > Ranks: the start rank of a new board (Newbie) was not on the rank ladder, the new users were never promoted to Member and Advanced Member (existing boards: switch on "Ladder Group" of the start rank)
* [FIXED] Admin > Ranks: a new start rank kept the old start rank, the new users got one of them; now the old start rank loses the flag
* [FIXED] Admin > Ranks: the start rank could lose its flag, then the registration of new users failed with an error; now a warning is shown (new text in all languages)
* [FIXED] Admin > Edit Rank: a name of spaces was saved as a rank without a name
* [FIXED] Admin > Edit Medal: the spaces around the name were saved, a name of spaces was saved too
* [FIXED] Admin > Edit BBCode Extension: a name of spaces saved an extension without a name
* [FIXED] Admin > Board Settings: the email address, the base url mask, the logo and the hours between the digests were saved for all boards (the value of the install), not for the board
* [FIXED] Admin > Re-Index on SQL Server: the recovery mode could not be changed for a database name with a - or a space, the name is quoted (and only the recovery modes are accepted)
* [FIXED] Admin > Board Settings: "Send digest every X hours" accepted 0 and negative numbers, the digest was then sent on each run of the task; at least 1 hour is required now (new text in all languages)
* [FIXED] Admin > Board Settings: a board name of spaces was saved, and the hint of the empty name was missing (the text was looked up on the wrong page)
* [FIXED] Profile, Admin > Edit User: an empty birthday was shown as 1903-01-01 and saving the profile stored it, the profile then showed the birthday "January 1, 1903"; the empty birthday stays empty and the profiles saved with it show no birthday
* [FIXED] Admin > Register User: the name rules of the register page were not checked (no semicolons, not the name of the guest or a bad word, the minimum and maximum length); the name of the guest was linked to the guest user, which got the roles of a new user
* [FIXED] Admin > Edit Role: the last admin role could lose the admin flag, then the board had no admins; now a warning is shown (new text in all languages)
* [FIXED] Admin > Spam Protection: a ban changed to the mask of another ban stopped with an error or was saved twice, a spam word could be added twice (new text in all languages)
* [FIXED] Admin > Replace Words: the same bad word could be added twice (also by the import, with another good word or twice in the file); the import counts only the added words (new text in all languages)
* [FIXED] Admin > Board Announcement: the end of the current announcement was shown as the saved invariant date in the time of the server; it is saved in utc and shown in the time zone of the user
* [FIXED] Board Announcement: the message was shown as raw html on every page, an admin with the access to the page could put a script on the pages of all users (also of the host admin); the announcement is formatted like a post now (html is encoded, BB codes like [b] or [url] format it)
* [FIXED] Admin > Private Messages: the number of the deleted messages was not shown after the delete, and the entered days were reset (new text in all languages)
* [FIXED] Admin > Edit Language: saving after selecting another page (without loading it) failed with an error; the texts of the loaded page are saved
* [FIXED] Admin > Edit Language: a page or text missing in the language file stopped the list with an error in the log (the texts after it were not shown), and a missing text could not be added; missing texts are shown as not translated and saving adds them to the file
* [FIXED] Moderate > Reported Posts: a report text with a "|" was split, the second part was shown as another report with the date "[error]"
* [FIXED] My Topics: "mark all as read" marked only the topics of the shown page
* [FIXED] Edit Avatar: an upload without a file or with a file that is not an image showed the page again without a message (new text in all languages)
* [FIXED] Register: a confirm password that differed was accepted on the server and the password typed first was saved (only the script of the page compared them)
* [FIXED] Error page: the message and the stack trace of an error were shown to every visitor (the last error of any user), now only host admins see them (the error is in the event log)
* [FIXED] New topic, reply, edit, quick reply: a max post size of 0 (unlimited) did not accept any text in the editor
* [FIXED] Login: the button stayed "Loading..." and disabled when the form was not sent (an empty required field), the login could not be tried again
* [FIXED] Search: Enter in the "posted by" and the tags field did nothing, now it searches (a search by the user or the tag alone is possible)
* [FIXED] New topic: the similar topics showed the "mark all as read" entry of the notification menu (a script error for guests, written into the similar topics) and a search was sent for every key; it waits for the end of the typing and shows only the newest answer
* [FIXED] Profile: guests (profile view permission "everyone") got the PM and email buttons, which led to "access denied"
* [FIXED] Profile: the tooltips of the blog, Facebook, XMPP, PM and email buttons showed the name of the user encoded twice (e.g. "O&#39;Brien")
* [FIXED] Active users: the guests and the hidden users were filtered after the paging, the guest list showed only the guests of the first sessions, pages had fewer entries and the count included the filtered users
* [FIXED] Edit message: a post edited to spam stayed approved and visible with the spam handling "flag as not approved"
* [FIXED] Registration: the "Default Notification Setting" and "Default Send Digest On for New Users" of the board settings were only used for users created by an admin or imported, users who registered themselves always had "Turn off notifications" and no digest; every new user gets the defaults now
* [FIXED] Admin Page Access: a new admin got "Host Admin permissions required!" even on the Admin Index until the host admin saved the page access once; every admin can open the Admin Index now, its actions (approve, delete and resend the email of unverified users) need the access to Users
* [FIXED] Access masks of new forums and roles: "Add to YAF" (Admin > Roles, roles of the membership provider) gave the new role the access mask with the id 1 in all forums ("Admin Access" with moderator rights on the first board), and on a second board new forums preselected a mask of the first board; a new board gets its own "Member Access" as default, a mask of another board falls back to the member access of the board
* [FIXED] BBCode: a numbered list without a list type (e.g. in an older post) was changed to roman numerals ([list=i]) when the post was edited; numbered lists ([list=1]) use the list style "decimal" (it was "number", a counter style that does not exist, the browsers fell back to decimal)
* [FIXED] Signature: the allowed BB codes of a user with several roles were the alphabetically last list of one role (e.g. only "URL" of one role instead of "B,I" and "URL" of two roles), and of the roles and the rank the longest list was used; all BB codes of the roles and the rank are allowed now
* [FIXED] Medals: a medal hidden in a group award (or the user award) was still shown in the profile when the user also had it from another award, and a medal awarded to several groups of the user was shown more than once
* [FIXED] Admin > Users: the texts of the "since" filter were not translated (English text in the code), the first option showed "Last Visit" without the date of the last visit
* [FIXED] Admin > Edit User > User Roles: all roles could be removed, the user had no role and could not read any forum; the last role is kept with a message (new text in all languages)
* [FIXED] Admin > Mail: "Mails queued." was shown although the mails are sent directly, also when the role had no users with an email address; the page says now how many users got the mail, or that nobody got it (new text in all languages)
* [FIXED] Admin > Board Settings: the email to a user who was awarded a medal could not be turned off (the setting had no switch); new switch "Email Users on Medal Award" (new texts in all languages)
* [FIXED] Mails: when the mail server throttles the sending (e.g. the hourly mail limit of the hoster, "You have exceeded your session messaging limits"), every mail wrote an error to the event log; the sending is paused for an hour with one warning (with the number of the mails not sent)
* [FIXED] Admin > Digest: "Send Test" reported "Sent via Direct successfully." also when there were no new or active topics and nothing was sent, and an error showed the whole stack trace; the test digest names the address it was sent to (new text in all languages)
* [FIXED] Install: an error message was escaped for a script and shown as html of the page (quotes were shown with a backslash, html in the message of an error was rendered); it is encoded now
* [FIXED] Install: an install that stopped after the database step could not be continued, the pages showed "No data for board ID: 1" instead of the install and the database step failed with "view already exists" (SQLite, MySQL, PostgreSQL)
* [FIXED] Host Settings > Cache, Search and Log, Admin > Delete Forum: 20 labels were not linked to their field (a click on the label did nothing, screen readers did not name the field)
* [FIXED] Admin > Event Log: the names of the event types in the type filter (e.g. "LoginFailure", "UserSuspended") were the english names of the code in every language; they are translated now (new texts in all languages)
* [FIXED] Admin > Import dialogs: the user import said "Select Import File" twice without the hint that xml and csv files are imported, and the BBCode import used texts of a page that does not exist (texts of the banned lists were shown); they have their own texts now (new texts in all languages)
* [FIXED] Admin > Edit Forum: the "Styles" of a forum were saved but never used (the help even said "Leave it empty."); they are applied to the forum name in the forum lists (board index, sub-forums) now; all languages
* [FIXED] Admin menu: the entries "Tags" and "Attachments" opened the pages "Topic Tags" and "User Attachments", and Edit Category and Delete Forum had the breadcrumb "Forums" instead of "Categories & Forums" like the menu and Edit Forum; the menu and the breadcrumbs use the page names now; all languages
* [FIXED] Forum select (move topics, delete forum, search, forum jump): a sub forum with a lower sort order than its parent was listed above the parent and every level was indented alike; the forums are listed as a tree, indented per level
* [FIXED] Admin > Forums: the pages split the list of categories and forums by rows, a category with more forums than the page size was shown on several pages, and of two categories with the same name only the first was shown; the pages list whole categories now
* [FIXED] Admin > Forums: a sub forum with a lower sort order than its parent was shown above the parent, the third level was indented like the second; the forums are shown as a tree, indented per level
* [FIXED] Admin > Edit Forum: saving a forum of an inactive category removed its parent forum (the list of the parent forums was empty for an inactive category)
* [FIXED] Admin > Event Log and Spam Log: "Clean Up" and deleting an entry also deleted the entries without a user, which are listed for every board, so an admin of one board deleted them for all boards; the entries have the board they were written on now (new BoardID column, Migration96: the existing entries get the board of their user), every board lists and deletes its own entries, the entries without a board and user (e.g. of background tasks) are only deleted by a host admin
* [FIXED] Upgrade: every upgrade replaced the BBCode extensions an admin had changed with the version of BBCodeExtensions.xml; the forum remembers the installed version of each extension now, the upgrade only updates the unchanged ones and keeps the changed ones (with a warning in the event log that a new version exists, the import of the file replaces them); an extension installed by an older version is updated like before
* [FIXED] Admin > Attachments: the usages of an attachment were the hits of the search index (the number in any post, only after an update of the index) and "Show Topic(s)" searched for the number; the usages are the posts with the attachment, "Show posts" leads to them
* [FIXED] Admin > Medals: wrong help text of Allow Hiding (users can not hide medals, the medal can be hidden for single users or groups with the Hide option of the award), the help of Hide named the user box (the medal is hidden in the user profile) and not that hiding needs Allow Hiding (all languages)
* [FIXED] Cookie Policy: the text was indented, had empty lines between all paragraphs, its "[br]" became stray </p> tags and its two links had no https:// (they opened a page of the forum); it listed poll cookies that do not exist (votes are stored in the database) and missed the security, collapsed categories, color mode and cookie notice cookies, all cookies are listed now with their name and lifetime (all languages)
* [FIXED] Color mode selector: the options were machine translations of other meanings, e.g. "Auto" as car (Chinese and others), "Light" as lamp light or lightweight and "Dark" as darkness; all languages use the light, dark and automatic color mode words now
* [FIXED] Forum Rules and Policies (Privacy page): the text had up to two empty lines between the paragraphs, its "[br]" became stray </p> tags and it showed a stray "[/b]", most section headings had the size of the text; it named BlogSpam.net (the service is closed, the forum does not use it), a contact form and a shopping cart the forum does not have, and did not mention IPInfoDB, embedded videos and the IP addresses stored with the posts and accounts; the cookie section links to the Cookie Policy (all languages)
* [FIXED] Outdated texts: the attachments list without uploads named an "Upload New File(s)" button that does not exist (and showed the html tags as text in the editor; Portuguese a translated "<forte>" tag), the tooltip of the topic "Tools" named e-mail and RSS subscriptions, the one of "Share it!" Facebook, Reddit and Tumblr (some languages also Twitter, Google+ and Digg), and "My Account" still the User Control Panel; all languages
* [FIXED] Languages: the labels of the buttons, menus and switches were reviewed in all languages, 1453 of them corrected: machine translations of another meaning (e.g. the "PM" button as "afternoon" in Czech, Slovak and Vietnamese or "Prime Minister" in Turkish and Estonian, "Team" as a sports team, "Post" as mail, "Atom Feed" as atom fodder, "Undelete" as "delete"), a Slovak "Description:" label with an unrelated text about devices, texts still in English, the formal "Sie" in the informal German file, missing diacritics, and different words for the same thing (e.g. watch/subscribe); English: "Split Message into a new Topic", "Edited by a Moderator" and "for comparing"
* [FIXED] Languages: all other texts of the forum (incl. the admin pages, the install and the e-mail templates) were reviewed in all languages, 31476 corrected: machine translations of another meaning (e.g. "board" as board of directors, "watch" as wrist watch in the notification "New Topic in a Watched Forum", "prune" as plums, "digest" as digesting food, "redo" as the color red, region names translated as words), texts cut off after the first sentence or still in English (most e-mail templates), broken placeholders and markup, the formal "Sie" in the informal German file, one word per term; English: 223 typos and wrong words (e.g. the "who is online" text of the login page said "Registers on the forum")
* [FIXED] Dates: the date and time formats of the languages were translated as words, the forum showed the word instead of the date (Russian "Дюймовый", Spanish "GRA11O", Romanian "D.", Persian "جف", the time in Slovak "Tón" and Chinese "时间"; Arabic and Hebrew used the default format), German, Dutch, Italian, Polish and Turkish showed the long date where the short one belongs, Vietnamese showed 12-hour times without AM/PM; a test checks the formats of all languages
* [FIXED] Languages: the texts whose English was corrected in meaning are updated in all languages: the "who is online" text of the login page (it said "registers"), the help of the share menu (it named Twitter, Buzz, Facebook, Digg, Reddit and Tumblr, the menu sends the topic by e-mail or copies its link), "move the topic" (some said "post"), the medal e-mail subject, the button names in the empty medal list, the rank description help (some said "role") and the IP range message
* [FIXED] Admin texts that described the forum wrongly: the IP ban of bots said it only applies when the registration is rejected (bots are always banned, also the name and email), the spam words note left out the signature, the prune confirmation said it is irreversible (topics not removed permanently can be restored), the digest help named web.config settings of old versions and "12:00 to 6:00am", private messages needed a permission per role (does not exist), "Is Forum Moderator" said "some admin access rights", "Lock inactive accounts" counted from the account creation (it is the last visit), "Host Admin" said "Host Settings" only (it is full host access), the new board admin help named a membership application, "YafBBCode" in titles and "Delete all Posts for User?" (no choice, the posts are always deleted); all languages
* [FIXED] RSS/Atom feeds: a plain quote ([quote] without a name) showed the text "</blockquote>" and closed html elements that were never opened, the quote was lost
* [FIXED] Quotes: the empty lines before and after a quote, around a quote inside a quote and at the start and end of the quoted text were shown as large gaps (line breaks next to the quote box); the text of a quote was a paragraph with the inner quotes in it (invalid html, the browser ended the paragraph at the inner quote and left empty paragraphs)
* [FIXED] Quotes: a [quote] without its [/quote] opened html that was never closed and a [/quote] without its [quote] closed the html of the page, so a single tag in a post broke the layout of the topic page; a tag without its partner stays text
* [FIXED] Signatures: every BB code is checked against the BB codes the roles and the rank allow: the items [*] of an allowed list and text in brackets (e.g. [1]) were refused as forbidden BB codes, a list with spaces (e.g. "URL, IMG") did not match; without allowed BB codes the message says that the signature can't contain BB codes; the undocumented entry ALL no longer allows every BB code
* [FIXED] Profile, admin > event log, spam log: for a user with the persian language (without the persian calendar) the date fields were read as persian dates: the birthday 1990-05-17 was saved as 2611-08-09, the dates of the log filters found nothing; the date of the date field is read as yyyy-MM-dd
* [FIXED] Search results: with a user language that writes dates day first (e.g. German) or with another calendar (Persian) the search results showed the raw stored date or a wrong date; the stored (invariant, utc) time is read as such
* [FIXED] Friends: a removed friend still listed the member as a friend (the friendship is stored for both members, only one side was removed): the friendship ends for both
* [FIXED] [media]: a topic with a media whose provider sent a response without a known type and without html could not be opened (error page): the media is left out
* [FIXED] Help: a search of 3 letters was refused as too short, although the message asks for at least 3 letters (the found words of 3 letters are marked too)
* [FIXED] Board index: the image of a forum without read access showed its new posts (the icon of a forum without image did not)
* [FIXED] Help: a searched word was also marked inside html tags and entities of the help text (e.g. "bbc" in an id, "profile" in a title): only the text is marked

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
* [FIXED] PM delete IDOR — no ownership check before deleting a UserPMessage by ID.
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
* bug fixes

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
