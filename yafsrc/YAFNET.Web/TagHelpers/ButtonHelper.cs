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

namespace YAF.Web.TagHelpers;

using System.ComponentModel;

using Microsoft.AspNetCore.Mvc.ViewFeatures;

using YAF.Types.Constants;

/// <summary>
/// Turns every <c>button</c> and <c>a</c> tag into a Bootstrap button: adds the button style and size classes, an
/// id, the <c>type</c>, an icon, a (localized) text and title, and the Bootstrap data attributes for modals,
/// dropdowns, collapses, popovers and confirm dialogs.
/// </summary>
/// <seealso cref="TagHelper" />
/// <seealso cref="IHaveServiceLocator" />
[HtmlTargetElement("button")]
[HtmlTargetElement("a")]
public class ButtonHelper : TagHelper, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ButtonHelper"/> class.
    /// </summary>
    /// <param name="serviceLocator">The service locator.</param>
    /// <param name="html">The HTML helper (to render the icon badge).</param>
    public ButtonHelper(IServiceLocator serviceLocator, IHtmlHelper html)
    {
        this.ServiceLocator = serviceLocator;
        this.html = html;
    }

    /// <summary>
    /// Gets or sets the button style (the Bootstrap button classes, e.g. <c>btn btn-primary</c>).
    /// </summary>
    /// <value>The button style; <see cref="YAF.Types.Constants.ButtonStyle.None"/> adds no button class.</value>
    [DefaultValue(ButtonStyle.None)]
    public ButtonStyle ButtonStyle { get; set; }

    /// <summary>
    /// Gets or sets the size of the button (<c>btn-sm</c>, <c>btn-lg</c>).
    /// </summary>
    /// <value>The size of the button.</value>
    [DefaultValue(ButtonSize.Normal)]
    public ButtonSize ButtonSize { get; set; }

    /// <summary>
    /// Gets or sets the name of the icon shown before the text (without the <c>fa-</c> prefix).
    /// </summary>
    /// <value>
    /// The name of the icon.
    /// </value>
    public string Icon { get; set; }

    /// <summary>
    /// Gets or sets the name of a second icon shown as badge on the icon.
    /// </summary>
    /// <value>The name of the badge icon.</value>
    public string IconBade { get; set; }

    /// <summary>
    /// Gets or sets the icon style class (e.g. <c>fas</c>, <c>far</c>).
    /// </summary>
    /// <value>
    /// The icon style class; <c>fa</c> if not set.
    /// </value>
    public string IconCssClass { get; set; }

    /// <summary>
    /// Gets or sets the CSS class of the icon color (e.g. <c>text-danger</c>).
    /// </summary>
    /// <value>
    /// The icon color class.
    /// </value>
    public string IconColor { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the text is hidden on small screens (only the icon is shown there).
    /// </summary>
    /// <value><c>true</c> to hide the text on small screens (it becomes the <c>aria-label</c>); otherwise, <c>false</c>.</value>
    public bool IconMobileOnly { get; set; }

    /// <summary>
    /// Gets or sets the tag of the localized question of a confirm dialog that is shown before the action.
    /// </summary>
    /// <value>
    /// The tag of the question; sets <c>data-bs-toggle="confirm"</c>.
    /// </value>
    public string ReturnConfirmTag { get; set; }

    /// <summary>
    /// Gets or sets the page of the language file with the question, without it the one of the current page.
    /// </summary>
    /// <value>The page.</value>
    public string ReturnConfirmPage { get; set; }

    /// <summary>
    /// Gets or sets the text of the button (HTML, not encoded).
    /// </summary>
    /// <value>The text.</value>
    public string Text { get; set; }

    /// <summary>
    /// Gets or sets the url that is loaded, e.g. into an ajax modal (rendered as <c>data-url</c>).
    /// </summary>
    /// <value>
    /// The url.
    /// </value>
    public string BsTargetUrl { get; set; }

    /// <summary>
    /// Gets or sets the target of a collapse (<c>data-bs-target</c>, only used with <c>bs-toggle="collapse"</c>).
    /// </summary>
    /// <value>The selector of the target.</value>
    public string BsTarget { get; set; }

    /// <summary>
    /// Gets or sets the Bootstrap toggle (<c>data-bs-toggle</c>, e.g. <c>dropdown</c>, <c>collapse</c>, <c>ajax-modal</c>).
    /// </summary>
    /// <value>
    /// The toggle.
    /// </value>
    public string BsToggle { get; set; }

    /// <summary>
    /// Gets or sets what the button closes (<c>data-bs-dismiss</c>, e.g. <c>modal</c>).
    /// </summary>
    public string BsDismiss { get; set; }

    /// <summary>
    /// Gets or sets the content of a popover (<c>data-bs-content</c>, double quotes are replaced by single quotes).
    /// </summary>
    /// <value>The content of the popover.</value>
    public string BsContent { get; set; }

    /// <summary>
    /// Gets or sets the title (tooltip) as text that is not localized.
    /// </summary>
    /// <value>The title.</value>
    public string TitleNonLocalized { get; set; }

    /// <summary>
    ///    Gets or sets the Localized Page for the optional button text
    /// </summary>
    public string TextLocalizedPage { get; set; }

    /// <summary>
    ///    Gets or sets the Localized Tag for the optional button text
    /// </summary>
    public string TextLocalizedTag { get; set; }

    /// <summary>
    /// Gets or sets the value for <c>{0}</c> in the localized button text.
    /// </summary>
    public string TextParam0 { get; set; }

    /// <summary>
    ///    Gets or sets the Localized Page for the optional button title
    /// </summary>
    public string TitleLocalizedPage { get; set; }

    /// <summary>
    ///    Gets or sets the Localized Tag for the optional button title
    /// </summary>
    public string TitleLocalizedTag { get; set; }

    /// <summary>
    /// Gets or sets the value for <c>{0}</c> in the localized title (the text of <see cref="TitleLocalizedPage"/>, otherwise of the current page).
    /// </summary>
    public string TitleParam0 { get; set; }

    /// <summary>
    ///   Gets or sets ServiceLocator.
    /// </summary>
    /// 
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// The HTML helper.
    /// </summary>
    private readonly IHtmlHelper html;

    /// <summary>
    /// Gets or sets the view context.
    /// </summary>
    /// <value>The view context.</value>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; }

    /// <summary>
    /// Adds the classes, attributes, icon, text and title to the button.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <param name="output">
    /// The output.
    /// </param>
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        (this.html as IViewContextAware)?.Contextualize(this.ViewContext);

        var actionClass = GetAttributeValue(this.ButtonStyle);

        var cssClass = new StringBuilder();

        cssClass.Append(actionClass);

        // add unique id if not exists
        if (!output.Attributes.ContainsName("id"))
        {
            output.Attributes.SetAttribute("id", context.UniqueId);
        }

        if (output.Attributes.ContainsName("class"))
        {
            cssClass.Append($" {output.Attributes[HtmlAttribute.Class].Value}");
        }

        if (output.TagName == "a" && !output.Attributes.ContainsName("role"))
        {
            output.Attributes.SetAttribute(HtmlAttribute.Role, HtmlTag.Button);
        }

        if (this.ButtonSize != ButtonSize.Normal)
        {
            cssClass.Append($" {GetButtonSizeClass(this.ButtonSize)}");
        }

        if (cssClass.Length > 0)
        {
            output.Attributes.SetAttribute(HtmlAttribute.Class, cssClass.ToString());
        }

        // Write Confirm Dialog
        if (this.ReturnConfirmTag.IsSet())
        {
            this.BsToggle = "confirm";
            output.Attributes.SetAttribute("data-title", this.ReturnConfirmPage.IsSet()
                    ? this.Get<ILocalization>().GetText(this.ReturnConfirmPage, this.ReturnConfirmTag)
                    : this.Get<ILocalization>().GetText(this.ReturnConfirmTag));
            output.Attributes.SetAttribute("data-yes", this.Get<ILocalization>().GetText("YES"));
            output.Attributes.SetAttribute("data-no", this.Get<ILocalization>().GetText("NO"));
        }

        // Write Modal
        if (this.BsTargetUrl.IsSet())
        {
            output.Attributes.SetAttribute("data-url", $"{this.BsTargetUrl}");
        }

        // Write popover content
        if (this.BsContent.IsSet())
        {
            output.Attributes.SetAttribute("data-bs-content", this.BsContent.Replace("\"", "'"));
            output.Attributes.SetAttribute(HtmlAttribute.Tabindex, "0");
        }

        if (this.BsDismiss.IsSet())
        {
            output.Attributes.SetAttribute("data-bs-dismiss", this.BsDismiss);
        }

        // Write Dropdown
        if (this.BsToggle.IsSet())
        {
            output.Attributes.SetAttribute("data-bs-toggle", this.BsToggle);

            switch (this.BsToggle)
            {
                case "ajax-modal":
                    output.Attributes.SetAttribute(HtmlAttribute.Type, HtmlTag.Button);
                    break;
                case "dropdown":
                    output.Attributes.SetAttribute(HtmlAttribute.AriaExpanded, "false");
                    output.Attributes.SetAttribute(HtmlAttribute.Type, HtmlTag.Button);
                    output.Attributes.SetAttribute("data-bs-auto-close", "outside");
                    break;
                case "collapse":
                    output.Attributes.SetAttribute("data-bs-target", this.BsTarget);
                    output.Attributes.SetAttribute(HtmlAttribute.AriaExpanded, "false");
                    break;
                case "confirm":
                    if (!output.Attributes.ContainsName(HtmlAttribute.Type))
                    {
                        output.Attributes.SetAttribute(HtmlAttribute.Type, output.Attributes.ContainsName("formaction") ? "submit" : HtmlTag.Button);
                    }

                    break;
            }
        }
        else
        {
            if (!output.Attributes.ContainsName(HtmlAttribute.Type))
            {
                output.Attributes.SetAttribute(
                    HtmlAttribute.Type,
                    output.Attributes.ContainsName("formaction") ? "submit" : "button");
            }
        }

        // Render Icon or Icon with Badge
        if (this.Icon.IsSet())
        {
            output.Content.AppendHtml(this.IconBade.IsSet() ? this.html.IconBadge(this.Icon, this.IconBade) : this.RenderIcon());
        }

        // Render span
        var spanTextTag = new TagBuilder(HtmlTag.Span);

        if (this.TextLocalizedTag.IsSet() || this.Text.IsSet())
        {
            spanTextTag.AddCssClass(
                this.IconMobileOnly ? "ms-1 d-none d-lg-inline-block" : "ms-1");

            spanTextTag.TagRenderMode = TagRenderMode.Normal;
        }

        // Render Text
        if (this.TextLocalizedTag.IsSet())
        {
            if (this.TextParam0.IsSet())
            {
                if (this.TextLocalizedPage.IsSet())
                {
                    spanTextTag.InnerHtml.Append(
                        string.Format(this.Get<ILocalization>().GetText(this.TextLocalizedPage, this.TextLocalizedTag), this.TextParam0));
                }
                else
                {
                    spanTextTag.InnerHtml.Append(
                        this.Get<ILocalization>().GetTextFormatted(this.TextLocalizedTag, this.TextParam0));
                }
            }
            else
            {
                var text = this.TextLocalizedPage.IsSet()
                               ? this.Get<ILocalization>().GetText(this.TextLocalizedPage, this.TextLocalizedTag)
                               : this.Get<ILocalization>().GetText(this.TextLocalizedTag);

                spanTextTag.InnerHtml.Append(text);
            }
        }

        // Render normal Text
        if (this.Text.IsSet())
        {
            spanTextTag.InnerHtml.AppendHtml(this.Text);
        }

        if (this.TextLocalizedTag.IsSet() || this.Text.IsSet())
        {
            output.Content.AppendHtml(spanTextTag);

            // the text is hidden on small screens (display: none), so it is not the accessible name of the button there
            if (this.IconMobileOnly && !output.Attributes.ContainsName(HtmlAttribute.AriaLabel))
            {
                using var writer = new System.IO.StringWriter();
                spanTextTag.InnerHtml.WriteTo(writer, System.Text.Encodings.Web.HtmlEncoder.Default);

                output.Attributes.SetAttribute(
                    HtmlAttribute.AriaLabel,
                    System.Net.WebUtility.HtmlDecode(writer.ToString()));
            }
        }

        if (this.TitleNonLocalized.IsSet())
        {
            output.Attributes.SetAttribute(HtmlAttribute.Title, this.TitleNonLocalized);
        }

        // Render Title
        if (this.TitleLocalizedTag.IsNotSet())
        {
            return;
        }

        if (this.TitleParam0.IsSet())
        {
            // the text of the given page (like the text of the button), otherwise of the current page
            var title = this.TitleLocalizedPage.IsSet()
                            ? string.Format(
                                this.Get<ILocalization>().GetText(this.TitleLocalizedPage, this.TitleLocalizedTag),
                                this.TitleParam0)
                            : this.Get<ILocalization>().GetTextFormatted(this.TitleLocalizedTag, this.TitleParam0);

            output.Attributes.SetAttribute(HtmlAttribute.Title, title);
        }
        else
        {
            var title = this.TitleLocalizedPage.IsSet()
                            ? this.Get<ILocalization>().GetText(this.TitleLocalizedPage, this.TitleLocalizedTag)
                            : this.Get<ILocalization>().GetText(this.TitleLocalizedTag);

            output.Attributes.SetAttribute(HtmlAttribute.Title, title);
        }
    }

    /// <summary>
    /// Renders the icon of the button (with a margin after it if the button has a text).
    /// </summary>
    /// <returns>The <c>i</c> tag.</returns>
    public TagBuilder RenderIcon()
    {
        var iconColorClass = this.IconColor.IsSet() ? $" {this.IconColor}" : this.IconColor;

        var iconCssClass = this.IconCssClass.IsSet() ? this.IconCssClass : "fa";

        var iconTag = new TagBuilder(HtmlTag.I);

        // space separator only for icon + text
        if (this.TextLocalizedTag.IsSet() || this.Text.IsSet())
        {
            iconTag.AddCssClass($"{iconCssClass} fa-{this.Icon} {iconColorClass} me-1");
        }
        else
        {
            iconTag.AddCssClass($"{iconCssClass} fa-{this.Icon} {iconColorClass}");
        }

        iconTag.TagRenderMode = TagRenderMode.Normal;

        return iconTag;
    }

    /// <summary>
    /// Gets the CSS classes of the button style.
    /// </summary>
    /// <param name="mode">The button style.</param>
    /// <returns>The CSS classes, an empty string for <see cref="YAF.Types.Constants.ButtonStyle.None"/>.</returns>
    private static string GetAttributeValue(ButtonStyle mode)
    {
        return mode switch
            {
                ButtonStyle.Primary => "btn btn-primary",
                ButtonStyle.Secondary => "btn btn-secondary",
                ButtonStyle.OutlineSecondary => "btn btn-outline-secondary",
                ButtonStyle.Success => "btn btn-success",
                ButtonStyle.OutlineSuccess => "btn btn-outline-success",
                ButtonStyle.Danger => "btn btn-danger",
                ButtonStyle.Warning => "btn btn-warning",
                ButtonStyle.Info => "btn btn-info",
                ButtonStyle.OutlineInfo => "btn btn-outline-info",
                ButtonStyle.Light => "btn btn-light",
                ButtonStyle.Dark => "btn btn-dark",
                ButtonStyle.Link => "btn btn-link",
                _ => string.Empty
            };
    }

    /// <summary>
    /// Gets the CSS class of the button size.
    /// </summary>
    /// <param name="size">
    /// The size.
    /// </param>
    /// <returns>
    /// The CSS class, an empty string for the normal size.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    /// The size is not a known value.
    /// </exception>
    private static string GetButtonSizeClass(ButtonSize size)
    {
        return size switch
            {
                ButtonSize.Normal => string.Empty,
                ButtonSize.Large => "btn-lg",
                ButtonSize.Small => "btn-sm",
                _ => throw new InvalidOperationException()
            };
    }
}