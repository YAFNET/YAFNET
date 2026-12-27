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

namespace YAF.Core.Handlers;

using System;
using System.Net;
using System.Web.SessionState;

/// <summary>
/// YAF Resource Handler for all kind of Stuff (Avatars, Attachments, Albums, etc.)
/// </summary>
public class ResourceHandler : IHttpHandler, IReadOnlySessionState, IHaveServiceLocator
{
    /// <summary>
    ///   Gets a value indicating whether IsReusable.
    /// </summary>
    public bool IsReusable => false;

    /// <summary>
    /// Gets ServiceLocator.
    /// </summary>
    public IServiceLocator ServiceLocator => BoardContext.Current.ServiceLocator;

    /// <summary>
    /// The process request.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    public void ProcessRequest(HttpContext context)
    {
        if (this.Get<ISession>().LastVisit.HasValue)
        {
            // defaults
            var previewCropped = false;
            var localizationFile = "english.json";

            if (context.Session["imagePreviewCropped"] is bool)
            {
                previewCropped = context.Session["imagePreviewCropped"].ToType<bool>();
            }

            if (context.Session["localizationFile"] is string)
            {
                localizationFile = context.Session["localizationFile"].ToString();
            }

            if (context.Session["localizationFile"] is string)
            {
                localizationFile = context.Session["localizationFile"].ToString();
            }

            /////////////
            if (context.Request.QueryString.Exists("userinfo"))
            {
                this.Get<IResources>().GetUserInfo(context);
            }
            else if (context.Request.QueryString.Exists("bbcodelist"))
            {
                this.Get<IResources>().GetCustomBBCodes(context);
            }
            else if (context.Request.QueryString.Exists("users"))
            {
                this.Get<IResources>().GetMentionUsers(context);
            }
            else if (context.Request.QueryString.Exists("u"))
            {
                this.Get<IResources>().GetResponseLocalAvatar(context);
            }
            else if (context.Request.QueryString.Exists("avatar"))
            {
                this.Get<IResources>().GetTextAvatar(context);
            }
            else if (context.Request.QueryString.Exists("a"))
            {
                this.Get<IAttachment>().GetResponseAttachment(context);
            }
            else if (context.Request.QueryString.Exists("i"))
            {
                // the access is checked for each user: another user of the same browser must not get the cached image
                var etagCodeCode =
                    $"{context.Request.QueryString.GetFirstOrDefault("i")}-{BoardContext.Current.PageUserID}";

                if (!CheckETagCode(context, etagCodeCode))
                {
                    this.Get<IAttachment>().GetResponseImage(context);
                }
            }
            else if (context.Request.QueryString.Exists("p"))
            {
                var etagCodeCode =
                    $"{context.Request.QueryString.GetFirstOrDefault("p")}{localizationFile.GetHashCode()}-{BoardContext.Current.PageUserID}";

                if (!CheckETagCode(context, etagCodeCode))
                {
                    this.Get<IAlbum>().GetResponseImagePreview(context, localizationFile, previewCropped);
                }
            }
            else if (context.Request.QueryString.Exists("cover") && context.Request.QueryString.Exists("album"))
            {
                var etagCode =
                    $"{context.Request.QueryString.GetFirstOrDefault("cover")}{localizationFile.GetHashCode()}";

                // without a cover it is a random image of the album
                if (context.Request.QueryString.GetFirstOrDefault("cover") == "0" || !CheckETagCode(context, etagCode))
                {
                    // album cover
                    this.Get<IAlbum>().GetAlbumCover(context, localizationFile, previewCropped);
                }
            }
            else if (context.Request.QueryString.Exists("imgprv"))
            {
                // album image preview
                var etagCode =
                    $"{context.Request.QueryString.GetFirstOrDefault("imgprv")}{localizationFile.GetHashCode()}";

                if (!CheckETagCode(context, etagCode))
                {
                    this.Get<IAlbum>().GetAlbumImagePreview(context, localizationFile, previewCropped);
                }
            }
            else if (context.Request.QueryString.Exists("image"))
            {
                var etagCode = $"{context.Request.QueryString.GetFirstOrDefault("image")}";

                if (!CheckETagCode(context, etagCode))
                {
                    // album image
                    this.Get<IAlbum>().GetAlbumImage(context);
                }
            }
        }
        else
        {
            // they don't have a session...
            context.Response.Write(
                "Please do not link directly to this resource. You must have a session in the forum.");
        }
    }

    /// <summary>
    /// Check if the eTag Code that sent from the client is match to the current eTag Code.
    ///   If so, set the status code to 'Not Modified' and stop the response.
    /// </summary>
    /// <param name="context">
    /// The context.
    /// </param>
    /// <param name="etagCode">
    /// The eTag Code.
    /// </param>
    /// <returns>
    /// The check eTag code.
    /// </returns>
    private static bool CheckETagCode(HttpContext context, string etagCode)
    {
        var ifNoneMatch = context.Request.Headers["If-None-Match"];

        // the browser sends the ETag as it was sent to it: in quotation marks (without them it never matched), a
        // proxy that compresses the answer marks it as weak
        var etag = $"\"{etagCode}\"";

        if (ifNoneMatch.IsNotSet() || !ifNoneMatch.Split(',').Select(x => x.Trim())
                .Any(x => x.Equals(etag, StringComparison.Ordinal) || x.Equals($"W/{etag}", StringComparison.Ordinal)))
        {
            return false;
        }

        if (context.Request.QueryString.Exists("v"))
        {
            return false;
        }

        context.Response.AppendHeader("Content-Length", "0");
        context.Response.StatusCode = HttpStatusCode.NotModified.ToType<int>();
        context.Response.StatusDescription = "Not modified";
        context.Response.SuppressContent = true;
        context.Response.SetPrivateETag(etag);
        context.Response.Flush();

        return true;
    }
}