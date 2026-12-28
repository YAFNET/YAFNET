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

namespace YAF.Core.BBCode;

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.UI;

using YAF.Core.BBCode.ReplaceRules;
using YAF.Types.Constants;

/// <summary>
/// The BBCode Class to Format Message From BB Code to HTML and Reverse.
/// </summary>
public class BBCode : IBBCode, IHaveServiceLocator
{
    /* Ederon : 6/16/2007 - conventions */

    /// <summary>
    ///   The _options.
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
    ///   An image of a post whose alternative text is its address (<c>[img=url]url[/img]</c>).
    /// </summary>
    private readonly static Regex ImageAddressAsAltRegex = new(
        @"(?<img><img src=""(?<src>[^""]*)"" )alt=""\k<src>""",
        RegexOptions.Compiled,
        TimeSpan.FromSeconds(1));

    /// <summary>
    /// Initializes a new instance of the <see cref="BBCode"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    /// <param name="processReplaceRulesFactory">
    /// The process replace rules factory.
    /// </param>
    public BBCode(
        IServiceLocator serviceLocator,
        Func<IEnumerable<bool>, IProcessReplaceRules> processReplaceRulesFactory)
    {
        this.ServiceLocator = serviceLocator;
        this.ProcessReplaceRulesFactory = processReplaceRulesFactory;
    }

    /// <summary>
    ///   Gets or sets ProcessReplaceRulesFactory.
    /// </summary>
    public Func<IEnumerable<bool>, IProcessReplaceRules> ProcessReplaceRulesFactory { get; set; }

    /// <summary>
    ///   Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets CustomBBCode.
    /// </summary>
    protected IDictionary<Types.Models.BBCode, Regex> CustomBBCode =>
        this.Get<IObjectStore>().GetOrSet(
            "CustomBBCodeRegExDictionary",
            () =>
                {
                    var bbcodeTable = this.GetCustomBBCode();

                    var dictionary = new Dictionary<Types.Models.BBCode, Regex>();

                    // a bb code with an invalid search expression is skipped (and logged), it must not break the
                    // display of all posts
                    bbcodeTable.Where(b => (b.UseModule ?? false) && b.ModuleClass.IsSet() && b.SearchRegex.IsSet())
                        .ForEach(
                            codeRow =>
                                {
                                    try
                                    {
                                        dictionary.Add(codeRow, new Regex(codeRow.SearchRegex, Options, RegexHelper.Timeout));
                                    }
                                    catch (ArgumentException ex)
                                    {
                                        this.Get<ILoggerService>().Error(
                                            ex,
                                            $"Invalid search expression of the bb code {codeRow.Name}");
                                    }
                                });

                    return (IDictionary<Types.Models.BBCode, Regex>)dictionary;
                });

    /// <summary>
    /// Formats the message with Custom BBCodes
    /// </summary>
    /// <param name="message">
    /// The message.
    /// </param>
    /// <param name="flags">
    /// The Message flags.
    /// </param>
    /// <param name="displayUserId">
    /// The display user id.
    /// </param>
    /// <param name="messageId">
    /// The message id.
    /// </param>
    /// <returns>
    /// Returns the formatted Message.
    /// </returns>
    public string FormatMessageWithCustomBBCode(
        string message,
        MessageFlags flags,
        int? displayUserId,
        int? messageId)
    {
        var workingMessage = message;

        // handle custom bbcodes row by row...
        this.CustomBBCode.ForEach(
            keyPair =>
                {
                    var codeRow = keyPair.Key;

                    // a missing module class (e.g. a removed extension) skips the bb code, the posts are still shown
                    var module = Type.GetType(codeRow.ModuleClass, false, false);

                    if (module == null || !typeof(BBCodeControl).IsAssignableFrom(module))
                    {
                        this.Get<ILoggerService>().Warn(
                            $"The module class {codeRow.ModuleClass} of the bb code {codeRow.Name} was not found");
                        return;
                    }

                    Match match;

                    do
                    {
                        match = keyPair.Value.Match(workingMessage);

                        if (!match.Success)
                        {
                            continue;
                        }

                        var sb = new StringBuilder();

                        var paramDic = new Dictionary<string, string> { { "inner", match.Groups["inner"].Value } };

                        // "inner", a duplicate or an empty name in the list of the variables is no error
                        foreach (var name in (codeRow.Variables ?? string.Empty).Split(';').Select(v => v.Trim())
                                     .Where(v => v.IsSet()))
                        {
                            paramDic[name] = match.Groups[name].Value;
                        }

                        sb.Append(workingMessage[..match.Groups[0].Index]);

                        // create/render the control...
                        var customModule = (BBCodeControl)Activator.CreateInstance(module);

                        // assign parameters...
                        customModule.CurrentMessageFlags = flags;
                        customModule.DisplayUserID = displayUserId;
                        customModule.MessageID = messageId;
                        customModule.Parameters = paramDic;

                        // render this control...
                        sb.Append(customModule.RenderToString());

                        sb.Append(workingMessage[(match.Groups[0].Index + match.Groups[0].Length)..]);

                        workingMessage = sb.ToString();
                    }
                    while (match.Success);
                });

        return workingMessage;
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
    public string ConvertHtmlToBBCodeForEdit(string message)
    {
        const bool DoFormatting = true;
        const bool TargetBlankOverride = false;
        const bool ForBBCodeEditing = true;

        // get the rules engine from the creator...
        var ruleEngine = this.ProcessReplaceRulesFactory(
        [
            DoFormatting, TargetBlankOverride, this.Get<BoardSettings>().UseNoFollowLinks, ForBBCodeEditing
        ]);

        if (!ruleEngine.HasRules)
        {
            this.CreateHtmlRules(ruleEngine);
        }

        ruleEngine.Process(ref message);

        return message;
    }

    /// <summary>
    /// Creates the rules that convert HTML to <see cref="BBCode"/>
    /// </summary>
    /// <param name="ruleEngine">
    /// The rule Engine.
    /// </param>
    public void CreateHtmlRules(IProcessReplaceRules ruleEngine)
    {
        // alignment
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<div align=\"center\">(?<inner>(.*?))</div>",
                "[center]${inner}[/center]",
                Options));
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<div align=\"left\">(?<inner>(.*?))</div>",
                "[left]${inner}[/left]",
                Options));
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
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule("<ul>(?<inner>(.*?))</ul>", "[list]${inner}[/list]", Options));

        ruleEngine.AddRule(
            new SimpleRegexReplaceRule(
                "<ol type=\"1\">(?<inner>(.*?))</ol>",
                "[list=1]${inner}[/list]",
                RegexOptions.Singleline));
        // an ordered list without a type is numbered (it was converted to roman numerals)
        ruleEngine.AddRule(
            new SimpleRegexReplaceRule("<ol>(?<inner>(.*?))</ol>", "[list=1]${inner}[/list]", Options));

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
            new SimpleRegexReplaceRule(
                "<div align=\"left\">(?<inner>(.*?))</div>",
                "[left]${inner}[/left]",
                Options));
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
                "<div style=\"margin-left:40px\">(?<inner>(.*?))</div>",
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
                Options)
                {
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

        ruleEngine.AddRule(new SimpleRegexReplaceRule("&nbsp;", string.Empty, Options) { RuleRank = 90 });

        // remove remaining tags
        ruleEngine.AddRule(new SimpleRegexReplaceRule("<[^>]+>", string.Empty, Options) { RuleRank = 100 });
    }

    /// <summary>
    /// Creates the rules that convert <see cref="BBCode"/> to HTML
    /// </summary>
    /// <param name="messageId">
    /// The message Id: the images of a post (greater than 0) are links to its gallery (lightbox). The rules are
    /// cached for all posts, the id itself is set by <see cref="SetImageGallery"/>.
    /// </param>
    /// <param name="ruleEngine">
    /// The rule Engine.
    /// </param>
    /// <param name="doFormatting">
    /// The do Formatting.
    /// </param>
    /// <param name="targetBlankOverride">
    /// The target Blank Override.
    /// </param>
    /// <param name="useNoFollow">
    /// The use No Follow.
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
        var target = this.Get<BoardSettings>().BlankLinks || targetBlankOverride
                         ? "target=\"_blank\""
                         : string.Empty;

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
                    new Regex(@"\[code(?:=[^\]]*)?\].*?\[/code\]|\[noparse\](?<inner>(.*?))\[/noparse\]", Options | RegexOptions.Compiled, RegexHelper.Timeout),
                    @"${inner}"));

            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    new Regex(@"\[B\](?<inner>(.*?))\[/B\]", Options | RegexOptions.Compiled, RegexHelper.Timeout),
                    "<strong>${inner}</strong>"));

            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(@"\[S\](?<inner>(.*?))\[/S\]", "<s>${inner}</s>", Options));

            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(@"\[I\](?<inner>(.*?))\[/I\]", "<em>${inner}</em>", Options));

            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(@"\[U\](?<inner>(.*?))\[/U\]", "<u>${inner}</u>", Options));
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(@"\[h\](?<inner>(.*?))\[/h\]", "<mark>${inner}</mark>", Options));

            // e-mails
            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[email=(?<email>[^""\r\n\]\[]*)\](?<inner>([^""\r\n\]\[]+?))\[/email\]",
                        Options | RegexOptions.Compiled,
                        RegexHelper.Timeout),
                    "<a href=\"mailto:${email}\">${inner}&nbsp;<i class=\"fa fa-external-link-alt\"></i></a>",
                    ["email"]));

            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    new Regex(
                        @"\[email[^\]]*\](?<inner>([^""\r\n\]\[]+?))\[/email\]",
                        Options | RegexOptions.Compiled,
                        RegexHelper.Timeout),
                    """<a href="mailto:${inner}">${inner}</a>"""));

            // urls
            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[url\=(?<http>(http://)|(https://)|(ftp://)|(ftps://))?(?<url>(?!\s*(?:javascript|data|vbscript|file)\s*:)[^""\x00-\x1F\]\[]*?)\](?<inner>(.+?))\[/url\]",
                        Options | RegexOptions.Compiled,
                        RegexHelper.Timeout),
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
                        RegexHelper.Timeout),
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
                        RegexHelper.Timeout),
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
                        RegexHelper.Timeout),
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
                        RegexHelper.Timeout),
                    "${before}<div data-oembed-url=\"//youtube.com/embed/${videoId}\" class=\"ratio ratio-16x9\"><iframe src=\"//youtube.com/embed/${videoId}?hd=1\"></iframe></div>",
                    [
                        "before", "videoId"
                    ],
                    [string.Empty])
                    {
                        RuleRank = 8
                    });

            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        """(?<before>^|[ ]|\[[A-Za-z0-9]\]|\[\*\]|[A-Za-z0-9])(?<!href=")(?<!src=")(?<inner>(http://|https://)youtu\.be\/(?<videoId>[A-Za-z0-9._%-]*)(\&\S+)?)""",
                        RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled,
                        RegexHelper.Timeout),
                    "${before}<div data-oembed-url=\"//youtube.com/embed/${videoId}\" class=\"ratio ratio-16x9\"><iframe src=\"//youtube.com/embed/${videoId}?hd=1\"></iframe></div>",
                    [
                        "before", "videoId"
                    ],
                    [string.Empty])
                    {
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
                new SimpleRegexReplaceRule(@"\[list\]\r\n(?<inner>(.*?))\[/list\]", "<ul>${inner}</ul>", Options)
                {
                    RuleRank = 17
                });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=1\]\r\n(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:decimal\">${inner}</ol>",
                    RegexOptions.Singleline)
                {
                    RuleRank = 18
                });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=i\]\r\n(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:lower-roman\">${inner}</ol>",
                    RegexOptions.Singleline)
                {
                    RuleRank = 19
                });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=I\]\r\n(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:upper-roman\">${inner}</ol>",
                    RegexOptions.Singleline)
                {
                    RuleRank = 20
                });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=a\]\r\n(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:lower-alpha\">${inner}</ol>",
                    RegexOptions.Singleline)
                {
                    RuleRank = 21
                });
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[list=A\]\r\n(?<inner>(.*?))\[/list\]",
                    "<ol style=\"list-style-type:upper-alpha\">${inner}</ol>",
                    RegexOptions.Singleline)
                {
                    RuleRank = 22
                });

            // bullets
            ruleEngine.AddRule(new SimpleRegexReplaceRule(@"\[\*\](?<inner>(.*?))\r\n", "<li>${inner}</li>", Options) {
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
                    "<div style=\"margin-left:40px\">${inner}</div>",
                    Options));

            // Tables
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[td\]",
                    "<td>",
                    Options));
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[/td\]",
                    "</td>",
                    Options));

            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[tr\]",
                    "<tr>",
                    Options));
            ruleEngine.AddRule(
                new SimpleRegexReplaceRule(
                    @"\[/tr\]",
                    "</tr>",
                    Options));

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
                imageHtml = $"<img src=\"${{http}}${{inner}}\" alt=\"{PostedImageAlt}\" class=\"img-user-posted img-thumbnail\" onerror=\"this.style.display='none'\" style=\"max-height:${{height}}px;\">";
                imageHtmlWithDesc =
                    "<img src=\"${http}${inner}\" alt=\"${description}\" title=\"${description}\" class=\"img-user-posted img-thumbnail\" onerror=\"this.style.display='none'\" style=\"max-height:${height}px;\">";
            }

            // image
            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[img\](?<http>(http://)|(https://)|(ftp://)|(ftps://))?(?<inner>(?!\s*(?:javascript|data|vbscript|file)\s*:)((?!.+logout)[^""\r\n\t\]\[]+?\.((googleusercontent[^\[]*)|(webp[^\[]*)|(svg[^\[]*)|(jpg[^\[]*)|(jpeg[^\[]*)|(bmp[^\[]*)|(png[^\[]*)|(gif[^\[]*)|(tif[^\[]*)|(ashx[^\[]*)|(php[^\[]*)|(aspx[^\[]*))))\[/img\]",
                        Options | RegexOptions.Compiled,
                        RegexHelper.Timeout),
                    imageHtml,
                    [
                        "http", "height"
                    ],
                    ["http://", this.Get<BoardSettings>().ImageThumbnailMaxHeight.ToString()])
                    {
                        RuleRank = 70
                    });

            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[img=(?<http>(http://)|(https://)|(ftp://)|(ftps://))?(?<inner>(?!\s*(?:javascript|data|vbscript|file)\s*:)((?!.+logout)[^""\r\n\t\]\[]+?\.((googleusercontent[^\[]*)|(webp[^\]\[/img\]]*)|(svg[^\]\[/img\]]*)|(jpg[^\]\[/img\]]*)|(jpeg[^\[\[/img\]]*)|(bmp[^\[\[/img\]]*)|(png[^\]\[/img\]]*)|(gif[^\]\[/img\]]*)|(tif[^\]\[/img\]]*)|(ashx[^\]\[/img\]]*)|(php[^\]\[/img\]]*)|(aspx[^\]\[/img\]]*))))\]\[/img\]",
                        Options | RegexOptions.Compiled,
                        RegexHelper.Timeout),
                    imageHtml,
                    [
                        "http", "height"
                    ],
                    ["http://", this.Get<BoardSettings>().ImageThumbnailMaxHeight.ToString()])
                    {
                        RuleRank = 71
                    });

            ruleEngine.AddRule(
                new VariableRegexReplaceRule(
                    new Regex(
                        @"\[img=(?<http>(http://)|(https://)|(ftp://)|(ftps://))?(?<inner>(?!\s*(?:javascript|data|vbscript|file)\s*:)((?!.+logout)[^""\r\n\t\]\[]+?\.((googleusercontent[^\[]*)|(webp[^\]]*)|(svg[^\]]*)|(jpg[^\]]*)|(jpeg[^\]]*)|(bmp[^\]]*)|(png[^\]]*)|(gif[^\]]*)|(tif[^\]]*)|(ashx[^\]]*)|(php[^\]]*)|(aspx[^\]]*))))\](?<description>[^\[]*)\[/img\]",
                        Options | RegexOptions.Compiled,
                        RegexHelper.Timeout),
                    imageHtmlWithDesc,
                    [
                        "http", "description", "height"
                    ],
                    ["http://", string.Empty, this.Get<BoardSettings>().ImageThumbnailMaxHeight.ToString()])
                    {
                        RuleRank = 72
                    });

            // basic hr and br rules
            var horizontalLineRule = new SingleRegexReplaceRule(
                "^[-][-][-][-][-]*[\r]?[\n]",
                "<hr />",
                RegexOptions.IgnoreCase | RegexOptions.Multiline);

            ruleEngine.AddRule(new SingleRegexReplaceRule(@"\[br\]", "</p>", Options));

            // Multiline, since ^ must match beginning of line
            var breakRule = new SingleRegexReplaceRule(
                                "\r\n",
                                "<br />",
                                RegexOptions.IgnoreCase | RegexOptions.Multiline)
                                {
                                    RuleRank = horizontalLineRule.RuleRank + 1
                                };

            // Ensure the newline rule is processed after the HR rule, otherwise the newline characters in the HR regex will never match
            ruleEngine.AddRule(horizontalLineRule);

            if (this.Get<BoardSettings>().EditorEnterMode is EnterMode.Br)
            {
                ruleEngine.AddRule(breakRule);
            }
            else
            {
                ruleEngine.AddRule(isEditMode ? breakRule : new SingleRegexReplaceRule(@"\r\n", "<p>", Options));
            }

            if (!isEditMode)
            {
                var breakRule2 = new SingleRegexReplaceRule(
                                     "\n\n",
                                     "<br /><br />",
                                     RegexOptions.IgnoreCase | RegexOptions.Multiline)
                {
                    RuleRank = horizontalLineRule.RuleRank + 2
                };

                ruleEngine.AddRule(breakRule2);
            }
        }

        // add rule for code block type with syntax highlighting
        ruleEngine.AddRule(
            new SyntaxHighlighterRegexReplaceRule(
                new Regex(@"\[code=(?<language>[^\]]*)\](?<inner>(.*?))\[/code\]\r\n|\[code=(?<language>[^\]]*)\](?<inner>(.*?))\[/code\]", Options, RegexHelper.Timeout),
                """<div class="code">${inner}</div>""")
                {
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
                new Regex(@"\[code\](?<inner>(.*?))\[/code\]\r\n|\[code\](?<inner>(.*?))\[/code\]", Options, RegexHelper.Timeout),
                """<div class="code">${inner}</div>"""));

        ruleEngine.AddRule(
            new QuoteRegexReplaceRule(
                // the innermost quote first, so nested quotes keep their order and attributions;
                // the line breaks before and after the quote belong to it (a quote is a block), the rule
                // runs before the line breaks become <br /> (the text of the quote stays text for the later rules)
                @"(?:\r?\n)*\[quote(?:=(?<quote>[^\]]*))?\](?<inner>(?:(?!\[quote[=\]]).)*?)\[/quote\](?:\r?\n)*",
                // one line: a line break in the html would become a <br /> too;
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
        if (html.Contains("img-user-posted"))
        {
            html = ImageAddressAsAltRegex.Replace(html, $"${{img}}{Placeholder}");
        }

        if (!html.Contains(Placeholder))
        {
            return html;
        }

        var text = System.Net.WebUtility.HtmlEncode(this.Get<ILocalization>().GetText("COMMON", "POSTED_IMAGE"));

        return html.Replace(Placeholder, $"alt=\"{text}\"");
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
        return html.IsNotSet() ? html : html.Replace(ImageGallery, $"data-gallery=\"gallery-{messageId}\"");
    }

    /// <summary>
    /// Handles localization for a Custom BBCode Elements using
    ///   the code [localization=tag]default[/localization]
    /// </summary>
    /// <param name="strToLocalize">
    /// The string to localize.
    /// </param>
    /// <returns>
    /// The localize custom bb code element.
    /// </returns>
    public string LocalizeCustomBBCodeElement(string strToLocalize)
    {
        var regExSearch = new Regex(@"\[localization=(?<tag>[^\]]*)\](?<inner>(.+?))\[/localization\]", Options, RegexHelper.Timeout);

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

            if (this.Get<ILocalization>().GetTextExists("BBCODEMODULE", tagValue))
            {
                localValue = this.Get<ILocalization>().GetText("BBCODEMODULE", tagValue);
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
    /// The do Formatting.
    /// </param>
    /// <param name="targetBlankOverride">
    /// The target Blank Override.
    /// </param>
    /// <returns>
    /// The make html.
    /// </returns>
    public string MakeHtml(string inputString, bool doFormatting, bool targetBlankOverride)
    {
        var ruleEngine = this.ProcessReplaceRulesFactory(
            [doFormatting, targetBlankOverride, this.Get<BoardSettings>().UseNoFollowLinks]);

        if (!ruleEngine.HasRules)
        {
            this.CreateBBCodeRules(
                0,
                ruleEngine,
                doFormatting,
                targetBlankOverride,
                this.Get<BoardSettings>().UseNoFollowLinks);
        }

        ruleEngine.Process(ref inputString);

        return this.LocalizePostedImageAlt(inputString);
    }

    /// <summary>
    /// Helper function that dandles registering "Custom BBCode" JavaScript (if there is any)
    ///   for all the custom BBCode.
    /// </summary>
    /// <param name="currentPage">
    /// The current Page.
    /// </param>
    /// <param name="currentType">
    /// The current Type.
    /// </param>
    public void RegisterCustomBBCodePageElements(Page currentPage, Type currentType)
    {
        this.RegisterCustomBBCodePageElements(currentPage, currentType, null);
    }

    /// <summary>
    /// Helper function that dandles registering "Custom BBCode" JavaScript (if there is any)
    ///   for all the custom BBCode. Defining editorID make the system also show "Editor JS" (if any).
    /// </summary>
    /// <param name="currentPage">
    /// The current Page.
    /// </param>
    /// <param name="currentType">
    /// The current Type.
    /// </param>
    /// <param name="editorID">
    /// The editor ID.
    /// </param>
    public void RegisterCustomBBCodePageElements(Page currentPage, Type currentType, string editorID)
    {
        var codes = this.GetCustomBBCode();
        const string ScriptID = "custombbcode";
        var javaScriptScriptBuilder = new StringBuilder();
        var cssBuilder = new StringBuilder();

        javaScriptScriptBuilder.Append("\r\n");
        cssBuilder.Append("\r\n");

        codes.ForEach(
            row =>
                {
                    string displayScript = null;
                    string editScript = null;

                    if (row.DisplayJS.IsSet())
                    {
                        displayScript = this.LocalizeCustomBBCodeElement(row.DisplayJS.Trim());
                    }

                    if (editorID.IsSet() && row.EditJS.IsSet())
                    {
                        editScript = this.LocalizeCustomBBCodeElement(row.EditJS.Trim());

                        // replace any instances of editor ID in the javascript in case the ID is needed
                        editScript = editScript.Replace("{editorid}", editorID);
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
            BoardContext.Current.PageElements.RegisterJsBlock(
                currentPage,
                $"{ScriptID}_script",
                javaScriptScriptBuilder.ToString());
        }

        if (cssBuilder.ToString().Trim().Length > 0)
        {
            // register the CSS from all custom bbcode...
            BoardContext.Current.PageElements.RegisterCssBlock($"{ScriptID}_css", cssBuilder.ToString());
        }
    }

    /// <summary>
    ///     The get custom bb code.
    /// </summary>
    /// <returns> Returns List with Custom BBCodes </returns>
    public IEnumerable<Types.Models.BBCode> GetCustomBBCode()
    {
        return this.Get<IDataCache>().GetOrSet(
            Constants.Cache.CustomBBCode,
            // in the execution order of the codes, lowest first (it was not used, the order of the database was used)
            () => this.GetRepository<Types.Models.BBCode>().GetByBoardId().OrderBy(b => b.ExecOrder).ThenBy(b => b.ID)
                .ToList());
    }

    /// <summary>
    /// Applies Custom BBCode Rules from the BBCode table
    /// </summary>
    /// <param name="rulesEngine">
    /// The rules Engine.
    /// </param>
    protected void AddCustomBBCodeRules(IProcessReplaceRules rulesEngine)
    {
        var bbcodeTable = this.GetCustomBBCode();

        // handle custom bbcodes row by row...
        bbcodeTable.Where(codeRow => !(codeRow.UseModule ?? false) && codeRow.SearchRegex.IsSet()).ForEach(
            codeRow =>
                {
                    // a bb code with an invalid search expression is skipped (and logged)
                    if (!ValidationHelper.IsValidRegex(codeRow.SearchRegex))
                    {
                        this.Get<ILoggerService>().Warn($"Invalid search expression of the bb code {codeRow.Name}");
                        return;
                    }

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
                        var rule = new SimpleRegexReplaceRule(codeRow.SearchRegex, codeRow.ReplaceRegex, Options)
                                       {
                                           RuleRank = 50
                                       };

                        rulesEngine.AddRule(rule);
                    }
                });
    }
}