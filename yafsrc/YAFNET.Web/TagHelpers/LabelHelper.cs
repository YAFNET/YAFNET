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

using Microsoft.AspNetCore.Mvc.ViewFeatures;

/// <summary>
/// Fills a <c>label</c> with the <c>localized-tag</c> attribute with the localized text and, with
/// <c>info-button</c>, an info button with the help text of the tag.
/// </summary>
[HtmlTargetElement("label", Attributes = "localized-tag")]
public class LabelHelper : TagHelper, IHaveServiceLocator, ILocalizationSupport
{
    /// <summary>
    /// Initializes a new instance of the <see cref="LabelHelper"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    /// <param name="htmlHelper">
    /// The html helper (to render the info icon).
    /// </param>
    public LabelHelper(IServiceLocator serviceLocator, IHtmlHelper htmlHelper)
    {
        this.ServiceLocator = serviceLocator;
        this.html = htmlHelper;
    }

    /// <summary>
    /// Gets or sets a value indicating whether the text contains BB code (not used).
    /// </summary>
    public bool EnableBBCode { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to show an info button with the help text (the text of the tag
    /// <c>{tag}_HELP</c>) as tooltip.
    /// </summary>
    /// <value><c>true</c> to show the info button if the help text exists; otherwise, <c>false</c>.</value>
    public bool InfoButton { get; set; }

    /// <summary>
    /// Gets or sets the page of the localized text (the page of the current page if not set).
    /// </summary>
    public string LocalizedPage { get; set; }

    /// <summary>
    /// Gets or sets the tag of the localized text.
    /// </summary>
    public string LocalizedTag { get; set; }

    /// <summary>
    /// Gets or sets the value for <c>{0}</c> in the text.
    /// </summary>
    public string Param0 { get; set; }

    /// <summary>
    /// Gets or sets the value for <c>{1}</c> in the text.
    /// </summary>
    public string Param1 { get; set; }

    /// <summary>
    /// Gets or sets the value for <c>{2}</c> in the text.
    /// </summary>
    public string Param2 { get; set; }

    private readonly IHtmlHelper html;

    /// <summary>
    ///   Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Gets or sets the view context.
    /// </summary>
    /// <value>The view context.</value>
    [HtmlAttributeNotBound]
    [ViewContext]
    public ViewContext ViewContext { get; set; }

    /// <summary>
    /// Replaces the content of the label with the (encoded) localized text and adds the info button.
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

        // Render Text
        if (this.LocalizedTag.IsNotSet())
        {
            return;
        }

        output.Content.Clear();

        var text = this.LocalizedPage.IsSet()
                       ? this.Get<ILocalization>().GetText(this.LocalizedPage, this.LocalizedTag)
                       : this.Get<ILocalization>().GetText(this.LocalizedTag);

        output.Content.Append(text.FormatWith(this.Param0, this.Param1, this.Param2));

        if (!this.InfoButton)
        {
            return;
        }

        // Render help Label (info tooltip)
        var tooltip = this.Get<ILocalization>().GetText(this.LocalizedPage, $"{this.LocalizedTag}_HELP");

        if (!tooltip.IsSet())
        {
            return;
        }

        var button = new TagBuilder(HtmlTag.Button);

        button.AddCssClass("btn btn-sm");
        button.MergeAttribute(HtmlAttribute.Type, HtmlTag.Button);
        button.MergeAttribute(HtmlAttribute.Title, tooltip);
        button.MergeAttribute("data-bs-html", "true");
        button.MergeAttribute("data-bs-toggle", "tooltip");
        button.MergeAttribute("data-bs-placement", "right");

        button.InnerHtml.AppendHtml(this.html.Icon("info-circle", "text-info", iconSize: "fa-lg"));

        output.Content.AppendHtml(button);
    }
}