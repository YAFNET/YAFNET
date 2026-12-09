/* Yet Another Forum.NET
 * Copyright (C) 2003-2005 Bjørnar Henden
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

 * https://www.apache.org/licenses/LICENSE-2.0

 * Unless required by applicable law or agreed to in writing,
 * software distributed under the License is distributed on an
 * "AS IS" BASIS, WITHOUT WARRANTIES OR CONDITIONS OF ANY
 * KIND, either express or implied.  See the License for the
 * specific language governing permissions and limitations
 * under the License.
 */

namespace YAF.Web.TagHelpers;

/// <summary>
/// Renders the <c>&lt;alert&gt;</c> tag as a Bootstrap alert (<c>&lt;div class="alert alert-{type}" role="alert"&gt;</c>).
/// The text is the content of the tag, the <c>message</c> attribute or the localized text of <c>localized-tag</c>.
/// </summary>
[HtmlTargetElement("alert")]
public class AlertTagHelper : TagHelper, IHaveServiceLocator, IHaveLocalization
{
    /// <summary>
    /// Initializes a new instance of the <see cref="AlertTagHelper"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public AlertTagHelper(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    ///   Gets Localization.
    /// </summary>
    public ILocalization Localization => field ??= this.Get<ILocalization>();

    /// <summary>
    /// Gets or sets the name of the icon shown before the text (without the <c>fa-</c> prefix).
    /// </summary>
    [HtmlAttributeName("icon")]
    public string Icon { get; set; }

    /// <summary>
    /// Gets or sets the CSS class of the icon color (e.g. <c>text-danger</c>).
    /// </summary>
    [HtmlAttributeName("icon-text-color")]
    public string IconTextColor { get; set; }

    /// <summary>
    /// Gets or sets additional CSS classes of the alert.
    /// </summary>
    [HtmlAttributeName("class")]
    public string CssClass { get; set; }

    /// <summary>
    /// Gets or sets the type of the alert (the Bootstrap color, e.g. <c>danger</c>, <c>info</c>).
    /// </summary>
    [HtmlAttributeName("type")]
    public MessageTypes Type { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the alert has a close button.
    /// </summary>
    [HtmlAttributeName("dismissible")]
    public bool Dismissible { get; set; }

    /// <summary>
    /// Gets or sets the page of the localized text (the page of the current page if not set).
    /// </summary>
    public string LocalizedPage { get; set; }

    /// <summary>
    /// Gets or sets the tag of the localized text, used if the tag has no content and no message.
    /// </summary>
    public string LocalizedTag { get; set; }

    /// <summary>
    /// Gets or sets the value for <c>{0}</c> in the localized text.
    /// </summary>
    /// <value>The value for <c>{0}</c>.</value>
    public string LocalizedParam0 { get; set; }

    /// <summary>
    /// Gets or sets the text (HTML) of the alert, used if the tag has no content.
    /// </summary>
    public string Message { get; set; }

    /// <summary>
    ///   Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Renders the alert: the icon, the text and, if dismissible, the close button.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <param name="output">
    /// The output.
    /// </param>
    public async override Task ProcessAsync(TagHelperContext context, TagHelperOutput output)
    {
        output.TagName = HtmlTag.Div;

        var cssClassAttribute = this.CssClass.IsSet() ? $" {this.CssClass}" :
                                    string.Empty;
        output.Attributes.Add(
            HtmlAttribute.Class,
            this.Dismissible
                ? $"text-break alert alert-{this.Type} alert-dismissible fade show{cssClassAttribute}"
                : $"text-break alert alert-{this.Type}{cssClassAttribute}");

        output.Attributes.Add(HtmlAttribute.Role, "alert");

        if (this.Icon.IsSet())
        {
            var iconTag = new TagBuilder(HtmlTag.I);

            iconTag.AddCssClass($"fa fa-{this.Icon} {this.IconTextColor} me-1");

            output.Content.AppendHtml(iconTag);
        }

        var childContent = await output.GetChildContentAsync();

        if (childContent is {IsEmptyOrWhiteSpace: false})
        {
            output.Content = childContent;
        }
        else
        {
            if (this.Message.IsSet())
            {
                output.Content.AppendHtml(this.Message);
            }
            else
            {
                if (this.LocalizedTag.IsSet())
                {
                    var text = this.LocalizedPage.IsSet()
                        ? this.GetText(this.LocalizedPage, this.LocalizedTag).FormatWith(this.LocalizedParam0)
                        : this.GetText(this.LocalizedTag).FormatWith(this.LocalizedParam0);

                    output.Content.AppendHtml(text);
                }
            }
        }

        if (!this.Dismissible)
        {
            return;
        }

        var closeButton = new TagBuilder(HtmlTag.Button);

        closeButton.MergeAttribute(HtmlAttribute.Type, HtmlTag.Button);
        closeButton.AddCssClass("btn-close");
        closeButton.MergeAttribute("data-bs-dismiss", "alert");
        closeButton.MergeAttribute(HtmlAttribute.AriaLabel, "close");

        output.Content.AppendHtml(closeButton);
    }
}