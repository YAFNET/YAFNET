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

using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;

using Microsoft.Extensions.Logging;

using YAF.Core.BBCode;
using YAF.Core.BBCode.ReplaceRules;

namespace YAF.Core.Services;

/// <summary>
/// Converts BB code to HTML and HTML to BB code, and handles the custom BB codes of the board.
/// </summary>
/// <param name="processReplaceRulesFactory">Creates the replace rules.</param>
/// <param name="boardContext">The board context (the current user).</param>
/// <param name="objectStore">The object store.</param>
/// <param name="logger">The logger.</param>
/// <param name="boardSettings">Gets the current settings of the board (they change when an administrator saves them).</param>
/// <param name="localization">Gets the texts in the language of the current user.</param>
/// <param name="dataCache">The data cache.</param>
/// <param name="bbCodeRepository">The BB code repository.</param>
public partial class BBCodeService(
    Func<IEnumerable<bool>, IProcessReplaceRules> processReplaceRulesFactory,
    BoardContext boardContext,
    IObjectStore objectStore,
    ILogger<BBCodeService> logger,
    Func<BoardSettings> boardSettings,
    Func<ILocalization> localization,
    IDataCache dataCache,
    IRepository<Types.Models.BBCode> bbCodeRepository) : IBBCodeService
{
    /// <summary>
    ///   The options of the regular expressions of the custom BB codes.
    /// </summary>
    private const RegexOptions Options = RegexOptions.IgnoreCase | RegexOptions.Singleline;

    /// <summary>
    ///   The placeholder of the alternative text of an image without a description: the rules are cached for all
    ///   languages, <see cref="LocalizePostedImageAlt"/> replaces it with the text of the language of the reader.
    /// </summary>
    private const string PostedImageAlt = "yaf-posted-image";

    /// <summary>
    ///   The placeholder of the gallery (lightbox) of the images of a post: the rules are cached for all posts,
    ///   <see cref="SetImageGallery"/> replaces it with the gallery of the post.
    /// </summary>
    private const string ImageGallery = "data-gallery=\"yaf-gallery\"";

    /// <summary>
    /// The types of the modules of the custom BBCodes, by their name.
    /// </summary>
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Type> ModuleTypes = new();

    /// <summary>
    ///   Gets or sets the factory of the replace rules engine for a combination of flags (cached per combination).
    /// </summary>
    public Func<IEnumerable<bool>, IProcessReplaceRules> ProcessReplaceRulesFactory { get; set; } = processReplaceRulesFactory;

    /// <summary>
    /// Gets the custom BB codes that are rendered by a module class, with their compiled search expressions
    /// (cached; codes with an invalid search expression are logged and skipped).
    /// </summary>
    protected IDictionary<Types.Models.BBCode, Regex> CustomBBCode =>
        objectStore.GetOrSet(
           Constants.Cache.CustomBBCodeRegExDictionary, () =>
            {
                var bbcodeTable = this.GetCustomBBCodes();
                var moduleCodes = bbcodeTable
                    .Where(b => (b.UseModule ?? false) && b.ModuleClass.IsSet() && b.SearchRegex.IsSet()).ToList();

                // an invalid search expression must not break the rendering of every post
                moduleCodes.Where(b => !ValidationHelper.IsValidRegex(b.SearchRegex)).ForEach(
                    b => logger.Log(
                        null,
                        this,
                        $"Custom BBCode {b.Name} has an invalid search expression and is ignored."));

                return moduleCodes.Where(b => ValidationHelper.IsValidRegex(b.SearchRegex))
                    .ToDictionary(
                        codeRow => codeRow,
                        codeRow => new Regex(codeRow.SearchRegex, Options, Constants.RegexTimeout));
            });

    /// <summary>
    /// Formats the custom BB codes of a message that are rendered by a module class (a <see cref="BBCodeControl"/>).
    /// A code whose module is not found is logged and left as it is.
    /// </summary>
    /// <param name="message">
    ///     The message.
    /// </param>
    /// <param name="messageId">
    ///     The message id.
    /// </param>
    /// <param name="displayUserId">
    ///     The id of the user of the message (passed to the modules).
    /// </param>
    /// <returns>
    /// The formatted message.
    /// </returns>
    public async Task<string> FormatMessageWithCustomBBCodeAsync(
        string message,
        int? messageId,
        int? displayUserId)
    {
        var workingMessage = message;

        // handle custom bbcodes row by row...
        foreach (var (codeRow, value) in this.CustomBBCode)
        {
            // the type of the module is looked up only for a code that is in the message (the lookup by the
            // name was about a fifth of a topic page, for every code and every post)
            if (!value.IsMatch(workingMessage))
            {
                continue;
            }

            // a missing module (e.g. extension not installed) leaves the text as it is
            var module = GetModuleType(codeRow.ModuleClass);

            if (module is null || !typeof(BBCodeControl).IsAssignableFrom(module))
            {
                logger.Log(
                    null,
                    this,
                    $"The module {codeRow.ModuleClass} of the custom BBCode {codeRow.Name} was not found.");
                continue;
            }

            Match match;

            do
            {
                match = value.Match(workingMessage);

                if (!match.Success)
                {
                    continue;
                }

                var sb = new StringBuilder();

                var paramDic = new Dictionary<string, string> { { "inner", match.Groups["inner"].Value } };

                if (codeRow.Variables.IsSet())
                {
                    // inner is always there, it (or a name that is entered twice) is no error
                    foreach (var name in codeRow.Variables.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                    {
                        paramDic[name] = match.Groups[name].Value;
                    }
                }

                sb.Append(workingMessage[..match.Groups[0].Index]);

                // create/render the control...
                var customModule = (BBCodeControl)Activator.CreateInstance(module);

                // assign parameters...
                if (customModule != null)
                {
                    customModule.DisplayUserID = displayUserId;
                    customModule.MessageID = messageId;
                    customModule.Parameters = paramDic;

                    // render this control...
                    await customModule.RenderAsync(sb);
                }

                sb.Append(workingMessage[(match.Groups[0].Index + match.Groups[0].Length)..]);

                workingMessage = sb.ToString();
            }
            while (match.Success);
        }

        return workingMessage;
    }

    /// <summary>
    /// Gets the type of the module of a custom BBCode (the types that were found are cached).
    /// </summary>
    /// <param name="moduleClass">The assembly qualified name of the module class.</param>
    /// <returns>The type, or <see langword="null"/> if it was not found.</returns>
    private static Type GetModuleType(string moduleClass)
    {
        if (moduleClass.IsNotSet())
        {
            return null;
        }

        if (ModuleTypes.TryGetValue(moduleClass, out var type))
        {
            return type;
        }

        type = Type.GetType(moduleClass, false, false);

        // a missing module is looked up again: it may be installed later
        if (type != null)
        {
            ModuleTypes.TryAdd(moduleClass, type);
        }

        return type;
    }

    /// <summary>
    /// Converts a message containing HTML to YAF BBCode for editing in a rich BBCode editor.
    /// </summary>
    /// <param name="message">
    /// String containing the body of the message to convert
    /// </param>
    /// <returns>
    /// The converted text
    /// </returns>
    public async Task<string> ConvertHtmlToBBCodeForEditAsync(string message)
    {
        if (message.IsNotSet())
        {
            return string.Empty;
        }

        const bool doFormatting = true;
        const bool targetBlankOverride = false;
        const bool forBbCodeEditing = true;

        // get the rules engine from the creator...
        var ruleEngine = this.ProcessReplaceRulesFactory(
            [
                      doFormatting, targetBlankOverride, boardSettings().UseNoFollowLinks, forBbCodeEditing
                  ]);

        if (!ruleEngine.HasRules)
        {
            CreateHtmlRules(ruleEngine);
        }

        // line breaks in html are only white space (the editors of older versions wrapped their html),
        // as bb code they would be shown, only <br> and <p> are line breaks; code blocks keep them
        message = HtmlLineBreakRegex().Replace(
            message,
            match => match.Groups["pre"].Success ? match.Value : " ");

        var bbCode = await ruleEngine.ProcessAsync(message);

        // the text of html is entity encoded, the bb code is the plain text (it is encoded when it is shown)
        return HttpUtility.HtmlDecode(bbCode).Trim();
    }

    /// <summary>
    /// An image of a post whose alternative text is its address (<c>[img=url]url[/img]</c>).
    /// </summary>
    [GeneratedRegex(@"(?<img><img src=""(?<src>[^""]*)"" )alt=""\k<src>""", RegexOptions.None, 1000)]
    private static partial Regex ImageAddressAsAltRegex();

    /// <summary>
    /// A code block of html or bb code (kept as it is) or a line break with the white space around it.
    /// </summary>
    [GeneratedRegex(@"(?<pre><pre[\s>].*?</pre>|\[code[=\]].*?\[/code\])|[ \t]*\r?\n\s*", RegexOptions.IgnoreCase | RegexOptions.Singleline, 1000)]
    private static partial Regex HtmlLineBreakRegex();

    /// <summary>
    /// Creates the rules that convert HTML to BB code.
    /// </summary>
    /// <param name="ruleEngine">The rule Engine.</param>
    private static void CreateHtmlRules(IProcessReplaceRules ruleEngine)
    {
        // alignment
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<div align=\"center\">(?<inner>(.*?))</div>",
                "[center]${inner}[/center]",
                Options));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule("<div align=\"left\">(?<inner>(.*?))</div>", "[left]${inner}[/left]", Options));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<div align=\"right\">(?<inner>(.*?))</div>",
                "[right]${inner}[/right]",
                Options));

        // alignment
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<p style=\"text-align: center;\">(?<inner>(.*?))</p>",
                "[center]${inner}[/center]",
                Options));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<p style=\"text-align: left;\">(?<inner>(.*?))</p>",
                "[left]${inner}[/left]",
                Options));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<p style=\"text-align: right;\">(?<inner>(.*?))</p>",
                "[right]${inner}[/right]",
                Options));

        // handle font sizes -- this rule class internally handles the "size" variable
        ruleEngine.AddRule(
            new VariableRegexReplaceRule(
                """<span style="font-size:(?<size>(.*?))px;">(?<inner>(.*?))</span>""",
                "[size=${size}]${inner}[/size]",
                Options,
                [
                    "size"
                ]) { RuleRank = 10 });

        // font
        ruleEngine.AddRule(
            new VariableRegexReplaceRule(
                """<span style="font-family: (?<font>(.*?));">(?<inner>(.*?))</span>""",
                "[font=${font}]${inner}[/font]",
                Options,
                ["font"]));

        // color
        ruleEngine.AddRule(
            new VariableRegexReplaceRule(
                """<span style="color: (?<color>(\#?[-a-z0-9]*));">(?<inner>(.*?))</span>""",
                "[color=${color}]${inner}[/color]",
                Options,
                ["color"]));

        // lists
        ruleEngine.AddRule(new SimpleRegexReplaceRule("<ul>(?<inner>(.*?))</ul>", "[list]${inner}[/list]", Options));

        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol type=\"1\">(?<inner>(.*?))</ol>",
                "[list=1]${inner}[/list]",
                RegexOptions.Singleline));
        // an ordered list without a type is numbered (it was converted to roman numerals)
        ruleEngine.AddRule(new SimpleRegexReplaceRule("<ol>(?<inner>(.*?))</ol>", "[list=1]${inner}[/list]", Options));

        // "decimal" is rendered now, "number" (an undefined counter style) is in older messages
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol style=\"list-style-type:decimal\">(?<inner>(.*?))</ol>",
                "[list=1]${inner}[/list]",
                RegexOptions.Singleline));

        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol style=\"list-style-type:number\">(?<inner>(.*?))</ol>",
                "[list=1]${inner}[/list]",
                RegexOptions.Singleline));

        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol type=\"a\">(?<inner>(.*?))</ol>",
                "[list=a]${inner}[/list]",
                RegexOptions.Singleline));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol type=\"A\">(?<inner>(.*?))</ol>",
                "[list=A]${inner}[/list]",
                RegexOptions.Singleline));

        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol style=\"list-style-type:lower-alpha\">(?<inner>(.*?))</ol>",
                "[list=a]${inner}[/list]",
                RegexOptions.Singleline));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol style=\"list-style-type:upper-alpha\">(?<inner>(.*?))</ol>",
                "[list=A]${inner}[/list]",
                RegexOptions.Singleline));

        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol type=\"i\">(?<inner>(.*?))</ol>",
                "[list=i]${inner}[/list]",
                RegexOptions.Singleline));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol type=\"I\">(?<inner>(.*?))</ol>",
                "[list=I]${inner}[/list]",
                RegexOptions.Singleline));

        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol style=\"list-style-type:lower-roman\">(?<inner>(.*?))</ol>",
                "[list=i]${inner}[/list]",
                RegexOptions.Singleline));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol style=\"list-style-type:upper-roman\">(?<inner>(.*?))</ol>",
                "[list=I]${inner}[/list]",
                RegexOptions.Singleline));

        // bullets
        // the [*] rule needs a line break at the end of the item;
        // inline tags run first (rank 0), rules that wrap an inner part protect the html inside it
        ruleEngine.AddRule(new SingleRegexReplaceRule("<li>", "[*]", Options) { RuleRank = 0 });
        ruleEngine.AddRule(new SingleRegexReplaceRule("</li>", "\r\n", Options) { RuleRank = 0 });

        // alignment
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<div align=\"center\">(?<inner>(.*?))</div>",
                "[center]${inner}[/center]",
                Options));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule("<div align=\"left\">(?<inner>(.*?))</div>", "[left]${inner}[/left]", Options));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<div align=\"right\">(?<inner>(.*?))</div>",
                "[right]${inner}[/right]",
                Options));

        // alignment
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<p style=\"text-align: center;\">(?<inner>(.*?))</p>",
                "[center]${inner}[/center]",
                Options));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<p style=\"text-align: left;\">(?<inner>(.*?))</p>",
                "[left]${inner}[/left]",
                Options));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<p style=\"text-align: right;\">(?<inner>(.*?))</p>",
                "[right]${inner}[/right]",
                Options));

        // Indent text
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<div style=\"margin-(?:left|inline-start):40px\">(?<inner>(.*?))</div>",
                "[indent]${inner}[/indent]",
                Options));

        ruleEngine.AddRule(new SingleRegexReplaceRule("<b>", "[b]", Options) { RuleRank = 0 });
        ruleEngine.AddRule(new SingleRegexReplaceRule("</b>", "[/b]", Options) { RuleRank = 0 });

        ruleEngine.AddRule(new SingleRegexReplaceRule("<strong>", "[b]", Options) { RuleRank = 0 });
        ruleEngine.AddRule(new SingleRegexReplaceRule("</strong>", "[/b]", Options) { RuleRank = 0 });

        ruleEngine.AddRule(new SingleRegexReplaceRule("<s>", "[s]", Options) { RuleRank = 0 });
        ruleEngine.AddRule(new SingleRegexReplaceRule("</s>", "[/s]", Options) { RuleRank = 0 });

        ruleEngine.AddRule(new SingleRegexReplaceRule("<em>", "[i]", Options) { RuleRank = 0 });
        ruleEngine.AddRule(new SingleRegexReplaceRule("</em>", "[/i]", Options) { RuleRank = 0 });

        ruleEngine.AddRule(new SingleRegexReplaceRule("<i>", "[i]", Options) { RuleRank = 0 });
        ruleEngine.AddRule(new SingleRegexReplaceRule("</i>", "[/i]", Options) { RuleRank = 0 });

        ruleEngine.AddRule(new SingleRegexReplaceRule("<(strike|del)>", "[s]", Options) { RuleRank = 0 });
        ruleEngine.AddRule(new SingleRegexReplaceRule("</(strike|del)>", "[/s]", Options) { RuleRank = 0 });

        ruleEngine.AddRule(new SingleRegexReplaceRule("<u>", "[u]", Options) { RuleRank = 0 });
        ruleEngine.AddRule(new SingleRegexReplaceRule("</u>", "[/u]", Options) { RuleRank = 0 });
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                """<span style="text-decoration: underline;">(?<inner>(.*?))</span>""",
                "[u]${inner}[/u]",
                Options));

        // urls
        ruleEngine.AddRule(
            new VariableRegexReplaceRule(
                """<a.*?href="(?<inner>(.*?))".*?>(?<description>(.*?))</a>""",
                "[url=${inner}]${description}[/url]",
                Options,
                [
                    "description"
                ]) { RuleRank = 2 });

        // e-mails
        ruleEngine.AddRule(
            new VariableRegexReplaceRule(
                """<a.*?href="mailto:(?<email>(.*?))".*?>(?<inner>(.*?))</a>""",
                "[email=${email}]${inner}[/email]",
                Options,
                [
                    "email"
                ]) { RuleRank = 1 });

        ruleEngine.AddRule(
            new VariableRegexReplaceRule(
                """<img.*?src="(?<inner>(.*?))".*?alt="(?<description>(.*?))".*?/>""",
                "[img=${inner}]${description}[/img]",
                Options,
                ["description"]));

        // an image without a description (after the rule above)
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                """<img[^>]*?src="(?<inner>([^"]*))"[^>]*>""",
                "[img]${inner}[/img]",
                Options) { RuleRank = 51 });

        // quotes of the html editors
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<blockquote[^>]*>(?<inner>(.*?))</blockquote>",
                "[quote]${inner}[/quote]",
                Options));

        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                """<span class="highlight">(?<inner>(.*?))</span>""",
                "[h]${inner}[/h]",
                Options));

        // CODE Tags
        ruleEngine.AddRule(
            new VariableRegexReplaceRule(
                """<div class="code">.*?<div class="innercode">.*?<pre class="brush:(?<language>(.*?));">(?<inner>(.*?))</pre>.*?</div>""",
                "[code=${language}]${inner}[/code]",
                Options,
                [
                    "language"
                ]) { RuleRank = 97 });

        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<div class=\"code\">.*?<div class=\"innercode\">(?<inner>(.*?))</div>",
                "[code]${inner}[/code]",
                Options) {
                             RuleRank = 98
                         });

        // note
        ruleEngine.AddRule(
            new VariableRegexReplaceRule(
                    """<div class="alert alert-(?<type>(.*?))" role="alert">(?<inner>(.*?))</div>""",
                    "[note=${type}]${inner}[/note]",
                    Options,
                    [
                        "type"
                    ])
                { RuleRank = 99 });

        ruleEngine.AddRule(new SimpleRegexReplaceRule("<br />", "\r\n", Options) { RuleRank = 0 });
        ruleEngine.AddRule(new SimpleRegexReplaceRule("<br>", "\r\n", Options) { RuleRank = 0 });

        // Format paragraphs (after the aligned paragraphs, equal ranks have no fixed order)
        ruleEngine.AddRule(new SimpleRegexReplaceRule("<p>", "\r\n\r\n", Options) { RuleRank = 90 });
        // there is no [br] BBCode ([br] is an emoji short code), <p> already adds the line breaks
        ruleEngine.AddRule(new SimpleRegexReplaceRule("</p>", string.Empty, Options) { RuleRank = 90 });

        ruleEngine.AddRule(new SimpleRegexReplaceRule("&nbsp;", " ", Options) { RuleRank = 90 });

        // remove remaining tags
        ruleEngine.AddRule(new SimpleRegexReplaceRule("<[^>]+>", string.Empty, Options) { RuleRank = 100 });
    }

    /// <summary>
    /// Creates the rules that convert BB code to HTML (also the rules of the custom BB codes).
    /// </summary>
    /// <param name="messageId">
    /// The message Id: the images of a post (greater than 0) are links to its gallery (lightbox). The rules are
    /// cached for all posts, the id itself is set by <see cref="SetImageGallery"/>.
    /// </param>
    /// <param name="ruleEngine">
    /// The rules engine the rules are added to.
    /// </param>
    /// <param name="doFormatting">
    /// Whether the formatting BB codes are converted.
    /// </param>
    /// <param name="targetBlankOverride">
    /// Whether the links open in a new window (also when the board setting is off).
    /// </param>
    /// <param name="useNoFollow">
    /// Whether the links get <c>rel="nofollow"</c>.
    /// </param>
    /// <param name="isEditMode">
    /// Indicates if the formatting is for the Editor.
    /// </param>
    public void CreateBBCodeRules(
        int messageId,
        IProcessReplaceRules ruleEngine,
        bool doFormatting,
        bool targetBlankOverride,
        bool useNoFollow,
        bool isEditMode = false)
    {
        var target = boardSettings().BlankLinks || targetBlankOverride ? "target=\"_blank\"" : string.Empty;

        var noFollow = useNoFollow ? "rel=\"nofollow\"" : string.Empty;

        // handle font sizes -- this rule class internally handles the "size" variable
        ruleEngine.AddRule(
            new FontSizeRegexReplaceRule(
                @"\[size=(?<size>(.*?))\](?<inner>(.*?))\[/size\]",
                """<span style="font-size:${size}">${inner}</span>""",
                Options));

        if (doFormatting)
        {
            // the block that starts first wins: a code block is matched too (without the inner group), so the rule
            // keeps it and a [noparse] inside of it is part of the code
            ruleEngine.AddRule(
                new CodeRegexReplaceRule(
                    new Regex(
                        @"\[code(?:=[^\]]*)?\].*?\[/code\]|\[noparse\](?<inner>(.*?))\[/noparse\]",
                        Options | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    "${inner}"));

            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    new Regex(
                        @"\[B\](?<inner>(.*?))\[/B\]",
                        Options | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    "<strong>${inner}</strong>"));

            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[S\](?<inner>(.*?))\[/S\]", "<s>${inner}</s>", Options));

            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[I\](?<inner>(.*?))\[/I\]", "<em>${inner}</em>", Options));

            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[U\](?<inner>(.*?))\[/U\]", "<u>${inner}</u>", Options));
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(@"\[h\](?<inner>(.*?))\[/h\]", "<mark>${inner}</mark>", Options));

            // e-mails
            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[email=(?<email>[^""\r\n\]\[]*)\](?<inner>([^""\r\n\]\[]+?))\[/email\]",
                        Options | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    "<a href=\"mailto:${email}\">${inner}&nbsp;<i class=\"fa fa-external-link-alt\"></i></a>",
                    ["email"]));

            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    new Regex(
                        @"\[email[^\]]*\](?<inner>([^""\r\n\]\[]+?))\[/email\]",
                        Options | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    """<a href="mailto:${inner}">${inner}</a>"""));

            // urls
            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[url\=(?<http>(http://)|(https://)|(ftp://)|(ftps://))?(?<url>(?!\s*(?:javascript|data|vbscript|file)\s*:)[^""\x00-\x1F\]\[]*?)\](?<inner>(.+?))\[/url\]",
                        Options | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    "<a {0} {1} href=\"${http}${url}\" title=\"${http}${url}\">${inner}&nbsp;<i class=\"fa fa-external-link-alt\"></i></a>"
                        .Replace("{0}", target).Replace("{1}", noFollow),
                    [
                        "url", "http"
                    ],
                    [
                        string.Empty, string.Empty // "http://"
                    ]) { RuleRank = 10 });

            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[url\](?<http>(http://)|(https://)|(ftp://)|(ftps://)|(mailto:))?(?<inner>(?!\s*(?:javascript|data|vbscript|file)\s*:)([^\x00-\x1F]+?))\[/url\]",
                        Options | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    "<a {0} {1} href=\"${http}${inner}\" title=\"${http}${inner}\">${http}${inner}&nbsp;<i class=\"fa fa-external-link-alt\"></i></a>"
                        .Replace("{0}", target).Replace("{1}", noFollow),
                    [
                        "http"
                    ],
                    [
                        string.Empty, string.Empty // "http://"
                    ]) { RuleRank = 11 });

            // urls
            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        """(?<before>^|[ ]|\[[A-Za-z0-9]\]|\[\*\]|[A-Za-z0-9])(?<!")(?<!href=")(?<!src=")(?!\S*youtu)(?<inner>(http|ftp|https):\/\/[\w\-_]+(\.[\w\-_]+)+([\w\-\.,@?^=%&amp;:/~\+#]*[\w\-\@?^=%&amp;/~\+#])?)""",
                        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    "${before}<a {0} {1} href=\"${inner}\" title=\"${inner}\">${inner}&nbsp;<i class=\"fa fa-external-link-alt\"></i></a>"
                        .Replace("{0}", target).Replace("{1}", noFollow),
                    [
                        "before"
                    ],
                    [string.Empty]) { RuleRank = 12 });

            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        """(?<before>^|[ ]|\[[A-Za-z0-9]\]|\[\*\]|[A-Za-z0-9])(?<!href=")(?<!src=")(?!\S*youtu)(?<inner>(http://|https://|ftp://)(?:[\w-]+\.)+[\w-]+(?:/[\w-./?%&=+;,:#~/(/)$]*[^.<|^.\[])?)""",
                        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    "${before}<a {0} {1} href=\"${inner}\" title=\"${inner}\">${inner}&nbsp;<i class=\"fa fa-external-link-alt\"></i></a>"
                        .Replace("{0}", target).Replace("{1}", noFollow),
                    [
                        "before"
                    ],
                    [string.Empty]) { RuleRank = 13 });

            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        """(?<before>^|[ ]|\[[A-Za-z0-9]\]|\[\*\]|[A-Za-z0-9])(?<!href=")(?<!src=")(?<inner>(http://|https://)(www.)?youtube\.com\/watch\?v=(?<videoId>[A-Za-z0-9._%-]*)(\&\S+)?)""",
                        RegexOptions.Multiline | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    "${before}<div data-oembed-url=\"//youtube.com/embed/${videoId}\" class=\"ratio ratio-16x9\"><iframe title=\"YouTube\" src=\"//youtube.com/embed/${videoId}?hd=1\"></iframe></div>",
                    [
                        "before", "videoId"
                    ],
                    [string.Empty]) {
                                                RuleRank = 8
                                            });

            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        """(?<before>^|[ ]|\[[A-Za-z0-9]\]|\[\*\]|[A-Za-z0-9])(?<!href=")(?<!src=")(?<inner>(http://|https://)youtu\.be\/(?<videoId>[A-Za-z0-9._%-]*)(\&\S+)?)""",
                        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    "${before}<div data-oembed-url=\"//youtube.com/embed/${videoId}\" class=\"ratio ratio-16x9\"><iframe title=\"YouTube\" src=\"//youtube.com/embed/${videoId}?hd=1\"></iframe></div>",
                    [
                        "before", "videoId"
                    ],
                    [string.Empty]) {
                                                RuleRank = 9
                                            });

            // font
            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    @"\[font=(?<font>([-a-z0-9, ]*))\](?<inner>(.*?))\[/font\]",
                    "<span style=\"font-family:${font}\">${inner}</span>",
                    Options,
                    ["font"]));

            // color
            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    @"\[color=(?<color>(\#?[-a-z0-9]*))\](?<inner>(.*?))\[/color\]",
                    "<span style=\"color:${color}\">${inner}</span>",
                    Options,
                    ["color"]));

            // lists
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(@"\[list\](\r?\n)*(?<inner>(.*?))\[/list\]", "<ul>${inner}</ul>", Options) {
                    RuleRank = 17
                });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=1\](\r?\n)*(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:decimal\">${inner}</ol>",
                    RegexOptions.Singleline) {
                                                 RuleRank = 18
                                             });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=i\](\r?\n)*(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:lower-roman\">${inner}</ol>",
                    RegexOptions.Singleline) {
                                                 RuleRank = 19
                                             });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=I\](\r?\n)*(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:upper-roman\">${inner}</ol>",
                    RegexOptions.Singleline) {
                                                 RuleRank = 20
                                             });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=a\](\r?\n)*(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:lower-alpha\">${inner}</ol>",
                    RegexOptions.Singleline) {
                                                 RuleRank = 21
                                             });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=A\](\r?\n)*(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:upper-alpha\">${inner}</ol>",
                    RegexOptions.Singleline) {
                                                 RuleRank = 22
                                             });

            // bullets
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(@"\[\*\](?<inner>(.*?))(\r?\n)+", "<li>${inner}</li>", Options) {
                    RuleRank = 14
                });

            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[li\]", "<li>", Options) { RuleRank = 15 });
            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[/li\]", "</li>", Options) { RuleRank = 16 });

            // alignment
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[center\](?<inner>(.*?))\[/center\]",
                    "<div align=\"center\">${inner}</div>",
                    Options));
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[left\](?<inner>(.*?))\[/left\]",
                    "<div align=\"left\">${inner}</div>",
                    Options));
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[right\](?<inner>(.*?))\[/right\]",
                    "<div align=\"right\">${inner}</div>",
                    Options));

            // indent
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[indent\](?<inner>(.*?))\[/indent\]",
                    "<div style=\"margin-inline-start:40px\">${inner}</div>",
                    Options));

            // Tables
            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[td\]", "<td>", Options));
            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[/td\]", "</td>", Options));

            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[tr\]", "<tr>", Options));
            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[/tr\]", "</tr>", Options));

            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[table\](?<inner>(.*?))\[/table\]",
                    "<table class=\"table table-striped\">${inner}</table>",
                    Options));

            string imageHtml;
            string imageHtmlWithDesc;

            if (messageId > 0)
            {
                imageHtml =
                    $"<a href=\"${{http}}${{inner}}\" data-toggle=\"lightbox\" {ImageGallery}><img src=\"${{http}}${{inner}}\" alt=\"{PostedImageAlt}\" class=\"img-user-posted img-thumbnail\" onerror=\"this.style.display='none'\" style=\"max-height:${{height}}px;\"></a>";
                imageHtmlWithDesc =
                    $"<a href=\"${{http}}${{inner}}\" title=\"${{description}}\" data-toggle=\"lightbox\" {ImageGallery}><img src=\"${{http}}${{inner}}\" alt=\"${{description}}\" class=\"img-user-posted img-thumbnail\" onerror=\"this.style.display='none'\" style=\"max-height:${{height}}px;\"></a>";
            }
            else
            {
                imageHtml =
                    $"<img src=\"${{http}}${{inner}}\" alt=\"{PostedImageAlt}\" class=\"img-user-posted img-thumbnail\" onerror=\"this.style.display='none'\" style=\"max-height:${{height}}px;\">";
                imageHtmlWithDesc =
                    "<img src=\"${http}${inner}\" alt=\"${description}\" title=\"${description}\" class=\"img-user-posted img-thumbnail\" onerror=\"this.style.display='none'\" style=\"max-height:${height}px;\">";
            }

            // image
            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[img\](?<http>(http://)|(https://)|(ftp://)|(ftps://))?(?<inner>((?!.+logout)[^""\r\n\]\[]+?\.((googleusercontent[^\[]*)|(webp[^\[]*)|(svg[^\[]*)|(jpg[^\[]*)|(jpeg[^\[]*)|(bmp[^\[]*)|(png[^\[]*)|(gif[^\[]*)|(tif[^\[]*)|(ashx[^\[]*)|(php[^\[]*)|(aspx[^\[]*))))\[/img\]",
                        Options | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    imageHtml,
                    [
                        "http", "height"
                    ],
                    ["http://", boardSettings().ImageThumbnailMaxHeight.ToString()]) {
                    RuleRank = 70
                });

            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[img=(?<http>(http://)|(https://)|(ftp://)|(ftps://))?(?<inner>((?!.+logout)[^""\r\n\]\[]+?\.((googleusercontent[^\[]*)|(webp[^\]\[/img\]]*)|(svg[^\]\[/img\]]*)|(jpg[^\]\[/img\]]*)|(jpeg[^\[\[/img\]]*)|(bmp[^\[\[/img\]]*)|(png[^\]\[/img\]]*)|(gif[^\]\[/img\]]*)|(tif[^\]\[/img\]]*)|(ashx[^\]\[/img\]]*)|(php[^\]\[/img\]]*)|(aspx[^\]\[/img\]]*))))\]\[/img\]",
                        Options | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    imageHtml,
                    [
                        "http", "height"
                    ],
                    ["http://", boardSettings().ImageThumbnailMaxHeight.ToString()]) {
                    RuleRank = 71
                });

            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[img=(?<http>(http://)|(https://)|(ftp://)|(ftps://))?(?<inner>((?!.+logout)[^""\r\n\]\[]+?\.((googleusercontent[^\[]*)|(webp[^\]]*)|(svg[^\]]*)|(jpg[^\]]*)|(jpeg[^\]]*)|(bmp[^\]]*)|(png[^\]]*)|(gif[^\]]*)|(tif[^\]]*)|(ashx[^\]]*)|(php[^\]]*)|(aspx[^\]]*))))\](?<description>[^\[]*)\[/img\]",
                        Options | RegexOptions.Compiled,
                        Constants.RegexTimeout),
                    imageHtmlWithDesc,
                    [
                        "http", "description", "height"
                    ],
                    ["http://", string.Empty, boardSettings().ImageThumbnailMaxHeight.ToString()]) {
                    RuleRank = 72
                });

            // basic hr and br rules
            var horizontalLineRule = new SingleRegexReplaceRule(
                "^[-][-][-][-][-]*[\r]?[\n]",
                "<hr />",
                RegexOptions.IgnoreCase | RegexOptions.Multiline);

            // Multiline, since ^ must match beginning of line
            var breakRule = new SingleRegexReplaceRule(
                                "\r\n",
                                "<br />",
                                RegexOptions.IgnoreCase | RegexOptions.Multiline) {
                                RuleRank = horizontalLineRule.RuleRank + 1
                            };

            // Ensure the newline rule is processed after the HR rule, otherwise the newline characters in the HR regex will never match
            ruleEngine.AddRule(horizontalLineRule);

            if (boardSettings().EditorEnterMode is EnterMode.Br)
            {
                ruleEngine.AddRule(breakRule);
            }
            else
            {
                ruleEngine.AddRule(isEditMode ? breakRule : new SingleRegexReplaceRule("\r\n", "</p>", Options));
            }

            if (!isEditMode)
            {
                var breakRule2 = new SingleRegexReplaceRule(
                                     "\n\n",
                                     "<br /><br />",
                                     RegexOptions.IgnoreCase | RegexOptions.Multiline) {
                                     RuleRank = horizontalLineRule.RuleRank + 2
                                 };

                ruleEngine.AddRule(breakRule2);
            }
        }

        // add rule for code block type with syntax highlighting
        ruleEngine.AddRule(
            new SyntaxHighlighterRegexReplaceRule(
                new Regex(
                    @"\[code=(?<language>[^\]]*)\](?<inner>(.*?))\[/code\]\r\n|\[code=(?<language>[^\]]*)\](?<inner>(.*?))\[/code\]",
                    Options | RegexOptions.NonBacktracking),
                """<div class="code">${inner}</div>""") {
                                                            RuleRank = 2
                                                        });

        // note
        ruleEngine.AddRule(
            new VariableRegexReplaceRule(
                @"\[note=(?<type>([-a-z, ]*))\](?<inner>(.*?))\[/note\]",
                "<div class=\"alert alert-${type}\" role=\"alert\">${inner}</div>",
                Options,
                ["type"]));

        // handle custom BBCode
        this.AddCustomBBCodeRules(ruleEngine);

        // add rule for code block type with no syntax highlighting
        ruleEngine.AddRule(
            new SyntaxHighlighterRegexReplaceRule(
                new Regex(
                    @"\[code\](?<inner>(.*?))\[/code\]\r\n|\[code\](?<inner>(.*?))\[/code\]",
                    Options | RegexOptions.NonBacktracking,
                    Constants.RegexTimeout),
                """<div class="code">${inner}</div>"""));

        ruleEngine.AddRule(
            new QuoteRegexReplaceRule(
                // the line breaks before and after the quote belong to it (a quote is a block), the rule
                // runs before the line breaks become <br /> (the text of the quote stays text for the later rules)
                @"(?:\r?\n)*\[quote(?:=(?<quote>[^\]]*))?\](?<inner>(?:(?!\[quote[=\]]).)*?)\[/quote\](?:\r?\n)*",
                // ${quote}: the header with the author (or the start of the collapsed quote)
                """<blockquote class="${quoteClass}">${quote}<div class="bbcode-quote-text">${quoteText}</div>${quoteEnd}</blockquote>""",
                Options) { RuleRank = 49 });

        // a [quote] or [/quote] without its partner stays text: a lone opening tag opened html that was
        // never closed, a lone closing tag closed the divs of the page
    }

    /// <summary>
    /// Replaces the placeholder of the alternative text of the images without a description (<c>[img]url[/img]</c>)
    /// with the text <c>POSTED_IMAGE</c> of the page <c>COMMON</c> in the language of the reader.
    /// </summary>
    /// <param name="html">
    /// The html of the message.
    /// </param>
    /// <returns>
    /// The html with the localized alternative texts.
    /// </returns>
    public string LocalizePostedImageAlt(string html)
    {
        const string Placeholder = $"alt=\"{PostedImageAlt}\"";

        if (html.IsNotSet())
        {
            return html;
        }

        // the WYSIWYG editor saved an image without a description with its address as the description
        // ([img=url]url[/img]): the address is no alternative text
        if (html.Contains("img-user-posted", StringComparison.Ordinal))
        {
            html = ImageAddressAsAltRegex().Replace(html, $"${{img}}{Placeholder}");
        }

        if (!html.Contains(Placeholder, StringComparison.Ordinal))
        {
            return html;
        }

        var text = WebUtility.HtmlEncode(localization().GetText("COMMON", "POSTED_IMAGE"));

        return html.Replace(Placeholder, $"alt=\"{text}\"", StringComparison.Ordinal);
    }

    /// <summary>
    /// Sets the gallery of the images of a post (the replace rules are cached for all posts).
    /// </summary>
    /// <param name="html">
    /// The html of the message.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// The html with the gallery of the post.
    /// </returns>
    public string SetImageGallery(string html, int messageId)
    {
        return html.IsNotSet()
                   ? html
                   : html.Replace(ImageGallery, $"data-gallery=\"gallery-{messageId}\"", StringComparison.Ordinal);
    }

    /// <summary>
    /// Replaces the <c>[localization=tag]default[/localization]</c> codes of a custom BB code element (script,
    /// css...) by the text of the tag of the language page <c>BBCODEMODULE</c>, or by the default text.
    /// </summary>
    /// <param name="strToLocalize">
    /// The string to localize.
    /// </param>
    /// <returns>
    /// The localized string.
    /// </returns>
    public string LocalizeCustomBBCodeElement(string strToLocalize)
    {
        var regExSearch = new Regex(
            @"\[localization=(?<tag>[^\]]*)\](?<inner>(.+?))\[/localization\]",
            Options,
            Constants.RegexTimeout);

        var sb = new StringBuilder(strToLocalize);

        var m = regExSearch.Match(strToLocalize);

        while (m.Success)
        {
            // get the localization tag...
            var tagValue = m.Groups["tag"].Value;
            var defaultValue = m.Groups["inner"].Value;

            // remove old code...
            sb.Remove(m.Groups[0].Index, m.Groups[0].Length);

            // insert localized value...
            var localValue = defaultValue;

            if (localization().GetTextExists("BBCODEMODULE", tagValue))
            {
                localValue = localization().GetText("BBCODEMODULE", tagValue);
            }

            sb.Insert(m.Groups[0].Index, localValue);
            m = regExSearch.Match(sb.ToString());
        }

        return sb.ToString();
    }

    /// <summary>
    /// Converts a string containing BBCode to the equivalent HTML string.
    /// </summary>
    /// <param name="inputString">
    /// Input string containing BBCode to convert to HTML
    /// </param>
    /// <param name="doFormatting">
    /// Whether the formatting BB codes are converted.
    /// </param>
    /// <param name="targetBlankOverride">
    /// Whether the links open in a new window.
    /// </param>
    /// <returns>
    /// The HTML.
    /// </returns>
    public async Task<string> MakeHtmlAsync(string inputString, bool doFormatting, bool targetBlankOverride)
    {
        var ruleEngine = this.ProcessReplaceRulesFactory(
            [doFormatting, targetBlankOverride, boardSettings().UseNoFollowLinks]);

        if (!ruleEngine.HasRules)
        {
            this.CreateBBCodeRules(
                0,
                ruleEngine,
                doFormatting,
                targetBlankOverride,
                boardSettings().UseNoFollowLinks);
        }

        return this.LocalizePostedImageAlt(await ruleEngine.ProcessAsync(inputString));
    }

    /// <summary>
    /// Registers the display scripts and styles of all custom BB codes on the current page.
    /// </summary>
    public void RegisterCustomBBCodeInlineElements()
    {
        this.RegisterCustomBBCodeInlineElements(null);
    }

    /// <summary>
    /// Registers the display scripts and styles of all custom BB codes on the current page, and with an editor
    /// id also their editor scripts (<c>{editorid}</c> in the scripts is replaced by the id).
    /// </summary>
    /// <param name="editorId">
    /// The id of the editor; empty for no editor scripts.
    /// </param>
    public void RegisterCustomBBCodeInlineElements(string editorId)
    {
        var codes = this.GetCustomBBCodes();
        const string scriptId = "custombbcode";
        var javaScriptScriptBuilder = new StringBuilder();
        var cssBuilder = new StringBuilder();

        codes.ForEach(
            row =>
            {
                string displayScript = null;
                string editScript = null;

                if (row.DisplayJS.IsSet())
                {
                    displayScript = this.LocalizeCustomBBCodeElement(row.DisplayJS.Trim());
                }

                if (editorId.IsSet() && row.EditJS.IsSet())
                {
                    editScript = this.LocalizeCustomBBCodeElement(row.EditJS.Trim());

                    // replace any instances of editor ID in the javascript in case the ID is needed
                    editScript = editScript.Replace("{editorid}", editorId);
                }

                if (displayScript.IsSet() || editScript.IsSet())
                {
                    javaScriptScriptBuilder.AppendLine($"{displayScript}\r\n{editScript}");
                }

                // see if there is any CSS associated with this BBCode
                if (row.DisplayCSS.IsSet())
                {
                    // yes, add it into the builder
                    cssBuilder.AppendLine(this.LocalizeCustomBBCodeElement(row.DisplayCSS.Trim()));
                }
            });

        if (javaScriptScriptBuilder.ToString().Trim().Length > 0)
        {
            boardContext.InlineElements.InsertJsBlock($"{scriptId}_script", javaScriptScriptBuilder.ToString());
        }

        if (cssBuilder.ToString().Trim().Length > 0)
        {
            // register the CSS from all custom bbcode...
            boardContext.InlineElements.InsertInternalCss($"{scriptId}_css", cssBuilder.ToString());
        }
    }

    /// <summary>
    ///     Gets the custom BB codes of the board in their execution order (cached).
    /// </summary>
    /// <returns> The custom BB codes. </returns>
    public IEnumerable<Types.Models.BBCode> GetCustomBBCodes()
    {
        return dataCache.GetOrSet(
            Constants.Cache.CustomBBCode,
            // in the execution order of the codes, lowest first (it was not used, the order of the database was used)
            () => bbCodeRepository.GetByBoardId().OrderBy(b => b.ExecOrder).ThenBy(b => b.ID)
                .ToList());
    }

    /// <summary>
    ///     Gets the custom BB codes of the board in their execution order (cached).
    /// </summary>
    /// <returns> The custom BB codes. </returns>
    public async Task<IEnumerable<Types.Models.BBCode>> GetCustomBBCodesAsync()
    {
        // the same cached list as GetCustomBBCodes (a cached task under the same key was never found by it,
        // the list was loaded from the database again on every call, and the other way round)
        var cached = dataCache.Get<List<Types.Models.BBCode>>(Constants.Cache.CustomBBCode);

        if (cached != null)
        {
            return cached;
        }

        var list = (await bbCodeRepository.GetByBoardIdAsync())
            .OrderBy(b => b.ExecOrder).ThenBy(b => b.ID).ToList();

        return dataCache.GetOrSet(Constants.Cache.CustomBBCode, () => list);
    }

    /// <summary>
    /// Adds the replace rules of the custom BB codes that are not rendered by a module class.
    /// </summary>
    /// <param name="rulesEngine">
    /// The rules engine the rules are added to.
    /// </param>
    protected void AddCustomBBCodeRules(IProcessReplaceRules rulesEngine)
    {
        var bbcodeTable = this.GetCustomBBCodes();

        // handle custom bbcodes row by row...
        bbcodeTable.Where(codeRow => !(codeRow.UseModule ?? false) && codeRow.SearchRegex.IsSet()).ForEach(
            codeRow =>
            {
                if (codeRow.Variables.IsSet())
                {
                    // handle variables...
                    var variables = codeRow.Variables.Split(';');

                    var rule = new VariableRegexReplaceRule(
                                   codeRow.SearchRegex,
                                   codeRow.ReplaceRegex,
                                   Options,
                                   variables) { RuleRank = 50 };

                    rulesEngine.AddRule(rule);
                }
                else
                {
                    // just standard replace...
                    var rule = new SimpleRegexReplaceRule(codeRow.SearchRegex, codeRow.ReplaceRegex, Options) {
                                   RuleRank = 50
                               };

                    rulesEngine.AddRule(rule);
                }
            });
    }
}