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
namespace YAF.Web.Controls;

/// <summary>
/// Shows a Reporters for reported posts
/// </summary>
public class BaseReportedPosts : BaseUserControl
{
    /// <summary>
    ///   Gets or sets MessageID.
    /// </summary>
    public virtual int MessageID { get; set; }

    /// <summary>
    ///   Gets or sets Resolved.
    /// </summary>
    public virtual string Resolved { get; set; }

    /// <summary>
    ///   Gets or sets ResolvedBy. It returns UserID as string value
    /// </summary>
    public virtual int? ResolvedBy { get; set; }

    /// <summary>
    ///   Gets or sets ResolvedDate.
    /// </summary>
    public virtual string ResolvedDate { get; set; }

    /// <summary>
    /// The render.
    /// </summary>
    /// <param name="writer">
    /// The writer.
    /// </param>
    override protected void Render(HtmlTextWriter writer)
    {
        var reportersList = this.GetRepository<User>().MessageReporters(this.MessageID);

        if (!reportersList.Any())
        {
            return;
        }

        writer.BeginRender();

        reportersList.ForEach(
            reporter =>
                {
                    writer.WriteLine("""<div class="alert alert-secondary" role="alert">""");

                    string howMany = null;
                    if (reporter.Item1.ReportedNumber > 1)
                    {
                        howMany = $"({this.GetTextFormatted("REPORTED_TIMES", reporter.Item1.ReportedNumber)})";
                    }

                    var reporterName = reporter.Item2.DisplayOrUserName();

                    // If the message was previously resolved we have not null string
                    // and can add an info about last user who resolved the message
                    if (this.ResolvedDate.IsSet() && DateTime.Parse(this.ResolvedDate, CultureInfo.CurrentCulture) > DateTime.MinValue)
                    {
                        var resolvedBy = this.ResolvedBy.HasValue
                                             ? this.GetRepository<User>().GetById(this.ResolvedBy.Value)
                                             : null;

                        // the user who resolved the older report may be deleted
                        if (resolvedBy != null)
                        {
                            var resolvedByName = resolvedBy.DisplayOrUserName();

                            writer.Write(
                                """<span class="fw-bold me-2">{0}</span><a href="{1}">{2}</a> : {3}""",
                                this.GetText("RESOLVEDBY"),
                                this.Get<LinkBuilder>().GetUserProfileLink(resolvedBy.ID, resolvedByName),
                                this.HtmlEncode(resolvedByName),
                                this.Get<IDateTimeService>().FormatDateTimeTopic(this.ResolvedDate));
                        }
                    }

                    writer.Write(
                        @"<span class=""fw-bold mx-2"">{3}</span><a href=""{1}"" class=""me-2"">{0}</a><em>{2}</em>",
                        this.HtmlEncode(reporterName),
                        this.Get<LinkBuilder>().GetUserProfileLink(reporter.Item2.ID, reporterName),
                        howMany,
                        this.GetText("REPORTEDBY"));

                    writer.Write(
                        @"<a class=""btn btn-secondary btn-sm ms-2"" href=""{1}""><i class=""fa fa-envelope""></i>&nbsp;{2} {0}</a>",
                        this.HtmlEncode(reporterName),
                        this.Get<LinkBuilder>().GetLink(
                            ForumPages.PostPrivateMessage,
                            new { u = reporter.Item2.ID, r = this.MessageID }),
                        this.GetText("REPLYTO"));

                    // a "|" in the text of a report is part of the text (it was split there, the rest was shown as another
                    // report with the date "[error]")
                    ReportTextHelper.Parse(reporter.Item1.ReportText).ForEach(
                        report =>
                            {
                                if (report.Date.HasValue)
                                {
                                    writer.Write(
                                        @"<p class=""card-text"">@<span class=""ps-1"">{0}</span></p>",
                                        this.Get<IDateTimeService>().FormatDateTimeTopic(report.Date.Value));
                                }

                                writer.Write(@"<p class=""card-text"">");

                                // the text of the user (stored as typed)
                                writer.Write(this.HtmlEncode(report.Text));

                                writer.WriteLine(@"</p>");
                            });

                    writer.Write("</div>");
                });

        // render controls...
        base.Render(writer);

        writer.EndRender();
    }
}