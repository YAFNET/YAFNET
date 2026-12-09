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

using System.Net;
using System.Text.Json;

/// <summary>
/// Renders an <c>option</c> with the <c>item</c> attribute for the Choices.js select: the text, value and selected
/// state of the item, and the label with an icon, a flag or an image in <c>data-custom-properties</c>.
/// </summary>
[HtmlTargetElement("option", Attributes = "item")]
public class OptionTagHelper : TagHelper, IHaveServiceLocator
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OptionTagHelper"/> class.
    /// </summary>
    /// <param name="serviceLocator">
    /// The service locator.
    /// </param>
    public OptionTagHelper(IServiceLocator serviceLocator)
    {
        this.ServiceLocator = serviceLocator;
    }

    /// <summary>
    /// Gets or sets the select list item of the option.
    /// </summary>
    [HtmlAttributeName("item")]
    public SelectListItem Item { get; set; }

    /// <summary>
    /// Gets or sets the name of the icon shown before the text (without the <c>fa-</c> prefix).
    /// </summary>
    /// <value>The name of the icon; if not set, the value of the item is used as image url.</value>
    public string IconName { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether to show a country flag (the value of the item is the country code).
    /// </summary>
    public bool IsFlagIcon { get; set; }

    /// <summary>
    ///   Gets or sets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator { get; set; }

    /// <summary>
    /// Sets the <c>data-custom-properties</c> label (for items with a value) and the <c>selected</c> attribute.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <param name="output">
    /// The output.
    /// </param>
    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (this.Item.Value.IsSet())
        {
            // the label is shown as html by the select script: the texts (e.g. names of forums and categories)
            // and values are encoded, the json is serialized (a quote in a name broke it)
            var text = WebUtility.HtmlEncode(this.Item.Text);
            var value = WebUtility.HtmlEncode(this.Item.Value);

            string label;

            if (this.IsFlagIcon)
            {
                label = $"<span class='fi fi-{value.ToLower()} mx-2'></span>{text}";
            }
            else
            {
                label = this.IconName.IsSet()
                            ? $"<i class='fas fa-{WebUtility.HtmlEncode(this.IconName)} text-secondary mx-2'></i>{text}"
                            : $"<img src='{value}' alt='{text}' class='ms-2' />&nbsp;<span class='ms-2'>{text}</span>";
            }

            output.Attributes.SetAttribute("data-custom-properties", JsonSerializer.Serialize(new { label }));
        }

        if (this.Item.Selected)
        {
            output.Attributes.SetAttribute("selected", "selected");
        }
    }
}